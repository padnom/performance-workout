using Performance.Application.Common.Functional;
using Performance.Application.Exercises.SaveExercise;
using Performance.Domain.Exercises;

namespace Performance.Application.Exercises;

/// <summary>Entry point of the exercises feature.</summary>
public interface IExercisesClient
{
    /// <summary>Built-in and stored exercises, hidden ones included.</summary>
    IReadOnlyList<Exercise> All { get; }

    /// <summary>The exercises the library shows (hidden ones left out).</summary>
    IReadOnlyList<Exercise> Visible { get; }

    Task<Result<Unit>> SaveAsync(SaveExerciseRequest request, CancellationToken cancellationToken = default);
}
