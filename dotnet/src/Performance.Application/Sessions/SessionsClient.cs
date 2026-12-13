using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Sessions.CreateSession;
using Performance.Application.Sessions.Favorites;
using Performance.Application.Sessions.Favorites.FavoriteHistorySession;
using Performance.Application.Sessions.Favorites.ToggleFavorite;
using Performance.Application.Sessions.ImportSession;
using Performance.Application.Sessions.RenameSession;

namespace Performance.Application.Sessions;

public sealed class SessionsClient(IPerformanceStore store, ITrainingCatalog catalog) : ISessionsClient
{
    public IReadOnlySet<string> FavoriteSessionIds => SessionFavoriteRules.Read(store.Data, catalog);
    public bool IsFavorite(string sessionId) => SessionFavoriteRules.Read(store.Data, catalog).Contains(sessionId);
    public bool CanFavorite(string sessionId) => SessionLibrary.ExistingSessionIds(store.Data, catalog).Contains(sessionId);
    public bool CanRename(string sessionId) => RenameSessionHandler.CanRename(store.Data, sessionId);

    public Task<Result<Unit>> ToggleFavoriteAsync(ToggleFavoriteRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => ToggleFavoriteHandler.Handle(data, catalog, request), cancellationToken);

    public Task<Result<Unit>> FavoriteHistorySessionAsync(FavoriteHistorySessionRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => FavoriteHistorySessionHandler.Handle(data, catalog, request), cancellationToken);

    public Task<Result<Unit>> CreateAsync(CreateSessionRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => CreateSessionHandler.Handle(data, catalog, request), cancellationToken);

    public Task<Result<Unit>> ImportAsync(ImportSessionRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => ImportSessionHandler.Handle(data, catalog, request), cancellationToken);

    public Task<Result<Unit>> RenameAsync(RenameSessionRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => RenameSessionHandler.Handle(data, request), cancellationToken);
}
