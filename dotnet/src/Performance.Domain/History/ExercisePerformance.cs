using Performance.Domain.Workouts;

namespace Performance.Domain.History;

public sealed record ExercisePerformance
{
    public required string ExerciseId { get; init; }
    public string? Gym { get; init; }
    public IReadOnlyList<TrainingSet> Sets { get; init; } = [];
}
