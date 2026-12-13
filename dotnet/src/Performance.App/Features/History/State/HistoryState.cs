using Performance.App.Shared.Store;
using Performance.Domain.History;

namespace Performance.App.Features.History.State;

/// <summary>One finished workout as the history shows it.</summary>
/// <param name="SessionName">Raw name: the log's own, else its planned session's, else "Séance libre" / "Séance".</param>
/// <param name="FavoriteTarget">The session the star toggles: the one it was done from, or its "Mes séances" copy.</param>
public sealed record HistoryEntry(TrainingSessionLog Log, string SessionName, string FavoriteTarget, bool IsFavorite);

/// <summary>The history read from the application layer, newest first.</summary>
public sealed record HistoryView(
    IReadOnlyList<HistoryEntry> Entries,
    IReadOnlyDictionary<string, string> ExerciseNames,
    bool HasActiveWorkout);

/// <summary>A message shown under one history card.</summary>
public sealed record HistoryNotice(string LogId, string Text);

/// <param name="Gym">Gym filter of the History page ("" for all).</param>
/// <param name="BusyLogId">Card whose favorite or share action is running; every card's buttons wait for it.</param>
/// <param name="Operation">The running card action, so a second tap before the re-render is ignored.</param>
public sealed record HistoryState(LoadStatus Status, string Gym, HistoryView? View, int Request, string? BusyLogId, HistoryNotice? Notice,
    Guid? Operation = null)
{
    public static readonly HistoryState Initial = new(LoadStatus.Idle, "", null, 0, null, null);
    public bool IsBusy => BusyLogId is not null;
}
