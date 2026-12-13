using Performance.App.Features.Workouts;
using Performance.App.Shared.Store;
using Performance.Domain.Exercises;

namespace Performance.App.Features.Exercises.State;

public static class ExercisesSelectors
{
    /// <summary>Catalog exercises available at the gym filter whose name, muscle or tags contain the search (memoized).</summary>
    public static readonly Selector<(ExercisesView View, string Gym, string Search), IReadOnlyList<Exercise>> Filtered = Selector.Create(
        ((ExercisesView View, string Gym, string Search) input) => (IReadOnlyList<Exercise>)input.View.Catalog.Where(exercise =>
            (input.Gym.Length == 0 || WorkoutUi.ExerciseGyms(exercise).Contains(input.Gym)) &&
            SearchText(exercise).Contains(input.Search, StringComparison.CurrentCultureIgnoreCase)).ToArray());

    /// <summary>Other catalog exercises with the same normalized name as the one being typed (3 characters or more).</summary>
    public static IReadOnlyList<Exercise> Similar(ExercisesView view, string name, string? editedId) =>
        name.Trim().Length < 3 ? [] : view.Catalog
            .Where(exercise => exercise.Id != editedId && WorkoutUi.NormalizeName(exercise.Name) == WorkoutUi.NormalizeName(name)).ToArray();

    private static string SearchText(Exercise exercise)
    {
        var primary = ExerciseMuscles.Primary(exercise);
        return $"{exercise.Name} {primary} {WorkoutUi.TagName(primary)} {string.Join(' ', exercise.Tags)} {string.Join(' ', exercise.Tags.Select(WorkoutUi.TagName))}";
    }
}
