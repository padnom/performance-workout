using Performance.Application.Common.Persistence;
using Performance.Domain.Exercises;
using Performance.Domain.History;
using Performance.Domain.Workouts;

namespace Performance.Application.History;

/// <summary>Keeps one <see cref="WorkoutHistoryIndex"/> per data snapshot, rebuilt when the history or the exercises change.</summary>
public sealed class HistoryClient(IPerformanceStore store, ITrainingCatalog catalog) : IHistoryClient
{
    private readonly Lock _lock = new();
    private IReadOnlyList<Exercise>? _exerciseSource;
    private IReadOnlyList<TrainingSessionLog>? _historySource;
    private WorkoutHistoryIndex? _index;

    public IReadOnlyList<ExerciseHistoryEntry> GetExerciseHistory(string exerciseId, string? gym = null) =>
        GetExerciseHistory(store.Data, exerciseId, gym);

    public IReadOnlyList<ExerciseHistoryEntry> GetExerciseHistory(PerformanceData data, string exerciseId, string? gym)
    {
        lock (_lock) { return Index(data).GetHistory(exerciseId, gym); }
    }

    public IReadOnlyList<TrainingSet> GetPreviousSets(string exerciseId, string gym) => GetPreviousSets(store.Data, exerciseId, gym);

    public IReadOnlyList<TrainingSet> GetPreviousSets(PerformanceData data, string exerciseId, string gym) =>
        GetExerciseHistory(data, exerciseId, gym).FirstOrDefault()?.Performance.Sets ?? [];

    public decimal? GetExerciseRecord(string exerciseId, string gym)
    {
        var data = store.Data;
        lock (_lock) { return Index(data).GetRecord(exerciseId, gym); }
    }

    /// <summary>The index is not thread-safe (it caches queries): call it under <see cref="_lock"/>.</summary>
    private WorkoutHistoryIndex Index(PerformanceData data)
    {
        if (_index is not null && ReferenceEquals(_exerciseSource, data.Exercises) && ReferenceEquals(_historySource, data.History))
            return _index;
        _index = new WorkoutHistoryIndex(catalog.Exercises.Concat(data.Exercises), data.History);
        _exerciseSource = data.Exercises;
        _historySource = data.History;
        return _index;
    }
}
