using Performance.Domain.Programs;

namespace Performance.App.Features.Home.State;

public sealed record HomeOpened;
public sealed record HomeLoaded(int Request, HomeView View);
public sealed record HomeLoadFailed(int Request);

/// <summary>A page asks to start (or preview) a session. Ignored while a workout is active.</summary>
/// <param name="ConfirmOnly">Skip the preview and ask only for the start confirmation.</param>
/// <param name="PreferPlanGym">Use the gym the session's exercises name, when they all name the same one.</param>
public sealed record SessionStartRequested(WorkoutSession Session, bool ConfirmOnly = false, bool PreferPlanGym = false);
/// <summary>The dialog opens on <paramref name="Session"/> in <paramref name="Gym"/>.</summary>
public sealed record SessionStartOpened(WorkoutSession Session, bool Preview, string Gym, SessionStartView View);
public sealed record SessionStartGymChanged(string Gym);
public sealed record SessionStartViewLoaded(int Request, SessionStartView View);
public sealed record SessionStartPreviewDone;
public sealed record SessionStartClosed;
public sealed record SessionStartMessageCleared;

/// <summary>A command from the dialog; one runs at a time, a second tap is ignored.</summary>
public abstract record SessionStartCommand
{
    public Guid Operation { get; init; } = Guid.NewGuid();
}

public sealed record SessionStartConfirmed : SessionStartCommand;
public sealed record SessionStartFavoriteToggled : SessionStartCommand;
public sealed record SessionStartRenamed(string Name) : SessionStartCommand;
public sealed record SessionStartCategoryToggled(string CategoryId) : SessionStartCommand;
public sealed record SessionStartCategoryCreated(string Name) : SessionStartCommand;
public sealed record SessionStartShared(bool AsText) : SessionStartCommand;

/// <summary>A command ended. <paramref name="View"/> is the dialog right after it, when it is still open.</summary>
public sealed record SessionStartCommandCompleted(Guid Operation, SessionStartStep Step, bool Success, string Message,
    SessionStartView? View = null, string? RenamedTo = null);
