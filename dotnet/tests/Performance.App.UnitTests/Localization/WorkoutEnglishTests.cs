using Performance.Tests.Shared;
using Performance.App.UnitTests.Setup;
using Performance.App.Shared;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Performance.Application;
using Performance.Domain.History;
using Performance.Domain.Workouts;
using Performance.Infrastructure.Exercises;
using Shouldly;
using Xunit;
using Performance.App.Features.Exercises;
using Performance.App.Features.Progress;
using Performance.App.Features.Sessions;
using Performance.Application.Common.Persistence;
using Performance.Application.Settings;

namespace Performance.App.UnitTests.Localization;

[Collection("DisplayLanguage")]
public sealed class WorkoutEnglishTests : IDisposable
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-10-02T12:00:00Z");
    private readonly BunitContext _context = new();
    private readonly Repository _repository = new();
    private readonly ApplicationClients _state;

    public WorkoutEnglishTests()
    {
        var clock = new Clock();
        _state = TestApp.Register(_context.Services, _repository, new DefaultTrainingCatalog(), clock);
        _context.Services.AddSingleton<TimeProvider>(clock);
    }

    [Fact]
    public async Task Progress_RendersEnglishTextsAndTags()
    {
        await _state.ReplaceDataAsync(new PerformanceData
        {
            History =
            [
                new TrainingSessionLog
                {
                    Id = "a", SessionId = "free", Date = Now.AddDays(-1), DurationMinutes = 30,
                    Exercises = [new ExercisePerformance { ExerciseId = "bench", Gym = "One Air", Sets = [new TrainingSet { Weight = "40", Reps = "8" }] }]
                }
            ]
        });
        using (DisplayLanguage.Use("en-US"))
        {
            var page = _context.Render<ProgressPage>();
            page.Find("h1").TextContent.ShouldBe("My progress");
            page.Find(".program-bars").TextContent.ShouldContain("Free workout");
            page.Find(".program-bars").TextContent.ShouldContain("1 workout");
            page.Find(".area-bars").TextContent.ShouldContain("Chest");
            page.Find(".area-bars").TextContent.ShouldNotContain("Pectoraux");
        }
    }

    [Fact]
    public void Exercises_RendersEnglishTextsAndTags()
    {
        using (DisplayLanguage.Use("en-US"))
        {
            var page = _context.Render<ExercisesPage>();
            page.WaitForAssertion(() => page.FindAll(".catalog-card").Count.ShouldBeGreaterThan(0));
            page.Find("h1").TextContent.ShouldBe("Exercises");
            page.Markup.ShouldContain("Filter by gym");
            page.Markup.ShouldContain("exercise(s)");
            page.Find(".catalog-card .muted").TextContent.ShouldContain("sets");
            page.Markup.ShouldContain("#Chest");
            page.Find(".primary-button").TextContent.ShouldContain("Create");
        }
    }

    [Fact]
    public void TagPicker_ShowsTranslatedTagButtons()
    {
        using (DisplayLanguage.Use("en-US"))
        {
            var page = _context.Render<TagPicker>();
            page.Markup.ShouldContain("Equipment");
            page.FindAll("button").Select(button => button.TextContent).ShouldContain("Chest");
        }
    }

    public void Dispose() => _context.Dispose();
    private sealed class Clock : TimeProvider { public override DateTimeOffset GetUtcNow() => Now; }
    private sealed class Repository : IPerformanceDataRepository
    {
        private PerformanceData _data = new();
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(_data);
        public ValueTask SaveAsync(PerformanceData data, CancellationToken cancellationToken = default) { _data = data; return ValueTask.CompletedTask; }
    }
}
