using Performance.App.Shared.Data;
using Performance.App.Shared.Store;
using static Performance.App.Resources.Text;

namespace Performance.App.Features.Workouts.State;

/// <summary>Loads the workout when the page opens, and again after each change once it has been opened.</summary>
public sealed class LoadWorkoutEffect(IState<WorkoutState> state, IWorkoutsGateway gateway) : IEffect
{
    public bool CanHandle(object action) => action is WorkoutOpened or PerformanceDataChanged;

    public async Task HandleAsync(object action, IActionDispatcher dispatcher)
    {
        var current = state.Value;
        if (current.Status == LoadStatus.Idle) return;
        var request = current.Request;
        try { dispatcher.Dispatch(new WorkoutLoaded(request, await gateway.LoadAsync())); }
        catch (Exception exception) when (exception is not OperationCanceledException) { dispatcher.Dispatch(new WorkoutLoadFailed(request)); }
    }
}

/// <summary>Runs an accepted command, then reports its message and the workout right after it.</summary>
public sealed class WorkoutCommandEffect(IState<WorkoutState> state, IWorkoutsGateway gateway) : IEffect
{
    public bool CanHandle(object action) => action is WorkoutCommand;

    public async Task HandleAsync(object action, IActionDispatcher dispatcher)
    {
        var command = (WorkoutCommand)action;
        // The reducer accepted it only if its page or card was free: a second tap does nothing.
        if (!state.Value.IsRunning(command.Operation)) return;
        string? error;
        try { error = await gateway.ExecuteAsync(command); }
        catch (Exception exception) when (exception is not OperationCanceledException) { error = ""; }
        WorkoutView? view;
        try { view = gateway.Snapshot(); }
        catch (Exception exception) when (exception is not OperationCanceledException) { view = null; }
        dispatcher.Dispatch(new WorkoutCommandCompleted(command.Operation, error is null,
            error is null ? "" : WorkoutUi.Error(error.Length == 0 ? null : error), view));
    }
}

/// <summary>Ends a rest whose timer reached zero on screen.</summary>
public sealed class CompleteRestEffect(IWorkoutsGateway gateway) : Effect<WorkoutRestExpired>
{
    protected override async Task HandleAsync(WorkoutRestExpired action, IActionDispatcher dispatcher)
    {
        string? message;
        try
        {
            var completion = await gateway.CompleteRestAsync(action.Deadline);
            message = completion.Error is { } error ? WorkoutUi.Error(error.Length == 0 ? null : error)
                : completion.Done ? T("Workout.RestDone") : null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException) { message = WorkoutUi.Error(null); }
        WorkoutView? view;
        try { view = gateway.Snapshot(); }
        catch (Exception exception) when (exception is not OperationCanceledException) { view = null; }
        dispatcher.Dispatch(new WorkoutRestCompleted(message, view));
    }
}

public static class WorkoutStore
{
    public static AppStore AddWorkout(this AppStore store, IServiceProvider services)
    {
        store.AddFeature(WorkoutReducers.Create());
        var gateway = (IWorkoutsGateway?)services.GetService(typeof(IWorkoutsGateway))
            ?? throw new InvalidOperationException("IWorkoutsGateway is not registered.");
        var state = store.Get<WorkoutState>();
        return store.AddEffect(new LoadWorkoutEffect(state, gateway))
            .AddEffect(new WorkoutCommandEffect(state, gateway))
            .AddEffect(new CompleteRestEffect(gateway));
    }
}
