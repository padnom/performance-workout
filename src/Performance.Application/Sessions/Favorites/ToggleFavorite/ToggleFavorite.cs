using Performance.Application.Common.Functional;

namespace Performance.Application.Sessions.Favorites.ToggleFavorite;

public sealed record ToggleFavoriteRequest(string SessionId);

public static class ToggleFavoriteHandler
{
    public static Result<PerformanceData> Handle(PerformanceData data, ITrainingCatalog catalog, ToggleFavoriteRequest request)
    {
        if (!SessionLibrary.ExistingSessionIds(data, catalog).Contains(request.SessionId)) return Errors.UnknownSession;
        var favorites = SessionFavoriteRules.Read(data, catalog);
        if (!favorites.Remove(request.SessionId)) favorites.Add(request.SessionId);
        return data with { Settings = SessionFavoriteRules.WithFavorites(data, favorites) };
    }
}
