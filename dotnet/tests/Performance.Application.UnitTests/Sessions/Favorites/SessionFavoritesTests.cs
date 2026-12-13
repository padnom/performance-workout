using JetBrains.Annotations;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Shouldly;
using Performance.Application.Common.Persistence;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Favorites.FavoriteHistorySession;
using Performance.Application.Sessions.Favorites.ToggleFavorite;

namespace Performance.Application.UnitTests.Sessions.Favorites;

[TestSubject(typeof(SessionsClient))]
public sealed class SessionFavoritesTests
{
    private const string Setting = "training-favorite-sessions";
    private const string LegacySetting = "training-favorite-programs";

    [Fact]
    public async Task ToggleSessionFavoriteAsync_CatalogSession_ShouldAddPersistAndRemove()
    {
        var repository = new Repository();
        var service = Create(repository);

        (await service.Sessions.ToggleFavoriteAsync(new ToggleFavoriteRequest("push-a"))).IsSuccess.ShouldBeTrue();

        service.Sessions.IsFavorite("push-a").ShouldBeTrue();
        service.Sessions.IsFavorite("push-b").ShouldBeFalse();
        repository.Stored.Settings[Setting].ShouldBe("[\"push-a\"]");
        var reopened = Create(repository);
        await reopened.Store.InitializeAsync();
        reopened.Sessions.FavoriteSessionIds.ShouldBe(["push-a"]);
        (await reopened.Sessions.ToggleFavoriteAsync(new ToggleFavoriteRequest("push-a"))).IsSuccess.ShouldBeTrue();
        reopened.Sessions.FavoriteSessionIds.ShouldBeEmpty();
    }

    [Fact]
    public async Task ToggleSessionFavoriteAsync_UnknownSession_ShouldFailWithoutWriting()
    {
        var repository = new Repository();
        var service = Create(repository);

        (await service.Sessions.ToggleFavoriteAsync(new ToggleFavoriteRequest("missing"))).ErrorCode().ShouldBe("UnknownSession");

        repository.Writes.ShouldBe(0);
    }

    [Fact]
    public async Task DeletedSession_ShouldDisappearFromFavorites()
    {
        var repository = new Repository { Stored = new PerformanceData { Programs = [Mine(Session("custom-1"), Session("custom-2"))],
            Settings = new Dictionary<string, string> { [Setting] = "[\"custom-1\",\"custom-2\"]" } } };
        var service = Create(repository);
        await service.Store.InitializeAsync();
        service.Sessions.FavoriteSessionIds.Count.ShouldBe(2);

        await service.ReplaceDataAsync(service.Store.Data with { Programs = [Mine(Session("custom-2"))] });

        service.Sessions.FavoriteSessionIds.ShouldBe(["custom-2"]);
    }

    [Fact]
    public async Task FavoriteHistorySessionAsync_FreeWorkout_ShouldSaveOnceInMySessionsAndFavorite()
    {
        var repository = new Repository();
        var service = Create(repository);
        var session = Session("history-session-log-1");

        (await service.Sessions.FavoriteHistorySessionAsync(new FavoriteHistorySessionRequest(session))).IsSuccess.ShouldBeTrue();
        (await service.Sessions.FavoriteHistorySessionAsync(new FavoriteHistorySessionRequest(session))).IsSuccess.ShouldBeTrue();

        var mine = service.Store.Data.Programs.Single(program => program.Id == MySessions.ProgramId);
        mine.Sessions.Select(item => item.Id).ShouldBe(["history-session-log-1"]);
        service.Sessions.FavoriteSessionIds.ShouldBe(["history-session-log-1"]);
        (await service.Sessions.ToggleFavoriteAsync(new ToggleFavoriteRequest("history-session-log-1"))).IsSuccess.ShouldBeTrue();
        service.Sessions.FavoriteSessionIds.ShouldBeEmpty();
        service.Store.Data.Programs.Single(program => program.Id == MySessions.ProgramId).Sessions.Count.ShouldBe(1);
    }

    [Fact]
    public async Task FavoriteHistorySessionAsync_ExistingSession_ShouldOnlyFavorite()
    {
        var repository = new Repository { Stored = new PerformanceData { Programs = [Mine(Session("custom-1"))] } };
        var service = Create(repository);
        await service.Store.InitializeAsync();

        (await service.Sessions.FavoriteHistorySessionAsync(new FavoriteHistorySessionRequest(Session("custom-1") with { Name = "Other" }))).IsSuccess.ShouldBeTrue();

        service.Store.Data.Programs.Single().Sessions.Single().Name.ShouldBe("Push");
        service.Sessions.FavoriteSessionIds.ShouldBe(["custom-1"]);
    }

