namespace Performance.Domain.Programs;

public sealed record WorkoutSession
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Color { get; init; }
    public string? Focus { get; init; }
    public IReadOnlyList<WorkoutExercise> Exercises { get; init; } = [];
    public IReadOnlyList<WorkoutExercise> OptionalExercises { get; init; } = [];
}
