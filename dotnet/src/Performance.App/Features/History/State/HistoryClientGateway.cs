using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises;
using Performance.Application.Programs;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Favorites;
using Performance.Application.Sessions.Favorites.FavoriteHistorySession;
using Performance.Application.Sessions.Favorites.ToggleFavorite;
using Performance.Application.Sessions.Sharing;
using Performance.Domain.History;
using Performance.Domain.Programs;

namespace Performance.App.Features.History.State;

/// <summary><see cref="IHistoryGateway"/> over the application's sessions, programs and exercises clients.</summary>
public sealed class HistoryClientGateway(IPerformanceStore data, ISessionsClient sessions, IProgramsClient programs,
    IExercisesClient exercises) : IHistoryGateway
{
    public async Task<HistoryView> LoadAsync(CancellationToken cancellationToken = default)
    {
        // Skips the store lock once loaded: a refresh runs inside a mutation that still holds it.
        if (!data.IsInitialized) await data.InitializeAsync(cancellationToken);
        var planned = programs.Programs.SelectMany(program => program.Sessions).ToArray();
        var favorites = sessions.FavoriteSessionIds;
        // Newest first; among equal dates, the last saved first.
        var entries = data.Data.History.Reverse().OrderByDescending(log => log.Date).Select(log =>
        {
            var target = FavoriteTarget(log);
            return new HistoryEntry(log, SessionName(log, planned), target, favorites.Contains(target));
        }).ToArray();
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var exercise in exercises.All) names[exercise.Id] = exercise.Name;
        return new HistoryView(entries, names, data.Data.ActiveWorkout is not null);
    }

    public WorkoutSession BuildSession(TrainingSessionLog log, string name)
    {
        var planned = programs.Programs.SelectMany(program => program.Sessions).FirstOrDefault(session => session.Id == log.SessionId);
        return SessionExport.FromLog(log, planned, name, exercises.All);
    }

    public async Task<FavoriteOutcome> ToggleFavoriteAsync(HistoryEntry entry, string exportName, CancellationToken cancellationToken = default)
    {
        var target = entry.FavoriteTarget;
        if (sessions.CanFavorite(target))
        {
            var toggled = await sessions.ToggleFavoriteAsync(new ToggleFavoriteRequest(target), cancellationToken);
            return toggled.Match(_ => new FavoriteOutcome(sessions.IsFavorite(target) ? FavoriteChange.Added : FavoriteChange.Removed),
                error => new FavoriteOutcome(null, error.Code));
        }

        WorkoutSession session;
        try { session = BuildSession(entry.Log, exportName) with { Id = target }; }
        catch (FormatException) { return new(null, HistoryGatewayErrors.NotExportable); }
        var saved = await sessions.FavoriteHistorySessionAsync(new FavoriteHistorySessionRequest(session), cancellationToken);
        return saved.Match(_ => new FavoriteOutcome(FavoriteChange.SavedCopy), error => new FavoriteOutcome(null, error.Code));
    }

    private string FavoriteTarget(TrainingSessionLog log) =>
        sessions.CanFavorite(log.SessionId) ? log.SessionId : SessionFavoriteRules.HistorySessionId(log.Id);

    private static string SessionName(TrainingSessionLog log, IReadOnlyList<WorkoutSession> planned) =>
        !string.IsNullOrWhiteSpace(log.Name) ? log.Name.Trim()
        : planned.FirstOrDefault(session => session.Id == log.SessionId)?.Name ?? (log.SessionId == "free" ? "Séance libre" : "Séance");
}
