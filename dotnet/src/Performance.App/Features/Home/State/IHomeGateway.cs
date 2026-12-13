using Performance.Domain.Programs;

namespace Performance.App.Features.Home.State;

/// <summary>What the home page and the start dialog need from the application (adapter over the clients).</summary>
public interface IHomeGateway
{
    Task<HomeView> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>The gym the dialog opens on, or null when a workout is already active (nothing to start).</summary>
    Task<string?> OpeningGymAsync(WorkoutSession session, bool preferPlanGym, CancellationToken cancellationToken = default);

    SessionStartView Read(WorkoutSession session, string gym);

    /// <summary>Runs a dialog command: null when it worked, otherwise the error code ("" for an unknown error).</summary>
    Task<string?> ExecuteAsync(SessionStartCommand command, WorkoutSession session, string gym, CancellationToken cancellationToken = default);

    /// <summary>Shares the session as it starts in <paramref name="gym"/>; returns the message to show.</summary>
    Task<string> ShareAsync(WorkoutSession session, string gym, bool asText);
}
