using System.Globalization;
using Performance.Application.Common.Functional;
using Performance.Application.AppUpdates;

namespace Performance.Application.Settings;

/// <summary>The user's preferences stored as settings: gym, rest notifications, last release notes seen.</summary>
public static class SettingsRules
{
    public const string GymSetting = "training-workout-gym";
    public const string LegacyGymSetting = "workoutGym";
    public const string DefaultGym = "One Air";
    public const string RestNotificationSetting = "training-rest-notifications-enabled";

    public static string CurrentGym(PerformanceData data) =>
        data.Settings.GetValueOrDefault(GymSetting) ?? data.Settings.GetValueOrDefault(LegacyGymSetting) ?? DefaultGym;

    public static bool RestNotificationsEnabled(PerformanceData data) =>
        bool.TryParse(data.Settings.GetValueOrDefault(RestNotificationSetting), out var enabled) && enabled;

    public static string? ReleaseNotesSeenVersion(PerformanceData data) => data.Settings.GetValueOrDefault(ReleaseNotes.SeenSetting);

    public static Result<PerformanceData> SetGym(PerformanceData data, string gym) =>
        string.IsNullOrWhiteSpace(gym) ? Errors.InvalidGym : With(data, GymSetting, gym);

    public static Result<PerformanceData> SetRestNotifications(PerformanceData data, bool enabled) =>
        With(data, RestNotificationSetting, enabled.ToString(CultureInfo.InvariantCulture));

    public static Result<PerformanceData> MarkReleaseNotesSeen(PerformanceData data, string version) =>
        With(data, ReleaseNotes.SeenSetting, version);

    private static PerformanceData With(PerformanceData data, string key, string value) =>
        data with { Settings = new Dictionary<string, string>(data.Settings, StringComparer.Ordinal) { [key] = value } };
}
