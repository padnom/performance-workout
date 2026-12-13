using Performance.Application.Common.Persistence;
using Performance.Application.Common.Functional;
using Performance.Application.Exercises;
using Performance.Application.Programs;
using Performance.Application.Programs.CreateProgram;
using Performance.Application.Programs.ImportPrograms;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Categories;
using Performance.Application.Sessions.Categories.CreateCategory;
using Performance.Application.Sessions.Categories.DeleteCategory;
using Performance.Application.Sessions.Categories.RenameCategory;
using Performance.Application.Sessions.CreateSession;
using Performance.Application.Sessions.Favorites.ToggleFavorite;
using Performance.Application.Sessions.ImportSession;
using Performance.Application.Settings;
using Performance.Application.Workouts;

namespace Performance.App.Features.Programs.State;

/// <summary><see cref="IProgramsGateway"/> over the application's programs, sessions, categories, exercises, workouts and settings clients.</summary>
public sealed class ProgramsClientGateway(IPerformanceStore data, IProgramsClient programs, ISessionsClient sessions,
    ISessionCategoriesClient categories, IExercisesClient exercises, IWorkoutsClient workouts, ISettingsClient settings) : IProgramsGateway
{
    public async Task<ProgramsView> LoadAsync(CancellationToken cancellationToken = default)
    {
        // Skips the store lock once loaded: a refresh runs inside a mutation that still holds it.
        if (!data.IsInitialized) await data.InitializeAsync(cancellationToken);
        return Snapshot();
    }

    public ProgramsView Snapshot()
    {
        var library = programs.Programs;
        var assignments = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var session in library.SelectMany(program => program.Sessions))
            if (!assignments.ContainsKey(session.Id) && categories.GetCategoryIds(session.Id) is { Count: > 0 } ids) assignments[session.Id] = ids;
        var snapshot = data.Data;
        var gym = settings.CurrentGym;
        return new ProgramsView(snapshot, library, exercises.All, exercises.Visible, sessions.FavoriteSessionIds, categories.Categories,
            assignments, snapshot.ActiveWorkout?.Session?.Name, snapshot.ActiveWorkout is not null, gym, workouts.GetRecommendedProgram(gym));
    }

    public async Task<string?> ExecuteAsync(ProgramsCommand command, CancellationToken cancellationToken = default)
    {
        var result = command switch
        {
            ProgramsFavoriteToggled favorite => await sessions.ToggleFavoriteAsync(new ToggleFavoriteRequest(favorite.SessionId), cancellationToken),
            ProgramCreated created => await CreateProgramRequest.Build().WithDraft(created.Program).AsFavorite(created.Favorite).Create()
                .BindAsync(request => programs.CreateAsync(request, cancellationToken)),
            ProgramSessionCreated created => await CreateSessionRequest.Build().WithDraft(created.Session).WithGym(created.Gym).Create()
                .BindAsync(request => sessions.CreateAsync(request, cancellationToken)),
            ProgramsSessionImported imported => await sessions.ImportAsync(new ImportSessionRequest(imported.Package), cancellationToken),
            ProgramsPackageImported imported => await programs.ImportAsync(new ImportProgramsRequest(imported.Package), cancellationToken),
            ProgramsCategoryCreated create => await CreateCategoryRequest.Build().WithName(create.Name).Create()
                .BindAsync(request => categories.CreateAsync(request, cancellationToken)),
            // An unknown category wins over an invalid name.
            ProgramsCategoryRenamed rename => categories.Categories.Any(category => category.Id == rename.CategoryId)
                ? await RenameCategoryRequest.Build().WithCategory(rename.CategoryId).WithName(rename.Name).Create()
                    .BindAsync(request => categories.RenameAsync(request, cancellationToken))
                : Result<Unit>.Failure(Errors.UnknownCategory),
            ProgramsCategoryDeleted delete => await categories.DeleteAsync(new DeleteCategoryRequest(delete.CategoryId), cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(command), command.GetType().Name, "Not a programs command."),
        };
        return result.Match<string?>(_ => null, error => error.Code);
    }
}
