using System.Collections.Immutable;
using Performance.App.Features.Workouts.Rest;
using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises;
using Performance.Application.History;
using Performance.Application.Settings;
using Performance.Application.Workouts;

namespace Performance.App.Features.Workouts.State;

/// <summary><see cref="IWorkoutsGateway"/> over the application's workouts, exercises, history and settings clients.</summary>
public sealed class WorkoutsClientGateway(IPerformanceStore data, IWorkoutsClient workouts, IExercisesClient exercises,
    IHistoryClient history, ISettingsClient settings, IServiceProvider services) : IWorkoutsGateway
{
    public async Task<WorkoutView> LoadAsync(CancellationToken cancellationToken = default)
    {
        // Skips the store lock once loaded: a refresh runs inside a mutation that still holds it.
        if (!data.IsInitialized) await data.InitializeAsync(cancellationToken);
        return Snapshot();
    }

    public WorkoutView Snapshot()
    {
        var active = workouts.Active;
        var cards = ImmutableDictionary.CreateBuilder<string, WorkoutCardView>();
        foreach (var plan in active?.Session?.Exercises ?? [])
        {
            if (cards.ContainsKey(plan.ExerciseId)) continue;
            var gym = workouts.GetExerciseGym(plan.ExerciseId);
            cards[plan.ExerciseId] = new WorkoutCardView(gym, workouts.GetSets(plan.ExerciseId),
                history.GetPreviousSets(plan.ExerciseId, gym), history.GetExerciseHistory(plan.ExerciseId, gym),
                workouts.GetRestSeconds(plan.ExerciseId), history.GetExerciseRecord(plan.ExerciseId, gym) ?? 0);
        }
        return new WorkoutView(active, exercises.All, exercises.Visible, cards.ToImmutable(), settings.CurrentGym, settings.RestNotificationsEnabled);
    }

    public async Task<string?> ExecuteAsync(WorkoutCommand command, CancellationToken cancellationToken = default)
    {
        var result = await (command switch
        {
            WorkoutGymChanged gym => workouts.SetActiveWorkoutGymAsync(gym.Gym, cancellationToken),
            WorkoutFinished => workouts.FinishAsync(cancellationToken),
            WorkoutCancelled => workouts.CancelAsync(cancellationToken),
            WorkoutOptionalExercisesAdded => workouts.AddOptionalExercisesAsync(cancellationToken),
            WorkoutExercisePicked { ReplacedId: { } replaced } pick => workouts.ReplaceExerciseAsync(replaced, pick.ExerciseId, cancellationToken),
            WorkoutExercisePicked pick => workouts.AddExerciseAsync(pick.ExerciseId, cancellationToken),
            WorkoutExerciseSaved { Editing: true } save => workouts.UpdateActiveExerciseAsync(save.Exercise, cancellationToken),
            WorkoutExerciseSaved { ReplacedId: { } replaced } save => workouts.CreateAndReplaceExerciseAsync(replaced, save.Exercise, cancellationToken),
            WorkoutExerciseSaved save => workouts.CreateAndAddExerciseAsync(save.Exercise, cancellationToken),
            WorkoutExerciseRemoved remove => workouts.RemoveExerciseAsync(remove.ExerciseId, cancellationToken),
            WorkoutRestExtended or WorkoutCardRestExtended => workouts.ExtendRestAsync(cancellationToken),
            WorkoutRestStopped or WorkoutCardRestStopped => workouts.StopRestAsync(cancellationToken),
            WorkoutSetValueChanged set => workouts.UpdateSetValueAsync(set.ExerciseId, set.Index, set.Field, set.Value, set.Gym, cancellationToken),
            WorkoutSetAdded set => workouts.AddSetAsync(set.ExerciseId, cancellationToken),
            WorkoutSetRemoved set => workouts.RemoveSetAsync(set.ExerciseId, set.Index, cancellationToken),
            WorkoutExerciseMoved move => workouts.MoveExerciseAsync(move.ExerciseId, move.Offset, cancellationToken),
            WorkoutExerciseGymChanged gym => workouts.SetExerciseGymAsync(gym.ExerciseId, gym.Gym, cancellationToken),
            WorkoutRestDurationChanged rest => workouts.SetRestDurationAsync(rest.ExerciseId, rest.Seconds, cancellationToken),
            WorkoutRestStarted rest => workouts.StartRestAsync(rest.ExerciseId, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(command), command.GetType().Name, "Unknown workout command."),
        });
        return ErrorOf(result);
    }

    public async Task<RestCompletion> CompleteRestAsync(DateTimeOffset deadline, CancellationToken cancellationToken = default)
    {
        if (services.GetService(typeof(RestNotificationCoordinator)) is RestNotificationCoordinator coordinator)
        {
            // The coordinator owns the feedback, so a native reminder and the screen never both ring.
            await coordinator.CompleteForegroundAsync(deadline);
            return new RestCompletion(workouts.Active is { RestEnd: null }, null);
        }
        var error = ErrorOf(await workouts.CompleteRestAsync(deadline, cancellationToken));
        if (error is not null) return new RestCompletion(false, error);
        if (workouts.Active?.RestEnd is not null) return new RestCompletion(false, null);
        if (settings.RestNotificationsEnabled && services.GetService(typeof(IWorkoutFeedback)) is IWorkoutFeedback feedback)
            feedback.NotifyRestCompleted();
        return new RestCompletion(true, null);
    }

    private static string? ErrorOf(Result<Unit> result) => result.Match<string?>(_ => null, error => error.Code);
}
