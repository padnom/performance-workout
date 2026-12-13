using Performance.App.Features.Workouts;
using Performance.Application;
using Performance.Application.Progress;

namespace Performance.App.Features.Progress.State;

/// <summary>
/// <see cref="IProgressQueries"/> over <see cref="WorkoutStateService"/>, until the application layer has a Progress façade.
/// Past logs only: a log dated in the future (clock change) is left out everywhere, as before.
/// </summary>
public sealed class WorkoutStateProgressQueries(WorkoutStateService service, TimeProvider clock) : IProgressQueries
{
    public async Task<ProgressView> LoadAsync(ProgressFilter filter, CancellationToken cancellationToken = default)
    {
        await service.InitializeAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var exercises = service.AllExercises;
        var gym = filter.Gym.Length == 0 ? null : filter.Gym;
        var exerciseId = exercises.Any(exercise => exercise.Id == filter.ExerciseId) ? filter.ExerciseId! : exercises.FirstOrDefault()?.Id ?? "";
        var resolved = filter with { ExerciseId = exerciseId, ExerciseGym = filter.ExerciseGym ?? service.CurrentGym };
        var history = service.Data.History;

        var curve = service.GetExerciseHistory(exerciseId, resolved.ExerciseGym)
            .Where(entry => entry.Date <= now && entry.Performance.Sets.Any(WorkoutUi.HasData)).ToArray();
        var curveGyms = WorkoutUi.Gyms.Concat(history.SelectMany(log => log.Exercises).Select(WorkoutUi.Gym))
            .Append(service.CurrentGym).Distinct().ToArray();
        string Name(string id) => exercises.FirstOrDefault(exercise => exercise.Id == id)?.Name ?? id;
        var records = history.Where(log => log.Date <= now).SelectMany(log => log.Exercises)
            .Where(performance => gym is null || WorkoutUi.Gym(performance) == gym)
            .GroupBy(performance => (Name: Name(performance.ExerciseId), Gym: WorkoutUi.Gym(performance)))
            .OrderBy(group => group.Key.Name).ThenBy(group => group.Key.Gym)
            .Select(group => (group.Key, Sets: group.SelectMany(performance => performance.Sets).Where(set => WorkoutUi.Number(set.Reps) > 0).ToArray()))
            .Where(group => group.Sets.Length > 0)
            .Select(group => new ExerciseRecord(group.Key.Name, group.Key.Gym, group.Sets.Max(set => WorkoutUi.Number(set.Weight)), group.Sets.Length))
            .ToArray();

        return new ProgressView(resolved,
            WorkoutProgress.Summarize(history, exercises, service.Programs, now, gym),
            exercises.Select(exercise => new ExerciseOption(exercise.Id, exercise.Name)).ToArray(),
            curveGyms, curve, records);
    }
}
