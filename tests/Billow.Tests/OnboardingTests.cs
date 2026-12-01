using Billow.Services;
using Xunit;

namespace Billow.Tests;

public class OnboardingTests
{
    static readonly DateTime Today = new(2026, 11, 30);

    [Fact] public void Catalog_NamesAreUnique_AndCategoriesValid()
    {
        var valid = new[] { "Streaming", "Software", "Membership", "Mobile Plan", "Other" };
        var names = ServiceCatalog.All.Select(i => i.Name.ToLowerInvariant()).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.Equal(true, ServiceCatalog.All.All(i => valid.Contains(i.Category) && (i.Currency is "PHP" or "USD")));
        Assert.Equal(true, ServiceCatalog.All.Length >= 12);
    }

    [Theory]
    [InlineData("Claude Pro", "Software", "USD")]
    [InlineData("Google AI Pro (Gemini)", "Software", "PHP")]
    [InlineData("Apple One", "Software", "PHP")]
    [InlineData("Apple TV+", "Streaming", "PHP")]
    [InlineData("Apple Arcade", "Streaming", "PHP")]
    [InlineData("Apple Music", "Streaming", "PHP")]
    [InlineData("iCloud+", "Software", "PHP")]
    public void Catalog_HasAiAndAppleServices(string name, string category, string currency)
    {
        var item = ServiceCatalog.All.SingleOrDefault(i => i.Name == name);
        Assert.NotNull(item);
        Assert.Equal(category, item!.Category);
        Assert.Equal(currency, item.Currency);
    }

    [Fact] public void Row_FromCatalog_UsesItsDefaults()
    {
        var r = OnboardingRow.From(new CatalogItem("ChatGPT Plus", "Software", "USD"), Today);
        Assert.Equal("USD", r.Currency);
        Assert.Equal(new DateTime(2026, 12, 30), r.Date);
        Assert.Equal(false, r.IsTrial);
        Assert.Null(r.Amount);
    }

    [Fact] public void Row_MonthEnd_DefaultDateIsClamped() =>
        Assert.Equal(new DateTime(2027, 2, 28), OnboardingRow.From(new CatalogItem("X", "Other"), new DateTime(2027, 1, 31)).Date);

    [Fact] public void Row_TrialToggle_MovesDate()
    {
        var r = OnboardingRow.From(new CatalogItem("Canva Pro", "Software"), Today);
        r.SetTrial(true, Today);  Assert.Equal(Today.AddDays(7), r.Date);
        r.SetTrial(false, Today); Assert.Equal(Today.AddMonths(1), r.Date);
    }

    [Fact] public void Validate_RequiresNameAndPrice()
    {
        var r = OnboardingRow.Custom(Today);
        Assert.Equal("Enter the service name.", r.Validate(Today));
        r.Name = "Gym";
        Assert.Equal(true, r.Validate(Today)!.StartsWith("Enter the price"));
        r.Amount = 0m; Assert.Equal(true, r.Validate(Today)!.StartsWith("Enter the price"));
        r.Amount = -5m; Assert.Equal(true, r.Validate(Today)!.StartsWith("Enter the price"));
        r.Amount = 1500m; Assert.Null(r.Validate(Today));
    }

    [Fact] public void Validate_TrialEndMustNotBePast()
    {
        var r = OnboardingRow.From(new CatalogItem("Canva Pro", "Software"), Today);
        r.Amount = 499m; r.SetTrial(true, Today);
        r.Date = Today.AddDays(-1);
        Assert.Equal("Pick a trial end date that is today or later.", r.Validate(Today));
        r.Date = Today; Assert.Null(r.Validate(Today));
    }

    [Fact] public void DeleteMessages_AreFriendly()
    {
        Assert.Equal(true, AuthMessages.FromDelete(new Exception("{\"code\":\"PGRST202\",\"message\":\"Could not find the function public.delete_my_account\"}")).Contains("migrations/003"));
        Assert.Equal(true, AuthMessages.FromDelete(new HttpRequestException("TypeError: Failed to fetch")).StartsWith("Can't reach the server"));
        Assert.Equal(true, AuthMessages.FromDelete(new Exception("Not signed in")).StartsWith("Your session has expired"));
        var generic = AuthMessages.FromDelete(new Exception("boom {secret}"));
        Assert.Equal("We couldn't delete your account. Please try again in a moment.", generic);
    }
}
