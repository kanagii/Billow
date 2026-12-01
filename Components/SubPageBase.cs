using Microsoft.AspNetCore.Components;
using Billow.Services;

namespace Billow.Components;

/// <summary>Base for anything that shows subscription data: re-renders whenever the shared list changes.</summary>
public abstract class SubPageBase : ComponentBase, IDisposable
{
    [Inject] protected SubscriptionService Subs { get; set; } = default!;
    [Inject] protected ToastService Toasts { get; set; } = default!;

    protected override void OnInitialized() => Subs.Changed += OnChanged;
    void OnChanged() => InvokeAsync(StateHasChanged);
    public virtual void Dispose() => Subs.Changed -= OnChanged;
}
