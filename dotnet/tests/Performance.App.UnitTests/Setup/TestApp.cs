using Microsoft.Extensions.DependencyInjection;
using Performance.App.Shared;
using Performance.Application;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises;
using Performance.Application.History;
using Performance.Application.Programs;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Categories;
using Performance.Application.Settings;
using Performance.Application.Workouts;
using Performance.Tests.Shared;

namespace Performance.App.UnitTests.Setup;

/// <summary>Registers the app's services for a bUnit test the way MauiProgram does, around one shared data store.</summary>
public static class TestApp
{
    /// <summary>
    /// Adds the application clients and the front store over <paramref name="repository"/>, and returns those same
    /// clients so tests can seed and read the data the components see.
    /// </summary>
    public static ApplicationClients Register(IServiceCollection services, IPerformanceDataRepository repository,
        ITrainingCatalog catalog, TimeProvider clock)
    {
        services.AddSingleton(repository);
        services.AddSingleton(catalog);
        services.AddSingleton(clock);
        services.AddApplicationFeatures();
        // Registered after AddApplicationFeatures so the components resolve these instances (last registration wins).
        var clients = new ApplicationClients(new PerformanceStore(repository), catalog, clock);
        services.AddSingleton(clients.Store);
        services.AddSingleton(clients.Categories);
        services.AddSingleton(clients.Sessions);
        services.AddSingleton(clients.Programs);
        services.AddSingleton(clients.Settings);
        services.AddSingleton(clients.Exercises);
        services.AddSingleton(clients.History);
        services.AddSingleton(clients.Workouts);
        services.AddPerformanceStore();
        return clients;
    }
}
