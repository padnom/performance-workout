using System.Globalization;
using Performance.Application.Common.Functional;
using Performance.Domain.Exercises;
using Performance.Domain.History;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using static Performance.Application.Programs.Authoring.ProgramAuthoringRules;
using Performance.Application.History;

namespace Performance.Application.Workouts;

// Adding, replacing, moving, editing and removing exercises of the active workout.
public sealed partial class WorkoutRules
{
    public Result<PerformanceData> AddExercise(string exerciseId)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        if (!Exercises.Any(exercise => exercise.Id == exerciseId)) return Fail("UnknownExercise");
        if (active.Session.Exercises.Any(item => item.ExerciseId == exerciseId)) return Fail("DuplicateExercise");
        var exercise = Exercises.First(item => item.Id == exerciseId);
        return (Data with { ActiveWorkout = AppendExercise(active, exercise) });
    }

    private ActiveWorkout AppendExercise(ActiveWorkout active, Exercise exercise)
    {
        var exerciseId = exercise.Id;
        var session = active.Session! with { Exercises = active.Session!.Exercises.Append(new WorkoutExercise { ExerciseId = exerciseId, Order = active.Session.Exercises.Count }).ToArray() };
        var gym = CompatibleGym(exercise, active.DefaultGym ?? CurrentGym);
        var gyms = new Dictionary<string, string>(active.ExerciseGyms, StringComparer.Ordinal) { [exerciseId] = gym };
        var draft = CopyDraft(active);
        draft[DraftKey(exerciseId, gym)] = Prefill(exerciseId, gym, Math.Clamp(exercise.Sets, 1, 20));
        return active with { Session = session, ExerciseGyms = gyms, Draft = draft };
    }

    public Result<PerformanceData> RemoveExercise(string exerciseId)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        if (!active.Session.Exercises.Any(item => item.ExerciseId == exerciseId)) return Fail("UnknownExercise");
        return (Data with { ActiveWorkout = WorkoutTransforms.RemoveExercise(active, exerciseId) });
    }

    public Result<PerformanceData> MoveExercise(string exerciseId, int offset)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        var ordered = active.Session.Exercises.OrderBy(item => item.Order).ToList();
        var from = ordered.FindIndex(item => item.ExerciseId == exerciseId);
        if (from < 0) return Fail("UnknownExercise");
        var to = Math.Clamp(from + offset, 0, ordered.Count - 1);
        if (to == from) return (Data);
        var moved = ordered[from];
        ordered.RemoveAt(from);
        ordered.Insert(to, moved);
        return (Data with { ActiveWorkout = active with { Session = WorkoutTransforms.Reorder(active.Session, ordered) } });
    }

    public Result<PerformanceData> ReplaceExercise(string oldId, string newId)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        var position = active.Session.Exercises.ToList().FindIndex(item => item.ExerciseId == oldId);
        var exercise = Exercises.FirstOrDefault(item => item.Id == newId);
        if (position < 0 || exercise is null) return Fail("UnknownExercise");
        if (active.Session.Exercises.Any(item => item.ExerciseId == newId)) return Fail("DuplicateExercise");
        var preferredGym = ResolveGym(active, oldId);
        var cleaned = WorkoutTransforms.RemoveExercise(active, oldId);
        var appended = AppendExercise(cleaned, exercise);
        var gym = CompatibleGym(exercise, preferredGym);
        var gyms = new Dictionary<string, string>(appended.ExerciseGyms, StringComparer.Ordinal) { [newId] = gym };
        var draft = new Dictionary<string, IReadOnlyList<TrainingSet>>(appended.Draft, StringComparer.Ordinal);
        draft.Remove(DraftKey(newId, CompatibleGym(exercise, active.DefaultGym ?? CurrentGym)));
        draft[DraftKey(newId, gym)] = PrefillReplacement(newId, gym, Math.Clamp(exercise.Sets, 1, 20));
        var exercises = active.Session.Exercises.ToArray();
        exercises[position] = new WorkoutExercise { ExerciseId = newId, Order = exercises[position].Order };
        var durations = new Dictionary<string, int>(appended.RestDurations, StringComparer.Ordinal) { [newId] = RestDuration.Parse(exercise.Rest) };
        return (Data with { ActiveWorkout = appended with
            { Session = WorkoutTransforms.Reorder(active.Session, exercises), ExerciseGyms = gyms, Draft = draft, RestDurations = durations } });
    }

    public Result<PerformanceData> UpdateActiveExercise(Exercise exercise)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        if (!active.Session.Exercises.Any(item => item.ExerciseId == exercise.Id)) return Fail("UnknownExercise");
        if (!IsValidEditableExercise(exercise)) return Fail("InvalidExercise");
        var saved = exercise with { Name = exercise.Name.Trim(), IsCustom = true };
        var draft = CopyDraft(active);
        foreach (var key in draft.Keys.Where(key => key.StartsWith($"{exercise.Id}@@", StringComparison.Ordinal)).ToArray())
            draft[key] = WorkoutTransforms.Resize(draft[key], saved.Sets);
        var gym = CompatibleGym(saved, ResolveGym(active, exercise.Id));
        var selectedKey = DraftKey(exercise.Id, gym);
        if (!draft.ContainsKey(selectedKey)) draft[selectedKey] = WorkoutTransforms.Resize(GetSets(exercise.Id, gym), saved.Sets);
        var gyms = new Dictionary<string, string>(active.ExerciseGyms, StringComparer.Ordinal) { [exercise.Id] = gym };
        var durations = new Dictionary<string, int>(active.RestDurations, StringComparer.Ordinal) { [exercise.Id] = RestDuration.Parse(saved.Rest) };
        var session = active.Session with { Exercises = active.Session.Exercises.Select(item => item.ExerciseId == saved.Id
            ? item with { Sets = saved.Sets, RepTarget = saved.RepTarget, Rest = saved.Rest } : item).ToArray() };
        return (Data with { Exercises = SaveDefinition(saved), ActiveWorkout = active with
            { Session = session, Draft = draft, ExerciseGyms = gyms, RestDurations = durations } });
    }

    public Result<PerformanceData> CreateAndAddExercise(Exercise exercise, string? replacedId)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        var position = replacedId is null ? -1 : active.Session.Exercises.ToList().FindIndex(item => item.ExerciseId == replacedId);
        if (replacedId is not null && position < 0) return Fail("UnknownExercise");
        if (!IsValidEditableExercise(exercise)) return Fail("InvalidExercise");
        var saved = exercise with { Id = string.IsNullOrWhiteSpace(exercise.Id) ? Guid.NewGuid().ToString("N") : exercise.Id, Name = exercise.Name.Trim(), IsCustom = true };
        if (AllExercises.Any(item => item.Id == saved.Id || WorkoutHistoryIndex.NormalizeName(item.Name) == WorkoutHistoryIndex.NormalizeName(saved.Name)))
            return Fail("ExerciseAlreadyExists");
        var preferredGym = replacedId is null ? null : ResolveGym(active, replacedId);
        var appended = AppendExercise(replacedId is null ? active : WorkoutTransforms.RemoveExercise(active, replacedId), saved);
        var durations = new Dictionary<string, int>(appended.RestDurations, StringComparer.Ordinal) { [saved.Id] = RestDuration.Parse(saved.Rest) };
        appended = appended with { RestDurations = durations };
        if (replacedId is not null)
        {
            // Put the new exercise where the replaced one was (it was appended last).
            var ordered = appended.Session!.Exercises.ToList();
            var created = ordered[^1];
            ordered.RemoveAt(ordered.Count - 1);
            ordered.Insert(position, created);
            var gyms = new Dictionary<string, string>(appended.ExerciseGyms, StringComparer.Ordinal);
            if (preferredGym is not null) gyms[saved.Id] = CompatibleGym(saved, preferredGym);
            appended = appended with { Session = WorkoutTransforms.Reorder(appended.Session, ordered), ExerciseGyms = gyms };
        }
        return (Data with { Exercises = SaveDefinition(saved), ActiveWorkout = appended });
    }

    private IReadOnlyList<Exercise> SaveDefinition(Exercise exercise) =>
        Data.Exercises.Where(item => item.Id != exercise.Id).Append(exercise).ToArray();

    private static bool IsValidEditableExercise(Exercise exercise) =>
        !string.IsNullOrWhiteSpace(exercise.Name) && !exercise.Id.Contains("@@", StringComparison.Ordinal)
        && exercise.Sets is >= 1 and <= 20
        && IsValidEditableRest(exercise.Rest)
        && exercise.Variants.Count > 0 && exercise.Variants.All(variant => !string.IsNullOrWhiteSpace(variant.Gym))
        && (string.IsNullOrWhiteSpace(exercise.Link) || Uri.TryCreate(exercise.Link, UriKind.Absolute, out var link) && link.Scheme is "http" or "https");

    public Result<PerformanceData> SetExerciseGym(string exerciseId, string gym)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        if (!active.Session.Exercises.Any(item => item.ExerciseId == exerciseId)) return Fail("UnknownExercise");
        if (string.IsNullOrWhiteSpace(gym)) return Fail("InvalidGym");
        var sets = GetSets(exerciseId, gym);
        var gyms = new Dictionary<string, string>(active.ExerciseGyms, StringComparer.Ordinal) { [exerciseId] = gym };
        var draft = CopyDraft(active);
        draft[DraftKey(exerciseId, gym)] = sets;
        return (Data with { ActiveWorkout = active with { ExerciseGyms = gyms, Draft = draft } });
    }

    public Result<PerformanceData> AddOptionalExercises()
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is not { } session) return Fail("NoActiveWorkout");
        var pending = session.OptionalExercises ?? [];
        if (pending.Count == 0) return (Data);
        if (ValidateOptionalExercises(pending) is { } error) return Fail(error);
        var added = pending.Where(item => !session.Exercises.Any(existing => existing.ExerciseId == item.ExerciseId)).ToArray();
        var gym = active.DefaultGym ?? CurrentGym;
        if (added.Any(item => !IsAvailableInGym(item.ExerciseId, gym))) return Fail("IncompatibleGym");
        return (Data with { ActiveWorkout = WithOptionalExercises(active, added, gym) });
    }

    private string? ValidateOptionalExercises(IReadOnlyList<WorkoutExercise> pending)
    {
        if (pending.Select(item => item.ExerciseId).Distinct(StringComparer.Ordinal).Count() != pending.Count)
            return "DuplicateExercise";
        if (pending.Any(item => !AllExercises.Any(exercise => exercise.Id == item.ExerciseId)))
            return "UnknownExercise";
        return null;
    }

    private ActiveWorkout WithOptionalExercises(ActiveWorkout active, IReadOnlyList<WorkoutExercise> added, string gym)
    {
        var draft = CopyDraft(active);
        var gyms = new Dictionary<string, string>(active.ExerciseGyms, StringComparer.Ordinal);
        var durations = new Dictionary<string, int>(active.RestDurations, StringComparer.Ordinal);
        foreach (var item in added)
        {
            var definition = AllExercises.First(exercise => exercise.Id == item.ExerciseId);
            gyms[item.ExerciseId] = gym;
            draft[DraftKey(item.ExerciseId, gym)] = Prefill(item.ExerciseId, gym, Math.Clamp(item.Sets ?? definition.Sets, 1, 20));
            durations[item.ExerciseId] = RestDuration.Parse(item.Rest ?? definition.Rest);
        }
        var session = active.Session!;
        return active with { Session = WorkoutTransforms.Reorder(session with { OptionalExercises = [] }, [.. session.Exercises, .. added]),
            Draft = draft, ExerciseGyms = gyms, RestDurations = durations };
    }
}
