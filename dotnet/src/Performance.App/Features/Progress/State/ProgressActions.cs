namespace Performance.App.Features.Progress.State;

public sealed record ProgressOpened;
public sealed record ProgressGymChanged(string Gym);
public sealed record ProgressExerciseChanged(string ExerciseId);
public sealed record ProgressExerciseGymChanged(string Gym);
public sealed record ProgressSearchChanged(string Search);

/// <summary>A view loaded for request number <paramref name="Request"/>; ignored if a newer request was made meanwhile.</summary>
public sealed record ProgressLoaded(int Request, ProgressView View);
public sealed record ProgressLoadFailed(int Request);
