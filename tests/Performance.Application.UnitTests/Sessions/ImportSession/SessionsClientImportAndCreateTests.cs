using JetBrains.Annotations;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises;
using Performance.Application.Sessions;
using Performance.Application.Sessions.CreateSession;
using Performance.Application.Sessions.ImportSession;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Shouldly;
using Performance.Application.Sessions.Sharing;

namespace Performance.Application.UnitTests.Sessions.ImportSession;

[TestSubject(typeof(SessionsClient))]
public sealed class SessionsClientImportAndCreateTests
{
    private static readonly Exercise Bench = new() { Id = "bench", Name = "Développé couché", MuscleGroup = "Pectoraux", Sets = 4, RepTarget = "8", Rest = "2:00" };

    [Fact]
    public async Task ImportAsync_ReusesAnIdenticalExerciseAndCopiesTheSession()
    {
        var client = Client(out var store);
        var package = new SessionPackage { Session = new WorkoutSession { Id = "file", Name = "Push", Exercises = [Plan("bench")] }, Exercises = [Bench] };

        (await client.ImportAsync(new ImportSessionRequest(package))).IsSuccess.ShouldBeTrue();

        var session = MySessions.Program(store.Data)!.Sessions.Single();
        session.Id.ShouldStartWith("imported-session-");
        session.Exercises.Single().ExerciseId.ShouldBe("bench");
        store.Data.Exercises.ShouldBeEmpty();
    }

    [Fact]
    public async Task ImportAsync_AddsAConflictingExerciseAsCustom()
    {
        var client = Client(out var store);
        var package = new SessionPackage { Session = new WorkoutSession { Id = "file", Name = "Push", Exercises = [Plan("bench")] }, Exercises = [Bench with { Sets = 5 }] };

        (await client.ImportAsync(new ImportSessionRequest(package))).IsSuccess.ShouldBeTrue();

        var added = store.Data.Exercises.Single();
        added.IsCustom.ShouldBeTrue();
        MySessions.Program(store.Data)!.Sessions.Single().Exercises.Single().ExerciseId.ShouldBe(added.Id);
    }

    [Fact]
    public async Task ImportAsync_RejectsAPackageWithoutItsDefinitions() =>
        (await Client(out _).ImportAsync(new ImportSessionRequest(new SessionPackage { Session = new WorkoutSession { Id = "file", Name = "Push", Exercises = [Plan("bench")] } })))
            .Match(_ => "", error => error.Code).ShouldBe(ImportSessionHandler.InvalidPackage.Code);

    [Fact]
    public async Task CreateAsync_SavesANormalizedCopyInMySessions()
    {
        var client = Client(out var store);
        var request = CreateSessionRequest.Build()
            .WithDraft(new WorkoutSession { Id = "draft", Name = "  Push  ", Exercises = [Plan("bench")] }).WithGym("Toutes").Create();

        (await request.BindAsync(valid => client.CreateAsync(valid))).IsSuccess.ShouldBeTrue();

        var session = MySessions.Program(store.Data)!.Sessions.Single();
        session.Id.ShouldStartWith("custom-session-");
        session.Name.ShouldBe("Push");
    }

    [Fact]
    public async Task CreateAsync_RejectsAnUnknownExercise()
    {
        var request = CreateSessionRequest.Build()
            .WithDraft(new WorkoutSession { Id = "draft", Name = "Push", Exercises = [Plan("ghost")] }).WithGym("Toutes").Create();

        (await request.BindAsync(valid => Client(out _).CreateAsync(valid))).IsFailure.ShouldBeTrue();
    }

    [Fact]
    public void ImportedExercises_KeepsAnIdenticalDefinitionAndRenamesAnother()
    {
        var imported = ImportedExercises.From([Bench], [Bench, Bench with { Id = "row", Name = "Rowing" }]);

        imported.Map["bench"].ShouldBe("bench");
        imported.Map["row"].ShouldStartWith("imported-exercise-");
        imported.Additions.Single().IsCustom.ShouldBeTrue();
    }

    private static WorkoutExercise Plan(string id) => new() { ExerciseId = id, Sets = 4, RepTarget = "10", Rest = "1:30" };

    private static SessionsClient Client(out PerformanceStore store)
    {
        store = new PerformanceStore(new Repository());
        return new SessionsClient(store, new Catalog());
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
