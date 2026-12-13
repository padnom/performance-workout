using System.Globalization;
using Performance.Application.Common.Functional;
using Performance.Domain.Exercises;
using Performance.Domain.History;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using static Performance.Application.Programs.Authoring.ProgramAuthoringRules;

namespace Performance.Application.Workouts;

// Starting, finishing and the gym of the active workout.
public sealed partial class WorkoutRules
{
    public Result<PerformanceData> Start(WorkoutSession session, string gym)
    {
        if (Data.ActiveWorkout is not null) return Fail("ActiveWorkoutExists");
        if (string.IsNullOrWhiteSpace(gym)) return Fail("InvalidGym");
        session = ResolveSessionForGym(session, gym);
        if (IsRecommendedSession(session.Id)) gym = NormalizeGym(gym);
        if (IsRecommendedSession(session.Id) && session.Exercises.Concat(session.OptionalExercises ?? [])
            .Any(item => !IsAvailableInGym(item.ExerciseId, gym))) return Fail("IncompatibleGym");
        if (session.Exercises.Any(item => !AllExercises.Any(exercise => exercise.Id == item.ExerciseId))) return Fail("UnknownExercise");
        if (session.Exercises.Select(item => item.ExerciseId).Distinct(StringComparer.Ordinal).Count() != session.Exercises.Count)
            return Fail("DuplicateExercise");
        var gyms = session.Exercises.ToDictionary(item => item.ExerciseId, item => InitialGym(item.ExerciseId, gym, item.Gym), StringComparer.Ordinal);
        var draft = session.Exercises.ToDictionary(item => DraftKey(item.ExerciseId, gyms[item.ExerciseId]),
            item => Prefill(item.ExerciseId, gyms[item.ExerciseId], SetCount(session, item.ExerciseId)), StringComparer.Ordinal);
        var active = new ActiveWorkout { Session = session, StartedAt = timeProvider.GetUtcNow(), DefaultGym = gym, ExerciseGyms = gyms, Draft = draft };
        return (Data with { ActiveWorkout = active });
    }

    public Result<PerformanceData> Cancel() =>
        Data.ActiveWorkout is null ? Fail("NoActiveWorkout") : Data with { ActiveWorkout = null };

    public Result<PerformanceData> Finish()
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        var draft = CopyDraft(active);
        if (draft.Values.SelectMany(sets => sets).Any(set => !IsValidSet(set))) return Fail("InvalidSet");
        var performances = active.Session.Exercises.SelectMany(item => BuildPerformances(item.ExerciseId, draft)).ToArray();
        if (performances.Length == 0) return Fail("EmptyWorkout");
        var now = timeProvider.GetUtcNow();
        var elapsed = active.StartedAt == DateTimeOffset.MinValue ? 0 : Math.Max(0, (now - active.StartedAt).TotalMinutes);
        var log = new TrainingSessionLog { Id = Guid.NewGuid().ToString("N"), Date = now, SessionId = active.Session.Id, Name = active.Session.Name,
            DurationMinutes = (int)Math.Min(int.MaxValue, elapsed), Exercises = performances };
        return (Data with { History = Data.History.Append(log).ToArray(), ActiveWorkout = null });
    }

    private static IEnumerable<ExercisePerformance> BuildPerformances(string exerciseId,
        IReadOnlyDictionary<string, IReadOnlyList<TrainingSet>> draft)
    {
        var prefix = $"{exerciseId}@@";
        return draft.Where(entry => entry.Key.StartsWith(prefix, StringComparison.Ordinal))
            .Select(entry => new ExercisePerformance
            {
                ExerciseId = exerciseId,
                Gym = entry.Key[prefix.Length..],
                Sets = entry.Value.Where(IsCompletedSet).ToArray()
            })
            .Where(performance => performance.Sets.Count > 0);
    }

    private static readonly string[] RecommendedRoles = ["push", "pull", "legs", "upper"];

    public WorkoutProgram? GetRecommendedProgram(string gym) => catalog.Programs
        .FirstOrDefault(program => program.Id == RecommendedProgramId(gym));

    /// <summary>Only the built-in gym sessions have equivalents. Custom and legacy sessions keep their identity.</summary>
    public WorkoutSession ResolveSessionForGym(WorkoutSession session, string gym)
    {
        var role = RecommendedRoles.FirstOrDefault(role => session.Id == $"one-air-{role}" || session.Id == $"basic-fit-{role}");
        var mapped = role is null ? null : GetRecommendedProgram(gym)?.Sessions
            .FirstOrDefault(candidate => candidate.Id.EndsWith($"-{role}", StringComparison.Ordinal));
        return mapped is null || mapped.Id == session.Id ? session : mapped;
    }

    public Result<PerformanceData> SetActiveWorkoutGym(string gym)
    {
        if (Data.ActiveWorkout?.Session is not { } session) return Fail("NoActiveWorkout");
        if (string.IsNullOrWhiteSpace(gym)) return Fail("InvalidGym");
        var active = Data.ActiveWorkout;
        var gyms = session.Exercises.ToDictionary(item => item.ExerciseId,
            item => ResolveGym(active, item.ExerciseId), StringComparer.Ordinal);
        return (Data with { ActiveWorkout = active with { DefaultGym = gym, ExerciseGyms = gyms, Draft = CopyDraft(active) } });
    }

    private static bool IsRecommendedSession(string id) => RecommendedRoles.Any(role =>
        id == $"one-air-{role}" || id == $"basic-fit-{role}");

    private static string? RecommendedProgramId(string gym) => NormalizeGym(gym) switch
    {
        "One Air" => "gym-one-air",
        "Basic-Fit" => "gym-basic-fit",
        _ => null
    };

    private static string NormalizeGym(string gym) => gym.Trim() == "Basic Fit" ? "Basic-Fit" : gym.Trim();
}
