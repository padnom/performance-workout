using Performance.App.UnitTests.Setup;
using Bunit;
using JetBrains.Annotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Performance.App.Shared.Store;
using Shouldly;
using Xunit;

namespace Performance.App.UnitTests.Shared.Store;

[TestSubject(typeof(AppStore))]
public sealed class StoreTests
{
    private sealed record CounterState(int Count, string? Error = null);
    private sealed record Increment(int By);
    private sealed record Load;
    private sealed record Loaded(int Count);
    private sealed record LoadFailed(string Error);
    private sealed record Ignored;

    private static Feature<CounterState> CounterFeature() => new Feature<CounterState>("counter", new CounterState(0))
        .On<Increment>((state, action) => state with { Count = state.Count + action.By })
        .On<Loaded>((state, action) => state with { Count = action.Count })
        .On<LoadFailed>((state, action) => state with { Error = action.Error })
        .On<Ignored>((state, _) => state);

    private sealed class LoadEffect(Func<Task<int>> load) : Effect<Load>
    {
        protected override async Task HandleAsync(Load action, IActionDispatcher dispatcher)
        {
            try { dispatcher.Dispatch(new Loaded(await load())); }
            catch (Exception exception) { dispatcher.Dispatch(new LoadFailed(exception.Message)); }
        }
    }

    [Fact]
    public void Dispatch_RunsReducerAndNotifiesOnce()
    {
        var store = new AppStore().AddFeature(CounterFeature());
        var state = store.Get<CounterState>();
        var notifications = 0;
        state.Changed += () => notifications++;

        store.Dispatch(new Increment(2));

        state.Value.Count.ShouldBe(2);
        notifications.ShouldBe(1);
    }

    [Fact]
    public void Dispatch_UnchangedStateDoesNotNotify()
    {
        var store = new AppStore().AddFeature(CounterFeature());
        var notifications = 0;
        store.Get<CounterState>().Changed += () => notifications++;

        store.Dispatch(new Ignored());
        store.Dispatch("unknown action");

        notifications.ShouldBe(0);
    }

    [Fact]
    public async Task Effect_DispatchesResultActionAfterReducers()
    {
        var completion = new TaskCompletionSource<int>();
        var store = new AppStore().AddFeature(CounterFeature()).AddEffect(new LoadEffect(() => completion.Task));

        store.Dispatch(new Load());
        store.Get<CounterState>().Value.Count.ShouldBe(0);
        completion.SetResult(7);

        await Eventually.Until(() => store.Get<CounterState>().Value.Count == 7);
    }

    [Fact]
    public void Effect_FailureBecomesAnAction()
    {
        var store = new AppStore().AddFeature(CounterFeature())
            .AddEffect(new LoadEffect(() => Task.FromException<int>(new IOException("disk"))));

        store.Dispatch(new Load());

        store.Get<CounterState>().Value.Error.ShouldBe("disk");
    }

    [Fact]
    public void Effect_UnhandledExceptionIsReportedAndStoreKeepsWorking()
    {
        var store = new AppStore().AddFeature(CounterFeature())
            .AddEffect(new LoadEffect(() => throw new InvalidOperationException("sync")));
        var throwing = new ThrowingEffect();
        store.AddEffect(throwing);
        Exception? reported = null;
        store.EffectFailed += (_, exception) => reported = exception;

        store.Dispatch(new Increment(1));
        store.Dispatch(new Increment(1));

        reported.ShouldBeOfType<NotSupportedException>();
        store.Get<CounterState>().Value.Count.ShouldBe(2);
    }

    private sealed class ThrowingEffect : Effect<Increment>
    {
        protected override Task HandleAsync(Increment action, IActionDispatcher dispatcher) => throw new NotSupportedException();
    }

    [Fact]
    public void Dispatch_FromChangedHandlerIsQueuedNotReentrant()
    {
        var store = new AppStore().AddFeature(CounterFeature());
        var state = store.Get<CounterState>();
        var seen = new List<int>();
        state.Changed += () =>
        {
            seen.Add(state.Value.Count);
            if (state.Value.Count == 1) store.Dispatch(new Increment(10));
        };

        store.Dispatch(new Increment(1));

        seen.ShouldBe([1, 11]);
    }

    [Fact]
    public void Registration_RejectsDuplicatesAndUnknownFeatures()
    {
        var store = new AppStore().AddFeature(CounterFeature());

        Should.Throw<InvalidOperationException>(() => store.AddFeature(CounterFeature()));
        Should.Throw<InvalidOperationException>(() => store.Get<string>());
        Should.Throw<InvalidOperationException>(() => CounterFeature().On<Increment>((state, _) => state));
    }

    [Fact]
    public void Selector_IsMemoizedAndKeepsEqualResults()
    {
        var projections = 0;
        var count = Selector.Create<CounterState, int>(state => { projections++; return state.Count; });
        var label = count.Then(value => $"#{value}");
        var first = new CounterState(3);

        label.Select(first).ShouldBe("#3");
        var again = label.Select(first);
        var errorOnly = label.Select(first with { Error = "x" });

        projections.ShouldBe(2);
        ReferenceEquals(again, errorOnly).ShouldBeTrue();
    }

    private sealed class CounterView : StoreComponent
    {
        private IState<CounterState> _counter = default!;
        protected override void OnInitialized() => _counter = Use<CounterState>();
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "button");
            builder.AddAttribute(1, "onclick", EventCallback.Factory.Create(this, () => Dispatch(new Increment(1))));
            builder.AddContent(2, _counter.Value.Count);
            builder.CloseElement();
        }
    }

    [Fact]
    public void StoreComponent_RendersStateAndUnsubscribesOnDispose()
    {
        using var context = new BunitContext();
        var store = new AppStore().AddFeature(CounterFeature());
        context.Services.AddSingleton(store);
        var view = context.Render<CounterView>();

        view.Find("button").Click();
        view.Find("button").TextContent.ShouldBe("1");
        store.Dispatch(new Increment(4));
        view.WaitForAssertion(() => view.Find("button").TextContent.ShouldBe("5"));

        view.Instance.Dispose();
        store.Dispatch(new Increment(1));
        store.Get<CounterState>().Value.Count.ShouldBe(6);
    }

    [Fact]
    public void Selector_SharedByThreads_NeverReturnsTheResultOfAnotherInput()
    {
        // Static selectors are shared by every store (and by tests running in parallel).
        var square = Selector.Create<int, long>(input => (long)input * input);
        Parallel.For(0, 200_000, new ParallelOptions { MaxDegreeOfParallelism = 8 }, index =>
        {
            var input = index % 7;
            square.Select(input).ShouldBe((long)input * input);
        });
    }
}
