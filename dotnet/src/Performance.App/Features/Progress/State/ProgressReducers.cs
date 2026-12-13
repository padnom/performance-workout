using Performance.App.Shared.Store;

namespace Performance.App.Features.Progress.State;

public static class ProgressReducers
{
    public static Feature<ProgressState> Create() => new Feature<ProgressState>("progress", ProgressState.Initial)
        .On<ProgressOpened>((state, _) => state.Status == LoadStatus.Loaded ? state : state with { Status = LoadStatus.Loading })
        .On<ProgressGymChanged>((state, action) => state.Filter.Gym == action.Gym ? state : state with { Filter = state.Filter with { Gym = action.Gym } })
        .On<ProgressExerciseChanged>((state, action) => state.Filter.ExerciseId == action.ExerciseId ? state
            : state with { Filter = state.Filter with { ExerciseId = action.ExerciseId } })
        .On<ProgressExerciseGymChanged>((state, action) => state.Filter.ExerciseGym == action.Gym ? state
            : state with { Filter = state.Filter with { ExerciseGym = action.Gym } })
        .On<ProgressSearchChanged>((state, action) => state.Search == action.Search ? state : state with { Search = action.Search })
        .On<ProgressLoaded>((state, action) => action.Requested != state.Filter ? state
            // The view resolves "let the app pick" choices; keep them so the next load asks for the same thing.
            : state with { Status = LoadStatus.Loaded, View = action.View, Filter = action.View.Filter })
        .On<ProgressLoadFailed>((state, action) => action.Requested != state.Filter ? state : state with { Status = LoadStatus.Failed });
}
