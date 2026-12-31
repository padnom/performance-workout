using Performance.Domain.Workouts;

namespace Performance.Application.History;

/// <summary>Entry point of the history feature: what was lifted before, per exercise and gym.</summary>
public interface IHistoryClient
{
    IReadOnlyList<ExerciseHistoryEntry> GetExerciseHistory(string exerciseId, string? gym = null);

    /// <summary>The sets of the last time the exercise was done in that gym.</summary>
    IReadOnlyList<TrainingSet> GetPreviousSets(string exerciseId, string gym);

    decimal? GetExerciseRecord(string exerciseId, string gym);

    /// <summary><see cref="GetExerciseHistory(string, string?)"/> for a given snapshot (the one a mutation is applied to).</summary>
    IReadOnlyList<ExerciseHistoryEntry> GetExerciseHistory(PerformanceData data, string exerciseId, string? gym);

    IReadOnlyList<TrainingSet> GetPreviousSets(PerformanceData data, string exerciseId, string gym);
}
