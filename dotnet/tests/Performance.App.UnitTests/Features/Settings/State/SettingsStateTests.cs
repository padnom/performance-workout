using Performance.App.UnitTests.Setup;
using JetBrains.Annotations;
using Performance.App.Features.Settings.State;
using Performance.App.Shared.Data;
using Performance.App.Shared.Store;
using Performance.Application;
using Shouldly;
using Xunit;
using static Performance.App.Resources.Text;

namespace Performance.App.UnitTests.Features.Settings.State;

[TestSubject(typeof(SettingsReducers))]
public sealed class SettingsStateTests
{
    private static readonly SettingsView View = new("One Air", 3, false);

    private static SettingsState Reduce(SettingsState state, params object[] actions) =>
        actions.Aggregate(state, (current, action) => SettingsReducers.Create().Reduce(current, action));

    [Fact]
    public void Commands_RunOneAtATimeAndOnlyTheAcceptedOneCompletes()
    {
        var gym = new SettingsGymChanged("Basic-Fit");
        var state = Reduce(SettingsState.Initial, gym, new SettingsBackupShareRequested());
        state.Operation.ShouldBe(gym.Operation);

        Reduce(state, new SettingsCommandCompleted(Guid.NewGuid(), "x")).ShouldBeSameAs(state);
        var done = Reduce(state, new SettingsCommandCompleted(gym.Operation, "Salle enregistrée"));
        done.IsBusy.ShouldBeFalse();
        done.Message.ShouldBe("Salle enregistrée");
    }

    [Fact]
    public void Import_PickKeepsTheBackupUntilConfirmedOrCancelled()
    {
        var pick = new SettingsImportPickRequested();
        var backup = new PerformanceData();
        var pending = Reduce(SettingsState.Initial, pick, new SettingsCommandCompleted(pick.Operation, "", backup, ImportStep: true));
        pending.PendingImport.ShouldBeSameAs(backup);

        Reduce(pending, new SettingsImportCancelled()).PendingImport.ShouldBeNull();
        var confirm = new SettingsImportConfirmed();
        var importing = Reduce(pending, confirm);
        importing.Operation.ShouldBe(confirm.Operation);
        Reduce(importing, new SettingsImportCancelled()).ShouldBeSameAs(importing);
        Reduce(SettingsState.Initial, new SettingsImportConfirmed()).ShouldBeSameAs(SettingsState.Initial);

        var gym = new SettingsGymChanged("Basic-Fit");
        Reduce(pending, gym, new SettingsCommandCompleted(gym.Operation, "ok")).PendingImport.ShouldBeSameAs(backup);
    }

    [Fact]
    public void Opening_ReloadsAndClearsTheLastMessage()
    {
        var state = SettingsState.Initial with { Status = LoadStatus.Loaded, View = View, Message = "old" };
        var opened = Reduce(state, new SettingsOpened());
        opened.Message.ShouldBe("");
        opened.Request.ShouldBe(state.Request + 1);
        opened.Status.ShouldBe(LoadStatus.Loaded);
    }

    private sealed class FakeGateway : ISettingsGateway
    {
        public int Loads { get; private set; }
        public List<string> Calls { get; } = [];
        public NotificationChange Notification { get; set; } = NotificationChange.Enabled;
        public TaskCompletionSource<string?>? PendingGym { get; set; }

        public Task<SettingsView> LoadAsync(CancellationToken cancellationToken = default) { Loads++; return Task.FromResult(View); }
        public Task<string?> SetGymAsync(string gym, CancellationToken cancellationToken = default) { Calls.Add("gym:" + gym); return PendingGym?.Task ?? Task.FromResult<string?>(null); }
        public Task<NotificationChange> SetNotificationsAsync(bool enabled) { Calls.Add("notify:" + enabled); return Task.FromResult(Notification); }
        public Task<bool> ShareDiagnosticsAsync() { Calls.Add("diagnostics"); return Task.FromResult(true); }
        public Task ShareBackupAsync(CancellationToken cancellationToken = default) { Calls.Add("backup"); return Task.CompletedTask; }
        public Task<PerformanceData?> PickBackupAsync(CancellationToken cancellationToken = default) { Calls.Add("pick"); return Task.FromResult<PerformanceData?>(new()); }
        public Task<(string? Error, int HistoryCount)> ImportAsync(PerformanceData data, CancellationToken cancellationToken = default) { Calls.Add("import"); return Task.FromResult<(string?, int)>((null, 7)); }
    }

    private sealed class Services(ISettingsGateway gateway) : IServiceProvider
    {
        public object? GetService(Type serviceType) => serviceType == typeof(ISettingsGateway) ? gateway : null;
    }

    private static (AppStore Store, FakeGateway Gateway) CreateStore()
    {
        var gateway = new FakeGateway();
        return (new AppStore().AddSettings(new Services(gateway)), gateway);
    }

    [Fact]
    public void Effects_LoadOnOpenAndOnSave()
    {
        var (store, gateway) = CreateStore();
        store.Dispatch(new PerformanceDataChanged());
        gateway.Loads.ShouldBe(0);
        store.Dispatch(new SettingsOpened());
        store.Dispatch(new PerformanceDataChanged());
        gateway.Loads.ShouldBe(2);
        store.Get<SettingsState>().Value.View.ShouldBe(View);
    }

    [Fact]
    public async Task Effects_ADoubleChangeWhileSavingRunsOnce()
    {
        var (store, gateway) = CreateStore();
        gateway.PendingGym = new();

        store.Dispatch(new SettingsGymChanged("Basic-Fit"));
        store.Dispatch(new SettingsGymChanged("One Air"));
        gateway.PendingGym.SetResult(null);

        await Eventually.Until(() => !store.Get<SettingsState>().Value.IsBusy);
        gateway.Calls.ShouldBe(["gym:Basic-Fit"]);
        store.Get<SettingsState>().Value.Message.ShouldBe(T("Settings.Message.GymSaved"));
    }

    [Fact]
    public void Effects_ImportFlowAndNotificationRevision()
    {
        var (store, gateway) = CreateStore();

        store.Dispatch(new SettingsImportPickRequested());
        store.Get<SettingsState>().Value.PendingImport.ShouldNotBeNull();
        store.Dispatch(new SettingsImportConfirmed());
        store.Get<SettingsState>().Value.Message.ShouldBe(T("Settings.Message.ImportDone", 7));
        store.Get<SettingsState>().Value.PendingImport.ShouldBeNull();

        gateway.Notification = NotificationChange.Denied;
        store.Dispatch(new SettingsNotificationsChanged(true));
        store.Get<SettingsState>().Value.NotificationRevision.ShouldBe(1);
        store.Get<SettingsState>().Value.Message.ShouldBe(T("Settings.Message.NotificationsDenied"));
        gateway.Calls.ShouldBe(["pick", "import", "notify:True"]);
    }
}
