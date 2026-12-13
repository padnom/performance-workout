using Performance.App.Shared.Data;
using Performance.App.Shared.Store;

namespace Performance.App.Features.Workouts.State;

public static class WorkoutReducers
{
    public static Feature<WorkoutState> Create() => new Feature<WorkoutState>("workout", WorkoutState.Initial)
        // Opening always reloads and clears what the last visit left (message, last outcome).
        .On<WorkoutOpened>((state, _) => state with
        {
            Status = state.Status == LoadStatus.Loaded ? state.Status : LoadStatus.Loading, Request = state.Request + 1,
            Message = "", LastOutcome = null,
        })
        .On<PerformanceDataChanged>((state, _) => state.Status == LoadStatus.Idle ? state : state with { Request = state.Request + 1 })
        .On<WorkoutLoaded>((state, action) => action.Request != state.Request ? state : state with { Status = LoadStatus.Loaded, View = action.View })
        .On<WorkoutLoadFailed>((state, action) => action.Request != state.Request ? state : state with { Status = LoadStatus.Failed })
        .On<WorkoutMessageCleared>((state, _) => state.Message.Length == 0 ? state : state with { Message = "" })
        .On<WorkoutGymChanged>(Start)
        .On<WorkoutFinished>(Start)
        .On<WorkoutCancelled>(Start)
        .On<WorkoutOptionalExercisesAdded>(Start)
        .On<WorkoutExercisePicked>(Start)
        .On<WorkoutExerciseSaved>(Start)
        .On<WorkoutExerciseRemoved>(Start)
        .On<WorkoutRestExtended>(Start)
        .On<WorkoutRestStopped>(Start)
        .On<WorkoutSetValueChanged>(Start)
        .On<WorkoutSetAdded>(Start)
        .On<WorkoutSetRemoved>(Start)
        .On<WorkoutExerciseMoved>(Start)
        .On<WorkoutExerciseGymChanged>(Start)
        .On<WorkoutRestDurationChanged>(Start)
        .On<WorkoutRestStarted>(Start)
        .On<WorkoutCardRestExtended>(Start)
        .On<WorkoutCardRestStopped>(Start)
        .On<WorkoutCommandCompleted>(Complete)
        .On<WorkoutRestCompleted>((state, action) => state with
        {
            Message = action.Message ?? state.Message,
            View = action.View ?? state.View, Request = action.View is null ? state.Request : state.Request + 1,
        });

    /// <summary>Accepts a command unless its page or card is already busy; set values are always accepted.</summary>
    private static WorkoutState Start(WorkoutState state, WorkoutCommand command)
    {
        if (state.IsRunning(command.Operation)) return state;
        if (command.Card is not { } card) return state.IsBusy ? state : state with { PageOperation = command.Operation };
        if (command is not WorkoutSetValueChanged && state.IsCardBusy(card)) return state;
        return state with { Running = state.Running.Add(command.Operation, card) };
    }

    private static WorkoutState Complete(WorkoutState state, WorkoutCommandCompleted action)
    {
        if (!state.IsRunning(action.Operation)) return state;
        var next = state.PageOperation == action.Operation
            ? state with { PageOperation = null, LastOutcome = new(action.Operation, action.Success) }
            : state with { Running = state.Running.Remove(action.Operation) };
        // The view read right after the command is newer than any load still running: those are dropped.
        return next with
        {
            Message = action.Message ?? state.Message,
            View = action.View ?? state.View,
            Request = action.View is null ? state.Request : state.Request + 1,
        };
    }
}
