using Performance.Domain.Exercises;
using Performance.Domain.Programs;

namespace Performance.UI.Features.Workouts.State;

/// <summary>Values the workout page derives from the state.</summary>
public static class WorkoutSelectors
{
    public static Exercise? Exercise(WorkoutView view, string? id) => view.AllExercises.FirstOrDefault(item => item.Id == id);

    public static IReadOnlyList<WorkoutExercise> Plans(WorkoutView view) =>
        view.Active?.Session?.Exercises.OrderBy(plan => plan.Order).ToArray() ?? [];

    public static bool IsFinished(WorkoutView view, WorkoutExercise plan) =>
        view.Cards.TryGetValue(plan.ExerciseId, out var card) && WorkoutUi.IsExerciseCompleted(card.Sets);

    /// <summary>The exercise in progress: the first one that still has a set to fill in.</summary>
    public static WorkoutExercise? CurrentPlan(WorkoutView view) => Plans(view).FirstOrDefault(plan => !IsFinished(view, plan));

    /// <summary>How far to move a finished exercise so it sits above the one in progress; 0 when it already does.</summary>
    public static int FinishedOffset(WorkoutView view, string exerciseId)
    {
        var plans = Plans(view).ToList();
        var current = plans.FindIndex(plan => !IsFinished(view, plan));
        return current < 0 ? 0 : Math.Min(0, current - plans.FindIndex(plan => plan.ExerciseId == exerciseId));
    }

    public static int CompletedSets(WorkoutView view) =>
        Plans(view).Sum(plan => view.Cards.TryGetValue(plan.ExerciseId, out var card) ? card.Sets.Count(WorkoutUi.IsWorkoutSetCompleted) : 0);

    public static int TotalSets(WorkoutView view) =>
        Plans(view).Sum(plan => view.Cards.TryGetValue(plan.ExerciseId, out var card) ? card.Sets.Count : 0);

    public static string RestExerciseName(WorkoutView view) => Exercise(view, view.Active?.RestExerciseId)?.Name ?? "";

    /// <summary>The normalized names already in the session, so the same movement is never added twice.</summary>
    public static IReadOnlySet<string> AddedNames(WorkoutView view) => Plans(view)
        .Select(plan => Exercise(view, plan.ExerciseId)).OfType<Exercise>()
        .Select(exercise => WorkoutUi.NormalizeName(exercise.Name)).ToHashSet(StringComparer.Ordinal);

    /// <summary>Catalog exercises matching <paramref name="search"/> (name, muscle, tags) that are not in the session yet.</summary>
    public static IReadOnlyList<Exercise> Available(WorkoutView view, string search)
    {
        var added = AddedNames(view);
        var wanted = WorkoutUi.NormalizeName(search);
        return view.Catalog.GroupBy(exercise => WorkoutUi.NormalizeName(exercise.Name)).Select(group => group.First())
            .Where(exercise => !added.Contains(WorkoutUi.NormalizeName(exercise.Name)) && WorkoutUi.NormalizeName(
                $"{exercise.Name} {ExerciseMuscles.Primary(exercise)} {WorkoutUi.TagName(ExerciseMuscles.Primary(exercise))} {string.Join(' ', exercise.Tags)} {string.Join(' ', exercise.Tags.Select(WorkoutUi.TagName))}")
                .Contains(wanted, StringComparison.Ordinal))
            .OrderBy(exercise => exercise.Name).ToArray();
    }

    /// <summary>True when every optional exercise works the abs (the usual "two abs" block).</summary>
    public static bool OptionalAreAbs(WorkoutView view) => view.Active?.Session?.OptionalExercises is { Count: > 0 } optional
        && optional.All(plan => Exercise(view, plan.ExerciseId) is { } definition && ExerciseMuscles.Primary(definition) == "Abdominaux");
}
