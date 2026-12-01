namespace Billow.Services;

/// <summary>Where a subscription is in its billing life on a given day. Computed, never stored.</summary>
public enum BillingState
{
    /// <summary>Free trial still running (its end date is today or later).</summary>
    Trial,
    /// <summary>Paying: a paid plan, or an auto-renewing trial whose end date has passed (it converted on that date).</summary>
    Paid,
    /// <summary>Trial ended with auto-renew off: no charge happened and none is coming.</summary>
    TrialLapsed
}

/// <summary>
/// The one place that decides whether a trial has converted, and from which date charges recur. The model, totals,
/// alerts and the payday planner all go through here, so every screen agrees.
///
/// Rules (all dates compared as calendar days in the user's local time):
/// - Trial ending today is still a trial: its first charge is today, and it is the last chance to cancel.
/// - Trial that ended before today and auto-renews: converted on the trial end date. Charges recur from that date,
///   using the drift-free schedule in <see cref="BillingSchedule"/>, so a trial ending Jan 31 renews Feb 28, Mar 31...
/// - Trial that ended before today without auto-renew: lapsed. No charge is invented.
/// Nothing is written to the database; the stored row stays "Trial" until the user edits it.
/// </summary>
public static class TrialConversion
{
    public static BillingState State(bool trialRecord, DateTime? trialEnd, bool autoRenew, DateTime today)
    {
        if (!trialRecord || trialEnd is null) return BillingState.Paid;    // the DB requires an end date for trials
        if (trialEnd.Value.Date >= today.Date) return BillingState.Trial;
        return autoRenew ? BillingState.Paid : BillingState.TrialLapsed;
    }

    /// <summary>Date the recurrence is computed from. Trials (running or converted): the trial end date, i.e. the first paid charge.</summary>
    public static DateTime Anchor(bool trialRecord, DateTime? trialEnd, DateTime? billingAnchor, DateTime nextBillingDate) =>
        trialRecord && trialEnd is { } t ? t.Date : (billingAnchor ?? nextBillingDate).Date;

    /// <summary>
    /// Next expected charge on or after <paramref name="today"/>. Running trial: its end date. Lapsed trial: its end date
    /// (in the past; callers must check <see cref="ExpectsCharge"/> before treating it as upcoming).
    /// </summary>
    public static DateTime NextCharge(BillingState state, DateTime anchor, string cycle, DateTime today) => state switch
    {
        BillingState.Paid => BillingSchedule.NextOnOrAfter(anchor, cycle, today),
        _ => anchor.Date
    };

    /// <summary>Whether the cost belongs in recurring monthly and yearly totals.</summary>
    public static bool CountsInTotals(BillingState state) => state == BillingState.Paid;

    /// <summary>Whether money will actually leave the account on <see cref="NextCharge"/>.</summary>
    public static bool ExpectsCharge(BillingState state, bool autoRenew) => state switch
    {
        BillingState.Paid => true,
        BillingState.Trial => autoRenew,
        _ => false
    };
}
