using Newtonsoft.Json;
using Postgrest.Attributes;
using Postgrest.Models;
using Billow.Services;

namespace Billow.Models;

[Table("subscriptions")]
public class Subscription : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("name")] public string Name { get; set; } = "";
    [Column("category")] public string Category { get; set; } = "Streaming";
    [Column("amount")] public decimal Amount { get; set; }
    [Column("currency")] public string Currency { get; set; } = "PHP";
    [Column("billing_cycle")] public string BillingCycle { get; set; } = "Monthly";
    [Column("next_billing_date")] public DateTime NextBillingDate { get; set; } = DateTime.Today.AddMonths(1);
    /// <summary>Trial or Paid. Independent of <see cref="Status"/>: a Paused subscription can still be in its trial phase.</summary>
    [Column("billing_phase")] public string BillingPhase { get; set; } = "Paid";
    /// <summary>Whether the plan renews (or converts from trial) automatically. Off does not mean access ends today.</summary>
    [Column("auto_renew")] public bool AutoRenew { get; set; } = true;
    /// <summary>Original billing date the user entered. Recurrence is computed from it so month-end dates never drift.</summary>
    [Column("billing_anchor", NullValueHandling.Include)] public DateTime? BillingAnchor { get; set; }
    [Column("trial_end_date", NullValueHandling.Include)] public DateTime? TrialEndDate { get; set; }
    [Column("payment_method")] public string PaymentMethod { get; set; } = "Credit/Debit Card";
    [Column("usage_status")] public string UsageStatus { get; set; } = "Regular";
    [Column("cancel_url", NullValueHandling.Include)] public string? CancelUrl { get; set; }
    [Column("cancel_guide", NullValueHandling.Include)] public string? CancelGuide { get; set; }
    /// <summary>Active, Paused or Ended.</summary>
    [Column("status")] public string Status { get; set; } = "Active";
    /// <summary>Soft delete: archived rows are hidden everywhere except the Archived view and can be restored.</summary>
    [Column("archived_at", NullValueHandling.Include)] public DateTime? ArchivedAt { get; set; }
    [Column("created_at", NullValueHandling.Ignore, true, true)] public DateTime CreatedAt { get; set; }

    // ---- computed helpers (not stored) ----
    [JsonIgnore] public bool IsFreeTrial => BillingPhase == "Trial";
    [JsonIgnore] public bool IsArchived => ArchivedAt is not null;
    [JsonIgnore] public bool IsActive => Status == "Active" && !IsArchived;

    /// <summary>Cost per month, normalising weekly (x52/12) and yearly (/12). In the subscription's own currency.</summary>
    [JsonIgnore] public decimal MonthlyAmount => Finance.MonthlyEquivalent(Amount, BillingCycle);

    /// <summary>Next scheduled charge. Trials: the trial end date. Paid: next occurrence from the billing anchor, today included.
    /// This is an expected date, not a confirmed transaction.</summary>
    [JsonIgnore] public DateTime NextCharge =>
        IsFreeTrial && TrialEndDate is { } t ? t.Date
        : BillingSchedule.NextOnOrAfter(BillingAnchor ?? NextBillingDate, BillingCycle, DateTime.Today);

    [JsonIgnore] public int DaysUntilCharge => (NextCharge - DateTime.Today).Days;
    [JsonIgnore] public bool TrialUrgent => IsActive && IsFreeTrial && DaysUntilCharge <= 3;
}

public static class Options
{
    public static readonly string[] Categories = { "Streaming", "Software", "Membership", "Mobile Plan", "Other" };
    public static readonly string[] Cycles = { "Weekly", "Monthly", "Yearly" };
    public static readonly string[] Payments = { "Credit/Debit Card", "GCash", "Maya", "Other" };
    public static readonly string[] Usages = { "Regular", "Rarely Used", "Unused" };
    public static readonly string[] Currencies = { "PHP", "USD" };
    public static readonly string[] Statuses = { "Active", "Paused", "Ended" };
    public static readonly string[] Phases = { "Trial", "Paid" };
}
