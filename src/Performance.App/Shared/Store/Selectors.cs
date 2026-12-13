namespace Performance.App.Shared.Store;

/// <summary>A memoized projection of one feature state (NgRx <c>createSelector</c>).</summary>
/// <remarks>Re-projects only when the input changes, and keeps the previous result when the new one is equal,
/// so components can compare by reference to know whether to re-render.</remarks>
public sealed class Selector<TInput, TResult>(Func<TInput, TResult> project, IEqualityComparer<TResult>? comparer = null)
{
    private readonly IEqualityComparer<TResult> _comparer = comparer ?? EqualityComparer<TResult>.Default;
    // Input and result are swapped together as one immutable pair: a selector can be shared by several stores
    // and threads, and a reader must never get the result of another input.
    private Memo? _memo;

    public TResult Select(TInput input)
    {
        var memo = Volatile.Read(ref _memo);
        if (memo is not null && EqualityComparer<TInput>.Default.Equals(input, memo.Input)) return memo.Result;
        var result = project(input);
        if (memo is not null && _comparer.Equals(result, memo.Result)) result = memo.Result;
        Volatile.Write(ref _memo, new Memo(input, result));
        return result;
    }

    private sealed record Memo(TInput Input, TResult Result);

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
