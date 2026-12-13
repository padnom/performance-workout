namespace Performance.App.Features.Workouts.State;

/// <summary>How an expired rest ended: <paramref name="Done"/> once the rest is over, or the error code.</summary>
public sealed record RestCompletion(bool Done, string? Error);

/// <summary>What the workout feature needs from the application (adapter over the clients).</summary>
public interface IWorkoutsGateway
{
    /// <summary>Loads the saved data once, then reads <see cref="Snapshot"/>.</summary>
    Task<WorkoutView> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>The workout as it is now.</summary>
    WorkoutView Snapshot();

    /// <summary>Runs a command: null when it worked, otherwise the error code ("" for an unknown error).</summary>
    Task<string?> ExecuteAsync(WorkoutCommand command, CancellationToken cancellationToken = default);

    /// <summary>Ends the rest that reached <paramref name="deadline"/> on screen, with its feedback when enabled.</summary>
    Task<RestCompletion> CompleteRestAsync(DateTimeOffset deadline, CancellationToken cancellationToken = default);
}
