using Performance.App.Shared.Data;
using Performance.App.Shared.Store;

namespace Performance.App.Features.Exercises.State;

/// <summary>Loads the catalog when the page opens, and again after each save once it has been opened.</summary>
public sealed class LoadExercisesEffect(IState<ExercisesState> state, IExercisesGateway gateway) : IEffect
{
    public bool CanHandle(object action) => action is ExercisesOpened or PerformanceDataChanged;

    public async Task HandleAsync(object action, IActionDispatcher dispatcher)
    {
        var current = state.Value;
        if (current.Status == LoadStatus.Idle) return;
        var request = current.Request;
        try { dispatcher.Dispatch(new ExercisesLoaded(request, await gateway.LoadAsync())); }
        catch (Exception exception) when (exception is not OperationCanceledException) { dispatcher.Dispatch(new ExercisesLoadFailed(request)); }
    }
}

/// <summary>Saves the exercise from the dialog.</summary>
public sealed class SaveExerciseEffect(IState<ExercisesState> state, IExercisesGateway gateway) : Effect<ExerciseSaveRequested>
{
    protected override async Task HandleAsync(ExerciseSaveRequested action, IActionDispatcher dispatcher)
    {
        // The reducer only starts saving from an open, idle dialog; anything else was refused.
        if (!state.Value.Editor.Saving) return;
        string? error;
        try { error = await gateway.SaveAsync(action.Exercise); }
        catch (Exception exception) when (exception is not OperationCanceledException) { error = ""; }
        dispatcher.Dispatch(error is null ? new ExerciseSaved() : new ExerciseSaveFailed(error.Length == 0 ? null : error));
    }
}

public static class ExercisesStore
{
    public static AppStore AddExercises(this AppStore store, IServiceProvider services)
    {
        store.AddFeature(ExercisesReducers.Create());
        var gateway = (IExercisesGateway?)services.GetService(typeof(IExercisesGateway))
            ?? throw new InvalidOperationException("IExercisesGateway is not registered.");
        var state = store.Get<ExercisesState>();
        return store.AddEffect(new LoadExercisesEffect(state, gateway)).AddEffect(new SaveExerciseEffect(state, gateway));
    }
}
