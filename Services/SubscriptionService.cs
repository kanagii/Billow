using Billow.Models;
using static Postgrest.Constants;

namespace Billow.Services;

public class SubscriptionService(Supabase.Client client, ToastService toasts)
{
    readonly HashSet<Guid> pending = new();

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
        catch (Exception ex)
        {
            Console.WriteLine($"[data] load failed: {ex.GetType().Name}: {ex.Message}");   // raw detail: browser console only
            Error = ActionMessages.LoadFailed(ex);
        }
        Loading = false; Changed?.Invoke();
    }

    static void Normalize(Subscription s)
    {
        // Stored phase, not today's computed state: a trial that already converted is still a Trial row until edited.
        if (s.IsTrialRecord && s.TrialEndDate is { } t) s.NextBillingDate = t;
        if (!s.IsTrialRecord) s.TrialEndDate = null;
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

    /// <summary>True while an action on this subscription is being saved. Buttons use it to block repeat clicks.</summary>
    public bool IsPending(Subscription s) => pending.Contains(s.Id);

    /// <summary>
    /// Runs one card/alert action. The change is sent on a copy and applied to the shown object only after Supabase
    /// confirms it, so a failed request never leaves the screen showing something that wasn't saved. Never throws:
    /// failures become a friendly toast with a Retry button. Returns true when the change was saved.
    /// </summary>
    public async Task<bool> PerformAsync(Subscription s, SubAction action)
    {
        if (client.Auth.CurrentUser is null)
        {
            toasts.Show("You're signed out. Sign in again to make changes.", "warn", 6000);
            return false;
        }
        if (!pending.Add(s.Id)) { toasts.Show(ActionMessages.Busy(s.Name), "info", 2500); return false; }
        Changed?.Invoke();
        try
        {
            switch (action)
            {
                case SubAction.Delete:
                    await client.From<Subscription>().Where(x => x.Id == s.Id).Delete();
                    Items.Remove(s); Archived.Remove(s);
                    break;
                default:
                    var draft = s.Copy();
                    Apply(draft, action);
                    await client.From<Subscription>().Update(draft);
                    Apply(s, action);   // saved: now it's safe to show
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[data] {action} failed for {s.Id}: {ex.GetType().Name}: {ex.Message}");
            toasts.Show(ActionMessages.Failure(action, s.Name, ex), "danger", 10000, "Retry", () => PerformAsync(s, action));
            return false;
        }
        finally
        {
            pending.Remove(s.Id);
            Changed?.Invoke();
        }

        toasts.Show(ActionMessages.Success(action, s.Name), "ok", 3000);
        await LoadAsync();   // refresh ordering and archive lists; a failed refresh keeps the saved local state
        return true;
    }

    static void Apply(Subscription s, SubAction action)
    {
        switch (action)
        {
            case SubAction.Pause: s.Status = "Paused"; break;
            case SubAction.Resume:
            case SubAction.Reactivate: s.Status = "Active"; break;
            case SubAction.End: s.Status = "Ended"; break;
            case SubAction.Archive: s.ArchivedAt = DateTime.UtcNow; break;   // soft delete, restorable
            case SubAction.Restore: s.ArchivedAt = null; break;
        }
    }
}
