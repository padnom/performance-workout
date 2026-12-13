using Performance.Application;
using Performance.Application.Common.Functional;
using Performance.Application.Programs;
using Performance.Application.Programs.CreateProgram;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Categories;
using Performance.Application.Sessions.Categories.CreateCategory;
using Performance.Application.Sessions.Categories.RenameCategory;
using Performance.Application.Sessions.CreateSession;
using Performance.Application.Sessions.RenameSession;
using Performance.Domain.Programs;

namespace Performance.Tests.Shared;

/// <summary>
/// Builder then client, in one call, for the requests the tests send often. Exactly what a caller writes:
/// an invalid request fails before the client is reached.
/// </summary>
public static class ClientShortcuts
{
    public static Task<Result<Unit>> CreateAsync(this ISessionsClient sessions, WorkoutSession draft, string gym, CancellationToken cancellationToken = default) =>
        CreateSessionRequest.Build().WithDraft(draft).WithGym(gym).Create()
            .BindAsync(request => sessions.CreateAsync(request, cancellationToken));

    public static Task<Result<Unit>> RenameAsync(this ISessionsClient sessions, string sessionId, string name, CancellationToken cancellationToken = default) =>
        RenameSessionRequest.Build().WithSession(sessionId).WithName(name).Create()
            .BindAsync(request => sessions.RenameAsync(request, cancellationToken));

    public static Task<Result<Unit>> CreateAsync(this IProgramsClient programs, WorkoutProgram draft, bool favorite = false, CancellationToken cancellationToken = default) =>
        CreateProgramRequest.Build().WithDraft(draft).AsFavorite(favorite).Create()
            .BindAsync(request => programs.CreateAsync(request, cancellationToken));

    public static Task<Result<Unit>> CreateAsync(this ISessionCategoriesClient categories, string name, string? sessionId = null, CancellationToken cancellationToken = default)
    {
        var builder = CreateCategoryRequest.Build().WithName(name);
        if (sessionId is not null) builder = builder.ForSession(sessionId);
        return builder.Create().BindAsync(request => categories.CreateAsync(request, cancellationToken));
    }

    public static Task<Result<Unit>> RenameAsync(this ISessionCategoriesClient categories, string categoryId, string name, CancellationToken cancellationToken = default) =>
        RenameCategoryRequest.Build().WithCategory(categoryId).WithName(name).Create()
            .BindAsync(request => categories.RenameAsync(request, cancellationToken));
}
