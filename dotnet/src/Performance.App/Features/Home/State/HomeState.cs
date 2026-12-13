using Performance.App.Shared.Store;
using Performance.Application.Sessions.Categories;
using Performance.Domain.Programs;

namespace Performance.App.Features.Home.State;

/// <summary>What the home page shows: the workout to resume and this week's counts.</summary>
/// <param name="ActiveSessionName">Stored name of the active workout's session, or null without one.</param>
public sealed record HomeView(bool HasActiveWorkout, string? ActiveSessionName, int WeekWorkouts, int WeekSets);

public sealed record HomeState(LoadStatus Status, HomeView? View, int Request)
{
    public static readonly HomeState Initial = new(LoadStatus.Idle, null, 0);
}

/// <summary>What the start dialog shows for its session, read for the chosen gym.</summary>
/// <param name="Resolved">The session as it will start in that gym (built-in sessions have gym equivalents).</param>
/// <param name="ExerciseNames">Names of the exercises, by id.</param>
public sealed record SessionStartView(WorkoutSession Resolved, bool CanFavorite, bool IsFavorite, bool CanRename,
    IReadOnlyList<SessionCategory> Categories, IReadOnlyList<string> AssignedCategories, IReadOnlyDictionary<string, string> ExerciseNames);

/// <summary>Which command ended, so the dialog can run what follows it (navigate, notify the page, close an input).</summary>
public enum SessionStartStep { Started, FavoriteToggled, Renamed, CategoryToggled, CategoryCreated, Shared }

public sealed record SessionStartOutcome(Guid Operation, SessionStartStep Step, bool Success);

/// <param name="Pending">The session in the dialog, or null when it is closed.</param>
/// <param name="Preview">True while the dialog shows the session's details, before the start confirmation.</param>
/// <param name="Operation">The running command; the dialog is busy until it ends.</param>
public sealed record SessionStartState(WorkoutSession? Pending, bool Preview, string Gym, SessionStartView? View, int Request,
    Guid? Operation, string Message, SessionStartOutcome? LastOutcome)
{
    public static readonly SessionStartState Closed = new(null, false, "One Air", null, 0, null, "", null);
    public bool IsBusy => Operation is not null;
}
