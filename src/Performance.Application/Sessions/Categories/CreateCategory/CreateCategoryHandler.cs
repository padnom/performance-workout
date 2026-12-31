using Performance.Application.Common.Functional;

namespace Performance.Application.Sessions.Categories.CreateCategory;

public static class CreateCategoryHandler
{
    public static Result<PerformanceData> Handle(PerformanceData data, IReadOnlySet<string> existingSessions, CreateCategoryRequest request)
    {
        var state = SessionCategoryRules.Read(data);
        return SessionCategoryRules.EnsureNameIsFree(state, request.Name, null)
            .Ensure(_ => state.Categories.Count < SessionCategoryRules.MaximumCategories, SessionCategoryRules.TooMany)
            .Ensure(_ => request.SessionId.Match(existingSessions.Contains, () => true), Errors.UnknownSession)
            .Map(_ =>
            {
                var category = new SessionCategory(request.CategoryId, request.Name);
                var updated = state with { Categories = [.. state.Categories, category] };
                return request.SessionId.Match(
                    sessionId =>
                    {
                        IEnumerable<string> assigned = state.Assignments.TryGetValue(sessionId, out var current) ? current.Append(category.Id) : [category.Id];
                        return updated with { Assignments = SessionCategoryRules.WithAssignment(state, existingSessions, sessionId, assigned) };
                    },
                    () => updated);
            })
            .Map(updated => SessionCategoryRules.Write(data, updated));
    }
}
