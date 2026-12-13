using Performance.App.Shared.Store;
using Performance.Application;

namespace Performance.App.Features.Settings.State;

/// <summary>The saved settings shown on the page.</summary>
public sealed record SettingsView(string CurrentGym, int HistoryCount, bool RestNotificationsEnabled);

/// <param name="Operation">The running action (gym, notifications, backup, diagnostics); others wait for it.</param>
/// <param name="Message">Last action's message ("" for none).</param>
/// <param name="PendingImport">A picked backup waiting for confirmation.</param>
/// <param name="NotificationRevision">Bumped after each notification change so the checkbox redraws from the saved value.</param>
public sealed record SettingsState(LoadStatus Status, SettingsView? View, int Request, Guid? Operation, string Message,
    PerformanceData? PendingImport, int NotificationRevision)
{
    public static readonly SettingsState Initial = new(LoadStatus.Idle, null, 0, null, "", null, 0);
    public bool IsBusy => Operation is not null;
}
