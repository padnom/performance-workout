using JetBrains.Annotations;
using Microsoft.Extensions.Time.Testing;
using Performance.Domain.Exercises;
using Performance.Domain.History;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using Shouldly;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises.SaveExercise;
using Performance.Application.Exercises;

namespace Performance.Application.UnitTests.Exercises;

[TestSubject(typeof(ExercisesClient))]
public sealed class WorkoutCatalogCacheTests
{
    [Fact]
    public async Task SaveExerciseAsync_AfterCatalogRead_ShouldRefreshCustomOverride()
    {
        // Arrange
        var service = CreateService();
        service.Exercises.All.ShouldHaveSingleItem().Name.ShouldBe("Press");
        service.Exercises.Visible.ShouldHaveSingleItem().Name.ShouldBe("Press");

        // Act
        await service.Exercises.SaveAsync(new SaveExerciseRequest(new Exercise { Id = "press", Name = "Personal press", Sets = 3 }));

        // Assert
        service.Exercises.All.ShouldHaveSingleItem().Name.ShouldBe("Personal press");
        service.Exercises.Visible.ShouldHaveSingleItem().Sets.ShouldBe(3);
    }

    [Fact]
    public async Task ReplaceDataAsync_AfterVisibleExercisesRead_ShouldRefreshHiddenIds()
    {
        // Arrange
        var service = CreateService();
        service.Exercises.Visible.ShouldHaveSingleItem();

        // Act
        await service.ReplaceDataAsync(new PerformanceData { HiddenExerciseIds = ["press"] });

        // Assert
        service.Exercises.Visible.ShouldBeEmpty();
        service.Exercises.All.ShouldHaveSingleItem().Id.ShouldBe("press");
    }

    [Fact]
    public async Task ReplaceDataAsync_AfterProgramsRead_ShouldRefreshProgramOverride()
    {
        // Arrange
        var service = CreateService();
        service.Programs.Programs.ShouldHaveSingleItem().Name.ShouldBe("Upper");

        // Act
        await service.ReplaceDataAsync(new PerformanceData
        {
            Programs = [new WorkoutProgram { Id = "upper", Name = "Custom upper" }, new WorkoutProgram { Id = "extra", Name = "Extra" }]
        });

        // Assert
        service.Programs.Programs.Count.ShouldBe(2);
        service.Programs.Programs.Single(program => program.Id == "upper").Name.ShouldBe("Custom upper");
    }

    [Fact]
    public async Task ReplaceDataAsync_AfterExerciseRead_ShouldRefreshImportedDefinitions()
    {
        // Arrange
        var service = CreateService();
        service.Exercises.All.ShouldHaveSingleItem();
        service.Exercises.Visible.ShouldHaveSingleItem();

        // Act
        await service.ReplaceDataAsync(new PerformanceData
        {
            Exercises = [new Exercise { Id = "press", Name = "Imported press" }, new Exercise { Id = "row", Name = "Row" }]
        });

        // Assert
        service.Exercises.All.Count.ShouldBe(2);
        service.Exercises.Visible.Single(exercise => exercise.Id == "press").Name.ShouldBe("Imported press");
    }

    [Fact]
    public async Task SaveExerciseAsync_AfterAliasHistoryRead_ShouldRefreshNameAliases()
    {
        // Arrange
        var service = CreateService();
        var session = new WorkoutSession { Id = "upper", Name = "Upper", Exercises = [new WorkoutExercise { ExerciseId = "press" }] };
        await service.ReplaceDataAsync(new PerformanceData
        {
            Exercises = [new Exercise { Id = "legacy-press", Name = "PRÉSS" }],
            History = [new TrainingSessionLog
            {
                Id = "old", SessionId = "upper", Date = new DateTimeOffset(2026, 10, 1, 10, 0, 0, TimeSpan.Zero),
                Exercises = [new ExercisePerformance { ExerciseId = "legacy-press", Gym = "One Air", Sets = [new TrainingSet { Weight = "50", Reps = "8" }] }]
            }]
        });
        await service.Workouts.StartAsync(session, "One Air");
        service.Workouts.GetSets("press")[0].Weight.ShouldBe("50");
        await service.Workouts.CancelAsync();

        // Act
        await service.Exercises.SaveAsync(new SaveExerciseRequest(new Exercise { Id = "press", Name = "Different movement" }));
        await service.Workouts.StartAsync(session, "One Air");

        // Assert
        service.Workouts.GetSets("press")[0].Weight.ShouldBe("");
    }

    private static ApplicationClients CreateService() => new(new FakeRepository(), new FakeCatalog(), new FakeTimeProvider());

    private sealed class FakeCatalog : ITrainingCatalog
    {
        public IReadOnlyList<Exercise> Exercises => [new Exercise { Id = "press", Name = "Press" }];
        public IReadOnlyList<WorkoutProgram> Programs => [new WorkoutProgram { Id = "upper", Name = "Upper" }];
    }

    private sealed class FakeRepository : IPerformanceDataRepository
    {
        private PerformanceData _stored = new();
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(_stored);
        public ValueTask SaveAsync(PerformanceData data, CancellationToken cancellationToken = default)
        {
            _stored = data;
            return ValueTask.CompletedTask;
        }
    }
}
