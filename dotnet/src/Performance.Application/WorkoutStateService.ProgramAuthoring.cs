using Performance.Application.Sessions.Favorites;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using static Performance.Application.Programs.Authoring.ProgramAuthoringRules;

namespace Performance.Application;

public sealed partial class WorkoutStateService
{
    public Task<WorkoutResult> CreateProgramAsync(WorkoutProgram draft, bool favorite = false,
        CancellationToken cancellationToken = default) =>
        MutateAsync(() => CreateProgram(draft, favorite), cancellationToken);

    private Change CreateProgram(WorkoutProgram draft, bool favorite)
    {
        if (!ValidAuthoredProgram(draft)) return Change.Failure("InvalidProgram");
        var gym = AuthoringGym(draft.Gym);
        if (gym is null) return Change.Failure("InvalidGym");
        var definitions = AllExercises.ToDictionary(exercise => exercise.Id, StringComparer.Ordinal);
        foreach (var session in draft.Sessions)
        {
            if (ValidateAuthoredSession(session, definitions, gym) is { } error) return Change.Failure(error);
        }
        var saved = CloneAuthoredProgram(draft, definitions, gym);
        var data = Data with { Programs = [.. Data.Programs, saved] };
        if (!favorite) return new(data);
        var favorites = SessionFavoriteRules.Read(Data, catalog);
        favorites.UnionWith(saved.Sessions.Select(session => session.Id));
        return new(data with { Settings = SessionFavoriteRules.WithFavorites(Data, favorites) });
    }

}

