using JetBrains.Annotations;
using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Shouldly;

namespace Performance.Application.UnitTests.Common.Persistence;

/// <summary>QA: failure paths of the store, which the whole app now goes through.</summary>
[TestSubject(typeof(PerformanceStore))]
public sealed class PerformanceStoreRobustnessTests
{
    [Fact]
    public async Task InitializeAsync_LoadsOnce_ReloadAsync_LoadsAgain()
    {
        var repository = new Repository();
        var store = new PerformanceStore(repository);

        await store.InitializeAsync();
        await store.InitializeAsync();
        await store.MutateAsync(data => data);
        repository.Loads.ShouldBe(1);

        await store.ReloadAsync();
        repository.Loads.ShouldBe(2);
    }

    [Fact]
    public async Task MutateAsync_TurnsAnAccessErrorIntoPersistenceFailed()
    {
        var store = new PerformanceStore(new Repository { SaveFailure = new UnauthorizedAccessException() });

        var result = await store.MutateAsync(data => data with { HiddenExerciseIds = ["x"] });

        ErrorCode(result).ShouldBe("PersistenceFailed");
    }

    [Fact]
    public async Task MutateAsync_FailedSaveKeepsDataAndDoesNotNotify()
    {
        var repository = new Repository();
        var store = new PerformanceStore(repository);
        await store.InitializeAsync();
        var before = store.Data;
        var notified = 0;
        store.DataChanged += _ => notified++;
        repository.SaveFailure = new IOException("disk full");

        await store.MutateAsync(data => data with { HiddenExerciseIds = ["x"] });

        store.Data.ShouldBeSameAs(before);
        notified.ShouldBe(0);
    }

    [Fact]
    public async Task MutateAsync_ReleasesTheLockAfterAFailedSave()
    {
        var repository = new Repository { SaveFailure = new IOException("disk full") };
        var store = new PerformanceStore(repository);
        await store.MutateAsync(data => data with { HiddenExerciseIds = ["x"] });
        repository.SaveFailure = null;

        var next = store.MutateAsync(data => data with { HiddenExerciseIds = ["y"] });

        (await next.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess.ShouldBeTrue();
        store.Data.HiddenExerciseIds.ShouldBe(["y"]);
    }

    [Fact]
    public async Task MutateAsync_ReleasesTheLockWhenTheMutationThrows()
    {
        var store = new PerformanceStore(new Repository());

        await Should.ThrowAsync<InvalidOperationException>(() => store.MutateAsync(_ => throw new InvalidOperationException()));

        (await store.MutateAsync(data => data).WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task MutateAsync_AThrowingObserverDoesNotFailTheSaveNorSkipOthers()
    {
        var repository = new Repository();
        var store = new PerformanceStore(repository);
        await store.InitializeAsync();
        var lateObserverCalls = 0;
        store.DataChanged += _ => throw new InvalidOperationException("observer bug");
        store.DataChanged += _ => lateObserverCalls++;

        var result = await store.MutateAsync(data => data with { HiddenExerciseIds = ["x"] });

        result.IsSuccess.ShouldBeTrue();
        repository.Saves.ShouldBe(1);
        lateObserverCalls.ShouldBe(1);
    }

    [Fact]
    public async Task MutateAsync_ObserversSeeTheSavedData()
    {
        var store = new PerformanceStore(new Repository());
        await store.InitializeAsync();
        PerformanceData? seen = null;
        store.DataChanged += data => seen = data;

        await store.MutateAsync(data => data with { HiddenExerciseIds = ["x"] });

        seen.ShouldBeSameAs(store.Data);
    }

    [Fact]
    public async Task MutateAsync_CancelledBeforeTheLockSavesNothing()
    {
        var repository = new Repository();
        var store = new PerformanceStore(repository);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() =>
            store.MutateAsync(data => data with { HiddenExerciseIds = ["x"] }, cancellation.Token));

        repository.Saves.ShouldBe(0);
    }

    private static string ErrorCode(Result<Unit> result) => result.Match(_ => "", error => error.Code);

    private sealed class Repository : IPerformanceDataRepository
    {
        public Exception? SaveFailure { get; set; }
        public int Loads { get; private set; }
        public int Saves { get; private set; }

        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default)
        {
            Loads++;
            return ValueTask.FromResult(new PerformanceData());
        }

        public async ValueTask SaveAsync(PerformanceData data, CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            if (SaveFailure is not null) throw SaveFailure;
            Saves++;
        }
    }
}
