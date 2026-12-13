using JetBrains.Annotations;
using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Favorites;
using Performance.Application.Sessions.Favorites.FavoriteHistorySession;
using Performance.Application.Sessions.Favorites.ToggleFavorite;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Shouldly;

namespace Performance.Application.UnitTests.Sessions.Favorites;

[TestSubject(typeof(SessionsClient))]
public sealed class SessionsClientTests
{
    private static readonly WorkoutSession Builtin = new() { Id = "push-a", Name = "Push A", Exercises = [new WorkoutExercise { ExerciseId = "bench" }] };

    [Fact]
    public async Task ToggleFavoriteAsync_AddsThenRemoves()
    {
        var client = Client(new PerformanceData());

        (await client.ToggleFavoriteAsync(new ToggleFavoriteRequest("push-a"))).IsSuccess.ShouldBeTrue();
        client.IsFavorite("push-a").ShouldBeTrue();

        (await client.ToggleFavoriteAsync(new ToggleFavoriteRequest("push-a"))).IsSuccess.ShouldBeTrue();
        client.FavoriteSessionIds.ShouldBeEmpty();
    }

    [Fact]
    public async Task ToggleFavoriteAsync_RejectsAnUnknownSession() =>
        (await Client(new PerformanceData()).ToggleFavoriteAsync(new ToggleFavoriteRequest("nope")))
            .Match(_ => "", error => error.Code).ShouldBe("UnknownSession");

    [Fact]
    public async Task FavoriteSessionIds_ReadTheLegacyFavoritePrograms()
    {
        var data = new PerformanceData { Settings = new Dictionary<string, string> { [SessionFavoriteRules.LegacyProgramsSetting] = "[\"push\"]" } };
        var client = Client(data, out var store);
        await store.InitializeAsync();

        client.FavoriteSessionIds.ShouldBe(["push-a"]);
    }

    [Fact]
    public async Task FavoriteHistorySessionAsync_SavesTheSessionInMySessions()
    {
        var client = Client(new PerformanceData(), out var store);
        var session = new WorkoutSession { Id = SessionFavoriteRules.HistorySessionId("log1"), Name = "  Séance libre ", Exercises = [new WorkoutExercise { ExerciseId = "bench" }] };

        (await client.FavoriteHistorySessionAsync(new FavoriteHistorySessionRequest(session))).IsSuccess.ShouldBeTrue();

        var mine = store.Data.Programs.Single(program => program.Id == MySessions.ProgramId);
        mine.Sessions.Single().Name.ShouldBe("Séance libre");
        client.IsFavorite(session.Id).ShouldBeTrue();
    }

    [Fact]
    public async Task FavoriteHistorySessionAsync_RejectsAnInvalidSession() =>
        (await Client(new PerformanceData()).FavoriteHistorySessionAsync(new FavoriteHistorySessionRequest(new WorkoutSession { Id = "x", Name = "" })))
            .Match(_ => "", error => error.Code).ShouldBe("InvalidProgramSession");

    private static SessionsClient Client(PerformanceData data) => Client(data, out _);

    private static SessionsClient Client(PerformanceData data, out PerformanceStore store)
    {
        store = new PerformanceStore(new Repository(data));
        return new SessionsClient(store, new Catalog());
    }

    private sealed class Catalog : ITrainingCatalog
    {
        public IReadOnlyList<Exercise> Exercises => [];
        public IReadOnlyList<WorkoutProgram> Programs => [new WorkoutProgram { Id = "push", Name = "Push", Sessions = [new WorkoutSession { Id = "push", Name = "Push" }, Builtin] }];
    }

    private sealed class Repository(PerformanceData data) : IPerformanceDataRepository
    {
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(data);
        public ValueTask SaveAsync(PerformanceData saved, CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
    }
}
