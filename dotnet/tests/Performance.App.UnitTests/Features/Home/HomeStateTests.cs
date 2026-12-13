using System.Collections.Immutable;
using JetBrains.Annotations;
using Performance.App.Features.Home.State;
using Performance.App.Shared.Data;
using Performance.App.Shared.Store;
using Performance.Domain.Programs;
using Shouldly;
using Xunit;
using static Performance.App.Resources.Text;

namespace Performance.App.UnitTests.Features.Home;

[TestSubject(typeof(SessionStartReducers))]
public sealed class HomeStateTests
{
    private static readonly WorkoutSession Legs = new() { Id = "legs", Name = "Jambes" };
    private static readonly SessionStartView View = new(Legs, true, false, true, [], [], ImmutableDictionary<string, string>.Empty);

    private static SessionStartState Reduce(SessionStartState state, params object[] actions) =>
        actions.Aggregate(state, (current, action) => SessionStartReducers.Create().Reduce(current, action));

    private static readonly SessionStartState Open = Reduce(SessionStartState.Closed, new SessionStartOpened(Legs, true, "One Air", View));

    [Fact]
    public void Commands_RunOneAtATime_AndNeedAnOpenDialog()
    {
        Reduce(SessionStartState.Closed, new SessionStartConfirmed()).ShouldBeSameAs(SessionStartState.Closed);
        var favorite = new SessionStartFavoriteToggled();
        var busy = Reduce(Open, favorite, new SessionStartConfirmed(), new SessionStartClosed(), new SessionStartGymChanged("Basic-Fit"));
        busy.Operation.ShouldBe(favorite.Operation);
        busy.Pending.ShouldBe(Legs);
        busy.Gym.ShouldBe("One Air");

        var done = Reduce(busy, new SessionStartCommandCompleted(favorite.Operation, SessionStartStep.FavoriteToggled, true, ""));
        done.IsBusy.ShouldBeFalse();
        done.LastOutcome.ShouldBe(new SessionStartOutcome(favorite.Operation, SessionStartStep.FavoriteToggled, true));
    }

    [Fact]
    public void Completions_CloseOnStartAndRenameThePendingSession()
    {
        var start = new SessionStartConfirmed();
        Reduce(Open, start, new SessionStartCommandCompleted(start.Operation, SessionStartStep.Started, true, "")).Pending.ShouldBeNull();
        Reduce(Open, start, new SessionStartCommandCompleted(start.Operation, SessionStartStep.Started, false, "Erreur")).Pending.ShouldBe(Legs);

        var rename = new SessionStartRenamed("Jambes lourdes");
        Reduce(Open, rename, new SessionStartCommandCompleted(rename.Operation, SessionStartStep.Renamed, true, "ok", View, "Jambes lourdes"))
            .Pending!.Name.ShouldBe("Jambes lourdes");
    }

    [Fact]
    public void GymChange_RereadsTheDialog_DroppingStaleReads()
    {
        var changed = Reduce(Open, new SessionStartGymChanged("Basic-Fit"));
        changed.Gym.ShouldBe("Basic-Fit");
        changed.Request.ShouldBe(Open.Request + 1);
        Reduce(changed, new SessionStartViewLoaded(Open.Request, View with { IsFavorite = true })).View.ShouldBe(View);
        Reduce(SessionStartState.Closed, new PerformanceDataChanged()).ShouldBeSameAs(SessionStartState.Closed);
    }

    [Fact]
    public void Effects_OpenOnTheFittingGym_RunCommands_AndSayWhenRenamed()
    {
        var gateway = new FakeGateway();
        var store = new AppStore().AddHome(new Services(gateway));
        store.Dispatch(new SessionStartRequested(Legs, ConfirmOnly: true));
        var state = store.Get<SessionStartState>().Value;
        state.Pending.ShouldBe(Legs);
        state.Preview.ShouldBeFalse();
        state.Gym.ShouldBe("Basic-Fit");

        store.Dispatch(new SessionStartRenamed(" Jambes 2 "));
        store.Dispatch(new SessionStartFavoriteToggled());
        gateway.Calls.ShouldBe(["SessionStartRenamed:Basic-Fit", "SessionStartFavoriteToggled:Basic-Fit"]);
        store.Get<SessionStartState>().Value.Message.ShouldBe("");
        store.Get<SessionStartState>().Value.Pending!.Name.ShouldBe("Jambes 2");

        gateway.Error = "";
        store.Dispatch(new SessionStartConfirmed());
        store.Get<SessionStartState>().Value.Message.ShouldBe(Performance.App.Features.Workouts.WorkoutUi.Error(null));

        gateway.Active = true;
        store.Dispatch(new SessionStartClosed());
        store.Dispatch(new SessionStartRequested(Legs));
        store.Get<SessionStartState>().Value.Pending.ShouldBeNull("A workout is already active.");
    }

    [Fact]
    public void Rename_SaysItIsSaved()
    {
        var gateway = new FakeGateway();
        var store = new AppStore().AddHome(new Services(gateway));
        store.Dispatch(new SessionStartRequested(Legs));
        store.Dispatch(new SessionStartRenamed("Jambes 2"));
        store.Get<SessionStartState>().Value.Message.ShouldBe(T("SessionStart.Renamed"));
    }

    [Fact]
    public void Home_LoadsOnOpenAndOnChange()
    {
        var gateway = new FakeGateway();
        var store = new AppStore().AddHome(new Services(gateway));
        store.Dispatch(new PerformanceDataChanged());
        gateway.Loads.ShouldBe(0);
        store.Dispatch(new HomeOpened());
        store.Dispatch(new PerformanceDataChanged());
        gateway.Loads.ShouldBe(2);
        store.Get<HomeState>().Value.View.ShouldBe(new HomeView(false, null, 2, 7));
    }

    private sealed class FakeGateway : IHomeGateway
    {
        public int Loads { get; private set; }
        public bool Active { get; set; }
        public string? Error { get; set; }
        public List<string> Calls { get; } = [];
        public Task<HomeView> LoadAsync(CancellationToken cancellationToken = default) { Loads++; return Task.FromResult(new HomeView(false, null, 2, 7)); }
        public Task<string?> OpeningGymAsync(WorkoutSession session, bool preferPlanGym, CancellationToken cancellationToken = default) =>
            Task.FromResult(Active ? null : "Basic-Fit");
        public SessionStartView Read(WorkoutSession session, string gym) => View with { Resolved = session };
        public Task<string?> ExecuteAsync(SessionStartCommand command, WorkoutSession session, string gym, CancellationToken cancellationToken = default)
        {
            Calls.Add($"{command.GetType().Name}:{gym}");
            return Task.FromResult(Error);
        }
        public Task<string> ShareAsync(WorkoutSession session, string gym, bool asText) => Task.FromResult("shared");
    }

    private sealed class Services(IHomeGateway gateway) : IServiceProvider
    {
        public object? GetService(Type serviceType) => serviceType == typeof(IHomeGateway) ? gateway : null;
    }
}
