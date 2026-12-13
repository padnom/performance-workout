using Performance.Tests.Shared;
using Performance.App.UnitTests.Setup;
using Bunit;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;
using Performance.App.Features.Exercises;
using Performance.App.Shared;
using Performance.Application;
using Performance.Application.Common.Persistence;
using Performance.Infrastructure.Exercises;
using Shouldly;
using Xunit;

namespace Performance.App.UnitTests.Features.Exercises;

[TestSubject(typeof(ExercisesPage))]
public sealed class ExercisesPageTests : IDisposable
{
    private readonly BunitContext _context = new();
    private readonly ApplicationClients _state;

    public ExercisesPageTests()
    {
        _state = TestApp.Register(_context.Services, new MemoryRepository(), new DefaultTrainingCatalog(), TimeProvider.System);
    }

    [Fact]
    public void Search_NarrowsTheCatalogThroughTheStore()
    {
        var page = _context.Render<ExercisesPage>();
        var all = page.FindAll(".catalog-card").Count;
        all.ShouldBeGreaterThan(1);

        page.Find(".search-input").Input("zzz-introuvable");

        page.FindAll(".catalog-card").ShouldBeEmpty();
        page.Find(".empty-state").ShouldNotBeNull();
    }

    [Fact]
    public void Create_RefusesAnInvalidFormThenSavesAndShowsTheExercise()
    {
        var page = _context.Render<ExercisesPage>();
        page.Find(".page-heading .primary-button").Click();

        page.Find("form").Submit();
        page.Find(".editor-dialog [role=alert]").ShouldNotBeNull();

        page.Find(".editor-dialog input[maxlength='150']").Change("Curl marteau test");
        page.Find(".tag-picker button").Click();
        page.Find("form").Submit();

        page.WaitForAssertion(() => page.FindAll(".editor-dialog").ShouldBeEmpty());
        page.Find(".notice[role=status]").ShouldNotBeNull();
        _state.Exercises.All.ShouldContain(exercise => exercise.Name == "Curl marteau test" && exercise.IsCustom);
        page.Find(".search-input").Input("Curl marteau test");
        page.FindAll(".catalog-card").Count.ShouldBe(1);
    }

    public void Dispose() => _context.Dispose();

    private sealed class MemoryRepository : IPerformanceDataRepository
    {
        private PerformanceData _data = new();
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(_data);
        public ValueTask SaveAsync(PerformanceData data, CancellationToken cancellationToken = default)
        {
            _data = data;
            return ValueTask.CompletedTask;
        }
    }
}
