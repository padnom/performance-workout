namespace Performance.App.Shared.Store;

/// <summary>Sends an action to every reducer, then to every effect (NgRx <c>Store.dispatch</c>).</summary>
public interface IDispatcher
{
    void Dispatch(object action);
}

/// <summary>Read-only view of one feature state, raised after each reduction that changed it (NgRx <c>store.select(feature)</c>).</summary>
public interface IState<out TState>
{
    TState Value { get; }
    event Action? Changed;
}

/// <summary>
/// Reflection-free, NgRx-style store: features register their initial state and pure reducers,
/// effects run side effects after reducers and dispatch new actions. Nothing is discovered by scanning,
/// so the trimmed AOT APK keeps everything it needs without IL warnings.
/// </summary>
public sealed class Store : IDispatcher
{
    private readonly Dictionary<Type, IFeatureSlot> _features = [];
    private readonly List<IEffect> _effects = [];
    private readonly Queue<object> _pending = new();
    private readonly object _gate = new();
    private bool _reducing;

    /// <summary>Raised when an effect throws; the store keeps running.</summary>
    public event Action<object, Exception>? EffectFailed;

    public Store AddFeature<TState>(Feature<TState> feature) where TState : class
    {
        ArgumentNullException.ThrowIfNull(feature);
        if (!_features.TryAdd(typeof(TState), new FeatureSlot<TState>(feature)))
            throw new InvalidOperationException($"Feature state {typeof(TState).Name} is already registered.");
        return this;
    }

    public Store AddEffect(IEffect effect)
    {
        ArgumentNullException.ThrowIfNull(effect);
        _effects.Add(effect);
        return this;
    }

    public IState<TState> Get<TState>() where TState : class =>
        _features.TryGetValue(typeof(TState), out var slot)
            ? (FeatureSlot<TState>)slot
            : throw new InvalidOperationException($"Feature state {typeof(TState).Name} is not registered.");

    public void Dispatch(object action)
    {
        ArgumentNullException.ThrowIfNull(action);
        lock (_gate)
        {
            _pending.Enqueue(action);
            // An action dispatched from a reducer or a Changed handler is queued, never reduced re-entrantly.
            if (_reducing) return;
            _reducing = true;
        }

        while (true)
        {
            object next;
            lock (_gate)
            {
                if (!_pending.TryDequeue(out next!)) { _reducing = false; return; }
            }
            Reduce(next);
        }
    }

    private void Reduce(object action)
    {
        var changed = new List<IFeatureSlot>();
        foreach (var slot in _features.Values)
            if (slot.Reduce(action)) changed.Add(slot);
        foreach (var slot in changed) slot.Notify();
        foreach (var effect in _effects)
            if (effect.CanHandle(action)) _ = RunEffectAsync(effect, action);
    }

    private async Task RunEffectAsync(IEffect effect, object action)
    {
        try { await effect.HandleAsync(action, this); }
        catch (Exception exception) { EffectFailed?.Invoke(action, exception); }
    }

    private interface IFeatureSlot
    {
        bool Reduce(object action);
        void Notify();
    }

    private sealed class FeatureSlot<TState>(Feature<TState> feature) : IFeatureSlot, IState<TState> where TState : class
    {
        public TState Value { get; private set; } = feature.InitialState;
        public event Action? Changed;

        public bool Reduce(object action)
        {
            var next = feature.Reduce(Value, action);
            if (ReferenceEquals(next, Value)) return false;
            Value = next;
            return true;
        }

        public void Notify() => Changed?.Invoke();
    }
}

/// <summary>A feature slice: its initial state and its pure reducers (NgRx <c>createFeature</c> + <c>createReducer</c>).</summary>
public sealed class Feature<TState>(string name, TState initialState) where TState : class
{
    private readonly Dictionary<Type, Func<TState, object, TState>> _reducers = [];

    public string Name { get; } = name;
    public TState InitialState { get; } = initialState;

    /// <summary>Adds a reducer for one action type (NgRx <c>on(action, reducer)</c>). Return the same instance when nothing changes.</summary>
    public Feature<TState> On<TAction>(Func<TState, TAction, TState> reducer)
    {
        ArgumentNullException.ThrowIfNull(reducer);
        if (!_reducers.TryAdd(typeof(TAction), (state, action) => reducer(state, (TAction)action)))
            throw new InvalidOperationException($"{Name} already reduces {typeof(TAction).Name}.");
        return this;
    }

    public TState Reduce(TState state, object action) =>
        _reducers.TryGetValue(action.GetType(), out var reducer) ? reducer(state, action) : state;
}

/// <summary>Side effect started after the reducers have seen an action (NgRx <c>createEffect</c>).</summary>
public interface IEffect
{
    bool CanHandle(object action);
    Task HandleAsync(object action, IDispatcher dispatcher);
}

/// <summary>Effect for one action type.</summary>
public abstract class Effect<TAction> : IEffect
{
    public bool CanHandle(object action) => action is TAction;
    public Task HandleAsync(object action, IDispatcher dispatcher) => HandleAsync((TAction)action, dispatcher);
    protected abstract Task HandleAsync(TAction action, IDispatcher dispatcher);
}
