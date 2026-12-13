using Performance.Tests.Shared;
using JetBrains.Annotations;
using Performance.Application;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using Shouldly;
using Xunit;
using Performance.Infrastructure.Backup;
using Performance.Infrastructure.Exercises;
using Performance.Infrastructure.Persistence;
using Performance.Infrastructure.Programs;
using Performance.Application.Programs.Sharing;
using Performance.Application.Programs.ImportPrograms;

namespace Performance.Infrastructure.IntegrationTests;

[TestSubject(typeof(Performance.Application.Programs.ProgramsClient))]
public sealed class ProgramAuthoringPersistenceTests
{
    [Fact]
    public async Task CreateProgramAsync_ReopenAndBackup_PreservesFavoritesWeekAndPersonalDraft()
    {
        // Arrange
        var directory = Path.Combine(Path.GetTempPath(), "performance-authoring-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "data.json");
        try
        {
            var service = Create(path);
            await service.Store.InitializeAsync();
            await service.Workouts.AddWeekSessionAsync("pa");
            await service.Workouts.StartAsync(service.Workouts.WeekSessions.Single(), "One Air");
            var exerciseId = service.Store.Data.ActiveWorkout!.Session!.Exercises[0].ExerciseId;
            await service.Workouts.UpdateSetAsync(exerciseId, 0, new() { Weight = "42,5", Reps = "10", Rir = "2" });
            var previous = service.Store.Data;

            // Act
            (await service.Programs.CreateAsync(Draft(), favorite: true)).IsSuccess.ShouldBeTrue();
            var created = service.Store.Data.Programs.Single(program => program.Id.StartsWith("custom-program-", StringComparison.Ordinal));
            var reopened = Create(path);
            await reopened.Store.InitializeAsync();
            var backup = new ReactLocalStorageMigrationAdapter().ExportBackup(reopened.Store.Data);
            var restoredData = new ReactLocalStorageMigrationAdapter().ImportBackup(backup);
            var backupPath = Path.Combine(directory, "restored.json");
            await new JsonPerformanceDataRepository(new JsonFileDocumentStore(backupPath)).SaveAsync(restoredData);
            var restored = Create(backupPath);
            await restored.Store.InitializeAsync();

            // Assert
            restored.Sessions.FavoriteSessionIds.OrderBy(id => id).ShouldBe(created.Sessions.Select(session => session.Id).Order());
            restored.Programs.Programs.Single(program => program.Id == created.Id).Sessions.Select(session => session.Name).ShouldBe(["Push perso", "Upper perso"]);
            restored.Workouts.WeekSessions.Single().Id.ShouldBe(previous.Programs.Single().Sessions.Single().Id);
            restored.Store.Data.ActiveWorkout!.Session!.Id.ShouldBe(previous.ActiveWorkout!.Session!.Id);
            restored.Workouts.GetSets(exerciseId)[0].ShouldBe(new TrainingSet { Weight = "42,5", Reps = "10", Rir = "2" });
            restored.Store.Data.ActiveWorkout.StartedAt.ShouldBe(previous.ActiveWorkout.StartedAt);
            File.Exists(path + ".tmp").ShouldBeFalse();
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task CreateProgramAsync_ExportAndImportCopy_ExcludesFavoritesAndStartsWithPlannedSets()
    {
        // Arrange
        var directory = Path.Combine(Path.GetTempPath(), "performance-authoring-share-" + Guid.NewGuid().ToString("N"));
        try
        {
            var service = Create(Path.Combine(directory, "source.json"));
            await service.Programs.CreateAsync(Draft(), favorite: true);
            var program = service.Store.Data.Programs.Single();
            var codec = new JsonProgramPackageCodec();
            var json = new ExportWorkoutProgramsUseCase(codec).Execute([program], service.Exercises.All);
            var destination = Create(Path.Combine(directory, "destination.json"));

            // Act
            (await destination.Programs.ImportAsync(new ImportProgramsRequest(new ImportWorkoutProgramsUseCase(codec).Execute(json)))).IsSuccess.ShouldBeTrue();
            var copy = destination.Store.Data.Programs.Single();
            (await destination.Workouts.AddWeekSessionAsync(copy.Sessions[0].Id)).IsSuccess.ShouldBeTrue();
            (await destination.Workouts.StartAsync(copy.Sessions[0], copy.Gym!)).IsSuccess.ShouldBeTrue();
            var reopened = Create(Path.Combine(directory, "destination.json"));
            await reopened.Store.InitializeAsync();

            // Assert
            json.ShouldNotContain("training-favorite-sessions");
            json.ShouldNotContain("settings");
            destination.Sessions.FavoriteSessionIds.ShouldBeEmpty();
            copy.Id.ShouldNotBe(program.Id);
            copy.Gym.ShouldBe("One Air");
            reopened.Workouts.WeekSessions.Single().Id.ShouldBe(copy.Sessions[0].Id);
            reopened.Workouts.GetSets("rope").Count.ShouldBe(4);
            reopened.Workouts.GetSets("rope").ShouldAllBe(set => set.Weight == "" && set.Reps == "" && set.Rir == "");
            reopened.Workouts.GetRestSeconds("rope").ShouldBe(90);
            reopened.Store.Data.History.ShouldBeEmpty();
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    private static ApplicationClients Create(string path) => new(
        new JsonPerformanceDataRepository(new JsonFileDocumentStore(path)), new DefaultTrainingCatalog(), TimeProvider.System);

    private static WorkoutProgram Draft() => new()
    {
        Id = "ignored", Name = "Mon programme", Gym = "One Air",
        Sessions = [Session("Push perso"), Session("Upper perso")]
    };

    private static WorkoutSession Session(string name) => new()
    {
        Id = "duplicate-draft-id", Name = name,
        Exercises = [new() { ExerciseId = "rope", Sets = 4, RepTarget = "10", Rest = "1:30" }]
    };
}
