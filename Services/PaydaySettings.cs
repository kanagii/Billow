using System.Globalization;
using Microsoft.JSInterop;

namespace Billow.Services;

/// <summary>
/// The user's paydays (days of the month) and optional take-home pay per payday, saved in the browser like the
/// exchange rate. Empty until the user sets them in Settings; the Dashboard then shows a prompt instead of the planner.
/// </summary>
public static class PaydaySettings
{
    const string DaysKey = "billow.paydays";
    const string PayKey = "billow.payamount";

    public static int[] Days { get; private set; } = Array.Empty<int>();
    /// <summary>Take-home pay per payday in PHP, or null when the user didn't enter it.</summary>
    public static decimal? PayAmount { get; private set; }
    public static bool IsSet => Days.Length > 0;

    /// <summary>Raised after a save so open pages can redraw.</summary>
    public static event Action? Changed;

    /// <summary>"15,31" to [15, 31]. Invalid parts are ignored.</summary>
    public static int[] Parse(string? raw) => PayPeriods.Normalize(
        (raw ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                   .Select(p => int.TryParse(p, NumberStyles.Integer, CultureInfo.InvariantCulture, out var d) ? d : 0));

    public static async Task LoadAsync(IJSRuntime js)
    {
        try
        {
            Days = Parse(await js.InvokeAsync<string?>("localStorage.getItem", DaysKey));
            var raw = await js.InvokeAsync<string?>("localStorage.getItem", PayKey);
            PayAmount = decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var p) && p > 0m ? p : null;
        }
        catch { /* storage unavailable: planner stays off */ }
    }

    public static async Task SaveAsync(IJSRuntime js, IEnumerable<int> days, decimal? payAmount)
    {
        Days = PayPeriods.Normalize(days);
        PayAmount = payAmount is > 0m ? payAmount : null;
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", DaysKey, string.Join(",", Days));
            if (PayAmount is { } pay) await js.InvokeVoidAsync("localStorage.setItem", PayKey, pay.ToString(CultureInfo.InvariantCulture));
            else await js.InvokeVoidAsync("localStorage.removeItem", PayKey);
        }
        catch { }
        Changed?.Invoke();
    }

    public static string[] StorageKeys => new[] { DaysKey, PayKey };

    /// <summary>"15th", "last day" etc. for labels.</summary>
    public static string Label(int day) => day >= 31 ? "last day" : day + (day % 100 is 11 or 12 or 13 ? "th" : (day % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" });
}
