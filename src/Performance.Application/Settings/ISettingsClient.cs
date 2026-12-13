using Performance.Application.Common.Functional;

namespace Performance.Application.Settings;

/// <summary>Entry point of the settings feature.</summary>
public interface ISettingsClient
{
    string CurrentGym { get; }
    bool RestNotificationsEnabled { get; }
    string? ReleaseNotesSeenVersion { get; }

    Task<Result<Unit>> SetGymAsync(string gym, CancellationToken cancellationToken = default);
    Task<Result<Unit>> SetRestNotificationsAsync(bool enabled, CancellationToken cancellationToken = default);
    Task<Result<Unit>> MarkReleaseNotesSeenAsync(string version, CancellationToken cancellationToken = default);
}
