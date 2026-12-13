using Performance.App.Shared.Data;
using Performance.App.Shared.Store;

namespace Performance.App.Features.Home.State;

public static class HomeReducers
{
    public static Feature<HomeState> Create() => new Feature<HomeState>("home", HomeState.Initial)
        .On<HomeOpened>((state, _) => state with
        {
            Status = state.View is null ? LoadStatus.Loading : state.Status, Request = state.Request + 1,
        })
        .On<PerformanceDataChanged>((state, _) => state.Status == LoadStatus.Idle ? state : state with { Request = state.Request + 1 })
        .On<HomeLoaded>((state, action) => action.Request != state.Request ? state : state with { Status = LoadStatus.Loaded, View = action.View })
        .On<HomeLoadFailed>((state, action) => action.Request != state.Request ? state : state with { Status = LoadStatus.Failed });
}

public static class SessionStartReducers
{
    public static Feature<SessionStartState> Create() => new Feature<SessionStartState>("session-start", SessionStartState.Closed)
        // A dialog that is busy keeps its session: the running command still belongs to it.
        .On<SessionStartOpened>((state, action) => state.IsBusy ? state : state with
        {
            Pending = action.Session, Preview = action.Preview, Gym = action.Gym, View = action.View,
            Request = state.Request + 1, Message = "", LastOutcome = null,
        })
        .On<SessionStartGymChanged>((state, action) => state.Pending is null || state.IsBusy || state.Gym == action.Gym ? state
            : state with { Gym = action.Gym, Request = state.Request + 1 })
        .On<PerformanceDataChanged>((state, _) => state.Pending is null ? state : state with { Request = state.Request + 1 })
        .On<SessionStartViewLoaded>((state, action) => state.Pending is null || action.Request != state.Request ? state : state with { View = action.View })
        .On<SessionStartPreviewDone>((state, _) => state.Preview ? state with { Preview = false } : state)
        .On<SessionStartClosed>((state, _) => state.IsBusy || state.Pending is null ? state : state with { Pending = null, View = null, Message = "" })
        .On<SessionStartMessageCleared>((state, _) => state.Message.Length == 0 ? state : state with { Message = "" })
        .On<SessionStartConfirmed>(Start)
        .On<SessionStartFavoriteToggled>(Start)
        .On<SessionStartRenamed>(Start)
        .On<SessionStartCategoryToggled>(Start)
        .On<SessionStartCategoryCreated>(Start)
        .On<SessionStartShared>(Start)
        .On<SessionStartCommandCompleted>((state, action) =>
        {
            if (action.Operation != state.Operation) return state;
            var next = state with
            {
                Operation = null, Message = action.Message, LastOutcome = new(action.Operation, action.Step, action.Success),
                View = action.View ?? state.View, Request = action.View is null ? state.Request : state.Request + 1,
            };
            if (!action.Success) return next;
            return action.Step switch
            {
                SessionStartStep.Started => next with { Pending = null, View = null },
                SessionStartStep.Renamed when action.RenamedTo is { } name && next.Pending is { } pending => next with { Pending = pending with { Name = name } },
                _ => next,
            };
        });

    private static SessionStartState Start(SessionStartState state, SessionStartCommand command) =>
        state.Pending is null || state.IsBusy ? state : state with { Operation = command.Operation, Message = "" };
}
