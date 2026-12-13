namespace Performance.App.Features.Progress.State;

public sealed record ProgressOpened;
public sealed record ProgressGymChanged(string Gym);
public sealed record ProgressExerciseChanged(string ExerciseId);
public sealed record ProgressExerciseGymChanged(string Gym);
public sealed record ProgressSearchChanged(string Search);

/// <summary>A view loaded for <paramref name="Requested"/>; ignored if the filter changed meanwhile.</summary>
public sealed record ProgressLoaded(ProgressFilter Requested, ProgressView View);
public sealed record ProgressLoadFailed(ProgressFilter Requested);
