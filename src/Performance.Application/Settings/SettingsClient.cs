using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;

namespace Performance.Application.Settings;

public sealed class SettingsClient(IPerformanceStore store) : ISettingsClient
{
    public string CurrentGym => SettingsRules.CurrentGym(store.Data);
    public bool RestNotificationsEnabled => SettingsRules.RestNotificationsEnabled(store.Data);
    public string? ReleaseNotesSeenVersion => SettingsRules.ReleaseNotesSeenVersion(store.Data);

    public Task<Result<Unit>> SetGymAsync(string gym, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => SettingsRules.SetGym(data, gym), cancellationToken);

    public Task<Result<Unit>> SetRestNotificationsAsync(bool enabled, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => SettingsRules.SetRestNotifications(data, enabled), cancellationToken);

    public Task<Result<Unit>> MarkReleaseNotesSeenAsync(string version, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => SettingsRules.MarkReleaseNotesSeen(data, version), cancellationToken);
}
