using JetBrains.Annotations;
using Performance.Application.Common.Persistence;
using Performance.Application.Programs;
using Performance.Application.Programs.CreateProgram;
using Performance.Application.Programs.ImportPrograms;
using Performance.Application.Sessions.Favorites;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Shouldly;
using Performance.Application.Programs.Sharing;

namespace Performance.Application.UnitTests.Programs;

[TestSubject(typeof(ProgramsClient))]
public sealed class ProgramsClientTests
{
    private static readonly Exercise Bench = new() { Id = "bench", Name = "Développé couché", Sets = 4, RepTarget = "8", Rest = "2:00" };

    [Fact]
    public async Task CreateAsync_SavesTheProgramAndItsFavorites()
    {
        var client = Client(out var store);
        var request = CreateProgramRequest.Build().WithDraft(Draft()).AsFavorite().Create();

        (await request.BindAsync(valid => client.CreateAsync(valid))).IsSuccess.ShouldBeTrue();

        var saved = store.Data.Programs.Single();
        saved.Name.ShouldBe("Mon programme");
        SessionFavoriteRules.Read(store.Data, new Catalog()).ShouldBe(saved.Sessions.Select(session => session.Id), ignoreOrder: true);
    }

    [Fact]
    public void Create_RejectsAProgramWithoutSessionsBeforeTheGym() =>
        CreateProgramRequest.Build().WithDraft(Draft() with { Sessions = [], Gym = "nowhere" }).Create()
            .Match(_ => "", error => error.Code).ShouldBe("InvalidProgram");

    [Fact]
    public void Create_RejectsAnUnknownGym() =>
        CreateProgramRequest.Build().WithDraft(Draft() with { Gym = "nowhere" }).Create()
            .Match(_ => "", error => error.Code).ShouldBe("InvalidGym");

    [Fact]
    public async Task CreateAsync_RejectsAnUnknownExercise()
    {
        var draft = Draft() with { Sessions = [new WorkoutSession { Id = "s", Name = "Push", Exercises = [Plan("ghost")] }] };

        (await CreateProgramRequest.Build().WithDraft(draft).Create().BindAsync(valid => Client(out _).CreateAsync(valid)))
            .IsFailure.ShouldBeTrue();
    }

    [Fact]
    public async Task ImportAsync_CopiesProgramsWithNewIds()
    {
        var client = Client(out var store);
        var package = new ProgramPackage { Programs = [Draft() with { Id = "shared" }], Exercises = [Bench] };

        (await client.ImportAsync(new ImportProgramsRequest(package))).IsSuccess.ShouldBeTrue();

        var program = store.Data.Programs.Single();
        program.Id.ShouldStartWith("imported-program-");
        program.Sessions.Single().Exercises.Single().ExerciseId.ShouldBe("bench");
    }

    [Fact]
    public async Task Programs_OverrideTheCatalogAndRefreshAfterAMutation()
    {
        var client = Client(out _);
        var before = client.Programs;
        client.Programs.ShouldBeSameAs(before);

        (await CreateProgramRequest.Build().WithDraft(Draft()).Create().BindAsync(valid => client.CreateAsync(valid))).IsSuccess.ShouldBeTrue();

        client.Programs.ShouldNotBeSameAs(before);
        client.Programs.Select(program => program.Name).ShouldContain("Mon programme");
        client.Programs.Select(program => program.Id).ShouldContain("builtin");
    }

    [Fact]
    public async Task ImportAsync_RejectsAnInvalidPackage() =>
        (await Client(out _).ImportAsync(new ImportProgramsRequest(new ProgramPackage { Programs = [] })))
            .Match(_ => "", error => error.Code).ShouldBe(ImportProgramsHandler.InvalidPackage.Code);

    private static WorkoutProgram Draft() => new()
    {
        Id = "draft", Name = "Mon programme", Gym = "Toutes",
        Sessions = [new WorkoutSession { Id = "s1", Name = "Push", Exercises = [Plan("bench")] }]
    };

    private static WorkoutExercise Plan(string id) => new() { ExerciseId = id, Sets = 4, RepTarget = "10", Rest = "1:30" };

    private static ProgramsClient Client(out PerformanceStore store)
    {
        store = new PerformanceStore(new Repository());
        return new ProgramsClient(store, new Catalog());
    }

    private sealed class Catalog : ITrainingCatalog
    {
        public IReadOnlyList<Exercise> Exercises => [Bench];
        public IReadOnlyList<WorkoutProgram> Programs => [new WorkoutProgram { Id = "builtin", Name = "Built-in", Sessions = [] }];
    }

    private sealed class Repository : IPerformanceDataRepository
    {
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(new PerformanceData());
        public ValueTask SaveAsync(PerformanceData saved, CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
    }
}
