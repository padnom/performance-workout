using Performance.App.Features.Workouts;
using Performance.App.Shared.Data;
using Performance.App.Shared.Store;
using static Performance.App.Resources.Text;

namespace Performance.App.Features.Settings.State;

/// <summary>Loads the settings when the page opens, and again after each save once it has been opened.</summary>
public sealed class LoadSettingsEffect(IState<SettingsState> state, ISettingsGateway gateway) : IEffect
{
    public bool CanHandle(object action) => action is SettingsOpened or PerformanceDataChanged;

    public async Task HandleAsync(object action, IActionDispatcher dispatcher)
    {
        var current = state.Value;
        if (current.Status == LoadStatus.Idle) return;
        var request = current.Request;
        try { dispatcher.Dispatch(new SettingsLoaded(request, await gateway.LoadAsync())); }
        catch (Exception exception) when (exception is not OperationCanceledException) { dispatcher.Dispatch(new SettingsLoadFailed(request)); }
    }
}

/// <summary>Runs the accepted page command and reports its message.</summary>
public sealed class SettingsCommandEffect(IState<SettingsState> state, ISettingsGateway gateway) : IEffect
{
    public bool CanHandle(object action) => action is SettingsCommand;

    public async Task HandleAsync(object action, IActionDispatcher dispatcher)
    {
        var command = (SettingsCommand)action;
        // Only the command the reducer accepted runs: a second tap while busy was refused.
        if (state.Value.Operation != command.Operation) return;
        var pending = state.Value.PendingImport;
        dispatcher.Dispatch(await RunAsync(command, pending));
    }

    private async Task<SettingsCommandCompleted> RunAsync(SettingsCommand command, Application.PerformanceData? pending)
    {
        var operation = command.Operation;
        switch (command)
        {
            case SettingsGymChanged gym:
                try
                {
                    var error = await gateway.SetGymAsync(gym.Gym);
                    return new(operation, error is null ? T("Settings.Message.GymSaved") : WorkoutUi.Error(error.Length == 0 ? null : error));
                }
                catch { return new(operation, WorkoutUi.Error(null)); }
            case SettingsNotificationsChanged notifications:
                try
                {
                    var message = await gateway.SetNotificationsAsync(notifications.Enabled) switch
                    {
                        NotificationChange.Unavailable => T("Settings.Message.NotificationsUnavailable"),
                        NotificationChange.Enabled => T("Settings.Message.NotificationsOn"),
                        NotificationChange.Disabled => T("Settings.Message.NotificationsOff"),
                        _ => T("Settings.Message.NotificationsDenied"),
                    };
                    return new(operation, message, NotificationsChanged: true);
                }
                catch { return new(operation, T("Settings.Message.NotificationsFailed"), NotificationsChanged: true); }
            case SettingsDiagnosticsShareRequested:
                try { return new(operation, await gateway.ShareDiagnosticsAsync() ? T("Settings.Message.DiagnosticsReady") : ""); }
                catch { return new(operation, T("Settings.Message.DiagnosticsFailed")); }
            case SettingsBackupShareRequested:
                try { await gateway.ShareBackupAsync(); return new(operation, T("Settings.Message.BackupReady")); }
                catch { return new(operation, T("Settings.Message.ExportFailed")); }
            case SettingsImportPickRequested:
                try { return new(operation, "", await gateway.PickBackupAsync(), ImportStep: true); }
                catch { return new(operation, T("Settings.Message.ImportFailed"), ImportStep: true); }
            case SettingsImportConfirmed when pending is not null:
                try
                {
                    var (error, count) = await gateway.ImportAsync(pending);
                    return new(operation, error is null ? T("Settings.Message.ImportDone", count) : WorkoutUi.Error(error.Length == 0 ? null : error), ImportStep: true);
                }
                catch { return new(operation, WorkoutUi.Error(null), ImportStep: true); }
            default:
                return new(operation, "");
        }
    }
}

public static class SettingsStore
{
    public static AppStore AddSettings(this AppStore store, IServiceProvider services)
    {
        store.AddFeature(SettingsReducers.Create());
        var gateway = (ISettingsGateway?)services.GetService(typeof(ISettingsGateway))
            ?? throw new InvalidOperationException("ISettingsGateway is not registered.");
        var state = store.Get<SettingsState>();
        return store.AddEffect(new LoadSettingsEffect(state, gateway)).AddEffect(new SettingsCommandEffect(state, gateway));
    }
}
