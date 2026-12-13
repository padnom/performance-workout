using Performance.App.Shared.Data;
using Performance.App.Shared.Store;

namespace Performance.App.Features.History.State;

public static class HistoryReducers
{
    public static Feature<HistoryState> Create() => new Feature<HistoryState>("history", HistoryState.Initial)
        .On<HistoryOpened>((state, _) => state.Status == LoadStatus.Loaded ? state
            : state with { Status = LoadStatus.Loading, Request = state.Request + 1 })
        .On<PerformanceDataChanged>((state, _) => state.Status == LoadStatus.Idle ? state : state with { Request = state.Request + 1 })
        .On<HistoryGymChanged>((state, action) => state.Gym == action.Gym ? state : state with { Gym = action.Gym })
        .On<HistoryLoaded>((state, action) => action.Request != state.Request ? state
            : state with { Status = LoadStatus.Loaded, View = action.View })
        .On<HistoryLoadFailed>((state, action) => action.Request != state.Request ? state : state with { Status = LoadStatus.Failed })
        .On<HistoryFavoriteToggled>((state, action) => Start(state, action.LogId, action.Operation))
        .On<HistoryActionStarted>((state, action) => Start(state, action.LogId, action.Operation))
        .On<HistoryActionCompleted>((state, action) => state with
        {
            BusyLogId = state.BusyLogId == action.LogId ? null : state.BusyLogId,
            Operation = state.BusyLogId == action.LogId ? null : state.Operation,
            Notice = action.Message.Length == 0 ? null : new HistoryNotice(action.LogId, action.Message),
        });

    private static HistoryState Start(HistoryState state, string logId, Guid operation) =>
        state.IsBusy ? state : state with { BusyLogId = logId, Notice = null, Operation = operation };
}
