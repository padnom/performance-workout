namespace Performance.Domain.Exercises;

public sealed record GymVariant
{
    public required string Gym { get; init; }
    public string? MachineName { get; init; }
    public string? PhotoUrl { get; init; }
    public string? Equipment { get; init; }
}
