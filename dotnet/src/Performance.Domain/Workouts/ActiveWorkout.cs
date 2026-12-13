using Performance.Domain.Programs;

namespace Performance.Domain.Workouts;

public sealed record ActiveWorkout
{
    public WorkoutSession? Session { get; init; }
    public DateTimeOffset StartedAt { get; init; }
    public IReadOnlyDictionary<string, IReadOnlyList<TrainingSet>> Draft { get; init; } = new Dictionary<string, IReadOnlyList<TrainingSet>>();
    public string? DefaultGym { get; init; }
    public IReadOnlyDictionary<string, string> ExerciseGyms { get; init; } = new Dictionary<string, string>();
    public IReadOnlyDictionary<string, int> RestDurations { get; init; } = new Dictionary<string, int>();
    public DateTimeOffset? RestEnd { get; init; }
    public string? RestExerciseId { get; init; }
}
