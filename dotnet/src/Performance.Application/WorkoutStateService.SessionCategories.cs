using Performance.Application.Common.Functional;
using Performance.Application.Sessions.Categories;
using Performance.Application.Sessions.Categories.CreateCategory;
using Performance.Application.Sessions.Categories.DeleteCategory;
using Performance.Application.Sessions.Categories.RenameCategory;
using Performance.Application.Sessions.Categories.ToggleCategory;

namespace Performance.Application;

/// <summary>Bridge kept while the UI moves to <see cref="ISessionCategoriesClient"/>.</summary>
public sealed partial class WorkoutStateService
{
    public const int MaximumCategories = SessionCategoryRules.MaximumCategories;
    public const int MaximumCategoryNameLength = SessionCategoryRules.MaximumNameLength;

    private SessionCategoriesClient Categories => _categories ??= new SessionCategoriesClient(_store, catalog);

    public IReadOnlyList<SessionCategory> SessionCategories => Categories.Categories;

    public IReadOnlyList<string> GetSessionCategoryIds(string sessionId) => Categories.GetCategoryIds(sessionId);

    public async Task<WorkoutResult> ToggleSessionCategoryAsync(string sessionId, string categoryId, CancellationToken cancellationToken = default) =>
        (await Categories.ToggleAsync(new ToggleCategoryRequest(sessionId, categoryId), cancellationToken)).ToWorkoutResult();

    /// <summary>Creates a category at the end of the list and, when given, puts that session in it.</summary>
    public async Task<WorkoutResult> CreateSessionCategoryAsync(string name, string? sessionId = null, CancellationToken cancellationToken = default)
    {
        var builder = CreateCategoryRequest.Build().WithName(name);
        if (sessionId is not null) builder = builder.ForSession(sessionId);
        return (await builder.Create().BindAsync(request => Categories.CreateAsync(request, cancellationToken))).ToWorkoutResult();
    }

    public Task<WorkoutResult> RenameSessionCategoryAsync(string categoryId, string name, CancellationToken cancellationToken = default)
    {
        var request = RenameCategoryRequest.Build().WithCategory(categoryId).WithName(name).Create();
        // An unknown category wins over an invalid name, as before the builder existed.
        return MutateAsync(data => SessionCategoryRules.Exists(SessionCategoryRules.Read(data), categoryId)
            ? request.Bind(valid => RenameCategoryHandler.Handle(data, valid))
            : Errors.UnknownCategory, cancellationToken);
    }

    /// <summary>Deletes a category; its sessions stay, they just leave it.</summary>
    public async Task<WorkoutResult> DeleteSessionCategoryAsync(string categoryId, CancellationToken cancellationToken = default) =>
        (await Categories.DeleteAsync(new DeleteCategoryRequest(categoryId), cancellationToken)).ToWorkoutResult();
}
