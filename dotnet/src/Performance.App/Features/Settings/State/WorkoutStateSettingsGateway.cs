using Performance.App.Diagnostics;
using Performance.App.Features.Workouts.Rest;
using Performance.Application;

namespace Performance.App.Features.Settings.State;

/// <summary>
/// <see cref="ISettingsGateway"/> over <see cref="WorkoutStateService"/> and the device services. Device services are
/// optional (absent in some tests and hosts), so they are resolved when used.
/// </summary>
public sealed class WorkoutStateSettingsGateway(WorkoutStateService service, IServiceProvider services) : ISettingsGateway
{
    public async Task<SettingsView> LoadAsync(CancellationToken cancellationToken = default)
    {
        await service.InitializeAsync(cancellationToken);
        if (Get<RestNotificationCoordinator>() is { } notifications) await notifications.SynchronizeAsync();
        return new SettingsView(service.CurrentGym, service.Data.History.Count, service.RestNotificationsEnabled);
    }

    public async Task<string?> SetGymAsync(string gym, CancellationToken cancellationToken = default)
    {
        var result = await service.SetGymAsync(gym, cancellationToken);
        return result.IsSuccess ? null : result.Error ?? "";
    }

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
        Require<IBackupFiles>().ShareBackupAsync(Require<ExportPerformanceBackupUseCase>().Execute(service.Data));

    public async Task<PerformanceData?> PickBackupAsync(CancellationToken cancellationToken = default)
    {
        var json = await Require<IBackupFiles>().PickBackupAsync();
        return json is null ? null : Require<ImportPerformanceBackupUseCase>().Execute(json);
    }

    public async Task<(string? Error, int HistoryCount)> ImportAsync(PerformanceData data, CancellationToken cancellationToken = default)
    {
        var result = await service.ReplaceDataAsync(data, cancellationToken);
        return result.IsSuccess ? (null, service.Data.History.Count) : (result.Error ?? "", 0);
    }

    private T? Get<T>() where T : class => services.GetService(typeof(T)) as T;
    private T Require<T>() where T : class => Get<T>() ?? throw new InvalidOperationException($"{typeof(T).Name} is not registered.");
}
