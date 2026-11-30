namespace Billow.Services;

/// <summary>One service being set up on the welcome screen. Pure data + validation, so it can be unit tested.</summary>
public sealed class OnboardingRow
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Category { get; set; } = "Other";
    public string Currency { get; set; } = "PHP";
    public string Cycle { get; set; } = "Monthly";
    public decimal? Amount { get; set; }
    public string PaymentMethod { get; set; } = "Credit/Debit Card";
    /// <summary>Next charge date, or the trial end date when <see cref="IsTrial"/>.</summary>
    public DateTime Date { get; set; }
    public bool IsTrial { get; set; }
    public bool IsCustom { get; set; }

    public static OnboardingRow From(CatalogItem item, DateTime today) =>
        new() { Name = item.Name, Category = item.Category, Currency = item.Currency, Date = today.Date.AddMonths(1) };

    public static OnboardingRow Custom(DateTime today) => new() { IsCustom = true, Date = today.Date.AddMonths(1) };

    /// <summary>Switching trial on/off also moves the date to a sensible default (7 days / next month).</summary>
    public void SetTrial(bool on, DateTime today)
    {
        if (IsTrial == on) return;
        IsTrial = on;
        Date = on ? today.Date.AddDays(7) : today.Date.AddMonths(1);
    }

    /// <summary>Returns a message, or null when the row is fine.</summary>
    public string? Validate(DateTime today)
    {
        if (string.IsNullOrWhiteSpace(Name)) return "Enter the service name.";
        if (Amount is null or <= 0m) return "Enter the price. Not sure? Use your best guess, you can edit it anytime.";
        if (Amount > 99_999_999m) return "That price is too large.";
        if (IsTrial && Date.Date < today.Date) return "Pick a trial end date that is today or later.";
        return null;
    }
}
