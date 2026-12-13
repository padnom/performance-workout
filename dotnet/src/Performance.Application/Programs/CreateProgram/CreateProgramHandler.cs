using Performance.Application.Common.Functional;
using Performance.Application.Exercises;
using Performance.Application.Sessions.Favorites;
using static Performance.Application.Programs.Authoring.ProgramAuthoringRules;

namespace Performance.Application.Programs.CreateProgram;

/// <summary>Pure rule: the data with the program saved (and its sessions in favorites if asked), or why it cannot be.</summary>
public static class CreateProgramHandler
{
    public static Result<PerformanceData> Handle(PerformanceData data, ITrainingCatalog catalog, CreateProgramRequest request)
    {
        var definitions = ExerciseLibrary.ById(ExerciseLibrary.All(data, catalog));
        foreach (var session in request.Draft.Sessions)
        {
            if (ValidateAuthoredSession(session, definitions, request.Gym) is { } error) return new Error(error);
        }
        var saved = CloneAuthoredProgram(request.Draft, definitions, request.Gym);
        var updated = data with { Programs = [.. data.Programs, saved] };
        if (!request.Favorite) return updated;
        var favorites = SessionFavoriteRules.Read(data, catalog);
        favorites.UnionWith(saved.Sessions.Select(session => session.Id));
        return updated with { Settings = SessionFavoriteRules.WithFavorites(data, favorites) };
    }
}
