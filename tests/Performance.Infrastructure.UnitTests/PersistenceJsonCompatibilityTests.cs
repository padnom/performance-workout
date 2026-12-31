using System.Text.Json;
using JetBrains.Annotations;
using Performance.Application;
using Performance.Domain.Exercises;
using Performance.Domain.History;
using Performance.Domain.Workouts;
using Shouldly;
using Performance.Infrastructure.Backup;
using Performance.Infrastructure.Persistence;
using Performance.Application.Common.Persistence;

namespace Performance.Infrastructure.UnitTests;

[TestSubject(typeof(JsonPerformanceDataRepository))]
public sealed class PersistenceJsonCompatibilityTests
{
    private const string MinimalSave = """
        {
          "exercises": [{ "id": "curl", "name": "Curl", "variants": [{ "gym": "one-air" }] }],
          "programs": [{ "id": "p", "name": "P", "sessions": [{ "id": "a", "name": "A", "exercises": [{ "exerciseId": "curl" }] }] }],
          "history": [{ "id": "log", "sessionId": "a", "exercises": [{ "exerciseId": "curl", "sets": [{}] }] }],
          "activeWorkout": { "session": { "id": "a", "name": "A" }, "draft": { "curl": [{}] } }
        }
        """;

    [Fact]
    public async Task LoadAsync_MembersMissingFromSave_KeepDomainDefaults()
    {
        // Arrange
        var repository = new JsonPerformanceDataRepository(new MemoryStore(MinimalSave));

        // Act
        var data = await repository.LoadAsync();

        // Assert
        var exercise = data.Exercises.Single();
        exercise.Sets.ShouldBe(4);
        exercise.MuscleGroup.ShouldBe("");
        exercise.RepTarget.ShouldBe("");
        exercise.Rest.ShouldBe("");
        exercise.Tags.ShouldBeEmpty();
        exercise.Variants.Single().Gym.ShouldBe("one-air");
        var session = data.Programs.Single().Sessions.Single();
        session.OptionalExercises.ShouldBeEmpty();
        session.Exercises.Single().ExerciseId.ShouldBe("curl");
        data.History.Single().Exercises.Single().Sets.Single().ShouldBe(new TrainingSet());
        var active = data.ActiveWorkout.ShouldNotBeNull();
        active.Session.ShouldNotBeNull().Exercises.ShouldBeEmpty();
        active.Draft["curl"].Single().ShouldBe(new TrainingSet());
        active.ExerciseGyms.ShouldBeEmpty();
        active.RestDurations.ShouldBeEmpty();
        data.HiddenExerciseIds.ShouldBeEmpty();
        data.Settings.ShouldBeEmpty();
        data.ReactLocalStorage.ShouldBeEmpty();
    }

    [Fact]
    public async Task LoadAsync_LegacyCasingAndQuotedNumbers_ReadsAsBefore()
    {
        // Arrange
        var json = """{ "Exercises": [{ "ID": "row", "Name": "Row", "sets": "5" }], "history": [] }""";
        var repository = new JsonPerformanceDataRepository(new MemoryStore(json));

        // Act
        var data = await repository.LoadAsync();

        // Assert
        data.Exercises.Single().Id.ShouldBe("row");
        data.Exercises.Single().Sets.ShouldBe(5);
    }

    [Fact]
    public void ImportBackup_MembersMissingFromNativeBackup_KeepDomainDefaults()
    {
        // Arrange
        var json = """{ "schemaVersion": 1, "exercises": [{ "id": "curl", "name": "Curl", "isCustom": true }], "history": [] }""";

        // Act
        var data = new ReactLocalStorageMigrationAdapter().ImportBackup(json);

        // Assert
        data.Exercises.Single().Sets.ShouldBe(4);
        data.Programs.ShouldBeEmpty();
    }

    [Fact]
    public void Export_CustomExercisesAndLogs_KeepsReactWireFormat()
    {
        // Arrange
        var data = new PerformanceData
        {
            Exercises = [new Exercise { Id = "curl", Name = "Curl", RepTarget = "8", Rest = "90s", Sets = 3, MuscleGroup = "Bras", IsCustom = true }],
            History = [new TrainingSessionLog
            {
                Id = "log", SessionId = "a", Name = "A", DurationMinutes = 40, Date = DateTimeOffset.Parse("2026-01-01T10:00:00Z"),
                Exercises = [new ExercisePerformance { ExerciseId = "curl", Gym = "one-air", Sets = [new TrainingSet { Weight = "20", Reps = "8", Rir = "1" }] }]
            }]
        };

        // Act
        var output = new ReactLocalStorageMigrationAdapter().Export(data);

        // Assert
        using var exercises = JsonDocument.Parse(output[ReactLocalStorageMigrationAdapter.CustomExercisesKey]);
        var exercise = exercises.RootElement.EnumerateArray().Single();
        exercise.EnumerateObject().Select(p => p.Name).ShouldBe(["id", "name", "target", "rest", "sets", "group", "tags", "gyms"]);
        exercise.GetProperty("target").GetString().ShouldBe("8");
        using var logs = JsonDocument.Parse(output[ReactLocalStorageMigrationAdapter.LogsKey]);
        var log = logs.RootElement.EnumerateArray().Single();
        log.EnumerateObject().Select(p => p.Name).ShouldBe(["id", "date", "sessionId", "name", "duration", "entries"]);
        var set = log.GetProperty("entries").GetProperty("curl@@one-air").EnumerateArray().Single();
        set.GetProperty("weight").GetString().ShouldBe("20");
        set.GetProperty("rir").GetString().ShouldBe("1");
    }

    private sealed class MemoryStore(string? json) : IJsonDocumentStore
    {
        public ValueTask<string?> ReadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(json);
        public ValueTask WriteAsync(string value, CancellationToken cancellationToken = default) { json = value; return ValueTask.CompletedTask; }
    }
}
