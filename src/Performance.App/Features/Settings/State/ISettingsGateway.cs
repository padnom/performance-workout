using Performance.Application;

namespace Performance.App.Features.Settings.State;

public enum NotificationChange
{
    Unavailable,
    Enabled,
    Disabled,
    Denied,
}

/// <summary>Settings, backups, rest notifications and diagnostics through the application layer and the device.</summary>
public interface ISettingsGateway
{
    Task<SettingsView> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns null on success, else the application error code ("" when unknown).</summary>
    Task<string?> SetGymAsync(string gym, CancellationToken cancellationToken = default);

    Task<NotificationChange> SetNotificationsAsync(bool enabled);

    /// <summary>False when diagnostics are not available on this device.</summary>
    Task<bool> ShareDiagnosticsAsync();

    Task ShareBackupAsync(CancellationToken cancellationToken = default);

    /// <summary>The backup the user picked and that decodes, or null when they cancelled. Throws when it can't be read.</summary>
    Task<PerformanceData?> PickBackupAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces all data; returns null and the new history count on success, else the error code.</summary>
    Task<(string? Error, int HistoryCount)> ImportAsync(PerformanceData data, CancellationToken cancellationToken = default);
}
