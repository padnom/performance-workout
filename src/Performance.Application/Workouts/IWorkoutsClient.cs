using Performance.Application.Common.Functional;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;

namespace Performance.Application.Workouts;

/// <summary>Entry point of the workouts feature: the active workout (sets, rest, exercises, gym) and the legacy week plan.</summary>
public interface IWorkoutsClient
{
    ActiveWorkout? Active { get; }
    IReadOnlyList<WorkoutSession> WeekSessions { get; }
    string GetExerciseGym(string exerciseId);
    int GetRestSeconds(string exerciseId);
    IReadOnlyList<TrainingSet> GetSets(string exerciseId, string? gym = null);
    WorkoutProgram? GetRecommendedProgram(string gym);

    /// <summary>Only the built-in gym sessions have equivalents. Custom and legacy sessions keep their identity.</summary>
    WorkoutSession ResolveSessionForGym(WorkoutSession session, string gym);

    Task<Result<Unit>> StartAsync(WorkoutSession session, string gym, CancellationToken cancellationToken = default);
    Task<Result<Unit>> FinishAsync(CancellationToken cancellationToken = default);
    Task<Result<Unit>> CancelAsync(CancellationToken cancellationToken = default);
    Task<Result<Unit>> SetActiveWorkoutGymAsync(string gym, CancellationToken cancellationToken = default);
    Task<Result<Unit>> UpdateSetAsync(string exerciseId, int index, TrainingSet set, string? gym = null, CancellationToken cancellationToken = default);
    Task<Result<Unit>> UpdateSetValueAsync(string exerciseId, int index, TrainingSetField field, string value, string? gym = null, CancellationToken cancellationToken = default);
    Task<Result<Unit>> AddSetAsync(string exerciseId, CancellationToken cancellationToken = default);
    Task<Result<Unit>> RemoveSetAsync(string exerciseId, int index, CancellationToken cancellationToken = default);
    Task<Result<Unit>> SetRestDurationAsync(string exerciseId, int seconds, CancellationToken cancellationToken = default);
    Task<Result<Unit>> StartRestAsync(string exerciseId, CancellationToken cancellationToken = default);
    Task<Result<Unit>> ExtendRestAsync(CancellationToken cancellationToken = default);
    Task<Result<Unit>> StopRestAsync(CancellationToken cancellationToken = default);
    Task<Result<Unit>> CompleteRestAsync(CancellationToken cancellationToken = default);
    Task<Result<Unit>> CompleteRestAsync(DateTimeOffset expectedDeadline, CancellationToken cancellationToken = default);
    Task<Result<Unit>> AddExerciseAsync(string exerciseId, CancellationToken cancellationToken = default);
    Task<Result<Unit>> ReplaceExerciseAsync(string oldId, string newId, CancellationToken cancellationToken = default);
    Task<Result<Unit>> MoveExerciseAsync(string exerciseId, int offset, CancellationToken cancellationToken = default);
    Task<Result<Unit>> RemoveExerciseAsync(string exerciseId, CancellationToken cancellationToken = default);
    Task<Result<Unit>> UpdateActiveExerciseAsync(Exercise exercise, CancellationToken cancellationToken = default);
    Task<Result<Unit>> CreateAndAddExerciseAsync(Exercise exercise, CancellationToken cancellationToken = default);
    Task<Result<Unit>> CreateAndReplaceExerciseAsync(string replacedId, Exercise exercise, CancellationToken cancellationToken = default);
    Task<Result<Unit>> SetExerciseGymAsync(string exerciseId, string gym, CancellationToken cancellationToken = default);
    Task<Result<Unit>> AddOptionalExercisesAsync(CancellationToken cancellationToken = default);
    Task<Result<Unit>> AddWeekSessionAsync(string sessionId, CancellationToken cancellationToken = default);
    Task<Result<Unit>> MoveWeekSessionAsync(int index, int delta, CancellationToken cancellationToken = default);
    Task<Result<Unit>> RemoveWeekSessionAsync(int index, CancellationToken cancellationToken = default);
    Task<Result<Unit>> UseGymProgramWeekAsync(string gym, CancellationToken cancellationToken = default);
}
