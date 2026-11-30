using System.Globalization;
using Microsoft.JSInterop;

namespace Billow.Services;

/// <summary>Persists the USD/PHP rate in the browser. A Settings screen will edit it later; until then it uses the default.</summary>
public static class FxSettings
{
    const string Key = "billow.usdphp";

    public static async Task LoadAsync(IJSRuntime js)
    {
        try
        {
            var raw = await js.InvokeAsync<string?>("localStorage.getItem", Key);
            if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var r) && r > 0m)
                Finance.UsdPhpRate = r;
        }
        catch { /* storage unavailable: keep default */ }
    }

    public static async Task SaveAsync(IJSRuntime js, decimal rate)
    {
        Finance.UsdPhpRate = rate;
        try { await js.InvokeVoidAsync("localStorage.setItem", Key, rate.ToString(CultureInfo.InvariantCulture)); } catch { }
    }
}
