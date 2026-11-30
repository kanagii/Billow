namespace Billow.Services;

/// <summary>
/// Recurring-date maths. Every occurrence is computed from the ORIGINAL anchor date, never by repeatedly adding to the
/// previous result, so month-end dates don't drift (Jan 31 gives Feb 28, then Mar 31, not Mar 28) and a Feb 29 yearly
/// bill returns to Feb 29 in leap years.
/// </summary>
public static class BillingSchedule
{
    /// <summary>The n-th charge after the anchor (n = 0 is the anchor itself).</summary>
    public static DateTime Occurrence(DateTime anchor, string cycle, int n) => cycle switch
    {
        "Weekly" => anchor.Date.AddDays(7 * n),
        "Yearly" => anchor.Date.AddYears(n),
        _ => anchor.Date.AddMonths(n)
    };

    /// <summary>First scheduled charge on or after <paramref name="from"/>. Today counts as "on".</summary>
    public static DateTime NextOnOrAfter(DateTime anchor, string cycle, DateTime from)
    {
        var a = anchor.Date;
        var f = from.Date;
        if (a >= f) return a;

        int estimate = cycle switch
        {
            "Weekly" => (f - a).Days / 7,
            "Yearly" => f.Year - a.Year,
            _ => (f.Year - a.Year) * 12 + f.Month - a.Month
        };

        var n = Math.Max(0, estimate - 1);
        while (Occurrence(a, cycle, n) < f) n++;
        while (n > 0 && Occurrence(a, cycle, n - 1) >= f) n--;
        return Occurrence(a, cycle, n);
    }
}
