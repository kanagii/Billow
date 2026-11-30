using Billow.Models;
using static Postgrest.Constants;

namespace Billow.Services;

public class SubscriptionService(Supabase.Client client)
{
    /// <summary>Non-archived subscriptions (any status). Archived ones are in <see cref="Archived"/>.</summary>
    public List<Subscription> Items { get; private set; } = new();
    public List<Subscription> Archived { get; private set; } = new();
    public bool Loading { get; private set; } = true;
    public string? Error { get; private set; }

    public event Action? Changed;
    public event Action<Subscription?>? EditorRequested;
    public void OpenEditor(Subscription? existing = null) => EditorRequested?.Invoke(existing);

    public async Task LoadAsync()
    {
        Loading = true; Changed?.Invoke();
        try
        {
            var res = await client.From<Subscription>().Order("next_billing_date", Ordering.Ascending).Get();
            Items = res.Models.Where(x => !x.IsArchived).ToList();
            Archived = res.Models.Where(x => x.IsArchived).OrderByDescending(x => x.ArchivedAt).ToList();
            Error = null;
        }
        catch (Exception ex) { Error = ex.Message; }
        Loading = false; Changed?.Invoke();
    }

    static void Normalize(Subscription s)
    {
        if (s.IsFreeTrial && s.TrialEndDate is { } t) s.NextBillingDate = t;
        if (!s.IsFreeTrial) s.TrialEndDate = null;
        s.BillingAnchor ??= s.NextBillingDate;
    }

    /// <summary>Forget everything held in memory (used when signing out).</summary>
    public void Clear()
    {
        Items = new(); Archived = new(); Error = null; Loading = true; Changed?.Invoke();
    }

    /// <summary>Adds several subscriptions in one request (used by first-time setup).</summary>
    public async Task AddManyAsync(IEnumerable<Subscription> subscriptions)
    {
        var uid = Guid.Parse(client.Auth.CurrentUser!.Id!);
        var list = subscriptions.ToList();
        foreach (var s in list) { s.UserId = uid; Normalize(s); }
        if (list.Count > 0) await client.From<Subscription>().Insert(list);
        await LoadAsync();
    }

    public async Task SaveAsync(Subscription s)
    {
        Normalize(s);

        if (s.Id == Guid.Empty)
        {
            s.UserId = Guid.Parse(client.Auth.CurrentUser!.Id!);
            await client.From<Subscription>().Insert(s);
        }
        else await client.From<Subscription>().Update(s);
        await LoadAsync();
    }

    public async Task SetStatusAsync(Subscription s, string status)
    {
        s.Status = status;
        await client.From<Subscription>().Update(s);
        await LoadAsync();
    }

    /// <summary>Soft delete: hides the subscription everywhere but keeps the record so it can be restored.</summary>
    public async Task ArchiveAsync(Subscription s)
    {
        s.ArchivedAt = DateTime.UtcNow;
        await client.From<Subscription>().Update(s);
        await LoadAsync();
    }

    public async Task RestoreAsync(Subscription s)
    {
        s.ArchivedAt = null;
        await client.From<Subscription>().Update(s);
        await LoadAsync();
    }

    /// <summary>Permanent removal. Only offered from the Archived view.</summary>
    public async Task DeleteAsync(Subscription s)
    {
        await client.From<Subscription>().Where(x => x.Id == s.Id).Delete();
        await LoadAsync();
    }
}
