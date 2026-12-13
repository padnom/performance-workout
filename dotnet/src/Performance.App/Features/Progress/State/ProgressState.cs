using Performance.App.Shared.Store;
using Performance.Application;
using Performance.Application.History;
using Performance.Application.Progress;

namespace Performance.App.Features.Progress.State;

/// <summary>What the user chose on the Progress page. Null exercise or curve gym means "let the app pick" (first load).</summary>
public sealed record ProgressFilter(string Gym, string? ExerciseId, string? ExerciseGym)
{
    public static readonly ProgressFilter Default = new("", "bench", null);
}

public sealed record ExerciseOption(string Id, string Name);

/// <summary>Best weight and set count of one exercise at one gym, for the "all records" list.</summary>
public sealed record ExerciseRecord(string ExerciseName, string Gym, decimal BestWeight, int Sets);

/// <summary>Everything the Progress page shows for one filter, read from the application layer.</summary>
public sealed record ProgressView(
    ProgressFilter Filter,
    WorkoutProgressSummary Summary,
    IReadOnlyList<ExerciseOption> Exercises,
    IReadOnlyList<string> CurveGyms,
    IReadOnlyList<ExerciseHistoryEntry> Curve,
    IReadOnlyList<ExerciseRecord> Records)
{
    public string ExerciseId => Filter.ExerciseId ?? "";
    public string ExerciseGym => Filter.ExerciseGym ?? "";
    public string ExerciseName(string id) => Exercises.FirstOrDefault(exercise => exercise.Id == id)?.Name ?? id;
}

/// <param name="Request">Bumped by every action that needs a reload; only the load answering the latest request is kept.</param>
public sealed record ProgressState(LoadStatus Status, ProgressFilter Filter, string Search, ProgressView? View, int Request = 0)
{
    public static readonly ProgressState Initial = new(LoadStatus.Idle, ProgressFilter.Default, "", null);
}
