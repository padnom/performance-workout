using Performance.App.Shared.Data;
using Performance.App.Shared.Store;

namespace Performance.App.Features.Programs.State;

public static class ProgramsReducers
{
    public static Feature<ProgramsState> Create() => new Feature<ProgramsState>("programs", ProgramsState.Initial)
        .On<ProgramsOpened>((state, _) => state with
        {
            Status = state.View is null ? LoadStatus.Loading : state.Status, Request = state.Request + 1, Message = "", LastOutcome = null,
        })
        .On<PerformanceDataChanged>((state, _) => state.Status == LoadStatus.Idle ? state : state with { Request = state.Request + 1 })
        .On<ProgramsLoaded>((state, action) => action.Request != state.Request ? state : state with { Status = LoadStatus.Loaded, View = action.View })
        .On<ProgramsLoadFailed>((state, action) => action.Request != state.Request ? state : state with { Status = LoadStatus.Failed })
        .On<ProgramsFavoriteToggled>(Start)
        .On<ProgramCreated>(Start)
        .On<ProgramSessionCreated>(Start)
        .On<ProgramsSessionImported>(Start)
        .On<ProgramsPackageImported>(Start)
        .On<ProgramsCategoryCreated>(Start)
        .On<ProgramsCategoryRenamed>(Start)
        .On<ProgramsCategoryDeleted>(Start)
        .On<ProgramsCommandCompleted>((state, action) => action.Operation != state.Operation ? state : state with
        {
            Operation = null, Message = action.Message, LastOutcome = new(action.Operation, action.Step, action.Success),
            View = action.View ?? state.View, Request = action.View is null ? state.Request : state.Request + 1,
        });

    private static ProgramsState Start(ProgramsState state, ProgramsCommand command) =>
        state.IsBusy || state.View is null ? state : state with { Operation = command.Operation, Message = "" };
}
