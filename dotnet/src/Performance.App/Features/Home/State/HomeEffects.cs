using Performance.App.Features.Workouts;
using Performance.App.Shared.Data;
using Performance.App.Shared.Store;
using static Performance.App.Resources.Text;

namespace Performance.App.Features.Home.State;

/// <summary>Loads the home page when it opens, and again after each change once it has been opened.</summary>
public sealed class LoadHomeEffect(IState<HomeState> state, IHomeGateway gateway) : IEffect
{
    public bool CanHandle(object action) => action is HomeOpened or PerformanceDataChanged;

    public async Task HandleAsync(object action, IActionDispatcher dispatcher)
    {
        var current = state.Value;
        if (current.Status == LoadStatus.Idle) return;
        var request = current.Request;
        try { dispatcher.Dispatch(new HomeLoaded(request, await gateway.LoadAsync())); }
        catch (Exception exception) when (exception is not OperationCanceledException) { dispatcher.Dispatch(new HomeLoadFailed(request)); }
    }
}

/// <summary>Opens the start dialog on the gym that fits the session, unless a workout is already active.</summary>
public sealed class OpenSessionStartEffect(IHomeGateway gateway) : Effect<SessionStartRequested>
{
    protected override async Task HandleAsync(SessionStartRequested action, IActionDispatcher dispatcher)
    {
        if (await gateway.OpeningGymAsync(action.Session, action.PreferPlanGym) is not { } gym) return;
        dispatcher.Dispatch(new SessionStartOpened(action.Session, !action.ConfirmOnly, gym, gateway.Read(action.Session, gym)));
    }
}

/// <summary>Reads the dialog again after a gym change or a data change.</summary>
public sealed class ReadSessionStartEffect(IState<SessionStartState> state, IHomeGateway gateway) : IEffect
{
    public bool CanHandle(object action) => action is SessionStartGymChanged or PerformanceDataChanged;

    public Task HandleAsync(object action, IActionDispatcher dispatcher)
    {
        var current = state.Value;
        if (current.Pending is { } session) dispatcher.Dispatch(new SessionStartViewLoaded(current.Request, gateway.Read(session, current.Gym)));
        return Task.CompletedTask;
    }
}

/// <summary>Runs the dialog command the reducer accepted.</summary>
public sealed class SessionStartCommandEffect(IState<SessionStartState> state, IHomeGateway gateway) : IEffect
{
    public bool CanHandle(object action) => action is SessionStartCommand;

    public async Task HandleAsync(object action, IActionDispatcher dispatcher)
    {
        var command = (SessionStartCommand)action;
        var current = state.Value;
        if (current.Operation != command.Operation || current.Pending is not { } session) return;
        var step = command switch
        {
            SessionStartConfirmed => SessionStartStep.Started,
            SessionStartFavoriteToggled => SessionStartStep.FavoriteToggled,
            SessionStartRenamed => SessionStartStep.Renamed,
            SessionStartCategoryToggled => SessionStartStep.CategoryToggled,
            SessionStartCategoryCreated => SessionStartStep.CategoryCreated,
            _ => SessionStartStep.Shared,
        };
        if (command is SessionStartShared share)
        {
            string shared;
            try { shared = await gateway.ShareAsync(session, current.Gym, share.AsText); }
            catch (Exception exception) when (exception is not OperationCanceledException) { shared = T("SessionSharer.Failed"); }
            dispatcher.Dispatch(new SessionStartCommandCompleted(command.Operation, step, true, shared));
            return;
        }

        string? error;
        try { error = await gateway.ExecuteAsync(command, session, current.Gym); }
        catch (Exception exception) when (exception is not OperationCanceledException) { error = ""; }
        if (error is not null)
        {
            dispatcher.Dispatch(new SessionStartCommandCompleted(command.Operation, step, false, WorkoutUi.Error(error.Length == 0 ? null : error)));
            return;
        }
        var renamed = (command as SessionStartRenamed)?.Name.Trim();
        var view = step == SessionStartStep.Started ? null : Read(session with { Name = renamed ?? session.Name }, current.Gym);
        dispatcher.Dispatch(new SessionStartCommandCompleted(command.Operation, step, true,
            step == SessionStartStep.Renamed ? T("SessionStart.Renamed") : "", view, renamed));
    }

    private SessionStartView? Read(Performance.Domain.Programs.WorkoutSession session, string gym)
    {
        try { return gateway.Read(session, gym); }
        catch (Exception exception) when (exception is not OperationCanceledException) { return null; }
    }
}

public static class HomeStore
{
    public static AppStore AddHome(this AppStore store, IServiceProvider services)
    {
        store.AddFeature(HomeReducers.Create()).AddFeature(SessionStartReducers.Create());
        var gateway = (IHomeGateway?)services.GetService(typeof(IHomeGateway))
            ?? throw new InvalidOperationException("IHomeGateway is not registered.");
        var home = store.Get<HomeState>();
        var start = store.Get<SessionStartState>();
        return store.AddEffect(new LoadHomeEffect(home, gateway))
            .AddEffect(new OpenSessionStartEffect(gateway))
            .AddEffect(new ReadSessionStartEffect(start, gateway))
            .AddEffect(new SessionStartCommandEffect(start, gateway));
    }
}
