using Performance.Application.Common.Functional;
using Performance.Domain.Exercises;

namespace Performance.Application.Exercises.SaveExercise;

/// <summary>Saves an exercise definition of the user (created or edited outside a workout).</summary>
public sealed record SaveExerciseRequest(Exercise Exercise);

public static class SaveExerciseHandler
{
    public static readonly Error InvalidExercise = new("InvalidExercise");

    public static Result<PerformanceData> Handle(PerformanceData data, SaveExerciseRequest request)
    {
        var exercise = request.Exercise;
        if (string.IsNullOrWhiteSpace(exercise.Name) || exercise.Sets < 1 || exercise.Sets > 20) return InvalidExercise;
        var saved = exercise with { Id = string.IsNullOrWhiteSpace(exercise.Id) ? Guid.NewGuid().ToString("N") : exercise.Id, IsCustom = true };
        return data with { Exercises = data.Exercises.Where(item => item.Id != saved.Id).Append(saved).ToArray() };
    }
}
