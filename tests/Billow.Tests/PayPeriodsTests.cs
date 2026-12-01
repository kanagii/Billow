using Billow.Services;
using Xunit;

namespace Billow.Tests;

public class PayPeriodsTests
{
    static DateTime D(int y, int m, int d) => new(y, m, d);
    static readonly int[] Semi = { 15, 31 };   // the common 15th / end-of-month payroll

    static ScheduledBill Bill(string name, DateTime anchor, decimal php, string cycle = "Monthly", string method = "GCash", DateTime? trialEnd = null)
        => new(name, anchor, cycle, php, method, trialEnd);

    [Fact] public void Normalize_DropsInvalid_Dedupes_Sorts() =>
        Assert.Equal(new[] { 5, 15, 31 }, PayPeriods.Normalize(new[] { 31, 0, 15, 15, 40, 5, -1 }));

    [Fact] public void Payday31_IsLastDayOfShortMonths()
    {
        Assert.Equal(D(2027, 2, 28), PayPeriods.PaydayIn(2027, 2, 31));
        Assert.Equal(D(2028, 2, 29), PayPeriods.PaydayIn(2028, 2, 31));
        Assert.Equal(D(2027, 4, 30), PayPeriods.PaydayIn(2027, 4, 31));
    }

    [Fact] public void LastPayday_PaydayItselfCounts() =>
        Assert.Equal(D(2027, 3, 15), PayPeriods.LastPaydayOnOrBefore(D(2027, 3, 15), Semi));

    [Fact] public void LastPayday_EarlyInMonth_IsPreviousMonthEnd() =>
        Assert.Equal(D(2027, 2, 28), PayPeriods.LastPaydayOnOrBefore(D(2027, 3, 3), Semi));

    [Fact] public void NextPayday_IsStrictlyAfter()
    {
        Assert.Equal(D(2027, 3, 31), PayPeriods.NextPaydayAfter(D(2027, 3, 15), Semi));
        Assert.Equal(D(2027, 4, 15), PayPeriods.NextPaydayAfter(D(2027, 3, 31), Semi));
    }

    [Fact] public void NextPayday_YearRollover() =>
        Assert.Equal(D(2028, 1, 10), PayPeriods.NextPaydayAfter(D(2027, 12, 10), new[] { 10 }));

    [Fact] public void Payday30And31_InFebruary_AreOneDate()
    {
        var days = new[] { 30, 31 };
        Assert.Equal(D(2027, 2, 28), PayPeriods.LastPaydayOnOrBefore(D(2027, 3, 5), days));
        Assert.Equal(D(2027, 3, 30), PayPeriods.NextPaydayAfter(D(2027, 2, 28), days));
    }

    [Fact] public void Plan_SplitsBillsIntoPeriods()
    {
        var bills = new[]
        {
            Bill("Netflix", D(2027, 1, 5), 549m),
            Bill("Spotify", D(2027, 1, 20), 169m, method: "Maya"),
        };
        var plan = PayPeriods.Plan(bills, Semi, today: D(2027, 3, 16));

        Assert.Equal(D(2027, 3, 15), plan[0].Start);
        Assert.Equal(D(2027, 3, 31), plan[0].NextPayday);
        Assert.Equal(D(2027, 3, 30), plan[0].End);
        Assert.Equal(new[] { "Spotify" }, plan[0].Charges.Select(c => c.Name));

        Assert.Equal(D(2027, 3, 31), plan[1].Start);
        Assert.Equal(D(2027, 4, 15), plan[1].NextPayday);
        Assert.Equal(new[] { "Netflix" }, plan[1].Charges.Select(c => c.Name));
        Assert.Equal(D(2027, 4, 5), plan[1].Charges[0].Date);
    }

    [Fact] public void Plan_BillsBeforeToday_AreMarkedPaid_TodayIsStillDue()
    {
        var bills = new[] { Bill("A", D(2027, 1, 16), 100m), Bill("B", D(2027, 1, 20), 200m) };
        var p = PayPeriods.Plan(bills, Semi, today: D(2027, 3, 20))[0];
        Assert.Equal(300m, p.Total);
        Assert.Equal(200m, p.StillDue);
        Assert.True(p.Charges.Single(c => c.Name == "A").AlreadyPaid);
        Assert.False(p.Charges.Single(c => c.Name == "B").AlreadyPaid);
    }

