using System.Globalization;
using Performance.Application.Common.Functional;
using Performance.Domain.Exercises;
using Performance.Domain.History;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using static Performance.Application.Programs.Authoring.ProgramAuthoringRules;

using Performance.Application.Exercises;
using Performance.Application.History;
using Performance.Application.Settings;

namespace Performance.Application.Workouts;

/// <summary>
/// The active workout's rules over one data snapshot: every command returns the new data or why it cannot be applied.
/// Built per call by <see cref="WorkoutsClient"/>; exercises and history come from their features' caches.
/// </summary>
public sealed partial class WorkoutRules(PerformanceData data, ITrainingCatalog catalog, IExercisesClient exercises,
    IHistoryClient history, TimeProvider timeProvider)
{
    private const string WeekProgramId = WorkoutTransforms.WeekProgramId;

    public PerformanceData Data { get; } = data;
    private IReadOnlyList<Exercise> AllExercises => exercises.AllIn(Data);
    private IReadOnlyList<Exercise> Exercises => exercises.VisibleIn(Data);
    private string CurrentGym => SettingsRules.CurrentGym(Data);
    private IReadOnlyList<WorkoutProgram> Programs => catalog.Programs.Concat(Data.Programs)
        .GroupBy(program => program.Id, StringComparer.Ordinal).Select(group => group.Last()).ToArray();
    public IReadOnlyList<WorkoutSession> WeekSessions => Data.Programs.FirstOrDefault(program => program.Id == WeekProgramId)?.Sessions ?? [];

    private static Error Fail(string code) => new(code);

    private IReadOnlyList<ExerciseHistoryEntry> GetExerciseHistory(string exerciseId, string? gym) => history.GetExerciseHistory(Data, exerciseId, gym);

    private IReadOnlyList<TrainingSet> GetPreviousSets(string exerciseId, string gym) => history.GetPreviousSets(Data, exerciseId, gym);

    public string GetExerciseGym(string exerciseId) => ResolveGym(Data.ActiveWorkout, exerciseId);

    public int GetRestSeconds(string exerciseId)
    {
        if (Data.ActiveWorkout?.RestDurations.TryGetValue(exerciseId, out var duration) == true) return duration;
        var plannedRest = Data.ActiveWorkout?.Session?.Exercises.FirstOrDefault(item => item.ExerciseId == exerciseId)?.Rest;
        return RestDuration.Parse(plannedRest ?? AllExercises.FirstOrDefault(exercise => exercise.Id == exerciseId)?.Rest);
    }

    public IReadOnlyList<TrainingSet> GetSets(string exerciseId, string? gym = null)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return [];
        var selectedGym = gym ?? ResolveGym(active, exerciseId);
        if (active.Draft.TryGetValue(DraftKey(exerciseId, selectedGym), out var gymSets)) return gymSets;
        if (selectedGym == ResolveGym(active, exerciseId) && active.Draft.TryGetValue(exerciseId, out var sets)) return sets;
        return Prefill(exerciseId, selectedGym, SetCount(active.Session, exerciseId));
    }

    private static string CompatibleGym(Exercise exercise, string preferredGym)
    {
        var gyms = exercise.Variants.Select(variant => variant.Gym).ToArray();
        if (gyms.Length == 0 || gyms.Contains(preferredGym, StringComparer.Ordinal) || gyms.Contains("Toutes", StringComparer.Ordinal)) return preferredGym;
        return gyms[0];
    }

    private string ResolveGym(ActiveWorkout? active, string exerciseId)
    {
        if (active?.ExerciseGyms.GetValueOrDefault(exerciseId) is { } selectedGym) return selectedGym;
        var plannedGym = active?.Session?.Exercises.FirstOrDefault(item => item.ExerciseId == exerciseId)?.Gym;
        if (plannedGym is { Length: > 0 } and not "Toutes") return plannedGym;
        return active?.DefaultGym ?? CurrentGym;
    }

    private int SetCount(WorkoutSession session, string exerciseId) => Math.Clamp(
        session.Exercises.FirstOrDefault(item => item.ExerciseId == exerciseId)?.Sets ?? AllExercises.FirstOrDefault(item => item.Id == exerciseId)?.Sets ?? 4, 1, 20);

    private string InitialGym(string exerciseId, string preferredGym, string? sessionGym = null)
    {
        var availableGyms = AllExercises.FirstOrDefault(item => item.Id == exerciseId)?.Variants.Select(variant => variant.Gym).ToArray() ?? [];
        if (availableGyms.Contains(preferredGym) || availableGyms.Contains("Toutes")) return preferredGym;
        if (availableGyms.Length > 0) return availableGyms[0];
        return sessionGym is { Length: > 0 } and not "Toutes" ? sessionGym : preferredGym;
    }

    private Dictionary<string, IReadOnlyList<TrainingSet>> CopyDraft(ActiveWorkout active)
    {
        var draft = new Dictionary<string, IReadOnlyList<TrainingSet>>(active.Draft, StringComparer.Ordinal);
        foreach (var exerciseId in active.Session!.Exercises.Select(item => item.ExerciseId))
            NormalizeDraftKey(draft, active, exerciseId);
        return draft;
    }

    private void NormalizeDraftKey(Dictionary<string, IReadOnlyList<TrainingSet>> draft, ActiveWorkout active, string exerciseId)
    {
        if (!draft.Remove(exerciseId, out var sets)) return;
        draft.TryAdd(DraftKey(exerciseId, ResolveGym(active, exerciseId)), sets);
    }

    private IReadOnlyList<TrainingSet> Prefill(string exerciseId, string gym, int count)
    {
        var previous = GetExerciseHistory(exerciseId, gym).FirstOrDefault(entry => entry.Performance.Sets
            .Any(set => !string.IsNullOrWhiteSpace(set.Weight) || !string.IsNullOrWhiteSpace(set.Reps)))?.Performance.Sets ?? [];
        return Enumerable.Range(0, count).Select(index => index < previous.Count ? previous[index] with { Reps = "", Rir = "" } : new TrainingSet()).ToArray();
    }

    private IReadOnlyList<TrainingSet> PrefillReplacement(string exerciseId, string gym, int count)
    {
        var previous = GetPreviousSets(exerciseId, gym);
        return Enumerable.Range(0, count).Select(index => new TrainingSet
        {
            Weight = index < previous.Count && !string.IsNullOrWhiteSpace(previous[index].Weight)
                ? previous[index].Weight : previous.LastOrDefault()?.Weight ?? ""
        }).ToArray();
    }

    private static string DraftKey(string exerciseId, string gym) => $"{exerciseId}@@{gym}";

    private bool IsAvailableInGym(string exerciseId, string gym)
    {
        var exercise = AllExercises.FirstOrDefault(exercise => exercise.Id == exerciseId);
        return exercise is not null && (exercise.Variants.Count == 0 || exercise.Variants
            .Any(variant => variant.Gym == "Toutes" || NormalizeGym(variant.Gym) == NormalizeGym(gym)));
    }
}
