using Performance.App.Shared.Data;
using Performance.App.Shared.Store;

namespace Performance.App.Features.Progress.State;

/// <summary>Loads the view when the page opens, a filter changes, or the saved data changes while the page has been opened.</summary>
public sealed class LoadProgressEffect(IState<ProgressState> state, IProgressQueries queries) : IEffect
{
    public bool CanHandle(object action) => action is ProgressOpened or ProgressGymChanged or ProgressExerciseChanged
        or ProgressExerciseGymChanged or PerformanceDataChanged;

    public async Task HandleAsync(object action, IActionDispatcher dispatcher)
    {
        // Reducers ran first: the state holds the request this action made, if it made one.
        var current = state.Value;
        if (current.Status == LoadStatus.Idle) return;
        var (request, filter) = (current.Request, current.Filter);
        ProgressView view;
        try { view = await queries.LoadAsync(filter); }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            dispatcher.Dispatch(new ProgressLoadFailed(request));
            return;
        }
        dispatcher.Dispatch(new ProgressLoaded(request, view));
    }
}

public static class ProgressStore
{
    public static AppStore AddProgress(this AppStore store, IServiceProvider services)
    {
        store.AddFeature(ProgressReducers.Create());
        var queries = (IProgressQueries?)services.GetService(typeof(IProgressQueries))
            ?? throw new InvalidOperationException("IProgressQueries is not registered.");
        return store.AddEffect(new LoadProgressEffect(store.Get<ProgressState>(), queries));
    }
}
