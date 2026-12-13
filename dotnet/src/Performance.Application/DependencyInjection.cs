using Microsoft.Extensions.DependencyInjection;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises;
using Performance.Application.History;
using Performance.Application.Programs;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Categories;
using Performance.Application.Settings;
using Performance.Application.Workouts;
using Performance.Application.Backup;
using Performance.Application.Programs.Sharing;
using Performance.Application.Sessions.Sharing;
using Performance.Application.Sharing;

namespace Performance.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the Application layer: the shared store, the feature clients and the use cases. The host only provides
    /// the ports (<see cref="IPerformanceDataRepository"/>, <see cref="ITrainingCatalog"/>, codecs, <see cref="TimeProvider"/>).
    /// Factories, not reflection, so the registrations stay trim- and AOT-safe.
    /// </summary>
    public static IServiceCollection AddApplicationFeatures(this IServiceCollection services)
    {
        services.AddSingleton<IPerformanceStore>(provider => new PerformanceStore(provider.GetRequiredService<IPerformanceDataRepository>()));
        // WorkoutStateService has two constructors (repository or store): build it from the shared store.
        services.AddSingleton(provider => new WorkoutStateService(provider.GetRequiredService<IPerformanceStore>(),
            provider.GetRequiredService<ITrainingCatalog>(), provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<ISessionCategoriesClient>(provider => new SessionCategoriesClient(
            provider.GetRequiredService<IPerformanceStore>(), provider.GetRequiredService<ITrainingCatalog>()));
        services.AddSingleton<IProgramsClient>(provider => new ProgramsClient(
            provider.GetRequiredService<IPerformanceStore>(), provider.GetRequiredService<ITrainingCatalog>()));
        services.AddSingleton<IExercisesClient>(provider => new ExercisesClient(
            provider.GetRequiredService<IPerformanceStore>(), provider.GetRequiredService<ITrainingCatalog>()));
        services.AddSingleton<IHistoryClient>(provider => new HistoryClient(
            provider.GetRequiredService<IPerformanceStore>(), provider.GetRequiredService<ITrainingCatalog>()));
        services.AddSingleton<ISettingsClient>(provider => new SettingsClient(provider.GetRequiredService<IPerformanceStore>()));
        services.AddSingleton<IWorkoutsClient>(provider => new WorkoutsClient(provider.GetRequiredService<IPerformanceStore>(),
            provider.GetRequiredService<ITrainingCatalog>(), provider.GetRequiredService<IExercisesClient>(),
            provider.GetRequiredService<IHistoryClient>(), provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<ISessionsClient>(provider => new SessionsClient(
            provider.GetRequiredService<IPerformanceStore>(), provider.GetRequiredService<ITrainingCatalog>()));

        services.AddTransient(provider => new ImportWorkoutProgramsUseCase(provider.GetRequiredService<IProgramPackageCodec>()));
        services.AddTransient(provider => new ExportWorkoutProgramsUseCase(provider.GetRequiredService<IProgramPackageCodec>()));
        services.AddTransient(provider => new ImportWorkoutSessionUseCase(provider.GetRequiredService<ISessionPackageCodec>()));
        services.AddTransient(provider => new ExportWorkoutSessionUseCase(provider.GetRequiredService<ISessionPackageCodec>()));
        services.AddTransient(provider => new ReadSharedFileUseCase(
            provider.GetRequiredService<IProgramPackageCodec>(), provider.GetRequiredService<ISessionPackageCodec>()));
        services.AddTransient(provider => new LoadPerformanceDataUseCase(provider.GetRequiredService<IPerformanceDataRepository>()));
        services.AddTransient(provider => new SavePerformanceDataUseCase(provider.GetRequiredService<IPerformanceDataRepository>()));
        services.AddTransient(provider => new ImportPerformanceBackupUseCase(provider.GetRequiredService<IBackupCodec>()));
        services.AddTransient(provider => new ExportPerformanceBackupUseCase(provider.GetRequiredService<IBackupCodec>()));
        return services;
    }
}
