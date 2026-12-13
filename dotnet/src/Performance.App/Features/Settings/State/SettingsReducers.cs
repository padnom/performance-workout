using Performance.App.Shared.Data;
using Performance.App.Shared.Store;

namespace Performance.App.Features.Settings.State;

public static class SettingsReducers
{
    public static Feature<SettingsState> Create() => new Feature<SettingsState>("settings", SettingsState.Initial)
        // Opening (or retrying after a failure) always reloads and clears the last message, as before the store.
        .On<SettingsOpened>((state, _) => state with
        {
            Status = state.View is null ? LoadStatus.Loading : state.Status, Request = state.Request + 1, Message = "", PendingImport = null,
        })
        .On<PerformanceDataChanged>((state, _) => state.Status == LoadStatus.Idle ? state : state with { Request = state.Request + 1 })
        .On<SettingsLoaded>((state, action) => action.Request != state.Request ? state : state with { Status = LoadStatus.Loaded, View = action.View })
        .On<SettingsLoadFailed>((state, action) => action.Request != state.Request ? state : state with { Status = LoadStatus.Failed })
        .On<SettingsGymChanged>(Start)
        .On<SettingsNotificationsChanged>(Start)
        .On<SettingsDiagnosticsShareRequested>(Start)
        .On<SettingsBackupShareRequested>(Start)
        .On<SettingsImportPickRequested>(Start)
        .On<SettingsImportConfirmed>((state, action) => state.PendingImport is null ? state : Start(state, action))
        .On<SettingsCommandCompleted>((state, action) => action.Operation != state.Operation ? state : state with
        {
            Operation = null, Message = action.Message, PendingImport = action.ImportStep ? action.PendingImport : state.PendingImport,
            NotificationRevision = action.NotificationsChanged ? state.NotificationRevision + 1 : state.NotificationRevision,
        })
        .On<SettingsImportCancelled>((state, _) => state.IsBusy || state.PendingImport is null ? state : state with { PendingImport = null })
        .On<SettingsMessageCleared>((state, _) => state.Message.Length == 0 ? state : state with { Message = "" });

    private static SettingsState Start(SettingsState state, SettingsCommand command) =>
        state.IsBusy ? state : state with { Operation = command.Operation };
}
