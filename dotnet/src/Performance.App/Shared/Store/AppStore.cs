namespace Performance.App.Shared.Store;

/// <summary>Sends an action to every reducer, then to every effect (NgRx <c>Store.dispatch</c>).</summary>
public interface IActionDispatcher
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
public sealed class AppStore : IActionDispatcher
{
    private readonly Dictionary<Type, IFeatureSlot> _features = [];
    private readonly List<IEffect> _effects = [];
    private readonly Queue<object> _pending = new();
    private readonly object _gate = new();
    private bool _reducing;

    /// <summary>Raised when an effect throws; the store keeps running.</summary>
    public event Action<object, Exception>? EffectFailed;

    public AppStore AddFeature<TState>(Feature<TState> feature) where TState : class
    {
        ArgumentNullException.ThrowIfNull(feature);
        if (!_features.TryAdd(typeof(TState), new FeatureSlot<TState>(feature)))
            throw new InvalidOperationException($"Feature state {typeof(TState).Name} is already registered.");
        return this;
    }

    public AppStore AddEffect(IEffect effect)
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

        // Every queued action is reduced even if one reducer or Changed handler throws, so the store never stays
        // locked in "reducing"; the first failure is rethrown to the dispatcher once the queue is empty.
        List<Exception>? failures = null;
        while (true)
        {
            object next;
            lock (_gate)
            {
                // Leaving "reducing" in the same lock that sees the empty queue, so no dispatch from another thread is stranded.
                if (!_pending.TryDequeue(out next!)) { _reducing = false; break; }
            }
            try { Reduce(next); }
            catch (Exception exception) { (failures ??= []).Add(exception); }
        }

        if (failures is { Count: 1 }) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(failures[0]);
        if (failures is { Count: > 1 }) throw new AggregateException(failures);
    }

    private void Reduce(object action)
    {
        // All reducers run before any state is committed: if one throws, no feature changes (no partial state).
        var commits = new List<Action>();
        foreach (var slot in _features.Values)
            if (slot.Prepare(action) is { } commit) commits.Add(commit);
        foreach (var commit in commits) commit();
        try
        {
            List<Exception>? failures = null;
            foreach (var slot in _features.Values)
                slot.Notify(ref failures);
            if (failures is { Count: 1 }) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(failures[0]);
            if (failures is { Count: > 1 }) throw new AggregateException(failures);
        }
        finally
        {
            // A throwing subscriber must not cancel the side effects of an action that was already reduced.
            foreach (var effect in _effects)
                if (effect.CanHandle(action)) _ = RunEffectAsync(effect, action);
        }
    }

    private async Task RunEffectAsync(IEffect effect, object action)
    {
        try { await effect.HandleAsync(action, this); }
        catch (Exception exception) { EffectFailed?.Invoke(action, exception); }
    }

    private interface IFeatureSlot
    {
        /// <summary>Runs the reducers; returns the commit of the new state, or null when nothing changed.</summary>
        Action? Prepare(object action);
        /// <summary>Notifies every subscriber once if the last commit changed the state, even if one of them throws.</summary>
        void Notify(ref List<Exception>? failures);
    }

    private sealed class FeatureSlot<TState>(Feature<TState> feature) : IFeatureSlot, IState<TState> where TState : class
    {
        public TState Value { get; private set; } = feature.InitialState;
        public event Action? Changed;

        private bool _dirty;

        public Action? Prepare(object action)
        {
            var next = feature.Reduce(Value, action);
            if (ReferenceEquals(next, Value)) return null;
            return () => { Value = next; _dirty = true; };
        }

        public void Notify(ref List<Exception>? failures)
        {
            if (!_dirty) return;
            _dirty = false;
            if (Changed is not { } changed) return;
            foreach (var subscriber in changed.GetInvocationList())
            {
                try { ((Action)subscriber)(); }
                catch (Exception exception) { (failures ??= []).Add(exception); }
            }
        }
    }
}

/// <summary>A feature slice: its initial state and its pure reducers (NgRx <c>createFeature</c> + <c>createReducer</c>).</summary>
public sealed class Feature<TState>(string name, TState initialState) where TState : class
{
    private readonly Dictionary<Type, Func<TState, object, TState>> _reducers = [];

    public string Name { get; } = name;
    public TState InitialState { get; } = initialState;

    /// <summary>Adds a reducer for one action type (NgRx <c>on(action, reducer)</c>). Return the same instance when nothing changes.</summary>
    /// <remarks>Matched on the exact runtime type of the action, like <see cref="Effect{TAction}"/>: actions are sealed records, not hierarchies.</remarks>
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
    Task HandleAsync(object action, IActionDispatcher dispatcher);
}

/// <summary>Effect for one action type, matched on the exact runtime type like reducers.</summary>
public abstract class Effect<TAction> : IEffect
{
    public bool CanHandle(object action) => action.GetType() == typeof(TAction);
    public Task HandleAsync(object action, IActionDispatcher dispatcher) => HandleAsync((TAction)action, dispatcher);
    protected abstract Task HandleAsync(TAction action, IActionDispatcher dispatcher);
}
