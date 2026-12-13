using Performance.Application.Common.Functional;
using Performance.Application.Sessions.CreateSession;
using Performance.Application.Sessions.Favorites.FavoriteHistorySession;
using Performance.Application.Sessions.Favorites.ToggleFavorite;
using Performance.Application.Sessions.ImportSession;
using Performance.Application.Sessions.RenameSession;

namespace Performance.Application.Sessions;

/// <summary>Entry point of the sessions feature (creation, import, favorites, renaming). Categories have their own client.</summary>
public interface ISessionsClient
{
    IReadOnlySet<string> FavoriteSessionIds { get; }
    bool IsFavorite(string sessionId);

    /// <summary>Whether a session can be a favorite: it exists and the library shows it.</summary>
    bool CanFavorite(string sessionId);

    /// <summary>Whether a session belongs to the user (stored programs, not the week plan) and can be renamed.</summary>
    bool CanRename(string sessionId);

    Task<Result<Unit>> ToggleFavoriteAsync(ToggleFavoriteRequest request, CancellationToken cancellationToken = default);
    Task<Result<Unit>> FavoriteHistorySessionAsync(FavoriteHistorySessionRequest request, CancellationToken cancellationToken = default);
    Task<Result<Unit>> CreateAsync(CreateSessionRequest request, CancellationToken cancellationToken = default);
    Task<Result<Unit>> ImportAsync(ImportSessionRequest request, CancellationToken cancellationToken = default);
    Task<Result<Unit>> RenameAsync(RenameSessionRequest request, CancellationToken cancellationToken = default);
}
