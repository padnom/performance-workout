using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises;
using Performance.Application.History;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;

namespace Performance.Application.Workouts;

public sealed class WorkoutsClient(IPerformanceStore store, ITrainingCatalog catalog, IExercisesClient exercises, IHistoryClient history,
    TimeProvider timeProvider) : IWorkoutsClient
{
    public ActiveWorkout? Active => store.Data.ActiveWorkout;
    public IReadOnlyList<WorkoutSession> WeekSessions => Rules(store.Data).WeekSessions;
    public string GetExerciseGym(string exerciseId) => Rules(store.Data).GetExerciseGym(exerciseId);
    public int GetRestSeconds(string exerciseId) => Rules(store.Data).GetRestSeconds(exerciseId);
    public IReadOnlyList<TrainingSet> GetSets(string exerciseId, string? gym = null) => Rules(store.Data).GetSets(exerciseId, gym);
    public WorkoutProgram? GetRecommendedProgram(string gym) => Rules(store.Data).GetRecommendedProgram(gym);
    public WorkoutSession ResolveSessionForGym(WorkoutSession session, string gym) => Rules(store.Data).ResolveSessionForGym(session, gym);

    public Task<Result<Unit>> StartAsync(WorkoutSession session, string gym, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).Start(session, gym), cancellationToken);

    public Task<Result<Unit>> FinishAsync(CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).Finish(), cancellationToken);

    public Task<Result<Unit>> CancelAsync(CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).Cancel(), cancellationToken);

    public Task<Result<Unit>> SetActiveWorkoutGymAsync(string gym, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).SetActiveWorkoutGym(gym), cancellationToken);

    public Task<Result<Unit>> UpdateSetAsync(string exerciseId, int index, TrainingSet set, string? gym = null, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).UpdateSet(exerciseId, index, set, gym), cancellationToken);

    public Task<Result<Unit>> UpdateSetValueAsync(string exerciseId, int index, TrainingSetField field, string value, string? gym = null, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).UpdateSetValue(exerciseId, index, field, value, gym), cancellationToken);

    public Task<Result<Unit>> AddSetAsync(string exerciseId, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).AddSet(exerciseId), cancellationToken);

    public Task<Result<Unit>> RemoveSetAsync(string exerciseId, int index, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).RemoveSet(exerciseId, index), cancellationToken);

    public Task<Result<Unit>> SetRestDurationAsync(string exerciseId, int seconds, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).SetRestDuration(exerciseId, seconds), cancellationToken);

    public Task<Result<Unit>> StartRestAsync(string exerciseId, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).StartRest(exerciseId), cancellationToken);

    public Task<Result<Unit>> ExtendRestAsync(CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).ExtendRest(), cancellationToken);

    public Task<Result<Unit>> StopRestAsync(CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).ClearRest(false), cancellationToken);

    public Task<Result<Unit>> CompleteRestAsync(CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).ClearRest(true), cancellationToken);

    public Task<Result<Unit>> CompleteRestAsync(DateTimeOffset expectedDeadline, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).CompleteRest(expectedDeadline), cancellationToken);

    public Task<Result<Unit>> AddExerciseAsync(string exerciseId, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).AddExercise(exerciseId), cancellationToken);

    public Task<Result<Unit>> ReplaceExerciseAsync(string oldId, string newId, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).ReplaceExercise(oldId, newId), cancellationToken);

    public Task<Result<Unit>> MoveExerciseAsync(string exerciseId, int offset, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).MoveExercise(exerciseId, offset), cancellationToken);

    public Task<Result<Unit>> RemoveExerciseAsync(string exerciseId, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).RemoveExercise(exerciseId), cancellationToken);

    public Task<Result<Unit>> UpdateActiveExerciseAsync(Exercise exercise, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).UpdateActiveExercise(exercise), cancellationToken);

    public Task<Result<Unit>> CreateAndAddExerciseAsync(Exercise exercise, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).CreateAndAddExercise(exercise, null), cancellationToken);

    public Task<Result<Unit>> CreateAndReplaceExerciseAsync(string replacedId, Exercise exercise, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).CreateAndAddExercise(exercise, replacedId), cancellationToken);

    public Task<Result<Unit>> SetExerciseGymAsync(string exerciseId, string gym, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).SetExerciseGym(exerciseId, gym), cancellationToken);

    public Task<Result<Unit>> AddOptionalExercisesAsync(CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).AddOptionalExercises(), cancellationToken);

    public Task<Result<Unit>> AddWeekSessionAsync(string sessionId, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).AddWeekSession(sessionId), cancellationToken);

    public Task<Result<Unit>> MoveWeekSessionAsync(int index, int delta, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).MoveWeekSession(index, delta), cancellationToken);

    public Task<Result<Unit>> RemoveWeekSessionAsync(int index, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).RemoveWeekSession(index), cancellationToken);

    public Task<Result<Unit>> UseGymProgramWeekAsync(string gym, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => Rules(data).UseGymProgramWeek(gym), cancellationToken);

    private WorkoutRules Rules(PerformanceData data) => new(data, catalog, exercises, history, timeProvider);
}
