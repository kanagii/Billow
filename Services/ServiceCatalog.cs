namespace Billow.Services;

/// <summary>A popular service a user can tick during setup. No prices on purpose: plans and prices change, so the user enters their own.</summary>
public sealed record CatalogItem(string Name, string Category, string Currency = "PHP");

public static class ServiceCatalog
{
    // Names deliberately contain the words GuideCatalog matches on, so cancellation steps attach automatically.
    public static readonly CatalogItem[] All =
    {
        new("Netflix", "Streaming"), new("Spotify", "Streaming"), new("YouTube Premium", "Streaming"), new("Disney+", "Streaming"),
        new("Amazon Prime", "Streaming"), new("Apple Music", "Streaming"), new("Apple TV+", "Streaming"), new("Apple Arcade", "Streaming"),
        new("HBO Max", "Streaming"), new("Viu", "Streaming"),
        // AI assistants: Claude and ChatGPT bill in USD on the web; Gemini is sold in PHP through Google One.
        new("ChatGPT Plus", "Software", "USD"), new("Claude Pro", "Software", "USD"), new("Google AI Pro (Gemini)", "Software"),
        // Apple One bundles Music, TV+, Arcade and iCloud+; it is listed on its own because many iPhone users pay for the bundle instead.
        new("Apple One", "Software"), new("iCloud+", "Software"), new("Google One", "Software"),
        new("Microsoft 365", "Software"), new("Canva Pro", "Software"), new("Adobe Creative Cloud", "Software"),
        new("Notion", "Software", "USD"), new("Dropbox", "Software", "USD"), new("Duolingo Super", "Software"),
        new("Gym membership", "Membership"),
        new("Mobile plan", "Mobile Plan"),
        new("Home internet", "Other"),
    };
}
