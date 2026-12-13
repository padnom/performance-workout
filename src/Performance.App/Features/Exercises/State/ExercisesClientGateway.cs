using Performance.App.Features.Workouts;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises;
using Performance.Application.Exercises.SaveExercise;
using Performance.Application.Settings;
using Performance.Domain.Exercises;

namespace Performance.App.Features.Exercises.State;

/// <summary><see cref="IExercisesGateway"/> over the application's exercises and settings clients.</summary>
public sealed class ExercisesClientGateway(IPerformanceStore data, IExercisesClient exercises, ISettingsClient settings) : IExercisesGateway
{
    public async Task<ExercisesView> LoadAsync(CancellationToken cancellationToken = default)
    {
        // Skips the store lock once loaded: a refresh runs inside a mutation that still holds it.
        if (!data.IsInitialized) await data.InitializeAsync(cancellationToken);
        var catalog = exercises.Visible.GroupBy(exercise => WorkoutUi.NormalizeName(exercise.Name))
            .Select(group => group.First()).OrderBy(exercise => exercise.Name).ToArray();
        return new ExercisesView(catalog, settings.CurrentGym);
    }

    public async Task<string?> SaveAsync(Exercise exercise, CancellationToken cancellationToken = default) =>
        (await exercises.SaveAsync(new SaveExerciseRequest(exercise), cancellationToken)).Match<string?>(_ => null, error => error.Code);
}
