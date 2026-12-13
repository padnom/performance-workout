using Performance.Application.Common.Functional;
using Performance.Application.Exercises;
using Performance.Application.Exercises.SaveExercise;
using Performance.Application.History;
using Performance.Application.Settings;
using Performance.Domain.Exercises;
using Performance.Domain.Workouts;

namespace Performance.Application;

/// <summary>Bridge kept while the UI moves to <see cref="ISettingsClient"/>, <see cref="IExercisesClient"/> and <see cref="IHistoryClient"/>.</summary>
public sealed partial class WorkoutStateService
{
    private SettingsClient SettingsFeature => _settings ??= new SettingsClient(_store);
    private ExercisesClient ExercisesFeature => _exercises ??= new ExercisesClient(_store, catalog);
    private HistoryClient HistoryFeature => _history ??= new HistoryClient(_store, catalog);

    public string CurrentGym => SettingsFeature.CurrentGym;
    public bool RestNotificationsEnabled => SettingsFeature.RestNotificationsEnabled;
    public string? ReleaseNotesSeenVersion => SettingsFeature.ReleaseNotesSeenVersion;

    public async Task<WorkoutResult> SetGymAsync(string gym, CancellationToken cancellationToken = default) =>
        (await SettingsFeature.SetGymAsync(gym, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> SetRestNotificationsEnabledAsync(bool enabled, CancellationToken cancellationToken = default) =>
        (await SettingsFeature.SetRestNotificationsAsync(enabled, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> MarkReleaseNotesSeenAsync(string version, CancellationToken cancellationToken = default) =>
        (await SettingsFeature.MarkReleaseNotesSeenAsync(version, cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> SaveExerciseAsync(Exercise exercise, CancellationToken cancellationToken = default) =>
        (await ExercisesFeature.SaveAsync(new SaveExerciseRequest(exercise), cancellationToken)).ToWorkoutResult();

    public IReadOnlyList<ExerciseHistoryEntry> GetExerciseHistory(string exerciseId, string? gym = null) =>
        HistoryFeature.GetExerciseHistory(exerciseId, gym);

    public IReadOnlyList<TrainingSet> GetPreviousSets(string exerciseId, string gym) => HistoryFeature.GetPreviousSets(exerciseId, gym);

    public decimal? GetExerciseRecord(string exerciseId, string gym) => HistoryFeature.GetExerciseRecord(exerciseId, gym);
}
