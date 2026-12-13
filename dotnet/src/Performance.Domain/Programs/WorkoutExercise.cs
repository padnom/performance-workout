namespace Performance.Domain.Programs;

public sealed record WorkoutExercise
{
    public required string ExerciseId { get; init; }
    public int Order { get; init; }
    public int? Sets { get; init; }
    public string? RepTarget { get; init; }
    public string? Rest { get; init; }
    public string? Gym { get; init; }
}
