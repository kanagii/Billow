namespace Billow.Services;

/// <summary>Things a user can do to a subscription from a card or alert.</summary>
public enum SubAction { Pause, Resume, End, Reactivate, Archive, Restore, Delete }

/// <summary>
/// Friendly feedback for subscription actions. Raw exception text never reaches the screen (it goes to the browser
/// console instead), so users never see SQL, stack traces or Supabase internals.
/// </summary>
public static class ActionMessages
{
    public const string Offline = "Check your connection and try again.";

    public static string Verb(SubAction a) => a switch
    {
        SubAction.Pause => "pause",
        SubAction.Resume => "resume",
        SubAction.End => "mark as ended",
        SubAction.Reactivate => "reactivate",
        SubAction.Archive => "archive",
        SubAction.Restore => "restore",
        _ => "delete"
    };

    public static string Success(SubAction a, string name) => a switch
    {
        SubAction.Pause => $"{name} paused.",
        SubAction.Resume => $"{name} resumed.",
        SubAction.End => $"{name} marked as ended.",
        SubAction.Reactivate => $"{name} is active again.",
        SubAction.Archive => $"{name} archived. Find it under Subscriptions > Archived.",
        SubAction.Restore => $"{name} restored.",
        _ => $"{name} deleted."
    };

    public static string Busy(string name) => $"Still saving {name}. One moment.";

    public static string Failure(SubAction a, string name, Exception ex) =>
        $"Couldn't {Verb(a)} {name}. Nothing was changed. {Reason(ex)}";

    public static string SaveFailed(Exception ex) => $"Your changes couldn't be saved. {Reason(ex)}";

    public static string LoadFailed(Exception ex) => IsConfig(ex)
        ? "Billow can't reach its database: the Supabase URL or key looks wrong. Check wwwroot/appsettings.json."
        : $"Your subscriptions couldn't be loaded. {Reason(ex)}";

    /// <summary>Second sentence of a failure message: connection, session, or a generic retry.</summary>
    public static string Reason(Exception ex)
    {
        var t = Flatten(ex);
        if (IsNetwork(t)) return Offline;
        if (Has(t, "jwt expired", "invalid jwt", "401", "not signed in", "28000"))
            return "Your session has expired. Sign in again, then retry.";
        if (Has(t, "42501", "row-level security", "permission denied", "403"))
            return "You don't have permission to change this item.";
        if (Has(t, "429", "rate limit", "too many requests"))
            return "Too many requests. Wait a moment and try again.";
        return "Please try again.";
    }

    static bool IsConfig(Exception ex) => Has(Flatten(ex), "invalid api key", "no api key found", "apikey");

    static bool IsNetwork(string t) => Has(t, "failed to fetch", "networkerror", "load failed", "network request failed",
        "httprequestexception", "name or service not known", "no such host", "timed out", "timeout", "connection refused", "net::err");

    static bool Has(string t, params string[] keys) => keys.Any(t.Contains);

    static string Flatten(Exception? ex)
    {
        var parts = new List<string>();
        for (var e = ex; e is not null; e = e.InnerException) { parts.Add(e.GetType().Name); parts.Add(e.Message); }
        return string.Join(" | ", parts).ToLowerInvariant();
    }
}
