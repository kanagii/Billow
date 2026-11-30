using Microsoft.JSInterop;

namespace Billow.Services;

/// <summary>Remembers (per user, per browser) that first-time setup was finished or skipped, so it never nags twice.</summary>
public static class Onboarding
{
    public static string Key(string userId) => $"billow.onboarding.done.{userId}";

    public static async Task<bool> IsDoneAsync(IJSRuntime js, string userId)
    {
        try { return await js.InvokeAsync<string?>("localStorage.getItem", Key(userId)) == "1"; }
        catch { return true; }   // storage unavailable: we can't remember a "skip", so don't nag
    }

    public static async Task MarkDoneAsync(IJSRuntime js, string userId)
    {
        try { await js.InvokeVoidAsync("localStorage.setItem", Key(userId), "1"); } catch { }
    }
}
