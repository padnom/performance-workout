namespace Performance.Domain.Workouts;

public sealed record TrainingSet
{
    public string Weight { get; init; } = "";
    public string Reps { get; init; } = "";
    public string Rir { get; init; } = "";
}
