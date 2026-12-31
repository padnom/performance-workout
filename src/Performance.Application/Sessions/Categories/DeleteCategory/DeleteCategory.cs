using Performance.Application.Common.Functional;

namespace Performance.Application.Sessions.Categories.DeleteCategory;

/// <summary>Deletes a category; its sessions stay, they just leave it.</summary>
public sealed record DeleteCategoryRequest(string CategoryId);

public static class DeleteCategoryHandler
{
    public static Result<PerformanceData> Handle(PerformanceData data, DeleteCategoryRequest request)
    {
        var state = SessionCategoryRules.Read(data);
        if (!SessionCategoryRules.Exists(state, request.CategoryId)) return Errors.UnknownCategory;
        return SessionCategoryRules.Write(data, new SessionCategoryState
        {
            Categories = state.Categories.Where(category => category.Id != request.CategoryId).ToArray(),
            Assignments = state.Assignments.ToDictionary(entry => entry.Key,
                entry => (IReadOnlyList<string>)entry.Value.Where(id => id != request.CategoryId).ToArray(), StringComparer.Ordinal)
        });
    }
}
