using JetBrains.Annotations;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Shouldly;
using Performance.Application.Common.Persistence;
using Performance.Application.Sessions.Categories;
using Performance.Application.Sessions.Categories.DeleteCategory;
using Performance.Application.Sessions.Categories.ToggleCategory;

namespace Performance.Application.UnitTests.Sessions.Categories;

[TestSubject(typeof(SessionCategoriesClient))]
public sealed class SessionCategoriesTests
{
    private const string Setting = "training-session-categories";

    [Fact]
    public void SessionCategories_NothingStored_ShouldOfferBuiltInCategories()
    {
        var service = Create(new Repository());

        service.Categories.Categories.Select(category => category.Id).ShouldBe(["legs", "upper", "back", "chest-shoulders", "arms", "full-body"]);
        service.Categories.Categories[0].DisplayName.ShouldBe("Jambes");
    }

    [Fact]
    public async Task ToggleSessionCategoryAsync_ShouldAllowSeveralCategoriesPersistAndRemove()
    {
        var repository = new Repository();
        var service = Create(repository);

        (await service.Categories.ToggleAsync(new ToggleCategoryRequest("push-a", "back"))).IsSuccess.ShouldBeTrue();
        (await service.Categories.ToggleAsync(new ToggleCategoryRequest("push-a", "upper"))).IsSuccess.ShouldBeTrue();

        service.Categories.GetCategoryIds("push-a").ShouldBe(["upper", "back"]);
        service.Categories.GetCategoryIds("push-b").ShouldBeEmpty();
        repository.Stored.Settings.ShouldContainKey(Setting);
        var reopened = Create(repository);
        await reopened.Store.InitializeAsync();
        reopened.Categories.GetCategoryIds("push-a").ShouldBe(["upper", "back"]);
        (await reopened.Categories.ToggleAsync(new ToggleCategoryRequest("push-a", "upper"))).IsSuccess.ShouldBeTrue();
        reopened.Categories.GetCategoryIds("push-a").ShouldBe(["back"]);
    }

    [Theory]
    [InlineData("missing", "legs", "UnknownSession")]
    [InlineData("push-a", "missing", "UnknownCategory")]
    public async Task ToggleSessionCategoryAsync_Unknown_ShouldFailWithoutWriting(string session, string category, string error)
    {
        var repository = new Repository();
        var service = Create(repository);

        (await service.Categories.ToggleAsync(new ToggleCategoryRequest(session, category))).ErrorCode().ShouldBe(error);

        repository.Writes.ShouldBe(0);
    }

    [Fact]
    public async Task CreateSessionCategoryAsync_ShouldAppendAndAssignTheSession()
    {
        var service = Create(new Repository());

        (await service.Categories.CreateAsync("  Upper + dos ", "push-a")).IsSuccess.ShouldBeTrue();

        var created = service.Categories.Categories[^1];
        created.DisplayName.ShouldBe("Upper + dos");
        service.Categories.GetCategoryIds("push-a").ShouldBe([created.Id]);
    }

    [Theory]
    [InlineData("", "InvalidCategoryName")]
    [InlineData("   ", "InvalidCategoryName")]
    [InlineData("jambes", "CategoryExists")]
    [InlineData("LEGS", "CategoryExists")]
    [InlineData("Pecs & epaules", "CategoryExists")]
    public async Task CreateSessionCategoryAsync_InvalidOrTakenName_ShouldFail(string name, string error)
    {
        var repository = new Repository();
        var service = Create(repository);

        (await service.Categories.CreateAsync(name)).ErrorCode().ShouldBe(error);

        repository.Writes.ShouldBe(0);
    }

    [Fact]
    public async Task CreateSessionCategoryAsync_TooLongName_ShouldFail()
    {
        var service = Create(new Repository());

        (await service.Categories.CreateAsync(new string('a', SessionCategoryRules.MaximumNameLength + 1))).ErrorCode().ShouldBe("InvalidCategoryName");
    }

    [Fact]
    public async Task RenameSessionCategoryAsync_ShouldKeepIdAndAssignments()
    {
        var service = Create(new Repository());
        await service.Categories.ToggleAsync(new ToggleCategoryRequest("push-a", "legs"));

        (await service.Categories.RenameAsync("legs", "Jambes & fessiers")).IsSuccess.ShouldBeTrue();
        (await service.Categories.RenameAsync("arms", "Dos")).ErrorCode().ShouldBe("CategoryExists");

        service.Categories.Categories[0].DisplayName.ShouldBe("Jambes & fessiers");
        service.Categories.GetCategoryIds("push-a").ShouldBe(["legs"]);
    }

    [Fact]
    public async Task DeleteSessionCategoryAsync_ShouldRemoveItFromSessions()
    {
        var service = Create(new Repository());
        await service.Categories.ToggleAsync(new ToggleCategoryRequest("push-a", "legs"));
        await service.Categories.ToggleAsync(new ToggleCategoryRequest("push-a", "arms"));

        (await service.Categories.DeleteAsync(new DeleteCategoryRequest("legs"))).IsSuccess.ShouldBeTrue();

        service.Categories.Categories.ShouldNotContain(category => category.Id == "legs");
        service.Categories.GetCategoryIds("push-a").ShouldBe(["arms"]);
    }

    [Fact]
    public async Task CorruptedSetting_ShouldFallBackToBuiltInCategories()
    {
        var repository = new Repository { Stored = new PerformanceData { Settings = new Dictionary<string, string> { [Setting] = "{not json" } } };
        var service = Create(repository);
        await service.Store.InitializeAsync();

        service.Categories.Categories.Count.ShouldBe(6);
    }

    private static WorkoutExercise Plan() => new() { ExerciseId = "press", Sets = 4, RepTarget = "10", Rest = "1:30" };
    private static WorkoutSession Session(string id) => new() { Id = id, Name = "Push", Exercises = [Plan()] };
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
