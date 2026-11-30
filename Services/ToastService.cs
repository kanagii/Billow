namespace Billow.Services;

public record Toast(Guid Id, string Message, string Kind);

public class ToastService
{
    public List<Toast> Toasts { get; } = new();
    public event Action? Changed;

    public void Show(string message, string kind = "info", int ms = 6000)
    {
        var t = new Toast(Guid.NewGuid(), message, kind);
        Toasts.Add(t); Changed?.Invoke();
        _ = Task.Delay(ms).ContinueWith(_ => Dismiss(t.Id));
    }

    public void Dismiss(Guid id)
    {
        Toasts.RemoveAll(t => t.Id == id); Changed?.Invoke();
    }
}
