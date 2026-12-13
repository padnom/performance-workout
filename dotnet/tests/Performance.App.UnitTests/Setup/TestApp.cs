using Microsoft.Extensions.DependencyInjection;
using Performance.App.Shared;
using Performance.Application;
using Performance.Application.Common.Persistence;

namespace Performance.App.UnitTests.Setup;

/// <summary>Registers the app's services for a bUnit test the way MauiProgram does, around one shared data store.</summary>
public static class TestApp
{
    /// <summary>
    /// Adds the application clients and the front store over <paramref name="repository"/>, and returns the
    /// <see cref="WorkoutStateService"/> bridge on the same data so tests can still seed and read through it.
    /// </summary>
    public static WorkoutStateService Register(IServiceCollection services, IPerformanceDataRepository repository,
        ITrainingCatalog catalog, TimeProvider clock)
    {
        services.AddSingleton(repository);
        services.AddSingleton(catalog);
        services.AddSingleton(clock);
        services.AddApplicationFeatures();
        // Registered after AddApplicationFeatures so the clients resolve this instance (last registration wins).
        var store = new PerformanceStore(repository);
        var state = new WorkoutStateService(store, catalog, clock);
        services.AddSingleton<IPerformanceStore>(store);
        services.AddSingleton(state);
        services.AddPerformanceStore();
        return state;
    }
}
