using System.Globalization;
using Performance.Application.Common.Functional;
using Performance.Domain.Exercises;
using Performance.Domain.History;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using static Performance.Application.Programs.Authoring.ProgramAuthoringRules;

namespace Performance.Application.Workouts;

// The rest timer between sets.
public sealed partial class WorkoutRules
{
    public Result<PerformanceData> SetRestDuration(string exerciseId, int seconds)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        if (!active.Session.Exercises.Any(item => item.ExerciseId == exerciseId)) return Fail("UnknownExercise");
        if (seconds is < 15 or > 600) return Fail("InvalidRestDuration");
        var durations = new Dictionary<string, int>(active.RestDurations, StringComparer.Ordinal) { [exerciseId] = seconds };
        return (Data with { ActiveWorkout = active with { RestDurations = durations } });
    }

    public Result<PerformanceData> StartRest(string exerciseId)
    {
        var active = Data.ActiveWorkout;
        if (active?.Session is null) return Fail("NoActiveWorkout");
        if (!active.Session.Exercises.Any(item => item.ExerciseId == exerciseId)) return Fail("UnknownExercise");
        return (Data with { ActiveWorkout = WithStartedRest(active, exerciseId) });
    }

    private ActiveWorkout WithStartedRest(ActiveWorkout active, string exerciseId) => active with
    {
        RestExerciseId = exerciseId,
        RestEnd = timeProvider.GetUtcNow().AddSeconds(GetRestSeconds(exerciseId))
    };

    public Result<PerformanceData> ExtendRest()
    {
        var active = Data.ActiveWorkout;
        if (active?.RestEnd is not { } deadline || deadline <= timeProvider.GetUtcNow()) return Fail("NoActiveRest");
        if (deadline > DateTimeOffset.MaxValue.AddSeconds(-30)) return Fail("InvalidRestDuration");
        return (Data with { ActiveWorkout = active with { RestEnd = deadline.AddSeconds(30) } });
    }

    /// <summary>Clears the rest only if <paramref name="expectedDeadline"/> is still the one shown and it is over.</summary>
    public Result<PerformanceData> CompleteRest(DateTimeOffset expectedDeadline) =>
        Data.ActiveWorkout?.RestEnd == expectedDeadline && expectedDeadline <= timeProvider.GetUtcNow()
            ? ClearRest(true) : Fail("StaleRest");

    public Result<PerformanceData> ClearRest(bool onlyExpired)
    {
        var active = Data.ActiveWorkout;
        if (active?.RestEnd is not { } deadline) return (Data);
        if (onlyExpired && deadline > timeProvider.GetUtcNow()) return (Data);
        return (Data with { ActiveWorkout = active with { RestEnd = null, RestExerciseId = null } });
    }
}
