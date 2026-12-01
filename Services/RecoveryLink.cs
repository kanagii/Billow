using System.Web;

namespace Billow.Services;

/// <summary>What a password-recovery link carried when it opened /reset-password.</summary>
public enum RecoveryLinkKind
{
    /// <summary>No recovery data in the URL (typed address, bookmark, or a refresh after the tokens were consumed).</summary>
    None,
    /// <summary>Supabase sent tokens with type=recovery. Hand the URL to the SDK to open the recovery session.</summary>
    Recovery,
    /// <summary>The link expired or was already used (Supabase uses otp_expired for both).</summary>
    Expired,
    /// <summary>Any other error, or tokens without type=recovery.</summary>
    Invalid
}

/// <summary>
/// Reads a Supabase recovery redirect without touching the tokens themselves. Supabase's implicit flow redirects to
/// <c>redirect_to#access_token=…&amp;refresh_token=…&amp;type=recovery</c>, or on failure to
/// <c>redirect_to#error=access_denied&amp;error_code=otp_expired&amp;error_description=…</c> (some versions also put the
/// error in the query string). This class only decides which case it is; the tokens are passed to
/// <c>Client.Auth.GetSessionFromUrl</c> and never logged or stored by Billow.
/// </summary>
public static class RecoveryLink
{
    public static RecoveryLinkKind Classify(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return RecoveryLinkKind.None;
        var fragment = HttpUtility.ParseQueryString(uri.Fragment.TrimStart('#'));
        var query = HttpUtility.ParseQueryString(uri.Query);
        string? Get(string key) => fragment.Get(key) ?? query.Get(key);

        var error = Get("error");
        var code = Get("error_code");
        var description = Get("error_description");
        if (!string.IsNullOrEmpty(error) || !string.IsNullOrEmpty(code) || !string.IsNullOrEmpty(description))
        {
            var t = $"{code} {description}".ToLowerInvariant();
            return t.Contains("otp_expired") || t.Contains("expired") ? RecoveryLinkKind.Expired : RecoveryLinkKind.Invalid;
        }

        if (!string.IsNullOrEmpty(fragment.Get("access_token")))
            return fragment.Get("type") == "recovery" && !string.IsNullOrEmpty(fragment.Get("refresh_token"))
                ? RecoveryLinkKind.Recovery
                : RecoveryLinkKind.Invalid;

        // PKCE links (?code=) are not used: Billow requests the implicit flow. Treat a stray code as unusable.
        if (!string.IsNullOrEmpty(query.Get("code"))) return RecoveryLinkKind.Invalid;
        return RecoveryLinkKind.None;
    }

    /// <summary>True when the URL looks like any Supabase auth redirect (tokens or an error), so it can be routed to /reset-password.</summary>
    public static bool HasAuthData(string url) => Classify(url) != RecoveryLinkKind.None;
}