    [Fact] public void Plan_WeeklyBill_CountsEveryWeek()
    {
        var p = PayPeriods.Plan(new[] { Bill("Load", D(2027, 3, 1), 50m, "Weekly") }, Semi, today: D(2027, 3, 15))[0];
        // Mar 15 to Mar 30: Mar 15, 22, 29
        Assert.Equal(3, p.Charges.Count);
        Assert.Equal(150m, p.Total);
    }

    [Fact] public void Plan_YearlyBill_OnlyInItsPeriod()
    {
        var bills = new[] { Bill("Domain", D(2026, 4, 2), 1200m, "Yearly") };
        var plan = PayPeriods.Plan(bills, Semi, today: D(2027, 3, 20), count: 3);
        Assert.Empty(plan[0].Charges);
        Assert.Single(plan[1].Charges);
        Assert.Empty(plan[2].Charges);
    }

    [Fact] public void Plan_Trial_ChargesFromTrialEnd_AndIsFlagged()
    {
        var bills = new[] { Bill("Trial", D(2027, 3, 1), 300m, trialEnd: D(2027, 3, 18)) };
        var p = PayPeriods.Plan(bills, Semi, today: D(2027, 3, 16))[0];
        var c = Assert.Single(p.Charges);
        Assert.Equal(D(2027, 3, 18), c.Date);
        Assert.True(c.IsTrialConversion);
    }

    [Fact] public void Plan_MonthEndBill_DoesNotDrift()
    {
        var bills = new[] { Bill("Gym", D(2027, 1, 31), 1500m) };
        // Periods: Apr 15-29, Apr 30-May 14, May 15-30, May 31-Jun 14
        var plan = PayPeriods.Plan(bills, Semi, today: D(2027, 4, 16), count: 4);
        Assert.Equal(new[] { D(2027, 4, 30), D(2027, 5, 31) }, plan.SelectMany(p => p.Charges).Select(c => c.Date));
        Assert.Equal(D(2027, 5, 31), plan[3].Charges.Single().Date);
    }

    [Fact] public void ByMethod_GroupsStillDue_LargestFirst()
    {
        var bills = new[]
        {
            Bill("A", D(2027, 1, 20), 100m, method: "GCash"),
            Bill("B", D(2027, 1, 21), 500m, method: "Maya"),
            Bill("C", D(2027, 1, 22), 150m, method: "GCash"),
        };
        var p = PayPeriods.Plan(bills, Semi, today: D(2027, 3, 16))[0];
        Assert.Equal(new[] { ("Maya", 500m), ("GCash", 250m) }, p.ByMethod);
    }

    [Fact] public void Leftover_NeedsPayAmount()
    {
        var p = PayPeriods.Plan(new[] { Bill("A", D(2027, 1, 20), 1000m) }, Semi, today: D(2027, 3, 16))[0];
        Assert.Null(p.Leftover(null));
        Assert.Equal(14000m, p.Leftover(15000m));
    }

    [Fact] public void IsHeavy_WhenOnePeriodCarriesMostBills()
    {
        var bills = new[]
        {
            Bill("Big", D(2027, 1, 20), 2000m),
            Bill("Small", D(2027, 1, 5), 200m),
        };
        var plan = PayPeriods.Plan(bills, Semi, today: D(2027, 3, 16));
        Assert.True(PayPeriods.IsHeavy(plan[0], plan));
        Assert.False(PayPeriods.IsHeavy(plan[1], plan));
    }

    [Fact] public void IsHeavy_NeverWithOnePeriodOrNoBills()
    {
        var one = PayPeriods.Plan(new[] { Bill("A", D(2027, 1, 20), 100m) }, Semi, D(2027, 3, 16), count: 1);
        Assert.False(PayPeriods.IsHeavy(one[0], one));
        var none = PayPeriods.Plan(Array.Empty<ScheduledBill>(), Semi, D(2027, 3, 16));
        Assert.False(PayPeriods.IsHeavy(none[0], none));
    }

    [Fact] public void SinglePayday_PeriodIsAMonth()
    {
        var p = PayPeriods.Plan(Array.Empty<ScheduledBill>(), new[] { 25 }, D(2027, 3, 10))[0];
        Assert.Equal(D(2027, 2, 25), p.Start);
        Assert.Equal(D(2027, 3, 25), p.NextPayday);
    }
}
