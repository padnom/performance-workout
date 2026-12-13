using Performance.Application.Common.Functional;

namespace Performance.Application.Sessions.Categories.ToggleCategory;

/// <summary>Puts a session in a category, or takes it out if it already is.</summary>
public sealed record ToggleCategoryRequest(string SessionId, string CategoryId);

public static class ToggleCategoryHandler
{
    public static Result<PerformanceData> Handle(PerformanceData data, IReadOnlySet<string> existingSessions, ToggleCategoryRequest request)
    {
        var state = SessionCategoryRules.Read(data);
        if (!existingSessions.Contains(request.SessionId)) return Errors.UnknownSession;
        if (!SessionCategoryRules.Exists(state, request.CategoryId)) return Errors.UnknownCategory;
        var assigned = state.Assignments.TryGetValue(request.SessionId, out var current) ? current.ToList() : [];
        if (!assigned.Remove(request.CategoryId)) assigned.Add(request.CategoryId);
        return SessionCategoryRules.Write(data, state with
        {
            Assignments = SessionCategoryRules.WithAssignment(state, existingSessions, request.SessionId, assigned)
        });
    }
}
