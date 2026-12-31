using Performance.Application.Common.Functional;
using Performance.Application.Programs.Authoring;
using Performance.Domain.Programs;

namespace Performance.Application.Sessions.Favorites.FavoriteHistorySession;

/// <summary>Marks a session built from the history as favorite, saving it in "Mes séances" when it is not there yet.</summary>
public sealed record FavoriteHistorySessionRequest(WorkoutSession Session);

public static class FavoriteHistorySessionHandler
{
    public static readonly Error InvalidSession = new("InvalidProgramSession");

    public static Result<PerformanceData> Handle(PerformanceData data, ITrainingCatalog catalog, FavoriteHistorySessionRequest request)
    {
        var session = request.Session;
        if (!ProgramAuthoringRules.ValidSessionStructure(session) || string.IsNullOrWhiteSpace(session.Id)) return InvalidSession;
        var favorites = SessionFavoriteRules.Read(data, catalog);
        favorites.Add(session.Id);
        if (SessionLibrary.ExistingSessionIds(data, catalog).Contains(session.Id))
            return data with { Settings = SessionFavoriteRules.WithFavorites(data, favorites) };
        if (MySessions.IsFull(data)) return MySessions.Full;
        var saved = session with { Name = session.Name.Trim(), Focus = session.Focus?.Trim() };
        return data with { Programs = MySessions.WithSessionAppended(data, saved), Settings = SessionFavoriteRules.WithFavorites(data, favorites) };
    }
}
