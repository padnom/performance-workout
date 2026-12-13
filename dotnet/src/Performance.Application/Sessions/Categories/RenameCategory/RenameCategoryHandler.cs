using Performance.Application.Common.Functional;

namespace Performance.Application.Sessions.Categories.RenameCategory;

public static class RenameCategoryHandler
{
    public static Result<PerformanceData> Handle(PerformanceData data, RenameCategoryRequest request)
    {
        var state = SessionCategoryRules.Read(data);
        if (!SessionCategoryRules.Exists(state, request.CategoryId)) return Errors.UnknownCategory;
        return SessionCategoryRules.EnsureNameIsFree(state, request.Name, request.CategoryId)
            .Map(name => state with
            {
                Categories = state.Categories.Select(category => category.Id == request.CategoryId ? category with { Name = name } : category).ToArray()
            })
            .Map(updated => SessionCategoryRules.Write(data, updated));
    }
}
