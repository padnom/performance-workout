using Performance.Application.Sessions;
using Performance.Domain.Programs;
using static Performance.Application.Programs.Authoring.ProgramAuthoringRules;

namespace Performance.Application;

public sealed partial class WorkoutStateService
{
    public const string SessionsProgramId = MySessions.ProgramId;

    public Task<WorkoutResult> ImportSessionAsync(SessionPackage package, CancellationToken cancellationToken = default) =>
        MutateAsync(() => ImportSession(package), cancellationToken);

    public Task<WorkoutResult> CreateSessionAsync(WorkoutSession draft, string gym, CancellationToken cancellationToken = default) =>
        MutateAsync(() => CreateSession(draft, gym), cancellationToken);

    private Change ImportSession(SessionPackage package)
    {
        try { SessionPackageValidation.Validate(package); }
        catch (FormatException) { return Change.Failure("InvalidSessionPackage"); }
        if (MySessions.IsFull(Data)) return Change.Failure(MySessions.Full.Code);
        var imported = MapImportedExercises(package.Exercises);
        var copy = package.Session with
        {
            Id = $"imported-session-{Guid.NewGuid():N}",
            Exercises = Remap(package.Session.Exercises, imported.Map),
            OptionalExercises = Remap(package.Session.OptionalExercises, imported.Map)
        };
        return new Change(Data with { Programs = MySessions.WithSessionAppended(Data, copy), Exercises = [.. Data.Exercises, .. imported.Additions] });
    }

    private Change CreateSession(WorkoutSession draft, string gym)
    {
        if (!ValidSessionStructure(draft)) return Change.Failure("InvalidProgramSession");
        var normalizedGym = AuthoringGym(gym);
        if (normalizedGym is null) return Change.Failure("InvalidGym");
        var definitions = AllExercises.ToDictionary(exercise => exercise.Id, StringComparer.Ordinal);
        if (ValidateAuthoredSession(draft, definitions, normalizedGym) is { } error) return Change.Failure(error);
        if (MySessions.IsFull(Data)) return Change.Failure(MySessions.Full.Code);
        var saved = draft with
        {
            Id = $"custom-session-{Guid.NewGuid():N}", Name = draft.Name.Trim(), Focus = draft.Focus?.Trim(),
            Exercises = CloneAuthoredPlans(draft.Exercises, definitions, normalizedGym),
            OptionalExercises = CloneAuthoredPlans(draft.OptionalExercises, definitions, normalizedGym)
        };
        return new Change(Data with { Programs = MySessions.WithSessionAppended(Data, saved) });
    }
}