    [Fact]
    public async Task FavoriteHistorySessionAsync_InvalidOrFull_ShouldFailWithoutWriting()
    {
        var full = Mine(Enumerable.Range(0, 100).Select(index => Session($"custom-{index}")).ToArray());
        var repository = new Repository { Stored = new PerformanceData { Programs = [full] } };
        var service = Create(repository);
        await service.Store.InitializeAsync();

        (await service.Sessions.FavoriteHistorySessionAsync(new FavoriteHistorySessionRequest(Session("new")))).ErrorCode().ShouldBe("SessionsProgramFull");
        (await service.Sessions.FavoriteHistorySessionAsync(new FavoriteHistorySessionRequest(Session("new") with { Exercises = [] }))).ErrorCode().ShouldBe("InvalidProgramSession");

        repository.Writes.ShouldBe(0);
    }

    [Fact]
    public async Task LegacyFavoritePrograms_ShouldBeReadAsVisibleSessionsAndReplacedOnFirstWrite()
    {
        var custom = new WorkoutProgram { Id = "custom-p", Name = "Perso", Gym = "Toutes", Sessions = [Session("c1"), Session("c2")] };
        var repository = new Repository { Stored = new PerformanceData { Programs = [custom], Settings = new Dictionary<string, string>
            { ["theme"] = "dark", [LegacySetting] = "[\"push\",\"custom-p\",\"stale\"]" } } };
        var service = Create(repository);
        await service.Store.InitializeAsync();

        service.Sessions.FavoriteSessionIds.OrderBy(id => id).ShouldBe(["c1", "c2", "push-a", "push-b"]);
        repository.Writes.ShouldBe(0);
        (await service.Sessions.ToggleFavoriteAsync(new ToggleFavoriteRequest("c1"))).IsSuccess.ShouldBeTrue();

        repository.Stored.Settings.ContainsKey(LegacySetting).ShouldBeFalse();
        repository.Stored.Settings["theme"].ShouldBe("dark");
        service.Sessions.FavoriteSessionIds.OrderBy(id => id).ShouldBe(["c2", "push-a", "push-b"]);
    }

    [Fact]
    public async Task SessionSetting_ShouldTakePrecedenceOverLegacyAndEmptyIsNotMigrated()
    {
        var repository = new Repository { Stored = new PerformanceData { Settings = new Dictionary<string, string>
            { [Setting] = "[]", [LegacySetting] = "[\"push\"]" } } };
        var service = Create(repository);
        await service.Store.InitializeAsync();

        service.Sessions.FavoriteSessionIds.ShouldBeEmpty();
    }

    [Fact]
    public async Task CreateProgramAsync_Favorite_ShouldFavoriteAllItsSessions()
    {
        var service = Create(new Repository());
        var draft = new WorkoutProgram { Id = "d", Name = "Perso", Gym = "One Air", Sessions = [Session("a"), Session("b")] };

        (await service.Programs.CreateAsync(draft, favorite: true)).IsSuccess.ShouldBeTrue();

        service.Sessions.FavoriteSessionIds.OrderBy(id => id).ShouldBe(service.Store.Data.Programs.Single().Sessions.Select(session => session.Id).Order());
        service.Sessions.FavoriteSessionIds.Count.ShouldBe(2);
    }

    [Fact]
    public void CanFavoriteSession_ShouldOnlyAcceptSessionsTheLibraryShows()
    {
        var service = Create(new Repository());

        service.Sessions.CanFavorite("push-a").ShouldBeTrue();
        service.Sessions.CanFavorite("push").ShouldBeFalse();
        service.Sessions.CanFavorite("missing").ShouldBeFalse();
    }

    private static WorkoutExercise Plan() => new() { ExerciseId = "press", Sets = 4, RepTarget = "10", Rest = "1:30" };
    private static WorkoutSession Session(string id) => new() { Id = id, Name = "Push", Exercises = [Plan()] };
    private static WorkoutProgram Mine(params WorkoutSession[] sessions) => new() { Id = MySessions.ProgramId, Name = "Mes séances", Gym = "Toutes", Sessions = sessions };
    private static ApplicationClients Create(Repository repository) => new(repository, new Catalog(), TimeProvider.System);

    private sealed class Catalog : ITrainingCatalog
    {
        public IReadOnlyList<Exercise> Exercises => [new Exercise { Id = "press", Name = "Press", Sets = 4, RepTarget = "10", Rest = "2:00", Variants = [new GymVariant { Gym = "One Air" }] }];
        public IReadOnlyList<WorkoutProgram> Programs =>
        [
            new WorkoutProgram { Id = "push", Name = "Push", Gym = "Toutes", Sessions = [Session("push"), Session("push-a"), Session("push-b")] }
        ];
    }

    private sealed class Repository : IPerformanceDataRepository
    {
        public PerformanceData Stored { get; set; } = new();
        public int Writes { get; private set; }
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(Stored);
        public ValueTask SaveAsync(PerformanceData data, CancellationToken cancellationToken = default)
        {
            Stored = data;
            Writes++;
            return ValueTask.CompletedTask;
        }
    }
}
