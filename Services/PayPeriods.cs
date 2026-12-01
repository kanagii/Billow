namespace Billow.Services;

/// <summary>A recurring bill reduced to what the payday planner needs. Amount is already in PHP.</summary>
/// <param name="Anchor">Date the recurrence is computed from (the billing anchor).</param>
/// <param name="TrialEnd">For a free trial: the first charge happens on this date, then recurs from it.</param>
public readonly record struct ScheduledBill(
    string Name, DateTime Anchor, string Cycle, decimal AmountPhp, string PaymentMethod, DateTime? TrialEnd = null);

/// <summary>One expected charge inside a pay period.</summary>
/// <param name="AlreadyPaid">The date is before today, so the charge should have gone through already.</param>
public readonly record struct PeriodCharge(string Name, DateTime Date, decimal AmountPhp, string PaymentMethod, bool IsTrialConversion, bool AlreadyPaid = false);

/// <summary>The days between one payday (inclusive) and the next (exclusive), and the bills that fall in them.</summary>
public sealed record PayPeriod(DateTime Start, DateTime NextPayday, IReadOnlyList<PeriodCharge> Charges)
{
    public DateTime End => NextPayday.AddDays(-1);
    /// <summary>Every bill in the period, including any already paid.</summary>
    public decimal Total => Charges.Sum(c => c.AmountPhp);
    /// <summary>Bills from today onwards that still need money ready.</summary>
    public decimal StillDue => Charges.Where(c => !c.AlreadyPaid).Sum(c => c.AmountPhp);

    /// <summary>Still-due total per payment method (e.g. how much needs to be in GCash), largest first.</summary>
    public IReadOnlyList<(string Method, decimal Amount)> ByMethod => Charges
        .Where(c => !c.AlreadyPaid)
        .GroupBy(c => c.PaymentMethod)
        .Select(g => (g.Key, g.Sum(c => c.AmountPhp)))
        .OrderByDescending(x => x.Item2)
        .ToList();

    /// <summary>What is left of one paycheck after this period's bills, or null when no pay amount is set.</summary>
    public decimal? Leftover(decimal? payAmount) => payAmount is > 0m ? payAmount.Value - Total : null;
}

/// <summary>
/// Payday maths. Paydays are days of the month (1-31). A day past the end of a short month falls on its last day,
/// so "30" means Feb 28 in February and "31" always means the last day of the month.
/// </summary>
public static class PayPeriods
{
    /// <summary>A period is "heavy" when it carries at least this share of the bills in the periods shown.</summary>
    public const decimal HeavyShare = 0.65m;

    /// <summary>Cleans user input: keeps valid days (1-31), removes duplicates, sorts.</summary>
    public static int[] Normalize(IEnumerable<int> days) =>
        days.Where(d => d is >= 1 and <= 31).Distinct().OrderBy(d => d).ToArray();

    public static DateTime PaydayIn(int year, int month, int day) =>
        new(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));

    /// <summary>All paydays in the given month, in date order (two settings can land on the same date, e.g. 30 and 31 in Feb).</summary>
    static IEnumerable<DateTime> PaydaysInMonth(int year, int month, int[] days) =>
        days.Select(d => PaydayIn(year, month, d)).Distinct().OrderBy(d => d);

    /// <summary>The most recent payday on or before <paramref name="date"/>.</summary>
    public static DateTime LastPaydayOnOrBefore(DateTime date, IEnumerable<int> paydays)
    {
        var days = Normalize(paydays);
        if (days.Length == 0) throw new ArgumentException("At least one payday is needed.", nameof(paydays));
        var d = date.Date;
        var first = new DateTime(d.Year, d.Month, 1);
        for (var m = first; ; m = m.AddMonths(-1))
        {
            var hit = PaydaysInMonth(m.Year, m.Month, days).Where(p => p <= d).ToList();
            if (hit.Count > 0) return hit[^1];
        }
    }

    /// <summary>The first payday strictly after <paramref name="date"/>.</summary>
    public static DateTime NextPaydayAfter(DateTime date, IEnumerable<int> paydays)
    {
        var days = Normalize(paydays);
        if (days.Length == 0) throw new ArgumentException("At least one payday is needed.", nameof(paydays));
        var d = date.Date;
        for (var m = new DateTime(d.Year, d.Month, 1); ; m = m.AddMonths(1))
        {
            var hit = PaydaysInMonth(m.Year, m.Month, days).FirstOrDefault(p => p > d);
            if (hit != default) return hit;
        }
    }

    /// <summary>Every charge of <paramref name="bill"/> in [from, to).</summary>
    public static IEnumerable<PeriodCharge> ChargesBetween(ScheduledBill bill, DateTime from, DateTime to)
    {
        var anchor = bill.Anchor.Date;
        var isTrial = bill.TrialEnd is not null;
        if (isTrial) anchor = bill.TrialEnd!.Value.Date;   // a trial costs nothing until it converts

        var next = BillingSchedule.NextOnOrAfter(anchor, bill.Cycle, from.Date);
        // Walk by occurrence index from the anchor so month-end dates never drift.
        var n = 0;
        while (BillingSchedule.Occurrence(anchor, bill.Cycle, n) < next) n++;
        for (var date = next; date < to.Date; date = BillingSchedule.Occurrence(anchor, bill.Cycle, ++n))
            yield return new PeriodCharge(bill.Name, date, bill.AmountPhp, bill.PaymentMethod,
                isTrial && date == anchor);
    }

    /// <summary>
    /// The current pay period (the one containing <paramref name="today"/>) followed by the next <paramref name="count"/>-1
    /// periods, each with the bills due in it. Charges before today are marked <see cref="PeriodCharge.AlreadyPaid"/>;
    /// charges due today are still due.
    /// </summary>
    public static IReadOnlyList<PayPeriod> Plan(IEnumerable<ScheduledBill> bills, IEnumerable<int> paydays, DateTime today, int count = 2)
    {
        var days = Normalize(paydays);
        var list = bills.ToList();
        var result = new List<PayPeriod>();
        var start = LastPaydayOnOrBefore(today, days);
        for (var i = 0; i < count; i++)
        {
            var next = NextPaydayAfter(start, days);
            var charges = list.SelectMany(b => ChargesBetween(b, start, next))
                              .Select(c => c with { AlreadyPaid = c.Date < today.Date })
                              .OrderBy(c => c.Date).ThenBy(c => c.Name).ToList();
            result.Add(new PayPeriod(start, next, charges));
            start = next;
        }
        return result;
    }

    /// <summary>True when <paramref name="period"/> carries at least <see cref="HeavyShare"/> of all bills in <paramref name="all"/>.</summary>
    public static bool IsHeavy(PayPeriod period, IReadOnlyList<PayPeriod> all)
    {
        var sum = all.Sum(p => p.Total);
        return all.Count > 1 && sum > 0m && period.Total / sum >= HeavyShare;
    }
}
