namespace Performance.App.Shared.Store;

/// <summary>A memoized projection of one feature state (NgRx <c>createSelector</c>).</summary>
/// <remarks>Re-projects only when the input changes, and keeps the previous result when the new one is equal,
/// so components can compare by reference to know whether to re-render.</remarks>
public sealed class Selector<TInput, TResult>(Func<TInput, TResult> project, IEqualityComparer<TResult>? comparer = null)
{
    private readonly IEqualityComparer<TResult> _comparer = comparer ?? EqualityComparer<TResult>.Default;
    private bool _hasValue;
    private TInput _lastInput = default!;
    private TResult _lastResult = default!;

    public TResult Select(TInput input)
    {
        if (_hasValue && EqualityComparer<TInput>.Default.Equals(input, _lastInput)) return _lastResult;
        var result = project(input);
        if (!_hasValue || !_comparer.Equals(result, _lastResult)) _lastResult = result;
        _lastInput = input;
        _hasValue = true;
        return _lastResult;
    }

    /// <summary>Composes a selector on this one's result (NgRx selectors built from other selectors).</summary>
    public Selector<TInput, TNext> Then<TNext>(Func<TResult, TNext> next, IEqualityComparer<TNext>? nextComparer = null)
    {
        var inner = new Selector<TResult, TNext>(next, nextComparer);
        return new Selector<TInput, TNext>(input => inner.Select(Select(input)), nextComparer);
    }
}

public static class Selector
{
    public static Selector<TInput, TResult> Create<TInput, TResult>(Func<TInput, TResult> project,
        IEqualityComparer<TResult>? comparer = null) => new(project, comparer);
}
