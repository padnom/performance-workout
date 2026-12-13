using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises.SaveExercise;
using Performance.Domain.Exercises;

namespace Performance.Application.Exercises;

/// <summary>Merges the catalog with the stored exercises once per data snapshot (the lists are read on every render).</summary>
public sealed class ExercisesClient(IPerformanceStore store, ITrainingCatalog catalog) : IExercisesClient
{
    private readonly Lock _lock = new();
    private IReadOnlyList<Exercise>? _allSource;
    private IReadOnlyList<Exercise> _all = [];
    private IReadOnlyList<Exercise>? _visibleSource;
    private IReadOnlyList<string>? _hiddenSource;
    private IReadOnlyList<Exercise> _visible = [];

    public IReadOnlyList<Exercise> All => AllOf(store.Data);

    public IReadOnlyList<Exercise> Visible
    {
        get
        {
            var data = store.Data;
            var all = AllOf(data);
            lock (_lock)
            {
                if (ReferenceEquals(_visibleSource, all) && ReferenceEquals(_hiddenSource, data.HiddenExerciseIds)) return _visible;
                _visible = ExerciseLibrary.Visible(all, data.HiddenExerciseIds);
                (_visibleSource, _hiddenSource) = (all, data.HiddenExerciseIds);
                return _visible;
            }
        }
    }

    public Task<Result<Unit>> SaveAsync(SaveExerciseRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => SaveExerciseHandler.Handle(data, request), cancellationToken);

    private IReadOnlyList<Exercise> AllOf(PerformanceData data)
    {
        lock (_lock)
        {
            if (ReferenceEquals(_allSource, data.Exercises)) return _all;
            _all = ExerciseLibrary.All(data, catalog);
            _allSource = data.Exercises;
            return _all;
        }
    }
}
