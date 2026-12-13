using Performance.Domain.Exercises;

namespace Performance.Application.Exercises;

/// <summary>The exercises the user can pick: the built-in catalog overridden by stored exercises with the same id.</summary>
public static class ExerciseLibrary
{
    public static IReadOnlyList<Exercise> All(PerformanceData data, ITrainingCatalog catalog) =>
        catalog.Exercises.Concat(data.Exercises).GroupBy(exercise => exercise.Id, StringComparer.Ordinal)
            .Select(group => group.Last()).ToArray();

    public static Dictionary<string, Exercise> ById(IEnumerable<Exercise> exercises) =>
        exercises.ToDictionary(exercise => exercise.Id, StringComparer.Ordinal);
}
