using JetBrains.Annotations;
using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Sessions.Categories;
using Performance.Application.Sessions.Categories.CreateCategory;
using Performance.Application.Sessions.Categories.DeleteCategory;
using Performance.Application.Sessions.Categories.RenameCategory;
using Performance.Application.Sessions.Categories.ToggleCategory;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Shouldly;

namespace Performance.Application.UnitTests.Sessions.Categories;

[TestSubject(typeof(SessionCategoriesClient))]
public sealed class SessionCategoriesClientTests
{
    private readonly SessionCategoriesClient _client;

    public SessionCategoriesClientTests()
    {
        var data = new PerformanceData
        {
            Programs = [new WorkoutProgram { Id = "mine", Name = "Mine", Sessions = [new WorkoutSession { Id = "s1", Name = "Jambes lourdes" }] }]
        };
        _client = new SessionCategoriesClient(new PerformanceStore(new Repository(data)), new Catalog());
    }

    [Fact]
    public void Categories_StartWithTheBuiltInOnes() =>
        _client.Categories.Select(category => category.Id).ShouldBe(["legs", "upper", "back", "chest-shoulders", "arms", "full-body"]);

    [Fact]
    public async Task CreateAsync_AddsTheCategoryAndAssignsTheSession()
    {
        var request = Build(CreateCategoryRequest.Build().WithName("  Cardio ").ForSession("s1").Create());

        (await _client.CreateAsync(request)).IsSuccess.ShouldBeTrue();

        _client.Categories.Last().Name.ShouldBe("Cardio");
        _client.GetCategoryIds("s1").ShouldBe([request.CategoryId]);
    }

    [Theory]
    [InlineData("jambes")] // built-in French name, any case
    [InlineData("Legs")]   // built-in English name
    public async Task CreateAsync_RejectsATakenName(string name) =>
        Code(await _client.CreateAsync(Build(CreateCategoryRequest.Build().WithName(name).Create()))).ShouldBe("CategoryExists");

    [Fact]
    public async Task CreateAsync_RejectsAnUnknownSession() =>
        Code(await _client.CreateAsync(Build(CreateCategoryRequest.Build().WithName("Cardio").ForSession("nope").Create()))).ShouldBe("UnknownSession");

    [Fact]
    public void CreateRequest_RejectsAnInvalidName()
    {
        Code(CreateCategoryRequest.Build().WithName("   ").Create()).ShouldBe("InvalidCategoryName");
        Code(CreateCategoryRequest.Build().WithName(new string('a', SessionCategoryRules.MaximumNameLength + 1)).Create()).ShouldBe("InvalidCategoryName");
    }

    [Fact]
    public async Task ToggleAsync_PutsInThenTakesOut()
    {
        (await _client.ToggleAsync(new ToggleCategoryRequest("s1", "legs"))).IsSuccess.ShouldBeTrue();
        _client.GetCategoryIds("s1").ShouldBe(["legs"]);

        (await _client.ToggleAsync(new ToggleCategoryRequest("s1", "legs"))).IsSuccess.ShouldBeTrue();
        _client.GetCategoryIds("s1").ShouldBeEmpty();
    }

    [Fact]
    public async Task ToggleAsync_ChecksTheSessionBeforeTheCategory() =>
        Code(await _client.ToggleAsync(new ToggleCategoryRequest("nope", "nope"))).ShouldBe("UnknownSession");

    [Fact]
    public async Task RenameAsync_RenamesAndKeepsTheOrder()
    {
        (await _client.RenameAsync(Build(RenameCategoryRequest.Build().WithCategory("back").WithName("Dos & lombaires").Create()))).IsSuccess.ShouldBeTrue();

        _client.Categories[2].ShouldBe(new SessionCategory("back", "Dos & lombaires"));
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheCategoryFromItsSessions()
    {
        await _client.ToggleAsync(new ToggleCategoryRequest("s1", "legs"));

        (await _client.DeleteAsync(new DeleteCategoryRequest("legs"))).IsSuccess.ShouldBeTrue();

        _client.Categories.ShouldNotContain(category => category.Id == "legs");
        _client.GetCategoryIds("s1").ShouldBeEmpty();
        Code(await _client.DeleteAsync(new DeleteCategoryRequest("legs"))).ShouldBe("UnknownCategory");
    }

    private static T Build<T>(Result<T> result) => result.Match(value => value, error => throw new InvalidOperationException(error.Code));
    private static string Code<T>(Result<T> result) => result.Match(_ => "", error => error.Code);

    private sealed class Catalog : ITrainingCatalog
    {
        public IReadOnlyList<Exercise> Exercises => [];
        public IReadOnlyList<WorkoutProgram> Programs => [];
    }

    private sealed class Repository(PerformanceData data) : IPerformanceDataRepository
    {
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(data);
        public ValueTask SaveAsync(PerformanceData saved, CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
    }
}
