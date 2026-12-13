using Performance.App.Features.Workouts;
using Performance.App.Shared.Data;
using Performance.App.Shared.Store;
using static Performance.App.Resources.Text;

namespace Performance.App.Features.History.State;

/// <summary>Loads the history when a history list opens, and again after each save once it has been opened.</summary>
public sealed class LoadHistoryEffect(IState<HistoryState> state, IHistoryGateway gateway) : IEffect
{
    public bool CanHandle(object action) => action is HistoryOpened or PerformanceDataChanged;

    public async Task HandleAsync(object action, IActionDispatcher dispatcher)
    {
        var current = state.Value;
        if (current.Status == LoadStatus.Idle) return;
        var request = current.Request;
        try { dispatcher.Dispatch(new HistoryLoaded(request, await gateway.LoadAsync())); }
        catch (Exception exception) when (exception is not OperationCanceledException) { dispatcher.Dispatch(new HistoryLoadFailed(request)); }
    }
}

/// <summary>Stars or un-stars the session behind a history card, saving a "Mes séances" copy when needed.</summary>
public sealed class ToggleHistoryFavoriteEffect(IState<HistoryState> state, IHistoryGateway gateway) : Effect<HistoryFavoriteToggled>
{
    protected override async Task HandleAsync(HistoryFavoriteToggled action, IActionDispatcher dispatcher)
    {
        // The reducer marked this card busy; another card's action already running means this toggle was refused.
        if (state.Value.BusyLogId != action.LogId) return;
        var entry = state.Value.View?.Entries.FirstOrDefault(item => item.Log.Id == action.LogId);
        string message;
        if (entry is null) message = WorkoutUi.Error(null);
        else
        {
            try
            {
                var outcome = await gateway.ToggleFavoriteAsync(entry, action.ExportName);
                message = outcome.Change switch
                {
                    FavoriteChange.SavedCopy => T("SessionHistory.FavoriteSaved"),
                    FavoriteChange.Added => T("SessionHistory.FavoriteAdded"),
                    FavoriteChange.Removed => T("SessionHistory.FavoriteRemoved"),
                    _ => outcome.Error == HistoryGatewayErrors.NotExportable ? T("SessionHistory.FavoriteFailed") : WorkoutUi.Error(outcome.Error),
                };
            }
            catch (Exception exception) when (exception is not OperationCanceledException) { message = WorkoutUi.Error(null); }
        }
        dispatcher.Dispatch(new HistoryActionCompleted(action.LogId, message));
    }
}

public static class HistoryGatewayErrors
{
    /// <summary>The log could not be turned into a session to save.</summary>
    public const string NotExportable = "HistoryNotExportable";
}

public static class HistoryStore
{
    public static AppStore AddHistory(this AppStore store, IServiceProvider services)
    {
        store.AddFeature(HistoryReducers.Create());
        var gateway = (IHistoryGateway?)services.GetService(typeof(IHistoryGateway))
            ?? throw new InvalidOperationException("IHistoryGateway is not registered.");
        var state = store.Get<HistoryState>();
        return store.AddEffect(new LoadHistoryEffect(state, gateway)).AddEffect(new ToggleHistoryFavoriteEffect(state, gateway));
    }
}
