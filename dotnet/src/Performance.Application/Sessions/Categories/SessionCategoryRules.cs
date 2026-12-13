using System.Text.Json;
using System.Text.Json.Serialization;
using Performance.Application.Common.Functional;
using Performance.Application.History;
using Performance.Application.Settings;

namespace Performance.Application.Sessions.Categories;

/// <summary>A personal category for sorting sessions (Jambes, Upper…). A built-in category keeps no name until it is renamed.</summary>
public sealed record SessionCategory(string Id, string? Name = null)
{
    /// <summary>The stored name, or the built-in name in the display language.</summary>
    public string DisplayName => Name ?? SessionCategoryRules.DefaultName(Id, DisplayLanguage.IsEnglish) ?? Id;
}

/// <summary>Stored form of the categories: their order and the categories of each session.</summary>
public sealed record SessionCategoryState
{
    public IReadOnlyList<SessionCategory> Categories { get; init; } = [];
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Assignments { get; init; } = new Dictionary<string, IReadOnlyList<string>>();
}

[JsonSerializable(typeof(SessionCategoryState))]
internal sealed partial class SessionCategoriesJsonContext : JsonSerializerContext;

/// <summary>
/// Personal session categories. They live in the settings, like the favorites: kept in the full backup, never in a shared
/// program or session, and they apply to built-in sessions without changing them. A session can be in several categories.
/// Pure functions over <see cref="PerformanceData"/>, shared by the use cases of this folder.
/// </summary>
public static class SessionCategoryRules
{
    public const string Setting = "training-session-categories";
    public const int MaximumCategories = 30;
    public const int MaximumNameLength = 30;

    public static readonly Error InvalidName = new("InvalidCategoryName");
    public static readonly Error AlreadyExists = new("CategoryExists");
    public static readonly Error TooMany = new("TooManyCategories");

    private static readonly (string Id, string French, string English)[] Defaults =
    [
        ("legs", "Jambes", "Legs"),
        ("upper", "Upper", "Upper body"),
        ("back", "Dos", "Back"),
        ("chest-shoulders", "Pecs & épaules", "Chest & shoulders"),
        ("arms", "Bras", "Arms"),
        ("full-body", "Full body", "Full body"),
    ];

    public static string? DefaultName(string id, bool english) =>
        Defaults.Where(item => item.Id == id).Select(item => english ? item.English : item.French).FirstOrDefault();

    public static bool Exists(SessionCategoryState state, string categoryId) => state.Categories.Any(category => category.Id == categoryId);

    /// <summary>Ids of the categories of a session, in category order.</summary>
    public static IReadOnlyList<string> CategoryIdsOf(SessionCategoryState state, string sessionId) =>
        state.Assignments.TryGetValue(sessionId, out var assigned)
            ? state.Categories.Select(category => category.Id).Where(assigned.Contains).ToArray()
            : [];

    /// <summary>Names are compared without case or accents, and against both languages of an unrenamed built-in category.</summary>
    public static Result<string> EnsureNameIsFree(SessionCategoryState state, string name, string? ownId)
    {
        var normalized = WorkoutHistoryIndex.NormalizeName(name);
        var taken = state.Categories.Where(category => category.Id != ownId).SelectMany(category => category.Name is { } stored
            ? [stored]
            : new[] { DefaultName(category.Id, false), DefaultName(category.Id, true) }.OfType<string>());
        return taken.Any(existing => WorkoutHistoryIndex.NormalizeName(existing) == normalized) ? AlreadyExists : name;
    }

    /// <summary>Assignments of sessions that still exist, with the given session's replaced; a session without category is dropped.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> WithAssignment(SessionCategoryState state, IReadOnlySet<string> existingSessions,
        string sessionId, IEnumerable<string> categoryIds)
    {
        var result = state.Assignments.Where(entry => existingSessions.Contains(entry.Key))
            .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal);
        var ids = categoryIds.Distinct(StringComparer.Ordinal).ToArray();
        if (ids.Length == 0) result.Remove(sessionId); else result[sessionId] = ids;
        return result;
    }

    /// <summary>Categories in display order. Without any choice stored yet, the built-in ones.</summary>
    public static SessionCategoryState Read(PerformanceData data)
    {
        var defaults = new SessionCategoryState { Categories = Defaults.Select(item => new SessionCategory(item.Id)).ToArray() };
        if (!data.Settings.TryGetValue(Setting, out var json) || string.IsNullOrWhiteSpace(json)) return defaults;
        try
        {
            var stored = JsonSerializer.Deserialize(json, SessionCategoriesJsonContext.Default.SessionCategoryState);
            if (stored is null) return defaults;
            var categories = (stored.Categories ?? []).Where(category => !string.IsNullOrWhiteSpace(category?.Id))
                .DistinctBy(category => category.Id, StringComparer.Ordinal).ToArray();
            var ids = categories.Select(category => category.Id).ToHashSet(StringComparer.Ordinal);
            var assignments = (stored.Assignments ?? new Dictionary<string, IReadOnlyList<string>>())
                .Where(entry => entry.Value is not null)
                .ToDictionary(entry => entry.Key, entry => (IReadOnlyList<string>)entry.Value.Where(id => id is not null && ids.Contains(id)).ToArray(), StringComparer.Ordinal);
            return new SessionCategoryState { Categories = categories, Assignments = assignments };
        }
        catch (JsonException) { return defaults; }
    }

    public static PerformanceData Write(PerformanceData data, SessionCategoryState state)
    {
        var settings = new Dictionary<string, string>(data.Settings, StringComparer.Ordinal)
        {
            [Setting] = JsonSerializer.Serialize(state, SessionCategoriesJsonContext.Default.SessionCategoryState)
        };
        return data with { Settings = settings };
    }
}
