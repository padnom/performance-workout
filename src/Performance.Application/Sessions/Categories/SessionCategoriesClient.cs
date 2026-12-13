using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Sessions.Categories.CreateCategory;
using Performance.Application.Sessions.Categories.DeleteCategory;
using Performance.Application.Sessions.Categories.RenameCategory;
using Performance.Application.Sessions.Categories.ToggleCategory;

namespace Performance.Application.Sessions.Categories;

public sealed class SessionCategoriesClient(IPerformanceStore store, ITrainingCatalog catalog) : ISessionCategoriesClient
{
    public IReadOnlyList<SessionCategory> Categories => SessionCategoryRules.Read(store.Data).Categories;

    public IReadOnlyList<string> GetCategoryIds(string sessionId) => SessionCategoryRules.CategoryIdsOf(SessionCategoryRules.Read(store.Data), sessionId);

    public Task<Result<Unit>> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => CreateCategoryHandler.Handle(data, SessionLibrary.ExistingSessionIds(data, catalog), request), cancellationToken);

    public Task<Result<Unit>> RenameAsync(RenameCategoryRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => RenameCategoryHandler.Handle(data, request), cancellationToken);

    public Task<Result<Unit>> DeleteAsync(DeleteCategoryRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => DeleteCategoryHandler.Handle(data, request), cancellationToken);

    public Task<Result<Unit>> ToggleAsync(ToggleCategoryRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => ToggleCategoryHandler.Handle(data, SessionLibrary.ExistingSessionIds(data, catalog), request), cancellationToken);
}
