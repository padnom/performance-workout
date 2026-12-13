using Performance.App.UnitTests.Setup;
using JetBrains.Annotations;
using Performance.App.Features.History.State;
using Performance.App.Shared.Data;
using Performance.App.Shared.Store;
using Performance.Domain.History;
using Performance.Domain.Programs;
using Shouldly;
using Xunit;

namespace Performance.App.UnitTests.Features.History.State;

[TestSubject(typeof(HistoryReducers))]
public sealed class HistoryStateTests
{
    private static TrainingSessionLog Log(string id, params string[] gyms) => new()
    {
        Id = id, SessionId = "s-" + id, Date = DateTimeOffset.Parse("2026-10-02T10:00:00Z"),
        Exercises = gyms.Select(gym => new ExercisePerformance { ExerciseId = "bench", Gym = gym }).ToArray(),
    };

    private static HistoryView View(params TrainingSessionLog[] logs) =>
        new(logs.Select(log => new HistoryEntry(log, "Push", log.SessionId, false)).ToArray(),
            new Dictionary<string, string> { ["bench"] = "Développé couché" }, false);

    private static HistoryState Reduce(HistoryState state, params object[] actions) =>
        actions.Aggregate(state, (current, action) => HistoryReducers.Create().Reduce(current, action));

    [Fact]
    public void Loaded_FromAnOlderRequestIsIgnored()
    {
        var state = Reduce(HistoryState.Initial, new HistoryOpened());
        var first = state.Request;
        state = Reduce(state, new PerformanceDataChanged());

        Reduce(state, new HistoryLoaded(first, View())).ShouldBeSameAs(state);
        Reduce(state, new HistoryLoaded(state.Request, View())).Status.ShouldBe(LoadStatus.Loaded);
    }

    [Fact]
    public void SavedDataBeforeAnyListOpenedDoesNothing() =>
        Reduce(HistoryState.Initial, new PerformanceDataChanged()).ShouldBeSameAs(HistoryState.Initial);

    [Fact]
    public void CardActions_AreOneAtATimeAndLeaveTheirMessage()
    {
        var state = Reduce(HistoryState.Initial, new HistoryActionCompleted("a", "old"), new HistoryFavoriteToggled("a", "Push"));
        state.BusyLogId.ShouldBe("a");
        state.Notice.ShouldBeNull();

        Reduce(state, new HistoryActionStarted("b")).ShouldBeSameAs(state);

        var done = Reduce(state, new HistoryActionCompleted("a", "Ajoutée"));
        done.IsBusy.ShouldBeFalse();
        done.Notice.ShouldBe(new HistoryNotice("a", "Ajoutée"));
    }

    [Fact]
    public void Selectors_FilterByGymAndLimit()
    {
        var view = View(Log("1", "One Air"), Log("2", "Basic-Fit", "One Air"), Log("3", "Basic-Fit"));

        HistorySelectors.Entries(view, "", null).Count.ShouldBe(3);
        HistorySelectors.Entries(view, "Basic-Fit", null).Select(entry => entry.Log.Id).ShouldBe(["2", "3"]);
        HistorySelectors.Entries(view, "", 2).Select(entry => entry.Log.Id).ShouldBe(["1", "2"]);
        HistorySelectors.Performances(Log("x", "One Air", "Basic-Fit"), "Basic-Fit").Count.ShouldBe(1);
        HistorySelectors.ExerciseName(view, "unknown").ShouldBe("");
    }

    private sealed class FakeGateway : IHistoryGateway
    {
        public HistoryView View { get; set; } = HistoryStateTests.View(Log("a", "One Air"));
        public FavoriteOutcome Outcome { get; set; } = new(FavoriteChange.Added);
        public TaskCompletionSource<FavoriteOutcome>? Pending { get; set; }
        public List<string> Toggled { get; } = [];
        public int Loads { get; private set; }

        public Task<HistoryView> LoadAsync(CancellationToken cancellationToken = default) { Loads++; return Task.FromResult(View); }
        public WorkoutSession BuildSession(TrainingSessionLog log, string name) => new() { Id = log.SessionId, Name = name };
        public Task<FavoriteOutcome> ToggleFavoriteAsync(HistoryEntry entry, string exportName, CancellationToken cancellationToken = default)
        {
            Toggled.Add($"{entry.FavoriteTarget}:{exportName}");
            return Pending?.Task ?? Task.FromResult(Outcome);
        }
    }

    private static (AppStore Store, FakeGateway Gateway) CreateStore()
    {
        var gateway = new FakeGateway();
        return (new AppStore().AddHistory(new Services(gateway)), gateway);
    }

    private sealed class Services(IHistoryGateway gateway) : IServiceProvider
    {
        public object? GetService(Type serviceType) => serviceType == typeof(IHistoryGateway) ? gateway : null;
    }

    [Fact]
    public void Effects_LoadOnOpenAndReloadOnSave()
    {
        var (store, gateway) = CreateStore();

        store.Dispatch(new PerformanceDataChanged());
        gateway.Loads.ShouldBe(0);
        store.Dispatch(new HistoryOpened());
        store.Dispatch(new PerformanceDataChanged());

        gateway.Loads.ShouldBe(2);
        store.Get<HistoryState>().Value.View.ShouldBeSameAs(gateway.View);
    }

    [Theory]
    [InlineData(FavoriteChange.SavedCopy, "SessionHistory.FavoriteSaved")]
    [InlineData(FavoriteChange.Removed, "SessionHistory.FavoriteRemoved")]
    public void FavoriteEffect_TogglesTheCardTargetAndReportsTheChange(FavoriteChange change, string messageKey)
    {
        var (store, gateway) = CreateStore();
        gateway.Outcome = new(change);
        store.Dispatch(new HistoryOpened());

        store.Dispatch(new HistoryFavoriteToggled("a", "Push · 02/10"));

        gateway.Toggled.ShouldBe(["s-a:Push · 02/10"]);
        var state = store.Get<HistoryState>().Value;
        state.IsBusy.ShouldBeFalse();
        state.Notice!.LogId.ShouldBe("a");
        state.Notice.Text.ShouldBe(App.Resources.Text.T(messageKey));
    }

    [Fact]
    public void FavoriteEffect_UnknownCardEndsWithAnErrorMessage()
    {
        var (store, gateway) = CreateStore();
        store.Dispatch(new HistoryOpened());

        store.Dispatch(new HistoryFavoriteToggled("missing", "x"));

        gateway.Toggled.ShouldBeEmpty();
        store.Get<HistoryState>().Value.Notice!.Text.ShouldNotBeNullOrEmpty();
        store.Get<HistoryState>().Value.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task FavoriteEffect_ADoubleTapOnTheSameStarTogglesOnce()
    {
        var (store, gateway) = CreateStore();
        store.Dispatch(new HistoryOpened());
        gateway.Pending = new();

        store.Dispatch(new HistoryFavoriteToggled("a", "Push"));
        store.Dispatch(new HistoryFavoriteToggled("a", "Push"));
        gateway.Pending.SetResult(new(FavoriteChange.Added));

        await Eventually.Until(() => store.Get<HistoryState>().Value.Operation is null);
        gateway.Toggled.Count.ShouldBe(1);
    }

    [Fact]
    public void CardActionStart_OnlyTheAcceptedStartOwnsTheOperation()
    {
        var first = new HistoryActionStarted("a");
        var state = Reduce(HistoryState.Initial, first, new HistoryActionStarted("a"));

        state.Operation.ShouldBe(first.Operation);
        Reduce(state, new HistoryActionCompleted("a", "")).Operation.ShouldBeNull();
    }
}
