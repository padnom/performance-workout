using Performance.Application.Common.Functional;
using Performance.Application.Exercises;
using static Performance.Application.Programs.Authoring.ProgramAuthoringRules;

namespace Performance.Application.Sessions.CreateSession;

/// <summary>Pure rule: the data with the session saved in "Mes séances", or why it cannot be.</summary>
public static class CreateSessionHandler
{
    public static Result<PerformanceData> Handle(PerformanceData data, ITrainingCatalog catalog, CreateSessionRequest request)
    {
        var draft = request.Draft;
        var definitions = ExerciseLibrary.ById(ExerciseLibrary.All(data, catalog));
        if (ValidateAuthoredSession(draft, definitions, request.Gym) is { } error) return new Error(error);
        if (MySessions.IsFull(data)) return MySessions.Full;
        var saved = draft with
        {
            Id = $"custom-session-{Guid.NewGuid():N}", Name = draft.Name.Trim(), Focus = draft.Focus?.Trim(),
            Exercises = CloneAuthoredPlans(draft.Exercises, definitions, request.Gym),
            OptionalExercises = CloneAuthoredPlans(draft.OptionalExercises, definitions, request.Gym)
        };
        return data with { Programs = MySessions.WithSessionAppended(data, saved) };
    }
}
