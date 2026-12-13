using Performance.App.Features.Workouts;
using Performance.App.Shared.Data;
using Performance.App.Shared.Store;

namespace Performance.App.Features.Programs.State;

/// <summary>Loads the programs page when it opens, and again after each change once it has been opened.</summary>
public sealed class LoadProgramsEffect(IState<ProgramsState> state, IProgramsGateway gateway) : IEffect
{
    public bool CanHandle(object action) => action is ProgramsOpened or PerformanceDataChanged;

    public async Task HandleAsync(object action, IActionDispatcher dispatcher)
    {
        var current = state.Value;
        if (current.Status == LoadStatus.Idle) return;
        var request = current.Request;
        try { dispatcher.Dispatch(new ProgramsLoaded(request, await gateway.LoadAsync())); }
        catch (Exception exception) when (exception is not OperationCanceledException) { dispatcher.Dispatch(new ProgramsLoadFailed(request)); }
    }
}

/// <summary>Runs the command the reducer accepted, then reports its message and the page right after it.</summary>
public sealed class ProgramsCommandEffect(IState<ProgramsState> state, IProgramsGateway gateway) : IEffect
{
    public bool CanHandle(object action) => action is ProgramsCommand;

    public async Task HandleAsync(object action, IActionDispatcher dispatcher)
    {
        var command = (ProgramsCommand)action;
        if (state.Value.Operation != command.Operation) return;
        var step = command switch
        {
            ProgramsFavoriteToggled => ProgramsStep.FavoriteToggled,
            ProgramCreated => ProgramsStep.ProgramCreated,
            ProgramsSessionImported => ProgramsStep.SessionImported,
            ProgramsPackageImported => ProgramsStep.ProgramsImported,
            ProgramsCategoryCreated => ProgramsStep.CategoryCreated,
            ProgramsCategoryRenamed => ProgramsStep.CategoryRenamed,
            ProgramsCategoryDeleted => ProgramsStep.CategoryDeleted,
            _ => ProgramsStep.SessionCreated,
        };
        string? error;
        try { error = await gateway.ExecuteAsync(command); }
        catch (Exception exception) when (exception is not OperationCanceledException) { error = ""; }
        ProgramsView? view;
        try { view = gateway.Snapshot(); }
        catch (Exception exception) when (exception is not OperationCanceledException) { view = null; }
        dispatcher.Dispatch(new ProgramsCommandCompleted(command.Operation, step, error is null,
            error is null ? "" : WorkoutUi.Error(error.Length == 0 ? null : error), view));
    }
}

public static class ProgramsStore
{
    public static AppStore AddPrograms(this AppStore store, IServiceProvider services)
    {
        store.AddFeature(ProgramsReducers.Create());
        var gateway = (IProgramsGateway?)services.GetService(typeof(IProgramsGateway))
            ?? throw new InvalidOperationException("IProgramsGateway is not registered.");
        var state = store.Get<ProgramsState>();
        return store.AddEffect(new LoadProgramsEffect(state, gateway)).AddEffect(new ProgramsCommandEffect(state, gateway));
    }
}
