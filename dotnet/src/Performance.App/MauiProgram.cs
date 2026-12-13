using Microsoft.Extensions.Logging;
using Performance.Application;
using Performance.Application.Common.Persistence;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Categories;
using Performance.Infrastructure.Backup;
using Performance.Infrastructure.Exercises;
using Performance.Infrastructure.Persistence;
using Performance.Infrastructure.Programs;
using Performance.Infrastructure.Sessions;
using Performance.App.Diagnostics;
using Performance.App.Features.AppUpdates;
using Performance.App.Features.Programs;
using Performance.App.Features.Settings;
using Performance.App.Features.Sharing;
using Performance.App.Features.Workouts.Rest;
using Performance.App.Shared;

namespace Performance.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>();

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddSingleton<IJsonDocumentStore>(_ =>
            new JsonFileDocumentStore(Path.Combine(FileSystem.AppDataDirectory, "performance-data.json")));
        builder.Services.AddSingleton<JsonPerformanceDataRepository>();
        builder.Services.AddSingleton<IAppDiagnostics, MauiAppDiagnostics>();
        builder.Services.AddSingleton<IPerformanceDataRepository>(services => new DiagnosticPerformanceDataRepository(
            services.GetRequiredService<JsonPerformanceDataRepository>(), services.GetRequiredService<IAppDiagnostics>()));
        builder.Services.AddSingleton<ITrainingCatalog, DefaultTrainingCatalog>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IPerformanceStore>(services => new PerformanceStore(services.GetRequiredService<IPerformanceDataRepository>()));
        // Explicit factory: WorkoutStateService has two constructors (repository or store).
        builder.Services.AddSingleton(services => new WorkoutStateService(services.GetRequiredService<IPerformanceStore>(),
            services.GetRequiredService<ITrainingCatalog>(), services.GetRequiredService<TimeProvider>()));
        builder.Services.AddSingleton<ISessionCategoriesClient, SessionCategoriesClient>();
        builder.Services.AddSingleton<ISessionsClient, SessionsClient>();
        builder.Services.AddPerformanceStore();
        builder.Services.AddSingleton<IBackupFiles, MauiBackupFiles>();
        builder.Services.AddSingleton<IProgramFiles, MauiProgramFiles>();
        builder.Services.AddSingleton<IProgramPackageCodec, JsonProgramPackageCodec>();
        builder.Services.AddTransient<ImportWorkoutProgramsUseCase>();
        builder.Services.AddTransient<ExportWorkoutProgramsUseCase>();
        builder.Services.AddSingleton<ISessionPackageCodec, JsonSessionPackageCodec>();
        builder.Services.AddTransient<ImportWorkoutSessionUseCase>();
        builder.Services.AddTransient<ExportWorkoutSessionUseCase>();
        builder.Services.AddTransient<ReadSharedFileUseCase>();
        builder.Services.AddSingleton<IncomingShareService>();
        builder.Services.AddSingleton<IWorkoutFeedback, MauiWorkoutFeedback>();
        builder.Services.AddSingleton<IRestNotificationScheduler, AndroidRestNotificationScheduler>();
        builder.Services.AddSingleton<RestNotificationCoordinator>();
        builder.Services.AddSingleton<AppNavigationService>();
        builder.Services.AddSingleton<ILanguagePreference, MauiLanguagePreference>();
        builder.Services.AddSingleton<IApkInstaller, AndroidApkInstaller>();
        builder.Services.AddSingleton(services => new AppUpdateService(new HttpClient(), services.GetRequiredService<IApkInstaller>(),
            services.GetRequiredService<TimeProvider>(), services.GetRequiredService<IAppDiagnostics>()));
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddSingleton<IReactLocalStorageAdapter, ReactLocalStorageMigrationAdapter>();
        builder.Services.AddTransient<LoadPerformanceDataUseCase>();
        builder.Services.AddTransient<SavePerformanceDataUseCase>();
        builder.Services.AddTransient<ImportPerformanceBackupUseCase>();
        builder.Services.AddTransient<ExportPerformanceBackupUseCase>();
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();
        // Every process start (UI or a rest notification firing in the background) shows texts in the chosen language.
        DisplayLanguage.Apply(app.Services.GetRequiredService<ILanguagePreference>().Value, System.Globalization.CultureInfo.InstalledUICulture);
        return app;
    }
}
