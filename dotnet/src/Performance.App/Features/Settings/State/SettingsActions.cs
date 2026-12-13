using Performance.Application;

namespace Performance.App.Features.Settings.State;

public sealed record SettingsOpened;
public sealed record SettingsLoaded(int Request, SettingsView View);
public sealed record SettingsLoadFailed(int Request);

/// <summary>A user action on the page; only one runs at a time, a second tap is ignored.</summary>
public abstract record SettingsCommand
{
    public Guid Operation { get; init; } = Guid.NewGuid();
}

public sealed record SettingsGymChanged(string Gym) : SettingsCommand;
public sealed record SettingsNotificationsChanged(bool Enabled) : SettingsCommand;
public sealed record SettingsDiagnosticsShareRequested : SettingsCommand;
public sealed record SettingsBackupShareRequested : SettingsCommand;
public sealed record SettingsImportPickRequested : SettingsCommand;
public sealed record SettingsImportConfirmed : SettingsCommand;

/// <summary>A command ended: its message, and for a pick or an import the backup left to confirm.</summary>
/// <param name="ImportStep">True for a pick or an import: <paramref name="PendingImport"/> replaces the pending backup.
/// Other commands leave it as it is.</param>
public sealed record SettingsCommandCompleted(Guid Operation, string Message, PerformanceData? PendingImport = null,
    bool NotificationsChanged = false, bool ImportStep = false);

public sealed record SettingsImportCancelled;
public sealed record SettingsMessageCleared;
