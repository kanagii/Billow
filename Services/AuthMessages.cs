namespace Billow.Services;

/// <summary>
/// Turns any sign-in / sign-up failure into a short, safe message. Raw server or network text is never shown to the user.
/// Supabase deliberately returns the SAME "invalid login credentials" answer for an unknown email and a wrong password,
/// so the app can't (and shouldn't) say which one it was: that would reveal which emails have accounts.
/// </summary>
public static class AuthMessages
{
    public const string BadCredentials = "Incorrect email or password. Check both and try again.";

    /// <summary>Checks the form before anything is sent. Returns null when it looks fine.</summary>
    public static string? Validate(string email, string password, bool signUp = false)
    {
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrEmpty(password)) return "Enter your email and password.";
        if (string.IsNullOrWhiteSpace(email)) return "Enter your email address.";
        var e = email.Trim();
        var at = e.IndexOf('@');
        if (at < 1 || at != e.LastIndexOf('@') || !e.Substring(at + 1).Contains('.') || e.EndsWith('.') || e.Contains(' '))
            return "That doesn't look like a valid email address.";
        if (string.IsNullOrEmpty(password)) return "Enter your password.";
        if (signUp && password.Length < 6) return "Use a password with at least 6 characters.";
        return null;
    }

    /// <summary>Friendly message for an exception thrown by Supabase or the network layer.</summary>
    public static string From(Exception ex, bool signUp = false)
    {
        var raw = Flatten(ex);
        var t = raw.ToLowerInvariant();
        bool Has(params string[] keys) => keys.Any(t.Contains);

        // Configuration problems first: "Invalid API key" must not be mistaken for a bad password.
        if (Has("invalid api key", "no api key found", "apikey", "invalid jwt", "jwt expired"))
            return "Billow can't reach its database: the Supabase key looks wrong. Check wwwroot/appsettings.json.";
        if (Has("failed to fetch", "networkerror", "load failed", "network request failed", "httprequestexception", "name or service not known",
                "no such host", "timed out", "timeout", "connection refused", "net::err", "typeerror", "fetch"))
            return "Can't reach the server. Check your internet connection and try again.";

        if (Has("email_not_confirmed", "email not confirmed"))
            return "Please confirm your email first. Check your inbox for the link we sent.";
        if (Has("over_request_rate_limit", "over_email_send_rate_limit", "rate limit", "too many requests", "429"))
            return "Too many attempts. Wait a minute and try again.";
        if (Has("user_already_exists", "already registered", "already been registered", "already exists"))
            return "An account with this email already exists. Try signing in instead.";
        if (Has("weak_password", "password should be", "password is too weak", "password must"))
            return "That password is too weak. Use at least 6 characters and mix letters and numbers.";
        if (Has("email_address_invalid", "invalid email", "unable to validate email", "validation_failed"))
            return "That doesn't look like a valid email address.";
        if (Has("signup_disabled", "signups not allowed", "signup is disabled"))
            return "New sign-ups are turned off right now.";
        if (Has("user_banned", "banned"))
            return "This account has been disabled.";
        if (!signUp && Has("invalid_credentials", "invalid login credentials", "invalid_grant", "invalid credentials", "400", "bad request", "unauthorized", "401"))
            return BadCredentials;

        return signUp ? "We couldn't create your account. Please try again in a moment."
                      : "We couldn't sign you in. Please try again in a moment.";
    }

    /// <summary>Friendly message when deleting the account fails.</summary>
    public static string FromDelete(Exception ex)
    {
        var t = Flatten(ex).ToLowerInvariant();
        if (t.Contains("could not find the function") || t.Contains("pgrst202") || t.Contains("delete_my_account") && t.Contains("not found"))
            return "Account deletion isn't set up on this database yet. Run migrations/003_delete_account.sql in Supabase, then try again.";
        if (t.Contains("failed to fetch") || t.Contains("networkerror") || t.Contains("httprequestexception") || t.Contains("timed out") || t.Contains("name or service not known"))
            return "Can't reach the server. Check your internet connection and try again.";
        if (t.Contains("not signed in") || t.Contains("jwt") || t.Contains("401") || t.Contains("28000"))
            return "Your session has expired. Sign in again, then delete your account.";
        return "We couldn't delete your account. Please try again in a moment.";
    }

    static string Flatten(Exception? ex)
    {
        var parts = new List<string>();
        for (var e = ex; e is not null; e = e.InnerException) { parts.Add(e.GetType().Name); parts.Add(e.Message); }
        return string.Join(" | ", parts);
    }
}
