using System.Text.Json;
using System.Text.Json.Serialization;

namespace Performance.Application;

/// <summary>A personal category for sorting sessions (Jambes, Upper…). A built-in category keeps no name until it is renamed.</summary>
public sealed record SessionCategory(string Id, string? Name = null)
{
    /// <summary>The stored name, or the built-in name in the display language.</summary>
    public string DisplayName => Name ?? WorkoutStateService.DefaultCategoryName(Id, DisplayLanguage.IsEnglish) ?? Id;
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
/// </summary>
public sealed partial class WorkoutStateService
{
    private const string SessionCategoriesSetting = "training-session-categories";
    public const int MaximumCategories = 30;
    public const int MaximumCategoryNameLength = 30;

    private static readonly (string Id, string French, string English)[] DefaultCategories =
    [
        ("legs", "Jambes", "Legs"),
        ("upper", "Upper", "Upper body"),
        ("back", "Dos", "Back"),
        ("chest-shoulders", "Pecs & épaules", "Chest & shoulders"),
        ("arms", "Bras", "Arms"),
        ("full-body", "Full body", "Full body"),
    ];

    internal static string? DefaultCategoryName(string id, bool english) =>
        DefaultCategories.Where(item => item.Id == id).Select(item => english ? item.English : item.French).FirstOrDefault();

    /// <summary>Categories in display order. Without any choice stored yet, the built-in ones.</summary>
    public IReadOnlyList<SessionCategory> SessionCategories => ReadCategories().Categories;

    /// <summary>Ids of the categories of a session, in category order.</summary>
    public IReadOnlyList<string> GetSessionCategoryIds(string sessionId)
    {
        var state = ReadCategories();
        if (!state.Assignments.TryGetValue(sessionId, out var assigned)) return [];
        return state.Categories.Select(category => category.Id).Where(assigned.Contains).ToArray();
    }

    public Task<WorkoutResult> ToggleSessionCategoryAsync(string sessionId, string categoryId, CancellationToken cancellationToken = default) =>
        MutateAsync(() => ToggleSessionCategory(sessionId, categoryId), cancellationToken);

    /// <summary>Creates a category at the end of the list and, when given, puts that session in it.</summary>
    public Task<WorkoutResult> CreateSessionCategoryAsync(string name, string? sessionId = null, CancellationToken cancellationToken = default) =>
        MutateAsync(() => CreateSessionCategory(name, sessionId), cancellationToken);

    public Task<WorkoutResult> RenameSessionCategoryAsync(string categoryId, string name, CancellationToken cancellationToken = default) =>
        MutateAsync(() => RenameSessionCategory(categoryId, name), cancellationToken);

    /// <summary>Deletes a category; its sessions stay, they just leave it.</summary>
    public Task<WorkoutResult> DeleteSessionCategoryAsync(string categoryId, CancellationToken cancellationToken = default) =>
        MutateAsync(() => DeleteSessionCategory(categoryId), cancellationToken);

    private Change ToggleSessionCategory(string sessionId, string categoryId)
    {
        var state = ReadCategories();
        if (!ExistingSessionIds().Contains(sessionId)) return Change.Failure("UnknownSession");
        if (state.Categories.All(category => category.Id != categoryId)) return Change.Failure("UnknownCategory");
        var assigned = state.Assignments.TryGetValue(sessionId, out var current) ? current.ToList() : [];
        if (!assigned.Remove(categoryId)) assigned.Add(categoryId);
        return WithCategories(state with { Assignments = WithAssignment(state, sessionId, assigned) });
    }

    private Change CreateSessionCategory(string name, string? sessionId)
    {
        var state = ReadCategories();
        var trimmed = name.Trim();
        if (NameError(state, trimmed, null) is { } error) return Change.Failure(error);
        if (state.Categories.Count >= MaximumCategories) return Change.Failure("TooManyCategories");
        if (sessionId is not null && !ExistingSessionIds().Contains(sessionId)) return Change.Failure("UnknownSession");
        var category = new SessionCategory($"category-{Guid.NewGuid():N}", trimmed);
        var updated = state with { Categories = state.Categories.Append(category).ToArray() };
        if (sessionId is not null)
        {
            var assigned = state.Assignments.TryGetValue(sessionId, out var current) ? current.Append(category.Id) : [category.Id];
            updated = updated with { Assignments = WithAssignment(state, sessionId, assigned) };
        }
        return WithCategories(updated);
    }

    private Change RenameSessionCategory(string categoryId, string name)
    {
        var state = ReadCategories();
        if (state.Categories.All(category => category.Id != categoryId)) return Change.Failure("UnknownCategory");
        var trimmed = name.Trim();
        if (NameError(state, trimmed, categoryId) is { } error) return Change.Failure(error);
        return WithCategories(state with
        {
            Categories = state.Categories.Select(category => category.Id == categoryId ? category with { Name = trimmed } : category).ToArray()
        });
    }

    private Change DeleteSessionCategory(string categoryId)
    {
        var state = ReadCategories();
        if (state.Categories.All(category => category.Id != categoryId)) return Change.Failure("UnknownCategory");
        return WithCategories(new SessionCategoryState
        {
            Categories = state.Categories.Where(category => category.Id != categoryId).ToArray(),
            Assignments = state.Assignments.ToDictionary(entry => entry.Key,
                entry => (IReadOnlyList<string>)entry.Value.Where(id => id != categoryId).ToArray(), StringComparer.Ordinal)
        });
    }

    /// <summary>Names are compared without case or accents, and against both languages of an unrenamed built-in category.</summary>
    private static string? NameError(SessionCategoryState state, string name, string? ownId)
    {
        if (name.Length == 0 || name.Length > MaximumCategoryNameLength) return "InvalidCategoryName";
        var normalized = WorkoutHistoryIndex.NormalizeName(name);
        var taken = state.Categories.Where(category => category.Id != ownId).SelectMany(category => category.Name is { } stored
            ? [stored]
            : new[] { DefaultCategoryName(category.Id, false), DefaultCategoryName(category.Id, true) }.OfType<string>());
        return taken.Any(existing => WorkoutHistoryIndex.NormalizeName(existing) == normalized) ? "CategoryExists" : null;
    }

    /// <summary>Assignments of sessions that still exist, with the given session's replaced; a session without category is dropped.</summary>
    private IReadOnlyDictionary<string, IReadOnlyList<string>> WithAssignment(SessionCategoryState state, string sessionId, IEnumerable<string> categoryIds)
    {
        var existing = ExistingSessionIds();
        var result = state.Assignments.Where(entry => existing.Contains(entry.Key))
            .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal);
        var ids = categoryIds.Distinct(StringComparer.Ordinal).ToArray();
        if (ids.Length == 0) result.Remove(sessionId); else result[sessionId] = ids;
        return result;
    }

    private SessionCategoryState ReadCategories()
    {
        var defaults = new SessionCategoryState { Categories = DefaultCategories.Select(item => new SessionCategory(item.Id)).ToArray() };
        if (!Data.Settings.TryGetValue(SessionCategoriesSetting, out var json) || string.IsNullOrWhiteSpace(json)) return defaults;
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

    private Change WithCategories(SessionCategoryState state)
    {
        var settings = new Dictionary<string, string>(Data.Settings, StringComparer.Ordinal)
        {
            [SessionCategoriesSetting] = JsonSerializer.Serialize(state, SessionCategoriesJsonContext.Default.SessionCategoryState)
        };
        return new(Data with { Settings = settings });
    }
}
