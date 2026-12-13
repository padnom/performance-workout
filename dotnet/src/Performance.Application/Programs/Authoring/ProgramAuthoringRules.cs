using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Performance.Application.Common.Builders;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;

namespace Performance.Application.Programs.Authoring;

/// <summary>
/// Pure rules for authored programs and sessions: structure, prescriptions, gyms, and the normalised copy that is stored.
/// A rule that fails returns the error code the UI translates.
/// </summary>
public static class ProgramAuthoringRules
{
    public static string? ValidateAuthoredSession(WorkoutSession? session, IReadOnlyDictionary<string, Exercise> definitions, string gym)
    {
        if (!ValidSessionStructure(session)) return "InvalidProgramSession";
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var plan in session.Exercises.Concat(session.OptionalExercises))
        {
            if (ValidateAuthoredPlan(plan, definitions, gym) is { } error) return error;
            if (!ids.Add(plan.ExerciseId)) return "DuplicateExercise";
        }
        return null;
    }

    public static bool ValidAuthoredProgram([NotNullWhen(true)] WorkoutProgram? draft) => draft is not null
        && ValidAuthoringText(draft.Name, 160) && ValidAuthoringOptionalText(draft.Description, 2000)
        && draft.Sessions is { Count: >= 1 and <= 100 };

    public static bool ValidSessionStructure([NotNullWhen(true)] WorkoutSession? session) => session is not null
        && ValidAuthoringText(session.Name, 160) && ValidAuthoringOptionalText(session.Focus, 300)
        && ValidAuthoringOptionalText(session.Color, 50) && session.Exercises is { Count: >= 1 and <= 80 }
        && session.OptionalExercises is { Count: <= 20 };

    public static string? ValidateAuthoredPlan(WorkoutExercise? plan, IReadOnlyDictionary<string, Exercise> definitions, string gym)
    {
        if (plan is null || !definitions.TryGetValue(plan.ExerciseId ?? "", out var definition)) return "UnknownExercise";
        if (!ValidPrescription(plan, definition)) return "InvalidExercise";
        return ValidatePlannedGym(plan.Gym, gym, definition);
    }

    public static bool ValidPrescription(WorkoutExercise plan, Exercise definition) =>
        ValidPrescriptionValues(plan.Sets ?? definition.Sets, plan.RepTarget ?? definition.RepTarget, plan.Rest ?? definition.Rest);

    public static bool ValidPrescriptionValues(int sets, string? repetitions, string? rest) => sets is >= 1 and <= 20
        && ValidAuthoringText(repetitions, 100) && rest is not null && ValidAuthoringText(rest, 100) && IsValidEditableRest(rest);

    public static string? ValidatePlannedGym(string? plannedGym, string gym, Exercise definition)
    {
        var exerciseGym = plannedGym is null ? gym : AuthoringGym(plannedGym);
        if (exerciseGym is null) return "InvalidGym";
        if (!PlannedGymMatchesProgram(gym, exerciseGym)) return "IncompatibleGym";
        var effectiveGym = gym == "Toutes" ? exerciseGym : gym;
        return IsEffectiveGymCompatible(definition, effectiveGym) ? null : "IncompatibleGym";
    }

    public static bool PlannedGymMatchesProgram(string gym, string exerciseGym) =>
        gym == "Toutes" || exerciseGym == "Toutes" || exerciseGym == gym;

    public static bool IsEffectiveGymCompatible(Exercise definition, string gym) =>
        gym == "Toutes" || IsAuthoringGymCompatible(definition, gym);

    public static WorkoutProgram CloneAuthoredProgram(WorkoutProgram draft, IReadOnlyDictionary<string, Exercise> definitions, string gym) => draft with
    {
        Id = $"custom-program-{Guid.NewGuid():N}", Name = draft.Name.Trim(), Description = draft.Description?.Trim(), Gym = gym,
        Sessions = draft.Sessions.Select(session => session with
        {
            Id = $"custom-session-{Guid.NewGuid():N}", Name = session.Name.Trim(), Focus = session.Focus?.Trim(),
            Exercises = CloneAuthoredPlans(session.Exercises, definitions, gym), OptionalExercises = CloneAuthoredPlans(session.OptionalExercises, definitions, gym)
        }).ToArray()
    };

    public static WorkoutExercise[] CloneAuthoredPlans(IReadOnlyList<WorkoutExercise> plans,
        IReadOnlyDictionary<string, Exercise> definitions, string gym) => plans.Select((plan, index) => plan with
        {
            Order = index, Sets = plan.Sets ?? definitions[plan.ExerciseId].Sets,
            RepTarget = (plan.RepTarget ?? definitions[plan.ExerciseId].RepTarget).Trim(),
            Rest = (plan.Rest ?? definitions[plan.ExerciseId].Rest).Trim(), Gym = plan.Gym is null ? gym : AuthoringGym(plan.Gym)
        }).ToArray();

    public static string? AuthoringGym(string? gym) => gym?.Trim() switch
    {
        "One Air" => "One Air", "Basic-Fit" or "Basic Fit" => "Basic-Fit", "Toutes" => "Toutes", _ => null
    };

    public static bool IsAuthoringGymCompatible(Exercise exercise, string gym) => exercise.Variants.Count == 0
        || exercise.Variants.Any(variant => AuthoringGym(variant.Gym) == "Toutes")
        || exercise.Variants.Any(variant => AuthoringGym(variant.Gym) == gym);

    public static bool ValidAuthoringText(string? value, int maximum) => Validation.IsRequiredText(value, maximum);
    public static bool ValidAuthoringOptionalText(string? value, int maximum) => value is null || value.Length <= maximum;

    public static bool IsValidEditableRest(string rest)
    {
        var parts = rest.Trim().Split(':');
        return parts.Length == 2 && parts[1].Length == 2
            && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) && minutes is >= 0 and <= 10
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) && seconds is >= 0 and < 60
            && minutes * 60 + seconds is >= 15 and <= 600;
    }
}
