using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Sessions.Categories;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;

namespace Performance.Application;

/// <summary>
/// Facade the UI still talks to. Loading, locking, saving and change notification live in
/// <see cref="IPerformanceStore"/>; every feature lives in its own folder behind an <c>I&lt;Feature&gt;Client</c>,
/// and the partial files of this class only bridge the old API to them until the UI calls the clients directly.
/// </summary>
public sealed partial class WorkoutStateService
{
    private readonly IPerformanceStore _store;
    private SessionCategoriesClient? _categories;
    private Sessions.SessionsClient? _sessions;
    private Performance.Application.Programs.ProgramsClient? _programs;
    private Performance.Application.Settings.SettingsClient? _settings;
    private Performance.Application.Exercises.ExercisesClient? _exercises;
    private Performance.Application.History.HistoryClient? _history;
    private Performance.Application.Workouts.WorkoutsClient? _workouts;
    private readonly ITrainingCatalog catalog;
    private readonly TimeProvider timeProvider;
    private readonly Lock _programCacheLock = new();
    private IReadOnlyList<WorkoutProgram>? _programSource;
    private IReadOnlyList<WorkoutProgram> _mergedPrograms = [];

    public WorkoutStateService(IPerformanceDataRepository repository, ITrainingCatalog catalog, TimeProvider timeProvider)
        : this(new PerformanceStore(repository), catalog, timeProvider)
    {
    }

    public WorkoutStateService(IPerformanceStore store, ITrainingCatalog catalog, TimeProvider timeProvider)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        this.catalog = catalog;
        this.timeProvider = timeProvider;
    }

    public PerformanceData Data => _store.Data;
    public bool IsInitialized => _store.IsInitialized;

    public event Action<PerformanceData>? DataChanged
    {
        add => _store.DataChanged += value;
        remove => _store.DataChanged -= value;
    }

    public IReadOnlyList<Exercise> AllExercises => ExercisesFeature.All;
    public IReadOnlyList<Exercise> Exercises => ExercisesFeature.Visible;
    public IReadOnlyList<WorkoutProgram> Programs => GetPrograms();

    public Task InitializeAsync(CancellationToken cancellationToken = default) => _store.InitializeAsync(cancellationToken);
    public Task ReloadAsync(CancellationToken cancellationToken = default) => _store.ReloadAsync(cancellationToken);

    public Task<WorkoutResult> ReplaceDataAsync(PerformanceData data, CancellationToken cancellationToken = default) =>
        MutateAsync(_ => data, cancellationToken);

    private IReadOnlyList<WorkoutProgram> GetPrograms()
    {
        var source = Data.Programs;
        lock (_programCacheLock)
        {
            if (ReferenceEquals(_programSource, source)) return _mergedPrograms;
            _mergedPrograms = catalog.Programs.Concat(source).GroupBy(program => program.Id, StringComparer.Ordinal)
                .Select(group => group.Last()).ToArray();
            _programSource = source;
            return _mergedPrograms;
        }
    }

    private async Task<WorkoutResult> MutateAsync(Func<PerformanceData, Result<PerformanceData>> mutation, CancellationToken cancellationToken) =>
        (await _store.MutateAsync(mutation, cancellationToken)).ToWorkoutResult();
}
