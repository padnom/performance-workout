using Performance.Application.Common.Functional;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Favorites;
using Performance.Application.Sessions.Favorites.FavoriteHistorySession;
using Performance.Application.Sessions.Favorites.ToggleFavorite;
using Performance.Domain.Programs;

namespace Performance.Application;

/// <summary>Bridge kept while the UI moves to <see cref="ISessionsClient"/>.</summary>
public sealed partial class WorkoutStateService
{
    private SessionsClient SessionsFeature => _sessions ??= new SessionsClient(_store, catalog);

    /// <summary>Id under which a free workout from the history is saved in "Mes séances".</summary>
    public static string HistorySessionId(string logId) => SessionFavoriteRules.HistorySessionId(logId);

    public IReadOnlySet<string> FavoriteSessionIds => SessionsFeature.FavoriteSessionIds;

    public bool IsSessionFavorite(string sessionId) => SessionsFeature.IsFavorite(sessionId);

    /// <summary>Whether a session can be a favorite: it exists and the library shows it (not the week plan, not a family's base session).</summary>
    public bool CanFavoriteSession(string sessionId) => SessionsFeature.CanFavorite(sessionId);

    public async Task<WorkoutResult> ToggleSessionFavoriteAsync(string sessionId, CancellationToken cancellationToken = default) =>
        (await SessionsFeature.ToggleFavoriteAsync(new ToggleFavoriteRequest(sessionId), cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> FavoriteHistorySessionAsync(WorkoutSession session, CancellationToken cancellationToken = default) =>
        (await SessionsFeature.FavoriteHistorySessionAsync(new FavoriteHistorySessionRequest(session), cancellationToken)).ToWorkoutResult();
}
