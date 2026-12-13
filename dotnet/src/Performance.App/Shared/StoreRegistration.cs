using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Performance.App.Features.Exercises.State;
using Performance.App.Features.History.State;
using Performance.App.Features.Home.State;
using Performance.App.Features.Programs.State;
using Performance.App.Features.Progress.State;
using Performance.App.Features.Settings.State;
using Performance.App.Features.Workouts.State;
using Performance.App.Shared.Data;
using Performance.Application.Exercises;
using Performance.Application.History;
using Performance.Application.Programs;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Categories;
using Performance.Application.Settings;
using Performance.Application.Workouts;
using Performance.Application.Common.Persistence;

using Performance.App.Shared.Store;

namespace Performance.App.Shared;

/// <summary>Registers the store with every migrated feature, explicitly (no assembly scanning, trim-safe).</summary>
public static class StoreRegistration
{
    /// <summary>Adds the store and the default read adapters (registered first wins, so tests can swap them).</summary>
    public static IServiceCollection AddPerformanceStore(this IServiceCollection services)
    {
        services.TryAddSingleton<IProgressQueries>(provider => new ProgressClientQueries(
            provider.GetRequiredService<IPerformanceStore>(), provider.GetRequiredService<IExercisesClient>(),
            provider.GetRequiredService<IHistoryClient>(), provider.GetRequiredService<IProgramsClient>(),
            provider.GetRequiredService<ISettingsClient>(), provider.GetService<TimeProvider>() ?? TimeProvider.System));
        services.TryAddSingleton<IHistoryGateway, HistoryClientGateway>();
        services.TryAddSingleton<IExercisesGateway, ExercisesClientGateway>();
        services.TryAddSingleton<ISettingsGateway, SettingsClientGateway>();
        services.TryAddSingleton<IWorkoutsGateway, WorkoutsClientGateway>();
        services.TryAddSingleton<IProgramsGateway, ProgramsClientGateway>();
        services.TryAddSingleton<IHomeGateway>(provider => new HomeClientGateway(provider.GetRequiredService<IPerformanceStore>(),
            provider.GetRequiredService<IWorkoutsClient>(), provider.GetRequiredService<ISessionsClient>(),
            provider.GetRequiredService<ISessionCategoriesClient>(), provider.GetRequiredService<IProgramsClient>(),
            provider.GetRequiredService<IExercisesClient>(), provider.GetRequiredService<ISettingsClient>(),
            provider.GetService<TimeProvider>() ?? TimeProvider.System, provider));
        services.AddSingleton(provider =>
        {
            var store = new AppStore().AddProgress(provider).AddHistory(provider).AddExercises(provider).AddSettings(provider).AddWorkout(provider).AddHome(provider).AddPrograms(provider);
            // Kept alive by the store's subscription to the service, for the app's lifetime.
            _ = new PerformanceDataBridge(provider.GetRequiredService<IPerformanceStore>(), store);
            return store;
        });
        services.AddSingleton<IActionDispatcher>(provider => provider.GetRequiredService<AppStore>());
        return services;
    }
}
