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
    // Trial conversion is decided in one place (Services/TrialConversion.cs) so totals, alerts and the planner agree.

    /// <summary>The stored phase is Trial. Use this when editing the row; use <see cref="IsFreeTrial"/> for anything shown.</summary>
    [JsonIgnore] public bool IsTrialRecord => BillingPhase == "Trial";

    /// <summary>Trial, Paid or TrialLapsed as of today. An auto-renewing trial whose end date has passed counts as Paid.</summary>
    [JsonIgnore] public BillingState State => TrialConversion.State(IsTrialRecord, TrialEndDate, AutoRenew, DateTime.Today);

    /// <summary>The free trial is still running today (expired trials are not trials any more).</summary>
    [JsonIgnore] public bool IsFreeTrial => State == BillingState.Trial;
    /// <summary>Trial ended and auto-renew was off: no charge is coming.</summary>
    [JsonIgnore] public bool TrialLapsed => State == BillingState.TrialLapsed;
    /// <summary>A trial that converted to paid on its end date (not yet saved as Paid).</summary>
    [JsonIgnore] public bool TrialConverted => IsTrialRecord && State == BillingState.Paid;

    [JsonIgnore] public bool IsArchived => ArchivedAt is not null;
    [JsonIgnore] public bool IsActive => Status == "Active" && !IsArchived;

    /// <summary>Counts in monthly and yearly totals: active and paying (including converted trials).</summary>
    [JsonIgnore] public bool CountsInTotals => IsActive && TrialConversion.CountsInTotals(State);
    /// <summary>Money will actually be taken on <see cref="NextCharge"/> (excludes lapsed trials and trials set not to renew).</summary>
    [JsonIgnore] public bool ExpectsCharge => IsActive && TrialConversion.ExpectsCharge(State, AutoRenew);
    /// <summary>Has a date worth listing as upcoming: running trials and paid plans, not lapsed trials.</summary>
    [JsonIgnore] public bool HasUpcomingDate => IsActive && State != BillingState.TrialLapsed;

    /// <summary>Cost per month, normalising weekly (x52/12) and yearly (/12). In the subscription's own currency.</summary>
    [JsonIgnore] public decimal MonthlyAmount => Finance.MonthlyEquivalent(Amount, BillingCycle);

    /// <summary>Date charges recur from: the trial end date for trials (running or converted), else the billing anchor.</summary>
    [JsonIgnore] public DateTime RecurrenceAnchor => TrialConversion.Anchor(IsTrialRecord, TrialEndDate, BillingAnchor, NextBillingDate);

    /// <summary>Next scheduled charge. Running trial: the trial end date. Paid or converted: next occurrence from the anchor,
    /// today included. Lapsed trial: the past end date (check <see cref="HasUpcomingDate"/>). An expected date, not a transaction.</summary>
    [JsonIgnore] public DateTime NextCharge => TrialConversion.NextCharge(State, RecurrenceAnchor, BillingCycle, DateTime.Today);

    [JsonIgnore] public int DaysUntilCharge => (NextCharge - DateTime.Today).Days;
    /// <summary>A running trial that will charge within 3 days (today included). Trials set not to renew can't surprise anyone.</summary>
    [JsonIgnore] public bool TrialUrgent => IsActive && IsFreeTrial && AutoRenew && DaysUntilCharge <= 3;

    /// <summary>Shallow copy, so a change can be saved first and applied to the shown object only after the database confirms it.</summary>
    public Subscription Copy() => (Subscription)MemberwiseClone();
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
