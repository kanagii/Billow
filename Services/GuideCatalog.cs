namespace Billow.Services;

public record Guide(string Service, string Url, string[] Steps, string? Note = null);

public static class GuideCatalog
{
    public const string Disclaimer = "Apps change their menus often. If a step doesn't match what you see, search the service's help page for “cancel subscription”.";

    public static readonly Guide[] All =
    {
        new("Netflix", "https://www.netflix.com/cancelplan", new[]
        {
            "Sign in at netflix.com and open your profile menu.",
            "Choose Account, then Membership & Billing.",
            "Select Cancel Membership and confirm.",
            "Netflix keeps access until the end of the paid period."
        }),
        new("Spotify", "https://www.spotify.com/account/subscription/", new[]
        {
            "Log in to spotify.com on a browser (the mobile app can't cancel).",
            "Open Account, then Manage your plan.",
            "Select Change plan, scroll to Spotify Free and pick Cancel Premium.",
            "Follow the prompts and confirm."
        }),
        new("YouTube Premium", "https://www.youtube.com/paid_memberships", new[]
        {
            "Open youtube.com/paid_memberships while signed in.",
            "Find YouTube Premium and tap Manage membership.",
            "Select Deactivate, then Continue to cancel.",
            "Confirm with Yes, cancel."
        }),
        new("iCloud", "https://support.apple.com/icloud", new[]
        {
            "On iPhone: Settings > your name > iCloud.",
            "Tap Manage Account Storage (or Manage Storage), then Change Storage Plan.",
            "Choose Downgrade Options and select the free 5 GB plan.",
            "Back up what you need first; going over the free limit stops backups."
        }),
        new("ChatGPT", "https://chatgpt.com/#settings", new[]
        {
            "Sign in to chatgpt.com on the web.",
            "Click your profile, then My plan.",
            "Choose Manage my subscription and follow the Stripe billing page to cancel.",
            "If you subscribed via iPhone, cancel in Settings > Subscriptions instead."
        }),
        new("GCash", "https://help.gcash.com", new[]
        {
            "Open the GCash app and go to your profile / Linked Accounts or Merchants.",
            "Find the merchant that charges you and choose Unlink or Disable auto-debit.",
            "Also cancel inside the merchant's own app so they stop billing.",
            "Keep the confirmation message in case of a disputed charge."
        }, "Menu names vary by app version."),
        new("Maya", "https://support.maya.ph", new[]
        {
            "Open the Maya app and go to More / Settings > Linked accounts or Subscriptions.",
            "Select the merchant and choose Unlink or Cancel.",
            "Cancel with the merchant too, since unlinking Maya alone may leave the plan open."
        }, "Menu names vary by app version."),
        new("Claude", "https://claude.ai/settings/billing", new[]
        {
            "Sign in to claude.ai on the web.",
            "Open Settings, then Billing.",
            "Choose Cancel plan and confirm. Access stays until the end of the paid period.",
            "If you subscribed in the iPhone app, cancel in Settings > your name > Subscriptions instead."
        }),
        new("Gemini", "https://one.google.com/settings", new[]
        {
            "Open one.google.com while signed in to the Google account that pays.",
            "Go to Settings, then Manage membership.",
            "Choose Cancel membership and confirm.",
            "If you subscribed in the iPhone app, cancel in Settings > your name > Subscriptions instead."
        }),
        // Matches every "Apple ..." name (Music, TV+, Arcade, One): all are managed in the same place on iPhone.
        new("Apple", "https://apps.apple.com/account/subscriptions", new[]
        {
            "On iPhone or iPad: open Settings, tap your name, then Subscriptions.",
            "Tap the subscription (Apple One, Apple Music, Apple TV+ or Apple Arcade).",
            "Tap Cancel Subscription and confirm. Access stays until the end of the paid period.",
            "On a Mac: App Store > your name > Account Settings > Subscriptions > Manage."
        }),
        new("Disney+", "https://www.disneyplus.com/account", new[]
        {
            "Sign in and open Account.",
            "Select your subscription, then Cancel Subscription.",
            "Confirm to finish."
        }),
    };

    static readonly Guide Generic = new("Any service", "", new[]
    {
        "Open the service's website or app and sign in.",
        "Look for Account, Billing, Membership or Subscription.",
        "Choose Cancel (or Turn off auto-renew) and confirm.",
        "Screenshot the confirmation and check your next statement.",
        "If it was billed through GCash or Maya, also unlink the merchant there."
    });

    /// <summary>Custom per-subscription guide wins; otherwise a built-in match by name; otherwise a generic checklist.</summary>
    public static Guide For(Models.Subscription s)
    {
        var builtIn = All.FirstOrDefault(g =>
            s.Name.Contains(g.Service, StringComparison.OrdinalIgnoreCase) ||
            (g.Service == "YouTube Premium" && s.Name.Contains("youtube", StringComparison.OrdinalIgnoreCase)));

        var url = !string.IsNullOrWhiteSpace(s.CancelUrl) ? s.CancelUrl! : builtIn?.Url ?? "";
        var steps = !string.IsNullOrWhiteSpace(s.CancelGuide)
            ? s.CancelGuide!.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : (builtIn ?? Generic).Steps;
        return new Guide(s.Name, url, steps, builtIn?.Note);
    }
}
