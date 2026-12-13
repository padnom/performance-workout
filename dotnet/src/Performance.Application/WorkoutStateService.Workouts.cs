using Performance.Application.Common.Functional;
using Performance.Application.Workouts;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;

namespace Performance.Application;

/// <summary>Bridge kept while the UI moves to <see cref="IWorkoutsClient"/>.</summary>
public sealed partial class WorkoutStateService
{
    private WorkoutsClient WorkoutsFeature => _workouts ??= new WorkoutsClient(_store, catalog, ExercisesFeature, HistoryFeature, timeProvider);

    public IReadOnlyList<WorkoutSession> WeekSessions => WorkoutsFeature.WeekSessions;
    public string GetExerciseGym(string exerciseId) => WorkoutsFeature.GetExerciseGym(exerciseId);
    public int GetRestSeconds(string exerciseId) => WorkoutsFeature.GetRestSeconds(exerciseId);
    public IReadOnlyList<TrainingSet> GetSets(string exerciseId, string? gym = null) => WorkoutsFeature.GetSets(exerciseId, gym);
    public WorkoutProgram? GetRecommendedProgram(string gym) => WorkoutsFeature.GetRecommendedProgram(gym);

    /// <summary>Only the built-in gym sessions have equivalents. Custom and legacy sessions keep their identity.</summary>
    public WorkoutSession ResolveSessionForGym(WorkoutSession session, string gym) => WorkoutsFeature.ResolveSessionForGym(session, gym);

    public async Task<WorkoutResult> StartAsync(WorkoutSession session, string gym, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.StartAsync(session, gym, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> FinishAsync(CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.FinishAsync(cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> CancelAsync(CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.CancelAsync(cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> SetActiveWorkoutGymAsync(string gym, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.SetActiveWorkoutGymAsync(gym, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> UpdateSetAsync(string exerciseId, int index, TrainingSet set, string? gym = null, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.UpdateSetAsync(exerciseId, index, set, gym, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> UpdateSetValueAsync(string exerciseId, int index, TrainingSetField field, string value, string? gym = null, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.UpdateSetValueAsync(exerciseId, index, field, value, gym, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> AddSetAsync(string exerciseId, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.AddSetAsync(exerciseId, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> RemoveSetAsync(string exerciseId, int index, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.RemoveSetAsync(exerciseId, index, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> SetRestDurationAsync(string exerciseId, int seconds, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.SetRestDurationAsync(exerciseId, seconds, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> StartRestAsync(string exerciseId, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.StartRestAsync(exerciseId, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> ExtendRestAsync(CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.ExtendRestAsync(cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> StopRestAsync(CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.StopRestAsync(cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> CompleteRestAsync(CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.CompleteRestAsync(cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> CompleteRestAsync(DateTimeOffset expectedDeadline, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.CompleteRestAsync(expectedDeadline, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> AddExerciseAsync(string exerciseId, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.AddExerciseAsync(exerciseId, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> ReplaceExerciseAsync(string oldId, string newId, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.ReplaceExerciseAsync(oldId, newId, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> MoveExerciseAsync(string exerciseId, int offset, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.MoveExerciseAsync(exerciseId, offset, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> RemoveExerciseAsync(string exerciseId, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.RemoveExerciseAsync(exerciseId, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> UpdateActiveExerciseAsync(Exercise exercise, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.UpdateActiveExerciseAsync(exercise, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> CreateAndAddExerciseAsync(Exercise exercise, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.CreateAndAddExerciseAsync(exercise, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> CreateAndReplaceExerciseAsync(string replacedId, Exercise exercise, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.CreateAndReplaceExerciseAsync(replacedId, exercise, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> SetExerciseGymAsync(string exerciseId, string gym, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.SetExerciseGymAsync(exerciseId, gym, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> AddOptionalExercisesAsync(CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.AddOptionalExercisesAsync(cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> AddWeekSessionAsync(string sessionId, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.AddWeekSessionAsync(sessionId, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> MoveWeekSessionAsync(int index, int delta, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.MoveWeekSessionAsync(index, delta, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> RemoveWeekSessionAsync(int index, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.RemoveWeekSessionAsync(index, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> UseGymProgramWeekAsync(string gym, CancellationToken cancellationToken = default) =>
        (await WorkoutsFeature.UseGymProgramWeekAsync(gym, cancellationToken)).ToWorkoutResult();

}
