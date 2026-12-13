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
