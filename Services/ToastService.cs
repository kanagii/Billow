namespace Billow.Services;

/// <param name="ActionLabel">Optional button text, e.g. "Retry".</param>
/// <param name="Action">Runs when the button is pressed; the toast closes first.</param>
public record Toast(Guid Id, string Message, string Kind, string? ActionLabel = null, Func<Task>? Action = null);

public class ToastService
{
    public List<Toast> Toasts { get; } = new();
    public event Action? Changed;

    public void Show(string message, string kind = "info", int ms = 6000, string? actionLabel = null, Func<Task>? action = null)
    {
        var t = new Toast(Guid.NewGuid(), message, kind, actionLabel, action);
        Toasts.Add(t); Changed?.Invoke();
        _ = Task.Delay(ms).ContinueWith(_ => Dismiss(t.Id));
    }

    public void Dismiss(Guid id)
    {
        if (Toasts.RemoveAll(t => t.Id == id) > 0) Changed?.Invoke();
    }

    public async Task RunAsync(Toast t)
    {
        Dismiss(t.Id);
        if (t.Action is not null) await t.Action();
    }
}
