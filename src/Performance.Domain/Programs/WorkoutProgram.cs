namespace Performance.Domain.Programs;

public sealed record WorkoutProgram
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public string? Gym { get; init; }
    public IReadOnlyList<WorkoutSession> Sessions { get; init; } = [];
}
