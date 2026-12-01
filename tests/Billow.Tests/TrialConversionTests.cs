using Billow.Services;
using Xunit;

namespace Billow.Tests;

/// <summary>Expired-trial handling: one rule (TrialConversion) shared by the model, totals, alerts and the payday planner.</summary>
public class TrialConversionTests
{
    static DateTime D(int y, int m, int d) => new(y, m, d);
    static readonly DateTime Today = D(2027, 3, 10);

    // What the Subscription model computes, without the Supabase model (same calls, same order).
    static (BillingState State, DateTime Next) Eval(DateTime trialEnd, bool autoRenew, string cycle = "Monthly", DateTime? today = null)
    {
        var t = today ?? Today;
        var state = TrialConversion.State(trialRecord: true, trialEnd, autoRenew, t);
        var anchor = TrialConversion.Anchor(true, trialEnd, billingAnchor: null, nextBillingDate: trialEnd);
        return (state, TrialConversion.NextCharge(state, anchor, cycle, t));
    }

    // 1. Not expired
    [Fact] public void Trial_NotExpired_StaysTrial_ChargesOnEndDate()
    {
        var (state, next) = Eval(D(2027, 3, 15), autoRenew: true);
        Assert.Equal(BillingState.Trial, state);
        Assert.Equal(D(2027, 3, 15), next);
        Assert.False(TrialConversion.CountsInTotals(state));
        Assert.True(TrialConversion.ExpectsCharge(state, autoRenew: true));
    }

    // 2. Expiring today: still a trial (last chance to cancel), first charge is today
    [Fact] public void Trial_ExpiringToday_IsStillTrial_ChargeToday()
    {
        var (state, next) = Eval(Today, autoRenew: true);
        Assert.Equal(BillingState.Trial, state);
        Assert.Equal(Today, next);
    }

    // 3. Expired yesterday: paid, next charge one cycle after the trial end
    [Fact] public void Trial_ExpiredYesterday_IsPaid_NextChargeNextCycle()
    {
        var (state, next) = Eval(D(2027, 3, 9), autoRenew: true);
        Assert.Equal(BillingState.Paid, state);
        Assert.Equal(D(2027, 4, 9), next);
        Assert.True(TrialConversion.CountsInTotals(state));
    }

    // 4. Expired several cycles ago: rolls forward without drift
    [Fact] public void Trial_ExpiredMonthsAgo_RollsForwardFromTrialEnd()
    {
        var (state, next) = Eval(D(2026, 11, 20), autoRenew: true);
        Assert.Equal(BillingState.Paid, state);
        Assert.Equal(D(2027, 3, 20), next);
    }

    [Fact] public void Trial_ExpiredSeveralDaysAgo_Weekly()
    {
        var (state, next) = Eval(D(2027, 3, 1), autoRenew: true, cycle: "Weekly");
        Assert.Equal(BillingState.Paid, state);
        Assert.Equal(D(2027, 3, 15), next);   // Mar 1, 8, 15
    }

    // 5. Expired with auto-renew off: lapsed, no invented charge, not in totals
    [Fact] public void Trial_Expired_AutoRenewOff_LapsesWithoutCharge()
    {
        var (state, _) = Eval(D(2027, 3, 9), autoRenew: false);
        Assert.Equal(BillingState.TrialLapsed, state);
        Assert.False(TrialConversion.CountsInTotals(state));
        Assert.False(TrialConversion.ExpectsCharge(state, autoRenew: false));
    }

    [Fact] public void Trial_Running_AutoRenewOff_ExpectsNoCharge() =>
        Assert.False(TrialConversion.ExpectsCharge(Eval(D(2027, 3, 12), autoRenew: false).State, autoRenew: false));

    // 6. Monthly and yearly after conversion
    [Fact] public void Yearly_AfterConversion()
    {
        var (state, next) = Eval(D(2026, 6, 1), autoRenew: true, cycle: "Yearly");
        Assert.Equal(BillingState.Paid, state);
        Assert.Equal(D(2027, 6, 1), next);
    }

    [Fact] public void Yearly_ConvertedLastYear_ChargedAgainToday() =>
        Assert.Equal(Today, Eval(D(2026, 3, 10), autoRenew: true, cycle: "Yearly").Next);

    // 7. Month-end recurrence after conversion
    [Fact] public void MonthEnd_TrialEndJan31_RenewsMonthEndWithoutDrift()
    {
        Assert.Equal(D(2027, 2, 28), Eval(D(2027, 1, 31), true, today: D(2027, 2, 1)).Next);
        Assert.Equal(D(2027, 3, 31), Eval(D(2027, 1, 31), true, today: D(2027, 3, 1)).Next);   // not Mar 28
        Assert.Equal(D(2027, 4, 30), Eval(D(2027, 1, 31), true, today: D(2027, 4, 1)).Next);
    }

