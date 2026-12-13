using Performance.App.Shared.Data;
using Performance.App.Shared.Store;

namespace Performance.App.Features.Progress.State;

/// <summary>Loads the view when the page opens, a filter changes, or the saved data changes while the page has been opened.</summary>
public sealed class LoadProgressEffect(IState<ProgressState> state, IProgressQueries queries) : IEffect
{
    public bool CanHandle(object action) => action is ProgressOpened or ProgressGymChanged or ProgressExerciseChanged
        or ProgressExerciseGymChanged or PerformanceDataChanged;

    public async Task HandleAsync(object action, IDispatcher dispatcher)
    {
        var current = state.Value;
        if (current.Status == LoadStatus.Idle) return;
        var filter = current.Filter;
        ProgressView view;
        try { view = await queries.LoadAsync(filter); }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            dispatcher.Dispatch(new ProgressLoadFailed(filter));
            return;
        }
        dispatcher.Dispatch(new ProgressLoaded(filter, view));
    }
}

public static class ProgressStore
{
    public static Store AddProgress(this Store store, IServiceProvider services)
    {
        store.AddFeature(ProgressReducers.Create());
        var queries = (IProgressQueries?)services.GetService(typeof(IProgressQueries))
            ?? throw new InvalidOperationException("IProgressQueries is not registered.");
        return store.AddEffect(new LoadProgressEffect(store.Get<ProgressState>(), queries));
    }
}
