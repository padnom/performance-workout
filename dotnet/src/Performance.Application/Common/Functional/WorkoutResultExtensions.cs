namespace Performance.Application.Common.Functional;

/// <summary>Bridges <see cref="Result{T}"/> to the <see cref="WorkoutResult"/> the UI reads today.</summary>
public static class WorkoutResultExtensions
{
    public static WorkoutResult ToWorkoutResult<T>(this Result<T> result) =>
        result.Match(_ => WorkoutResult.Success(), error => WorkoutResult.Failure(error.Code));
}
