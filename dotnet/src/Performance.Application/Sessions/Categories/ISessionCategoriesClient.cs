using Performance.Application.Common.Functional;
using Performance.Application.Sessions.Categories.CreateCategory;
using Performance.Application.Sessions.Categories.DeleteCategory;
using Performance.Application.Sessions.Categories.RenameCategory;
using Performance.Application.Sessions.Categories.ToggleCategory;

namespace Performance.Application.Sessions.Categories;

/// <summary>Entry point of the session categories feature: one method per use case.</summary>
public interface ISessionCategoriesClient
{
    /// <summary>Categories in display order. Without any choice stored yet, the built-in ones.</summary>
    IReadOnlyList<SessionCategory> Categories { get; }

    /// <summary>Ids of the categories of a session, in category order.</summary>
    IReadOnlyList<string> GetCategoryIds(string sessionId);

    Task<Result<Unit>> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<Result<Unit>> RenameAsync(RenameCategoryRequest request, CancellationToken cancellationToken = default);
    Task<Result<Unit>> DeleteAsync(DeleteCategoryRequest request, CancellationToken cancellationToken = default);
    Task<Result<Unit>> ToggleAsync(ToggleCategoryRequest request, CancellationToken cancellationToken = default);
}
