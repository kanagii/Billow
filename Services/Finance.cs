namespace Billow.Services;

public readonly record struct BillingLine(decimal Amount, string Cycle, string Currency);

/// <param name="MonthlyPhp">Sum of monthly equivalents that could be converted to PHP.</param>
/// <param name="YearlyPhp">Sum of yearly equivalents that could be converted to PHP.</param>
/// <param name="Unconverted">Monthly equivalent per currency that has no conversion rate. Never silently added in.</param>
public sealed record FinanceTotals(decimal MonthlyPhp, decimal YearlyPhp, IReadOnlyDictionary<string, decimal> Unconverted);

/// <summary>One row of the Dashboard's "Spending by category".</summary>
/// <param name="MonthlyPhp">Exact monthly total in PHP (use for bar widths).</param>
/// <param name="DisplayPhp">Rounded to centavos so that all rows add up exactly to the rounded monthly total.</param>
/// <param name="Percent">Whole percent; all rows add up to exactly 100.</param>
public sealed record CategorySpend(string Category, decimal MonthlyPhp, decimal DisplayPhp, int Percent, int Count);

/// <summary>
/// All money maths lives here. decimal throughout, no rounding until display, and currencies are only combined
/// through an explicit rate. Only PHP and USD (via <see cref="UsdPhpRate"/>) can be converted.
/// </summary>
public static class Finance
{
    public const string HomeCurrency = "PHP";
    public const decimal DefaultUsdPhpRate = 58m;

    static decimal _usdPhp = DefaultUsdPhpRate;

    /// <summary>Configurable USD to PHP rate (persisted by <see cref="FxSettings"/>). Must be positive.</summary>
    public static decimal UsdPhpRate
    {
        get => _usdPhp;
        set => _usdPhp = value > 0m ? value : throw new ArgumentOutOfRangeException(nameof(value), "Rate must be greater than zero.");
    }

    public static bool CanConvert(string currency) => currency is "PHP" or "USD";

    public static decimal MonthlyEquivalent(decimal amount, string cycle) => cycle switch
    {
        "Weekly" => amount * 52m / 12m,
        "Yearly" => amount / 12m,
        _ => amount
    };

    public static decimal YearlyEquivalent(decimal amount, string cycle) => cycle switch
    {
        "Weekly" => amount * 52m,
        "Yearly" => amount,
        _ => amount * 12m
    };

    /// <summary>Converts to PHP, or null when no rate exists for that currency.</summary>
    public static decimal? ToPhp(decimal amount, string currency, decimal? usdPhpRate = null) => currency switch
    {
        "PHP" => amount,
        "USD" => amount * (usdPhpRate ?? UsdPhpRate),
        _ => null
    };

    public static FinanceTotals Total(IEnumerable<BillingLine> lines, decimal? usdPhpRate = null)
    {
        decimal monthly = 0m, yearly = 0m;
        var unconverted = new Dictionary<string, decimal>();

        foreach (var l in lines)
        {
            var m = MonthlyEquivalent(l.Amount, l.Cycle);
            var y = YearlyEquivalent(l.Amount, l.Cycle);
            var mp = ToPhp(m, l.Currency, usdPhpRate);
            if (mp is null)
            {
                unconverted[l.Currency] = unconverted.GetValueOrDefault(l.Currency) + m;
                continue;
            }
            monthly += mp.Value;
            yearly += ToPhp(y, l.Currency, usdPhpRate)!.Value;
        }
        return new FinanceTotals(monthly, yearly, unconverted);
    }

    /// <summary>
    /// Monthly spend per category, largest first, computed with <see cref="Total"/> so it uses the same cycle
    /// normalisation and currency conversion as the headline total. Callers pass only lines that count in totals
    /// (see TrialConversion). Categories that add nothing are left out. Display amounts and percentages are rounded
    /// with the largest-remainder method, so the rows always add up to the shown total and to 100%.
    /// </summary>
    public static IReadOnlyList<CategorySpend> ByCategory(IEnumerable<(string Category, BillingLine Line)> items, decimal? usdPhpRate = null)
    {
        var groups = items
            .GroupBy(i => i.Category)
            .Select(g => (Category: g.Key, Monthly: Total(g.Select(x => x.Line), usdPhpRate).MonthlyPhp, Count: g.Count()))
            .Where(g => g.Monthly > 0m)
            .OrderByDescending(g => g.Monthly).ThenBy(g => g.Category, StringComparer.Ordinal)
            .ToList();
        if (groups.Count == 0) return Array.Empty<CategorySpend>();

        var total = groups.Sum(g => g.Monthly);
        var display = Apportion(groups.Select(g => g.Monthly).ToArray(), Round(total), 0.01m);
        var percent = Apportion(groups.Select(g => g.Monthly / total * 100m).ToArray(), 100m, 1m);
        return groups.Select((g, i) => new CategorySpend(g.Category, g.Monthly, display[i], (int)percent[i], g.Count)).ToList();
    }

    /// <summary>Rounds each value down to <paramref name="step"/>, then gives the leftover steps to the largest remainders,
    /// so the results add up to <paramref name="target"/> exactly.</summary>
    public static decimal[] Apportion(decimal[] values, decimal target, decimal step)
    {
        var floors = values.Select(v => Math.Floor(v / step) * step).ToArray();
        var left = (int)Math.Round((target - floors.Sum()) / step);
        foreach (var i in values.Select((v, i) => (Rem: v - floors[i], i)).OrderByDescending(x => x.Rem).ThenBy(x => x.i).Take(Math.Max(0, left)).Select(x => x.i))
            floors[i] += step;
        return floors;
    }

    /// <summary>Display rounding only (2 dp, half away from zero).</summary>
    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
