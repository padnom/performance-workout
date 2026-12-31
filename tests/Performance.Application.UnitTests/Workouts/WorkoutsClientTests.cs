using JetBrains.Annotations;
using Microsoft.Extensions.Time.Testing;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises;
using Performance.Application.History;
using Performance.Application.Workouts;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using Shouldly;

namespace Performance.Application.UnitTests.Workouts;

[TestSubject(typeof(WorkoutsClient))]
public sealed class WorkoutsClientTests
{
    private static readonly Exercise Bench = new() { Id = "bench", Name = "Bench", Sets = 2, Rest = "1:30", Variants = [new GymVariant { Gym = "Toutes" }] };
    private static readonly WorkoutSession Push = new() { Id = "push", Name = "Push", Exercises = [new WorkoutExercise { ExerciseId = "bench" }] };

    [Fact]
    public async Task AWholeWorkout_StartsLogsASetRestsAndFinishesInTheHistory()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 13, 9, 0, 0, TimeSpan.Zero));
        var client = Client(time, out var store);

        (await client.StartAsync(Push, "One Air")).IsSuccess.ShouldBeTrue();
        client.GetSets("bench").Count.ShouldBe(2);
        (await client.UpdateSetAsync("bench", 0, new TrainingSet { Weight = "60", Reps = "8" })).IsSuccess.ShouldBeTrue();
        client.Active!.RestEnd.ShouldBe(time.GetUtcNow().AddSeconds(90));

        time.Advance(TimeSpan.FromSeconds(90));
        (await client.CompleteRestAsync(client.Active.RestEnd!.Value)).IsSuccess.ShouldBeTrue();
        (await client.FinishAsync()).IsSuccess.ShouldBeTrue();

        client.Active.ShouldBeNull();
        store.Data.History.Single().Exercises.Single().Sets.Single().Weight.ShouldBe("60");
    }

    [Fact]
    public async Task StartAsync_RefusesASecondWorkout()
    {
        var client = Client(new FakeTimeProvider(), out _);
        await client.StartAsync(Push, "One Air");

        (await client.StartAsync(Push, "One Air")).Match(_ => "", error => error.Code).ShouldBe("ActiveWorkoutExists");
    }

    [Fact]
    public async Task Commands_WithoutAnActiveWorkout_AreRejected()
    {
        var client = Client(new FakeTimeProvider(), out _);

        (await client.AddSetAsync("bench")).Match(_ => "", error => error.Code).ShouldBe("NoActiveWorkout");
        (await client.CancelAsync()).Match(_ => "", error => error.Code).ShouldBe("NoActiveWorkout");
    }

    private static WorkoutsClient Client(TimeProvider time, out PerformanceStore store)
    {
        store = new PerformanceStore(new Repository());
        var catalog = new Catalog();
        return new WorkoutsClient(store, catalog, new ExercisesClient(store, catalog), new HistoryClient(store, catalog), time);
    }

    private sealed class Catalog : ITrainingCatalog
    {
        public IReadOnlyList<Exercise> Exercises => [Bench];
        public IReadOnlyList<WorkoutProgram> Programs => [];
    }

    private sealed class Repository : IPerformanceDataRepository
    {
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(new PerformanceData());
        public ValueTask SaveAsync(PerformanceData saved, CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
    }
}
