namespace Billow.Services;

/// <summary>A popular service a user can tick during setup. No prices on purpose: plans and prices change, so the user enters their own.</summary>
public sealed record CatalogItem(string Name, string Category, string Currency = "PHP");

public static class ServiceCatalog
{
    // Names deliberately contain the words GuideCatalog matches on, so cancellation steps attach automatically.
    public static readonly CatalogItem[] All =
    {
        new("Netflix", "Streaming"), new("Spotify", "Streaming"), new("YouTube Premium", "Streaming"), new("Disney+", "Streaming"),
        new("Amazon Prime", "Streaming"), new("Apple Music", "Streaming"), new("HBO Max", "Streaming"), new("Viu", "Streaming"),
        new("ChatGPT Plus", "Software", "USD"), new("iCloud+", "Software"), new("Google One", "Software"),
        new("Microsoft 365", "Software"), new("Canva Pro", "Software"), new("Adobe Creative Cloud", "Software"),
        new("Gym membership", "Membership"),
        new("Mobile plan", "Mobile Plan"),
        new("Home internet", "Other"),
    };
}
