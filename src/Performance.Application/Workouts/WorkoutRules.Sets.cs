using System.Globalization;
using Performance.Application.Common.Functional;
using Performance.Domain.Exercises;
using Performance.Domain.History;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using static Performance.Application.Programs.Authoring.ProgramAuthoringRules;

namespace Performance.Application.Workouts;

// The sets typed during the active workout.
public sealed partial class WorkoutRules
{
    public Result<PerformanceData> UpdateSetValue(string exerciseId, int index, TrainingSetField field, string value, string? gym)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        if (!active.Session.Exercises.Any(item => item.ExerciseId == exerciseId)) return Fail("UnknownExercise");
        if (!Enum.IsDefined(field)) return Fail("InvalidSetField");
        if (value is null) return Fail("InvalidSet");
        var selectedGym = gym ?? ResolveGym(active, exerciseId);
        if (string.IsNullOrWhiteSpace(selectedGym)) return Fail("InvalidGym");
        var sets = GetSets(exerciseId, selectedGym);
        if (index < 0 || index >= sets.Count) return Fail("InvalidSetIndex");
        var updated = field switch
        {
            TrainingSetField.Weight => sets[index] with { Weight = value },
            TrainingSetField.Reps => sets[index] with { Reps = value },
            TrainingSetField.Rir => sets[index] with { Rir = value },
            _ => sets[index]
        };
        return UpdateSet(exerciseId, index, updated, selectedGym);
    }

    public Result<PerformanceData> UpdateSet(string exerciseId, int index, TrainingSet set, string? gym)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        if (!active.Session.Exercises.Any(item => item.ExerciseId == exerciseId)) return Fail("UnknownExercise");
        var selectedGym = gym ?? ResolveGym(active, exerciseId);
        if (string.IsNullOrWhiteSpace(selectedGym)) return Fail("InvalidGym");
        var sets = GetSets(exerciseId, selectedGym).ToArray();
        if (index < 0 || index >= sets.Length) return Fail("InvalidSetIndex");
        if (!IsValidSet(set)) return Fail("InvalidSet");
        var startRest = string.IsNullOrWhiteSpace(sets[index].Reps) && IsCompletedSet(set);
        sets[index] = set;
        var draft = CopyDraft(active);
        draft[DraftKey(exerciseId, selectedGym)] = sets;
        var gyms = new Dictionary<string, string>(active.ExerciseGyms, StringComparer.Ordinal) { [exerciseId] = selectedGym };
        var updated = active with { Draft = draft, ExerciseGyms = gyms };
        if (startRest) updated = WithStartedRest(updated, exerciseId);
        return (Data with { ActiveWorkout = updated });
    }

    public Result<PerformanceData> AddSet(string exerciseId) => ResizeSets(exerciseId, sets => sets.Count >= 20
        ? null : [.. sets, new TrainingSet { Weight = sets.LastOrDefault()?.Weight ?? "" }], "SetLimit");

    public Result<PerformanceData> RemoveSet(string exerciseId, int index)
    {
        if (Data.ActiveWorkout?.Session?.Exercises.Any(item => item.ExerciseId == exerciseId) == true
            && (index < 0 || index >= GetSets(exerciseId).Count)) return Fail("InvalidSetIndex");
        return ResizeSets(exerciseId, sets => sets.Count <= 1 ? null : sets.Where((_, position) => position != index).ToArray(), "LastSet");
    }

    private Result<PerformanceData> ResizeSets(string exerciseId, Func<IReadOnlyList<TrainingSet>, IReadOnlyList<TrainingSet>?> resize, string limitError)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        if (!active.Session.Exercises.Any(item => item.ExerciseId == exerciseId)) return Fail("UnknownExercise");
        var gym = ResolveGym(active, exerciseId);
        if (resize(GetSets(exerciseId, gym)) is not { } sets) return Fail(limitError);
        var draft = CopyDraft(active);
        draft[DraftKey(exerciseId, gym)] = sets;
        return (Data with { ActiveWorkout = active with { Draft = draft } });
    }

    private static bool IsValidSet(TrainingSet set) => IsValidDecimal(set.Weight, decimal.MaxValue)
        && IsValidRepetitions(set.Reps) && IsValidDecimal(set.Rir, 10);

    private static bool IsValidDecimal(string? text, decimal maximum) => string.IsNullOrWhiteSpace(text)
        || decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out var value) && value >= 0 && value <= maximum;

    private static bool IsValidRepetitions(string? text) => string.IsNullOrWhiteSpace(text)
        || int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value >= 0;

    private static bool IsCompletedSet(TrainingSet set) => IsValidSet(set)
        && int.TryParse(set.Reps?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var repetitions) && repetitions > 0;
}