    // Paid rows ignore trial fields and keep their own anchor
    [Fact] public void PaidRecord_UsesBillingAnchor()
    {
        var anchor = TrialConversion.Anchor(trialRecord: false, trialEnd: null, billingAnchor: D(2027, 1, 31), nextBillingDate: D(2027, 2, 28));
        Assert.Equal(D(2027, 1, 31), anchor);
        Assert.Equal(BillingState.Paid, TrialConversion.State(false, null, autoRenew: false, Today));
        Assert.Equal(D(2027, 3, 31), TrialConversion.NextCharge(BillingState.Paid, anchor, "Monthly", Today));
    }

    [Fact] public void TrialRecord_WithoutEndDate_IsTreatedAsPaid() =>
        Assert.Equal(BillingState.Paid, TrialConversion.State(true, null, true, Today));

    [Fact] public void TimeOfDay_IsIgnored()
    {
        var state = TrialConversion.State(true, D(2027, 3, 10).AddHours(23), true, D(2027, 3, 10).AddHours(1));
        Assert.Equal(BillingState.Trial, state);
    }

    // 8. Consistency: the planner's next charge equals the model's, and totals include converted trials only
    [Fact] public void PayPeriods_AgreesWithModel_ForConvertedTrial()
    {
        var trialEnd = D(2027, 1, 31);
        var (_, modelNext) = Eval(trialEnd, autoRenew: true, today: D(2027, 3, 1));
        var bill = new ScheduledBill("Trial", trialEnd, "Monthly", 300m, "GCash", TrialEnd: trialEnd);
        var plannerNext = PayPeriods.ChargesBetween(bill, D(2027, 3, 1), D(2027, 5, 1)).First().Date;
        Assert.Equal(modelNext, plannerNext);
    }

    [Fact] public void PayPeriods_AgreesWithModel_ForRunningTrial()
    {
        var trialEnd = D(2027, 3, 18);
        var bill = new ScheduledBill("Trial", trialEnd, "Monthly", 300m, "GCash", TrialEnd: trialEnd);
        var first = PayPeriods.ChargesBetween(bill, Today, D(2027, 5, 1)).First();
        Assert.Equal(Eval(trialEnd, true).Next, first.Date);
        Assert.True(first.IsTrialConversion);
    }

    [Fact] public void Totals_IncludeConvertedTrial_ExcludeRunningAndLapsed()
    {
        var rows = new (DateTime End, bool AutoRenew, decimal Amount)[]
        {
            (D(2027, 3, 1), true, 300m),    // converted: counts
            (D(2027, 3, 20), true, 500m),   // running: not yet
            (D(2027, 3, 1), false, 700m),   // lapsed: never
        };
        var lines = rows.Where(r => TrialConversion.CountsInTotals(TrialConversion.State(true, r.End, r.AutoRenew, Today)))
                        .Select(r => new BillingLine(r.Amount, "Monthly", "PHP"));
        var totals = Finance.Total(lines);
        Assert.Equal(300m, totals.MonthlyPhp);
        Assert.Equal(3600m, totals.YearlyPhp);
    }
}

public class ActionMessagesTests
{
    [Fact] public void NetworkFailure_IsConnectionMessage_WithoutRawText()
    {
        var m = ActionMessages.Failure(SubAction.Pause, "Netflix", new HttpRequestException("TypeError: Failed to fetch"));
        Assert.Equal("Couldn't pause Netflix. Nothing was changed. " + ActionMessages.Offline, m);
    }

    [Fact] public void ServerError_NeverLeaksDetails()
    {
        var m = ActionMessages.Failure(SubAction.Archive, "Spotify", new Exception("{\"code\":\"23514\",\"message\":\"new row violates check constraint \\\"subscriptions_status_check\\\"\"}"));
        Assert.DoesNotContain("23514", m);
        Assert.DoesNotContain("constraint", m);
        Assert.Equal("Couldn't archive Spotify. Nothing was changed. Please try again.", m);
    }

    [Fact] public void ExpiredSession_SaysSignInAgain() =>
        Assert.Contains("Sign in again", ActionMessages.Failure(SubAction.Delete, "iCloud", new Exception("JWT expired")));

    [Fact] public void Rls_SaysPermission() =>
        Assert.Contains("permission", ActionMessages.Failure(SubAction.End, "X", new Exception("new row violates row-level security policy")));

    [Fact] public void LoadFailure_BadKey_PointsToConfig() =>
        Assert.Contains("appsettings.json", ActionMessages.LoadFailed(new Exception("Invalid API key")));

    [Fact] public void Save_Network() =>
        Assert.Equal("Your changes couldn't be saved. " + ActionMessages.Offline, ActionMessages.SaveFailed(new Exception("Load failed")));
}
