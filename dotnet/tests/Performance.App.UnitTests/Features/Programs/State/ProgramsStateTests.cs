using JetBrains.Annotations;
using Performance.App.Features.Programs.State;
using Performance.App.Shared.Data;
using Performance.App.Shared.Store;
using Performance.Application;
using Performance.Domain.Programs;
using Shouldly;
using Xunit;

namespace Performance.App.UnitTests.Features.Programs.State;

[TestSubject(typeof(ProgramsReducers))]
public sealed class ProgramsStateTests
{
    private static readonly ProgramsView View = new(new PerformanceData(), [], [], [], new HashSet<string>(), [],
        new Dictionary<string, IReadOnlyList<string>> { ["legs"] = ["lower"] }, null, false, "One Air", null);

    private static ProgramsState Reduce(ProgramsState state, params object[] actions) =>
        actions.Aggregate(state, (current, action) => ProgramsReducers.Create().Reduce(current, action));

    private static readonly ProgramsState Loaded = ProgramsState.Initial with { Status = LoadStatus.Loaded, View = View };

    [Fact]
    public void Commands_RunOneAtATime_OnlyOnceLoaded()
    {
        Reduce(ProgramsState.Initial, new ProgramsFavoriteToggled("legs")).ShouldBeSameAs(ProgramsState.Initial);
        var favorite = new ProgramsFavoriteToggled("legs");
        var busy = Reduce(Loaded, favorite, new ProgramCreated(new WorkoutProgram { Id = "p", Name = "P" }, false));
        busy.Operation.ShouldBe(favorite.Operation);

        var updated = View with { CurrentGym = "Basic-Fit" };
        var done = Reduce(busy, new ProgramsCommandCompleted(favorite.Operation, ProgramsStep.FavoriteToggled, false, "Erreur", updated));
        done.IsBusy.ShouldBeFalse();
        done.Message.ShouldBe("Erreur");
        done.LastOutcome.ShouldBe(new ProgramsOutcome(favorite.Operation, ProgramsStep.FavoriteToggled, false));
        done.View.ShouldBeSameAs(updated);
        done.Request.ShouldBe(busy.Request + 1);
    }

    [Fact]
    public void View_ListsCategoriesOfASession()
    {
        View.CategoriesOf("legs").ShouldBe(["lower"]);
        View.CategoriesOf("push").ShouldBeEmpty();
    }

    [Fact]
    public async Task Effects_LoadAndRunTheAcceptedCommandOnce()
    {
        var gateway = new FakeGateway { Pending = new() };
        var store = new AppStore().AddPrograms(new Services(gateway));
        store.Dispatch(new PerformanceDataChanged());
        gateway.Loads.ShouldBe(0);
        store.Dispatch(new ProgramsOpened());
        gateway.Loads.ShouldBe(1);

        store.Dispatch(new ProgramsFavoriteToggled("legs"));
        store.Dispatch(new ProgramsFavoriteToggled("legs"));
        gateway.Pending.SetResult(null);

        await Setup.Eventually.Until(() => !store.Get<ProgramsState>().Value.IsBusy);
        gateway.Calls.ShouldBe(["ProgramsFavoriteToggled"]);
        store.Get<ProgramsState>().Value.LastOutcome!.Success.ShouldBeTrue();
    }

    private sealed class FakeGateway : IProgramsGateway
    {
        public int Loads { get; private set; }
        public TaskCompletionSource<string?>? Pending { get; init; }
        public List<string> Calls { get; } = [];
        public Task<ProgramsView> LoadAsync(CancellationToken cancellationToken = default) { Loads++; return Task.FromResult(View); }
        public ProgramsView Snapshot() => View;
        public Task<string?> ExecuteAsync(ProgramsCommand command, CancellationToken cancellationToken = default)
        {
            Calls.Add(command.GetType().Name);
            return Pending?.Task ?? Task.FromResult<string?>(null);
        }
    }

    private sealed class Services(IProgramsGateway gateway) : IServiceProvider
    {
        public object? GetService(Type serviceType) => serviceType == typeof(IProgramsGateway) ? gateway : null;
    }
}
