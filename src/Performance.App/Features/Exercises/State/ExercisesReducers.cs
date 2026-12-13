using Performance.App.Features.Workouts;
using Performance.App.Shared.Data;
using Performance.App.Shared.Store;

namespace Performance.App.Features.Exercises.State;

public static class ExercisesReducers
{
    public static Feature<ExercisesState> Create() => new Feature<ExercisesState>("exercises", ExercisesState.Initial)
        .On<ExercisesOpened>((state, _) => state.Status == LoadStatus.Loaded ? state
            : state with { Status = LoadStatus.Loading, Request = state.Request + 1 })
        .On<PerformanceDataChanged>((state, _) => state.Status == LoadStatus.Idle ? state : state with { Request = state.Request + 1 })
        .On<ExercisesLoaded>((state, action) => action.Request != state.Request ? state : state with { Status = LoadStatus.Loaded, View = action.View })
        .On<ExercisesLoadFailed>((state, action) => action.Request != state.Request ? state : state with { Status = LoadStatus.Failed })
        .On<ExercisesSearchChanged>((state, action) => state.Search == action.Search ? state : state with { Search = action.Search })
        .On<ExercisesGymChanged>((state, action) => state.Gym == action.Gym ? state : state with { Gym = action.Gym })
        .On<ExerciseEditorOpened>((state, _) => state.Editor.Saving ? state : state with { Editor = new(true, false, ""), Saved = false })
        .On<ExerciseEditorClosed>((state, _) => state.Editor.Saving ? state : state with { Editor = ExerciseEditor.Closed })
        .On<ExerciseEditorRejected>((state, action) => state with { Editor = state.Editor with { Message = action.Message } })
        .On<ExerciseSaveRequested>((state, _) => !state.Editor.Open || state.Editor.Saving ? state
            : state with { Editor = state.Editor with { Saving = true, Message = "" } })
        .On<ExerciseSaved>((state, _) => state with { Editor = ExerciseEditor.Closed, Saved = true })
        .On<ExerciseSaveFailed>((state, action) => state with { Editor = state.Editor with { Saving = false, Message = WorkoutUi.Error(action.Error) } });
}
