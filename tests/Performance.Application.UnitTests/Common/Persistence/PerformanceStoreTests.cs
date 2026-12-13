using JetBrains.Annotations;
using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Shouldly;

namespace Performance.Application.UnitTests.Common.Persistence;

[TestSubject(typeof(PerformanceStore))]
public sealed class PerformanceStoreTests
{
    [Fact]
    public async Task MutateAsync_LoadsSavesAndNotifies()
    {
        var repository = new Repository();
        var store = new PerformanceStore(repository);
        var notified = 0;
        store.DataChanged += _ => notified++;

        var result = await store.MutateAsync(data => data with { HiddenExerciseIds = ["squat"] });

        result.IsSuccess.ShouldBeTrue();
        store.IsInitialized.ShouldBeTrue();
        repository.Saves.ShouldBe(1);
        repository.Saved!.HiddenExerciseIds.ShouldBe(["squat"]);
        store.Data.ShouldBeSameAs(repository.Saved);
        notified.ShouldBe(2); // load, then save
    }

    [Fact]
    public async Task MutateAsync_SavesNothingOnFailure()
    {
        var repository = new Repository();
        var store = new PerformanceStore(repository);

        var result = await store.MutateAsync(_ => Errors.UnknownSession);

        result.Match(_ => "", error => error.Code).ShouldBe("UnknownSession");
        repository.Saves.ShouldBe(0);
    }

    [Fact]
    public async Task MutateAsync_SavesNothingWhenTheDataIsUnchanged()
    {
        var repository = new Repository();
        var store = new PerformanceStore(repository);

        (await store.MutateAsync(data => data)).IsSuccess.ShouldBeTrue();
        repository.Saves.ShouldBe(0);
    }

    [Fact]
    public async Task MutateAsync_TurnsAnIoErrorIntoPersistenceFailed()
    {
        var store = new PerformanceStore(new Repository { FailSave = true });

        var result = await store.MutateAsync(data => data with { HiddenExerciseIds = ["x"] });

        result.Match(_ => "", error => error.Code).ShouldBe("PersistenceFailed");
        store.Data.HiddenExerciseIds.ShouldBeEmpty();
    }

    [Fact]
    public async Task MutateAsync_SerialisesConcurrentMutations()
    {
        var store = new PerformanceStore(new Repository());

        await Task.WhenAll(Enumerable.Range(0, 20).Select(index =>
            store.MutateAsync(data => data with { HiddenExerciseIds = [.. data.HiddenExerciseIds, $"e{index}"] })));

        store.Data.HiddenExerciseIds.Count.ShouldBe(20);
    }

    private sealed class Repository : IPerformanceDataRepository
    {
        public bool FailSave { get; init; }
        public int Saves { get; private set; }
        public PerformanceData? Saved { get; private set; }

        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(new PerformanceData());

        public async ValueTask SaveAsync(PerformanceData data, CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            if (FailSave) throw new IOException("disk full");
            Saves++;
            Saved = data;
        }
    }
}
