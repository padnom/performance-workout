using Performance.Domain.History;
using Performance.Domain.Programs;

namespace Performance.App.Features.History.State;

public enum FavoriteChange
{
    /// <summary>The card's session could not be starred, so a copy was saved in "Mes séances" as a favorite.</summary>
    SavedCopy,
    Added,
    Removed,
}

/// <summary>Outcome of a favorite toggle: a change, or an application error code.</summary>
public sealed record FavoriteOutcome(FavoriteChange? Change, string? Error = null);

/// <summary>Reads and changes the history through the application layer.</summary>
public interface IHistoryGateway
{
    Task<HistoryView> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>The session a log replays or exports. Throws <see cref="FormatException"/> when the log can't become one.</summary>
    WorkoutSession BuildSession(TrainingSessionLog log, string name);

    Task<FavoriteOutcome> ToggleFavoriteAsync(HistoryEntry entry, string exportName, CancellationToken cancellationToken = default);
}
