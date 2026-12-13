using Performance.Application;
using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises;
using Performance.Application.History;
using Performance.Application.Programs;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Categories;
using Performance.Application.Settings;
using Performance.Application.Workouts;

namespace Performance.Tests.Shared;

/// <summary>
/// The Application layer as the UI sees it: one shared <see cref="IPerformanceStore"/> and every feature client
/// over it, wired like <see cref="DependencyInjection.AddApplicationFeatures"/> does.
/// </summary>
public sealed class ApplicationClients
{
    public ApplicationClients(IPerformanceDataRepository repository, ITrainingCatalog catalog, TimeProvider timeProvider)
        : this(new PerformanceStore(repository), catalog, timeProvider)
    {
    }

    public ApplicationClients(IPerformanceStore store, ITrainingCatalog catalog, TimeProvider timeProvider)
    {
        Store = store;
        Categories = new SessionCategoriesClient(store, catalog);
        Sessions = new SessionsClient(store, catalog);
        Programs = new ProgramsClient(store, catalog);
        Settings = new SettingsClient(store);
        Exercises = new ExercisesClient(store, catalog);
        History = new HistoryClient(store, catalog);
        Workouts = new WorkoutsClient(store, catalog, Exercises, History, timeProvider);
    }

    public IPerformanceStore Store { get; }
    public ISessionCategoriesClient Categories { get; }
    public ISessionsClient Sessions { get; }
    public IProgramsClient Programs { get; }
    public ISettingsClient Settings { get; }
    public IExercisesClient Exercises { get; }
    public IHistoryClient History { get; }
    public IWorkoutsClient Workouts { get; }

    /// <summary>Test setup: replaces the whole stored data in one mutation.</summary>
    public Task<Result<Unit>> ReplaceDataAsync(PerformanceData data) => Store.MutateAsync(_ => data);
}
