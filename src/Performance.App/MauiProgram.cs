using Microsoft.Extensions.Logging;
using Performance.Application;
using Performance.Application.Backup;
using Performance.Application.Common.Persistence;
using Performance.Application.Programs.Sharing;
using Performance.Application.Sessions.Sharing;
using Performance.Application.Settings;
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
        builder.Services.AddApplicationFeatures();
        builder.Services.AddPerformanceStore();
        builder.Services.AddSingleton<IBackupFiles, MauiBackupFiles>();
        builder.Services.AddSingleton<IProgramFiles, MauiProgramFiles>();
        builder.Services.AddSingleton<IProgramPackageCodec, JsonProgramPackageCodec>();
        builder.Services.AddSingleton<ISessionPackageCodec, JsonSessionPackageCodec>();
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
        builder.Services.AddSingleton<IBackupCodec, ReactLocalStorageMigrationAdapter>();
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
