using Performance.App.Shared.Store;
using Performance.Application;
using Performance.Application.Sessions.Categories;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;

namespace Performance.App.Features.Programs.State;

/// <summary>A snapshot of everything the programs page reads.</summary>
/// <param name="Data">The saved data, for the sharing dialog (it re-reads on each change).</param>
/// <param name="Catalog">Exercises that can be added to a new program or session.</param>
/// <param name="CategoryAssignments">Category ids of each session that has some, in category order.</param>
/// <param name="Recommended">The recommended program of the current gym, if any.</param>
public sealed record ProgramsView(PerformanceData Data, IReadOnlyList<WorkoutProgram> Programs, IReadOnlyList<Exercise> AllExercises,
    IReadOnlyList<Exercise> Catalog, IReadOnlySet<string> Favorites, IReadOnlyList<SessionCategory> Categories,
    IReadOnlyDictionary<string, IReadOnlyList<string>> CategoryAssignments, string? ActiveSessionName, bool HasActiveWorkout,
    string CurrentGym, WorkoutProgram? Recommended)
{
    public IReadOnlyList<string> CategoriesOf(string sessionId) =>
        CategoryAssignments.TryGetValue(sessionId, out var ids) ? ids : [];
}

public enum ProgramsStep { FavoriteToggled, ProgramCreated, SessionCreated, SessionImported, ProgramsImported, CategoryCreated, CategoryRenamed, CategoryDeleted }

public sealed record ProgramsOutcome(Guid Operation, ProgramsStep Step, bool Success);

/// <param name="Operation">The running command (favorite, creation); a second one is ignored.</param>
/// <param name="Message">Message of the last command ("" for none).</param>
public sealed record ProgramsState(LoadStatus Status, ProgramsView? View, int Request, Guid? Operation, string Message, ProgramsOutcome? LastOutcome)
{
    public static readonly ProgramsState Initial = new(LoadStatus.Idle, null, 0, null, "", null);
    public bool IsBusy => Operation is not null;
}
