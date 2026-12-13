using JetBrains.Annotations;
using Performance.App.Shared.Store;
using Shouldly;
using Xunit;
namespace Performance.App.UnitTests.Shared.Store;
[TestSubject(typeof(App.Shared.Store.Store))]
public sealed class StoreRecoveryTests
{
    private sealed record S(int N);
    private sealed record Boom;
    private sealed record Inc;
    [Fact]
    public void StoreRecoversAfterReducerThrows()
    {
        var store = new App.Shared.Store.Store().AddFeature(new Feature<S>("s", new S(0))
            .On<Boom>((_, _) => throw new InvalidOperationException("x"))
            .On<Inc>((s, _) => s with { N = s.N + 1 }));
        Should.Throw<InvalidOperationException>(() => store.Dispatch(new Boom()));
        store.Dispatch(new Inc());
        store.Get<S>().Value.N.ShouldBe(1);
    }
    [Fact]
    public void ChangedHandlerThrowingDoesNotWedgeStore()
    {
        var store = new App.Shared.Store.Store().AddFeature(new Feature<S>("s", new S(0)).On<Inc>((s, _) => s with { N = s.N + 1 }));
        var first = true;
        store.Get<S>().Changed += () => { if (first) { first = false; throw new InvalidOperationException(); } };
        Should.Throw<InvalidOperationException>(() => store.Dispatch(new Inc()));
        store.Dispatch(new Inc());
        store.Get<S>().Value.N.ShouldBe(2);
    }

    private sealed record Derived : Inc2;
    private record Inc2;
    private sealed class CountingEffect : Effect<Inc2>
    {
        public int Runs;
        protected override Task HandleAsync(Inc2 action, IDispatcher dispatcher) { Runs++; return Task.CompletedTask; }
    }
    [Fact]
    public void EffectsAndReducersMatchTheExactActionType()
    {
        var effect = new CountingEffect();
        var store = new App.Shared.Store.Store().AddFeature(new Feature<S>("s", new S(0)).On<Inc2>((s, _) => s with { N = s.N + 1 }))
            .AddEffect(effect);
        store.Dispatch(new Derived());
        store.Dispatch(new Inc2());
        store.Get<S>().Value.N.ShouldBe(1);
        effect.Runs.ShouldBe(1);
    }
    [Fact]
    public void ThrowingSubscriberStillRunsEffects()
    {
        var effect = new CountingEffect();
        var store = new App.Shared.Store.Store().AddFeature(new Feature<S>("s", new S(0)).On<Inc2>((s, _) => s with { N = s.N + 1 }))
            .AddEffect(effect);
        store.Get<S>().Changed += () => throw new InvalidOperationException();
        Should.Throw<InvalidOperationException>(() => store.Dispatch(new Inc2()));
        effect.Runs.ShouldBe(1);
    }
}

public sealed class StoreAtomicityTests
{
    private sealed record A(int N);
    private sealed record B(int N);
    private sealed record Go;

    [Fact]
    public void ThrowingReducerLeavesEveryFeatureUnchanged()
    {
        var store = new App.Shared.Store.Store()
            .AddFeature(new Feature<A>("a", new A(0)).On<Go>((s, _) => s with { N = 1 }))
            .AddFeature(new Feature<B>("b", new B(0)).On<Go>((_, _) => throw new InvalidOperationException()));
        var notified = false;
        store.Get<A>().Changed += () => notified = true;

        Should.Throw<InvalidOperationException>(() => store.Dispatch(new Go()));

        store.Get<A>().Value.N.ShouldBe(0);
        notified.ShouldBeFalse();
    }

    [Fact]
    public void ThrowingSubscriberDoesNotSkipTheOthers()
    {
        var store = new App.Shared.Store.Store()
            .AddFeature(new Feature<A>("a", new A(0)).On<Go>((s, _) => s with { N = 1 }))
            .AddFeature(new Feature<B>("b", new B(0)).On<Go>((s, _) => s with { N = 1 }));
        var seen = new List<string>();
        store.Get<A>().Changed += () => throw new InvalidOperationException();
        store.Get<A>().Changed += () => seen.Add("a");
        store.Get<B>().Changed += () => seen.Add("b");

        Should.Throw<InvalidOperationException>(() => store.Dispatch(new Go()));

        seen.ShouldBe(["a", "b"]);
    }
}
