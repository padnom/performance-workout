using System.Text.Json;
using System.Text.Json.Serialization;
using Performance.Domain.Programs;

namespace Performance.Application.Sessions.Favorites;

[JsonSerializable(typeof(string[]))]
internal sealed partial class ProgramFavoritesJsonContext : JsonSerializerContext;

/// <summary>Favorite sessions, stored in the settings as a sorted JSON array of ids.</summary>
public static class SessionFavoriteRules
{
    public const string Setting = "training-favorite-sessions";
    public const string LegacyProgramsSetting = "training-favorite-programs";

    /// <summary>Id under which a free workout from the history is saved in "Mes séances".</summary>
    public static string HistorySessionId(string logId) => $"history-session-{logId}";

    /// <summary>
    /// Favorite sessions that still exist. Without the session setting, the former favorite programs are read as
    /// favorites of all their visible sessions; the former setting is dropped on the next write.
    /// </summary>
    public static HashSet<string> Read(PerformanceData data, ITrainingCatalog catalog)
    {
        if (data.Settings.TryGetValue(Setting, out var json))
        {
            var existing = SessionLibrary.ExistingSessionIds(data, catalog);
            return ParseIds(json).Where(existing.Contains).ToHashSet(StringComparer.Ordinal);
        }
        if (!data.Settings.TryGetValue(LegacyProgramsSetting, out var legacy)) return new(StringComparer.Ordinal);
        var programs = ParseIds(legacy).ToHashSet(StringComparer.Ordinal);
        return SessionLibrary.Programs(data, catalog).Where(program => programs.Contains(program.Id))
            .SelectMany(ProgramFamilies.VisibleSessions).Select(session => session.Id).ToHashSet(StringComparer.Ordinal);
    }

    public static Dictionary<string, string> WithFavorites(PerformanceData data, IEnumerable<string> favorites)
    {
        var settings = new Dictionary<string, string>(data.Settings, StringComparer.Ordinal)
        {
            [Setting] = JsonSerializer.Serialize(favorites.Order(StringComparer.Ordinal).ToArray(), ProgramFavoritesJsonContext.Default.StringArray)
        };
        settings.Remove(LegacyProgramsSetting);
        return settings;
    }

    private static string[] ParseIds(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try { return (JsonSerializer.Deserialize(json, ProgramFavoritesJsonContext.Default.StringArray) ?? []).Where(id => id is not null).ToArray(); }
        catch (JsonException) { return []; }
    }
}
