using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Performance.App.Features.Progress.State;
using Performance.App.Shared.Data;
using Performance.Application;

namespace Performance.App.Shared.Store;

/// <summary>Registers the store with every migrated feature, explicitly (no assembly scanning, trim-safe).</summary>
public static class StoreRegistration
{
    /// <summary>Adds the store and the default read adapters (registered first wins, so tests can swap them).</summary>
    public static IServiceCollection AddPerformanceStore(this IServiceCollection services)
    {
        services.TryAddSingleton<IProgressQueries, WorkoutStateProgressQueries>();
        services.AddSingleton(provider =>
        {
            var store = new Store().AddProgress(provider);
            // Kept alive by the store's subscription to the service, for the app's lifetime.
            _ = new PerformanceDataBridge(provider.GetRequiredService<WorkoutStateService>(), store);
            return store;
        });
        services.AddSingleton<IDispatcher>(provider => provider.GetRequiredService<Store>());
        return services;
    }
}
