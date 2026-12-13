namespace Performance.App.Features.History.State;

public sealed record HistoryOpened;
public sealed record HistoryGymChanged(string Gym);
public sealed record HistoryLoaded(int Request, HistoryView View);
public sealed record HistoryLoadFailed(int Request);

/// <param name="ExportName">Name given to the "Mes séances" copy when the card's session can't be starred itself.</param>
public sealed record HistoryFavoriteToggled(string LogId, string ExportName)
{
    /// <summary>Identifies this tap: only the tap that made the card busy runs (a quick double tap toggles once).</summary>
    public Guid Operation { get; init; } = Guid.NewGuid();
}

/// <summary>A card action (favorite, share, replay) started: buttons wait and the card's message clears.</summary>
public sealed record HistoryActionStarted(string LogId)
{
    /// <summary>Identifies this start: the caller goes on only if the state's operation is this one.</summary>
    public Guid Operation { get; init; } = Guid.NewGuid();
}

/// <summary>A card action ended with a message for that card (empty for none).</summary>
public sealed record HistoryActionCompleted(string LogId, string Message);
