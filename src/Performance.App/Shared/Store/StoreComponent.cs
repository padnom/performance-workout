using Microsoft.AspNetCore.Components;

namespace Performance.App.Shared.Store;

/// <summary>
/// Base for components that read the store: subscribe to feature states with <see cref="Use{TState}"/>,
/// dispatch with <see cref="Dispatch"/>. Re-renders on the renderer's thread and unsubscribes on dispose.
/// </summary>
public abstract class StoreComponent : ComponentBase, IDisposable
{
    private readonly List<Action> _unsubscribe = [];

    [Inject] protected AppStore Store { get; set; } = default!;

    protected void Dispatch(object action) => Store.Dispatch(action);

    /// <summary>Subscribes this component to a feature state. Call it once per state, in <c>OnInitialized</c>:
    /// every call adds a subscription until the component is disposed.</summary>
    protected IState<TState> Use<TState>() where TState : class
    {
        var state = Store.Get<TState>();
        void Changed() => _ = InvokeAsync(() => { OnStateChanged(); StateHasChanged(); });
        state.Changed += Changed;
        _unsubscribe.Add(() => state.Changed -= Changed);
        return state;
    }

    /// <summary>Called on the renderer's thread before a store-driven re-render.</summary>
    protected virtual void OnStateChanged() { }

    public virtual void Dispose()
    {
        foreach (var unsubscribe in _unsubscribe) unsubscribe();
        _unsubscribe.Clear();
        GC.SuppressFinalize(this);
    }
}
