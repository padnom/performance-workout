using JetBrains.Annotations;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises;
using Performance.Application.Exercises.SaveExercise;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Shouldly;

namespace Performance.Application.UnitTests.Exercises;

[TestSubject(typeof(ExercisesClient))]
public sealed class ExercisesClientTests
{
    private static readonly Exercise Bench = new() { Id = "bench", Name = "Développé couché", Sets = 4 };

    [Fact]
    public async Task SaveAsync_OverridesTheCatalogAndKeepsTheListsCachedPerSnapshot()
    {
        var store = new PerformanceStore(new Repository(new PerformanceData { HiddenExerciseIds = ["row"] }));
        await store.InitializeAsync();
        var client = new ExercisesClient(store, new Catalog());
        var before = client.All;
        client.All.ShouldBeSameAs(before);
        client.Visible.Select(exercise => exercise.Id).ShouldBe(["bench"]);

        (await client.SaveAsync(new SaveExerciseRequest(Bench with { Name = "Bench" }))).IsSuccess.ShouldBeTrue();

        client.All.ShouldNotBeSameAs(before);
        var saved = client.All.Single(exercise => exercise.Id == "bench");
        saved.Name.ShouldBe("Bench");
        saved.IsCustom.ShouldBeTrue();
    }

    [Fact]
    public async Task SaveAsync_RejectsAnExerciseWithoutName() =>
        (await new ExercisesClient(new PerformanceStore(new Repository(new PerformanceData())), new Catalog())
            .SaveAsync(new SaveExerciseRequest(Bench with { Name = " " })))
            .Match(_ => "", error => error.Code).ShouldBe("InvalidExercise");

    private sealed class Catalog : ITrainingCatalog
    {
        public IReadOnlyList<Exercise> Exercises => [Bench, new Exercise { Id = "row", Name = "Rowing", Sets = 3 }];
        public IReadOnlyList<WorkoutProgram> Programs => [];
    }

    private sealed class Repository(PerformanceData data) : IPerformanceDataRepository
    {
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(data);
        public ValueTask SaveAsync(PerformanceData saved, CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
    }
}
