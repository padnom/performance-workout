using Performance.Application;
using Performance.Application.Sessions.Sharing;
using Performance.Domain.History;
using Performance.Domain.Programs;

namespace Performance.App.Features.History.State;

/// <summary><see cref="IHistoryGateway"/> over <see cref="WorkoutStateService"/>, until the application layer has a History façade.</summary>
public sealed class WorkoutStateHistoryGateway(WorkoutStateService service) : IHistoryGateway
{
    public async Task<HistoryView> LoadAsync(CancellationToken cancellationToken = default)
    {
        await service.InitializeAsync(cancellationToken);
        var sessions = service.Programs.SelectMany(program => program.Sessions).ToArray();
        var favorites = service.FavoriteSessionIds;
        // Newest first; among equal dates, the last saved first.
        var entries = service.Data.History.Reverse().OrderByDescending(log => log.Date).Select(log =>
        {
            var target = FavoriteTarget(log);
            return new HistoryEntry(log, SessionName(log, sessions), target, favorites.Contains(target));
        }).ToArray();
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var exercise in service.AllExercises) names[exercise.Id] = exercise.Name;
        return new HistoryView(entries, names, service.Data.ActiveWorkout is not null);
    }

    public WorkoutSession BuildSession(TrainingSessionLog log, string name)
    {
        var planned = service.Programs.SelectMany(program => program.Sessions).FirstOrDefault(session => session.Id == log.SessionId);
        return SessionExport.FromLog(log, planned, name, service.AllExercises);
    }

    public async Task<FavoriteOutcome> ToggleFavoriteAsync(HistoryEntry entry, string exportName, CancellationToken cancellationToken = default)
    {
        var target = entry.FavoriteTarget;
        if (service.CanFavoriteSession(target))
        {
            var toggled = await service.ToggleSessionFavoriteAsync(target, cancellationToken);
            return toggled.IsSuccess
                ? new(service.IsSessionFavorite(target) ? FavoriteChange.Added : FavoriteChange.Removed)
                : new(null, toggled.Error);
        }

        WorkoutSession session;
        try { session = BuildSession(entry.Log, exportName) with { Id = target }; }
        catch (FormatException) { return new(null, HistoryGatewayErrors.NotExportable); }
        var saved = await service.FavoriteHistorySessionAsync(session, cancellationToken);
        return saved.IsSuccess ? new(FavoriteChange.SavedCopy) : new(null, saved.Error);
    }

    private string FavoriteTarget(TrainingSessionLog log) =>
        service.CanFavoriteSession(log.SessionId) ? log.SessionId : WorkoutStateService.HistorySessionId(log.Id);

    private static string SessionName(TrainingSessionLog log, IReadOnlyList<WorkoutSession> sessions) =>
        !string.IsNullOrWhiteSpace(log.Name) ? log.Name.Trim()
        : sessions.FirstOrDefault(session => session.Id == log.SessionId)?.Name ?? (log.SessionId == "free" ? "Séance libre" : "Séance");
}
