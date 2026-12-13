using Performance.App.Diagnostics;
using Performance.App.Features.Workouts.Rest;
using Performance.Application;
using Performance.Application.Backup;
using Performance.Application.Common.Persistence;
using Performance.Application.Settings;

namespace Performance.App.Features.Settings.State;

/// <summary>
/// <see cref="ISettingsGateway"/> over the application's settings client and data store, and the device services.
/// Device services are optional (absent in some tests and hosts), so they are resolved when used.
/// </summary>
public sealed class SettingsClientGateway(IPerformanceStore data, ISettingsClient settings, IServiceProvider services) : ISettingsGateway
{
    public async Task<SettingsView> LoadAsync(CancellationToken cancellationToken = default)
    {
        // Skips the store lock once loaded: a refresh runs inside a mutation that still holds it.
        if (!data.IsInitialized) await data.InitializeAsync(cancellationToken);
        if (Get<RestNotificationCoordinator>() is { } notifications) await notifications.SynchronizeAsync();
        return new SettingsView(settings.CurrentGym, data.Data.History.Count, settings.RestNotificationsEnabled);
    }

    public async Task<string?> SetGymAsync(string gym, CancellationToken cancellationToken = default) =>
        (await settings.SetGymAsync(gym, cancellationToken)).Match<string?>(_ => null, error => error.Code);

    public async Task<NotificationChange> SetNotificationsAsync(bool enabled)
    {
        if (Get<RestNotificationCoordinator>() is not { } notifications) return NotificationChange.Unavailable;
        try { return await notifications.SetEnabledAsync(enabled) ? enabled ? NotificationChange.Enabled : NotificationChange.Disabled : NotificationChange.Denied; }
        catch (Exception exception)
        {
            Get<IAppDiagnostics>()?.Record("settings.notifications", TimeSpan.Zero, exception);
            throw;
        }
    }

    public async Task<bool> ShareDiagnosticsAsync()
    {
        if (Get<IAppDiagnostics>() is not { } diagnostics) return false;
        try { await diagnostics.ShareAsync(); return true; }
        catch (Exception exception)
        {
            diagnostics.Record("diagnostics.share", TimeSpan.Zero, exception);
            throw;
        }
    }

    public Task ShareBackupAsync(CancellationToken cancellationToken = default) =>
        Require<IBackupFiles>().ShareBackupAsync(Require<ExportPerformanceBackupUseCase>().Execute(data.Data), cancellationToken);

    public async Task<PerformanceData?> PickBackupAsync(CancellationToken cancellationToken = default)
    {
        var json = await Require<IBackupFiles>().PickBackupAsync(cancellationToken);
        return json is null ? null : Require<ImportPerformanceBackupUseCase>().Execute(json);
    }

    private T? Get<T>() where T : class => services.GetService(typeof(T)) as T;
    private T Require<T>() where T : class => Get<T>() ?? throw new InvalidOperationException($"{typeof(T).Name} is not registered.");

    public async Task<(string? Error, int HistoryCount)> ImportAsync(PerformanceData backup, CancellationToken cancellationToken = default) =>
        (await data.MutateAsync(_ => backup, cancellationToken)).Match<(string?, int)>(_ => (null, data.Data.History.Count), error => (error.Code, 0));
}
