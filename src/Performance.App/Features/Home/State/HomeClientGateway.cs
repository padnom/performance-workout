using Performance.App.Features.Programs;
using Performance.App.Features.Sessions;
using Performance.App.Features.Workouts;
using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises;
using Performance.Application.Programs;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Categories;
using Performance.Application.Sessions.Categories.CreateCategory;
using Performance.Application.Sessions.Categories.ToggleCategory;
using Performance.Application.Sessions.Favorites.ToggleFavorite;
using Performance.Application.Sessions.RenameSession;
using Performance.Application.Sessions.Sharing;
using Performance.Application.Settings;
using Performance.Application.Workouts;
using Performance.Domain.History;
using Performance.Domain.Programs;

namespace Performance.App.Features.Home.State;

/// <summary><see cref="IHomeGateway"/> over the application's workouts, sessions, categories, programs, exercises and settings clients.</summary>
public sealed class HomeClientGateway(IPerformanceStore data, IWorkoutsClient workouts, ISessionsClient sessions,
    ISessionCategoriesClient categories, IProgramsClient programs, IExercisesClient exercises, ISettingsClient settings,
    TimeProvider clock, IServiceProvider services) : IHomeGateway
{
    public async Task<HomeView> LoadAsync(CancellationToken cancellationToken = default)
    {
        // Skips the store lock once loaded: a refresh runs inside a mutation that still holds it.
        if (!data.IsInitialized) await data.InitializeAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var zone = clock.LocalTimeZone;
        var week = data.Data.History.Where(log => CalendarWeek.Contains(log.Date, now, zone)).ToArray();
        var active = data.Data.ActiveWorkout;
        return new HomeView(active is not null, active?.Session?.Name, week.Length, week.Sum(log => WorkoutUi.CompletedSets(log).Count()));
    }

    public async Task<string?> OpeningGymAsync(WorkoutSession session, bool preferPlanGym, CancellationToken cancellationToken = default)
    {
        // Skips the store lock once loaded: a refresh runs inside a mutation that still holds it.
        if (!data.IsInitialized) await data.InitializeAsync(cancellationToken);
        if (data.Data.ActiveWorkout is not null) return null;
        var library = programs.Programs;
        var programGym = library.FirstOrDefault(program => (program.Gym is "One Air" or "Basic-Fit" or "Basic Fit")
            && program.Sessions.Any(candidate => candidate.Id == session.Id))?.Gym;
        var inMySessions = library.Any(program => program.Id == MySessions.ProgramId && program.Sessions.Any(candidate => candidate.Id == session.Id));
        var gym = programGym ?? (preferPlanGym || inMySessions ? PlanGym(session) : null) ?? settings.CurrentGym;
        return gym.Trim() == "Basic Fit" ? "Basic-Fit" : gym;
    }

    public SessionStartView Read(WorkoutSession session, string gym)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var exercise in exercises.All) names.TryAdd(exercise.Id, exercise.Name);
        return new SessionStartView(workouts.ResolveSessionForGym(session, gym), sessions.CanFavorite(session.Id),
            sessions.IsFavorite(session.Id), sessions.CanRename(session.Id), categories.Categories,
            categories.GetCategoryIds(session.Id), names);
    }

    public async Task<string?> ExecuteAsync(SessionStartCommand command, WorkoutSession session, string gym, CancellationToken cancellationToken = default)
    {
        var result = command switch
        {
            SessionStartConfirmed => await workouts.StartAsync(session, gym, cancellationToken),
            SessionStartFavoriteToggled => await sessions.ToggleFavoriteAsync(new ToggleFavoriteRequest(session.Id), cancellationToken),
            // An unknown session wins over an invalid name.
            SessionStartRenamed rename => sessions.CanRename(session.Id)
                ? await RenameSessionRequest.Build().WithSession(session.Id).WithName(rename.Name).Create()
                    .BindAsync(request => sessions.RenameAsync(request, cancellationToken))
                : Result<Unit>.Failure(Errors.UnknownSession),
            SessionStartCategoryToggled toggle => await categories.ToggleAsync(new ToggleCategoryRequest(session.Id, toggle.CategoryId), cancellationToken),
            SessionStartCategoryCreated create => await CreateCategoryRequest.Build().WithName(create.Name).ForSession(session.Id).Create()
                .BindAsync(request => categories.CreateAsync(request, cancellationToken)),
            _ => throw new ArgumentOutOfRangeException(nameof(command), command.GetType().Name, "Not a start dialog command."),
        };
        return result.Match<string?>(_ => null, error => error.Code);
    }

    public Task<string> ShareAsync(WorkoutSession session, string gym, bool asText)
    {
        var resolved = workouts.ResolveSessionForGym(session, gym);
        WorkoutSession Build() => SessionExport.FromPlan(resolved, gym, exercises.All);
        var sharer = new SessionSharer(services);
        return asText ? sharer.ShareTextAsync(Build) : sharer.ShareFileAsync(Build);
    }

    private static string? PlanGym(WorkoutSession session)
    {
        var gyms = session.Exercises.Concat(session.OptionalExercises)
            .Select(plan => plan.Gym is null ? null : ProgramDraft.NormalizeGym(plan.Gym)).Distinct().ToArray();
        return gyms is [("One Air" or "Basic-Fit") and var gym] ? gym : null;
    }
}
