using JetBrains.Annotations;
using Performance.Application.Common.Persistence;
using Performance.Application.History;
using Performance.Domain.Exercises;
using Performance.Domain.History;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using Shouldly;

namespace Performance.Application.UnitTests.History;

[TestSubject(typeof(HistoryClient))]
public sealed class HistoryClientTests
{
    [Fact]
    public async Task ReadsTheLatestSetsAndTheRecordPerGym()
    {
        var data = new PerformanceData
        {
            History =
            [
                Log("old", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), "100"),
                Log("new", new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero), "90")
            ]
        };
        var store = new PerformanceStore(new Repository(data));
        await store.InitializeAsync();
        var client = new HistoryClient(store, new Catalog());

        client.GetExerciseHistory("bench").Select(entry => entry.SessionId).ShouldBe(["new", "old"]);
        client.GetPreviousSets("bench", "One Air").Single().Weight.ShouldBe("90");
        client.GetExerciseRecord("bench", "One Air").ShouldBe(100m);
        client.GetPreviousSets("bench", "Basic-Fit").ShouldBeEmpty();
    }

    private static TrainingSessionLog Log(string id, DateTimeOffset date, string weight) => new()
    {
        Id = id, SessionId = id, Date = date,
        Exercises = [new ExercisePerformance { ExerciseId = "bench", Gym = "One Air", Sets = [new TrainingSet { Weight = weight, Reps = "8" }] }]
    };

    private sealed class Catalog : ITrainingCatalog
    {
        public IReadOnlyList<Exercise> Exercises => [new Exercise { Id = "bench", Name = "Bench", Sets = 4 }];
        public IReadOnlyList<WorkoutProgram> Programs => [];
    }

    private sealed class Repository(PerformanceData data) : IPerformanceDataRepository
    {
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(data);
        public ValueTask SaveAsync(PerformanceData saved, CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
    }
}
