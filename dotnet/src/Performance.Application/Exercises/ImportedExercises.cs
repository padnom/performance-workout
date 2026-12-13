using Performance.Domain.Exercises;
using Performance.Domain.Programs;

namespace Performance.Application.Exercises;

/// <summary>
/// Exercise definitions brought by a shared program or session: an identical local definition is reused,
/// any other one is added as a custom exercise under a new id.
/// </summary>
public sealed record ImportedExercises(IReadOnlyDictionary<string, string> Map, IReadOnlyList<Exercise> Additions)
{
    public static ImportedExercises From(IReadOnlyList<Exercise> existing, IEnumerable<Exercise> definitions)
    {
        var local = ExerciseLibrary.ById(existing);
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var additions = new List<Exercise>();
        foreach (var definition in definitions)
        {
            if (local.TryGetValue(definition.Id, out var same) && SameDefinition(same, definition))
            {
                map.Add(definition.Id, same.Id);
                continue;
            }
            var id = $"imported-exercise-{Guid.NewGuid():N}";
            map.Add(definition.Id, id);
            additions.Add(definition with { Id = id, IsCustom = true });
        }
        return new ImportedExercises(map, additions);
    }

    /// <summary>The plans pointing at the local ids.</summary>
    public WorkoutExercise[] Remap(IReadOnlyList<WorkoutExercise> plans) =>
        plans.Select(plan => plan with { ExerciseId = Map[plan.ExerciseId] }).ToArray();

    private static bool SameDefinition(Exercise first, Exercise second) => first.Name == second.Name
        && first.AlternativeName == second.AlternativeName && first.MuscleGroup == second.MuscleGroup
        && first.RepTarget == second.RepTarget && first.Sets == second.Sets && first.Rest == second.Rest && first.Link == second.Link
        && first.Tags.Order(StringComparer.Ordinal).SequenceEqual(second.Tags.Order(StringComparer.Ordinal), StringComparer.Ordinal)
        && first.Variants.OrderBy(variant => variant.Gym, StringComparer.Ordinal)
            .SequenceEqual(second.Variants.OrderBy(variant => variant.Gym, StringComparer.Ordinal));
}
