using Performance.App.Features.Workouts;
using Performance.Domain.History;

namespace Performance.App.Features.History.State;

/// <summary>Pure projections of the history for a list.</summary>
public static class HistorySelectors
{
    /// <summary>Entries with at least one exercise at <paramref name="gym"/> ("" for all), newest first, at most <paramref name="limit"/>.</summary>
    public static IReadOnlyList<HistoryEntry> Entries(HistoryView view, string gym, int? limit)
    {
        var entries = view.Entries.Where(entry => gym.Length == 0 || entry.Log.Exercises.Any(performance => WorkoutUi.Gym(performance) == gym));
        return (limit is > 0 ? entries.Take(limit.Value) : entries).ToArray();
    }

    /// <summary>The exercises of a log shown for the gym filter.</summary>
    public static IReadOnlyList<ExercisePerformance> Performances(TrainingSessionLog log, string gym) =>
        log.Exercises.Where(performance => gym.Length == 0 || WorkoutUi.Gym(performance) == gym).ToArray();

    public static string ExerciseName(HistoryView view, string id) => view.ExerciseNames.GetValueOrDefault(id) ?? "";
}
