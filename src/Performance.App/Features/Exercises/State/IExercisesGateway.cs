using Performance.Domain.Exercises;

namespace Performance.App.Features.Exercises.State;

/// <summary>Reads and saves exercises through the application layer.</summary>
public interface IExercisesGateway
{
    Task<ExercisesView> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves a new or edited exercise; returns null on success, else the application error code.</summary>
    Task<string?> SaveAsync(Exercise exercise, CancellationToken cancellationToken = default);
}
