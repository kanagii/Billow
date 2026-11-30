namespace Billow.Services;

public readonly record struct BillingLine(decimal Amount, string Cycle, string Currency);

/// <param name="MonthlyPhp">Sum of monthly equivalents that could be converted to PHP.</param>
/// <param name="YearlyPhp">Sum of yearly equivalents that could be converted to PHP.</param>
/// <param name="Unconverted">Monthly equivalent per currency that has no conversion rate. Never silently added in.</param>
public sealed record FinanceTotals(decimal MonthlyPhp, decimal YearlyPhp, IReadOnlyDictionary<string, decimal> Unconverted);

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

    /// <summary>Display rounding only (2 dp, half away from zero).</summary>
    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
