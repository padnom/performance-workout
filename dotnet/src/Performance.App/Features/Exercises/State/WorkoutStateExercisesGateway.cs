using Performance.App.Features.Workouts;
using Performance.Application;
using Performance.Domain.Exercises;

namespace Performance.App.Features.Exercises.State;

/// <summary><see cref="IExercisesGateway"/> over <see cref="WorkoutStateService"/>, until the application layer has an Exercises façade.</summary>
public sealed class WorkoutStateExercisesGateway(WorkoutStateService service) : IExercisesGateway
{
    public async Task<ExercisesView> LoadAsync(CancellationToken cancellationToken = default)
    {
        await service.InitializeAsync(cancellationToken);
        var catalog = service.Exercises.GroupBy(exercise => WorkoutUi.NormalizeName(exercise.Name))
            .Select(group => group.First()).OrderBy(exercise => exercise.Name).ToArray();
        return new ExercisesView(catalog, service.CurrentGym);
    }

    public async Task<string?> SaveAsync(Exercise exercise, CancellationToken cancellationToken = default)
    {
        var result = await service.SaveExerciseAsync(exercise, cancellationToken);
        return result.IsSuccess ? null : result.Error ?? "";  // "" = failed without a code
    }
}
