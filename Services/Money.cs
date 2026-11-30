using System.Globalization;
using Billow.Models;

namespace Billow.Services;

public static class Money
{
    // Static, approximate rates used only to roll mixed currencies into one PHP total. Edit as needed.
    static readonly Dictionary<string, string> Symbols = new() { ["PHP"] = "₱", ["USD"] = "$" };

    /// <summary>Monthly cost in PHP. Currencies with no rate return 0 here; use Finance.Total to see them listed separately.</summary>
    public static decimal MonthlyPhp(Subscription s) => Finance.ToPhp(s.MonthlyAmount, s.Currency) ?? 0m;

    public static decimal ToPhp(decimal amount, string currency) => Finance.ToPhp(amount, currency) ?? 0m;

    /// <summary>"≈ ₱1,160.00" for a convertible non-PHP amount, otherwise null (nothing to show).</summary>
    public static string? ApproxPhp(decimal amount, string currency) =>
        currency != Finance.HomeCurrency && Finance.ToPhp(amount, currency) is { } php ? "≈ " + Format(php) : null;

    public static string Format(decimal amount, string currency = "PHP") =>
        (Symbols.TryGetValue(currency, out var sym) ? sym : currency + " ") +
        Finance.Round(amount).ToString("N2", CultureInfo.InvariantCulture);

    /// <summary>Badge class per payment source: GCash = info (blue), Maya = success (green), Card and other = neutral.</summary>
    public static string PaymentBadge(string method) => method switch
    {
        "GCash" => "chip-info",
        "Maya" => "chip-success",
        "Credit/Debit Card" => "chip-neutral",
        _ => "chip-neutral"
    };

    public static string When(int days) => days switch
    {
        < 0 => "overdue",
        0 => "today",
        1 => "tomorrow",
        _ => $"in {days} days"
    };
}
