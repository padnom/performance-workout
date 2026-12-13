using Performance.Tests.Shared;
using Performance.App.UnitTests.Setup;
using Bunit;
using JetBrains.Annotations;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Performance.Application;
using Performance.Domain.Workouts;
using Performance.Infrastructure.Exercises;
using Performance.Infrastructure.Programs;
using Shouldly;
using Xunit;
using Performance.App.Features.Programs;
using Performance.App.Features.Workouts;
using Performance.App.Features.Workouts.Rest;
using Performance.App.Shared;
using Performance.Application.Common.Persistence;
using Performance.Application.Programs.Sharing;
using Performance.Application.Programs.ImportPrograms;

namespace Performance.App.UnitTests.Features.Programs;

[TestSubject(typeof(ProgramsPage))]
public sealed class TrainingProgramsUiTests : IDisposable
{
    private readonly BunitContext _context = new();
    private readonly Repository _repository = new();
    private readonly Files _files = new();
    private readonly AppNavigationService _navigation = new();
    private readonly JsonProgramPackageCodec _codec = new();
    private readonly ApplicationClients _state;

    public TrainingProgramsUiTests()
    {
        _state = TestApp.Register(_context.Services, _repository, new DefaultTrainingCatalog(), TimeProvider.System);
        _context.Services.AddSingleton(TimeProvider.System);
        _context.Services.AddSingleton<IProgramFiles>(_files);
        _context.Services.AddSingleton<IProgramPackageCodec>(_codec);
        _context.Services.AddTransient<ImportWorkoutProgramsUseCase>();
        _context.Services.AddTransient<ExportWorkoutProgramsUseCase>();
        _context.Services.AddSingleton(_navigation);
        _context.Services.AddSingleton<IWorkoutFeedback>(new Feedback());
    }

    [Fact]
    public void Programs_Categories_FileFromPreviewFilterAndManage()
    {
        var page = _context.Render<ProgramsPage>();
        var sessionId = page.FindAll("[data-group=push] .library-row")[0].GetAttribute("data-session")!;
        var total = page.FindAll(".library-row").Count;

        // Act: file the session in "Dos" from its preview
        page.Find($"[data-session={sessionId}] .library-open").Click();
        page.Find(".session-categories [data-category=back]").Click();

        // Assert
        _state.Categories.GetCategoryIds(sessionId).ShouldBe(["back"]);
        page.Find(".session-categories [data-category=back]").GetAttribute("aria-pressed").ShouldBe("true");

        // Act: create a new category from the preview
        page.Find(".category-chip-new").Click();
        page.Find(".category-chip-input").Input("Upper + dos");
        page.Find(".category-chip-save").Click();

        // Assert
        _state.Categories.Categories[^1].DisplayName.ShouldBe("Upper + dos");
        _state.Categories.GetCategoryIds(sessionId).Count.ShouldBe(2);
        page.Find(".start-close").Click();
        page.Find($"[data-session={sessionId}] .library-category-names").TextContent.ShouldBe("Dos · Upper + dos");

        // Act: filter by category
        page.Find(".category-filter[data-category=back]").Click();

        // Assert
        page.FindAll(".library-row").Select(row => row.GetAttribute("data-session")).ShouldBe([sessionId]);

        // Act: filter by an empty category, then clear
        page.Find(".category-filter[data-category=legs]").Click();
        page.Find(".library-empty").TextContent.ShouldContain("Aucune séance dans cette catégorie");
        page.Find(".category-filter[data-category=legs]").Click();
        page.FindAll(".library-row").Count.ShouldBe(total);

        // Act: rename and delete from the manager
        page.Find(".manage-categories").Click();
        page.Find(".category-item[data-category=back] .category-rename").Click();
        page.Find(".category-rename-input").Input("Dos & lombaires");
        page.Find(".category-rename-save").Click();
        page.Find(".category-item[data-category=legs] .category-delete").Click();

        // Assert
        _state.Categories.Categories.Single(category => category.Id == "back").DisplayName.ShouldBe("Dos & lombaires");
        page.FindAll(".category-filter[data-category=legs]").ShouldBeEmpty();
        page.Find(".category-manager-close").Click();
        page.FindAll(".category-manager").ShouldBeEmpty();
    }

    [Fact]
    public void Programs_Library_ListsGymProgramAndFiltersFamiliesWithoutWriting()
    {
        // Act
        var page = _context.Render<ProgramsPage>();

        // Assert
        page.FindAll("[data-group=gym-one-air] .library-row").Count.ShouldBe(4);
        page.Find("[data-group=gym-one-air] h2").TextContent.ShouldBe("Programme On Air");
        page.FindAll("[data-group=gym-basic-fit]").ShouldBeEmpty();
        page.FindAll(".library-filter").Select(button => button.TextContent).ShouldBe(["Tous", "★ Favoris", "Mes séances", "On Air", "Classiques", "Ciblées"]);
        page.FindAll("[data-group=push] .library-row").Count.ShouldBe(4);
        page.FindAll("[data-session=push]").ShouldBeEmpty();

        // Act
        page.Find("[data-filter=gym]").Click();

        // Assert
        page.FindAll(".library-group").Select(group => group.GetAttribute("data-group")).ShouldBe(["gym-one-air"]);

        // Act
        page.Find("[data-filter=classic]").Click();

        // Assert
        page.FindAll(".library-group").Select(group => group.GetAttribute("data-group")).ShouldBe(["push", "pull", "legs", "upper", "arms", "full"]);

        // Act
        page.Find("[data-filter=targeted]").Click();

        // Assert
        page.FindAll(".library-group").Count.ShouldBe(5);
        _repository.Saves.ShouldBe(0);
    }

    [Theory]
    [InlineData("presse", "quads-calves")]
    [InlineData("ischio", "hams-glutes")]
    public void Programs_LibrarySearch_MatchesSessionExercisesAndMuscles(string search, string expectedGroup)
    {
        // Arrange
        var page = _context.Render<ProgramsPage>();
        var before = page.FindAll(".library-row").Count;

        // Act
        page.Find(".library-search").Input(search);

        // Assert
        var rows = page.FindAll(".library-row");
        rows.Count.ShouldBeGreaterThan(0);
        rows.Count.ShouldBeLessThan(before);
        page.FindAll($"[data-group={expectedGroup}] .library-row").ShouldNotBeEmpty();

        // Act
        page.Find(".library-search").Input("zzz introuvable");

        // Assert
        page.FindAll(".library-row").ShouldBeEmpty();
        page.Find(".library-empty").TextContent.ShouldContain("Aucune séance ne correspond");
    }

    [Fact]
    public async Task Programs_GymFilter_FollowsCurrentGym()
    {
        // Arrange
        await _state.Store.InitializeAsync();
        await _state.Settings.SetGymAsync("Basic-Fit");

        // Act
        var page = _context.Render<ProgramsPage>();

        // Assert
        page.FindAll("[data-group=gym-one-air]").ShouldBeEmpty();
        page.FindAll("[data-group=gym-basic-fit] .library-row").Count.ShouldBe(4);
        page.Find("[data-filter=gym]").TextContent.ShouldBe("Basic-Fit");
    }

    [Fact]
    public async Task Programs_Menu_BackClosesWithoutWrite()
    {
        // Arrange
        var page = _context.Render<ProgramsPage>();
        page.Find(".programs-menu-toggle").Click();
        page.Find(".programs-menu").ShouldNotBeNull();

        // Act
        await page.InvokeAsync(() => _navigation.RequestBackAsync());

        // Assert
        page.FindAll("[role=dialog]").ShouldBeEmpty();
        _repository.Saves.ShouldBe(0);
    }

    [Fact]
    public void Programs_Start_GymChangeMapsPreviewAndActualSession()
    {
        // Arrange
        var page = _context.Render<ProgramsPage>();
        page.Find("[data-session=one-air-push] .library-open").Click();

        // Act
        page.Find(".start-preview select").Change("Basic-Fit");

        // Assert
        page.Find(".start-preview").TextContent.ShouldNotContain("Life Fitness Chest Press");
        _state.Store.Data.ActiveWorkout.ShouldBeNull();

        // Act
        page.Find(".start-preview .primary-button").Click();
        page.Find("[role=dialog] .primary-button").Click();

        // Assert
        page.WaitForAssertion(() => _state.Store.Data.ActiveWorkout!.Session!.Id.ShouldBe("basic-fit-push"));
        _state.Store.Data.ActiveWorkout!.DefaultGym.ShouldBe("Basic-Fit");
    }

    [Fact]
    public async Task Workout_OptionalAbs_AreNotCountedUntilManualAddition()
    {
        // Arrange
        await _state.Store.InitializeAsync();
        await _state.Workouts.StartAsync(_state.Workouts.GetRecommendedProgram("One Air")!.Sessions[0], "One Air");
        var page = _context.Render<WorkoutPage>();

        // Assert
        page.Find(".workout-completion").TextContent.ShouldContain("0 / 20");
        page.Find(".optional-abs").TextContent.ShouldContain("10–15");
        _state.Store.Data.ActiveWorkout!.Session!.Exercises.Count.ShouldBe(5);

        // Act
        page.Find(".add-optional-abs").Click();

        // Assert
        page.WaitForAssertion(() => page.FindAll(".optional-abs").ShouldBeEmpty());
        _state.Store.Data.ActiveWorkout!.Session!.Exercises.Count.ShouldBe(7);
        page.Find(".workout-completion").TextContent.ShouldContain("0 / 24");
    }

    [Fact]
    public async Task Programs_ActiveWorkout_ShowsMessageInsteadOfOpeningSession()
    {
        // Arrange
        await _state.Store.InitializeAsync();
        await _state.Workouts.StartAsync(_state.Workouts.GetRecommendedProgram("One Air")!.Sessions[0], "One Air");
        var active = _state.Store.Data.ActiveWorkout;
        var page = _context.Render<ProgramsPage>();

        // Act
        page.Find("[data-session=pc] .library-start").Click();

        // Assert
        page.FindAll("[role=dialog]").ShouldBeEmpty();
        page.Find(".notice").TextContent.ShouldContain("Une séance est déjà en cours");
        page.Find(".resume-workout").ShouldNotBeNull();
        _state.Store.Data.ActiveWorkout.ShouldBeSameAs(active);
    }

    [Fact]
    public async Task Programs_ImportedBasicFitProgram_StartsInItsOwnGymIncludingStandardEquipment()
    {
        // Arrange
        await _state.Store.InitializeAsync();
        var original = _state.Workouts.GetRecommendedProgram("Basic-Fit")!;
        var shareable = original with { Sessions = original.Sessions.Select(session => session with
        {
            Exercises = session.Exercises.Select(plan => plan with { Gym = null }).ToArray(),
            OptionalExercises = session.OptionalExercises.Select(plan => plan with { Gym = null }).ToArray()
        }).ToArray() };
        var json = new ExportWorkoutProgramsUseCase(_codec).Execute([shareable], _state.Exercises.All);
        (await _state.Programs.ImportAsync(new ImportProgramsRequest(new ImportWorkoutProgramsUseCase(_codec).Execute(json)))).IsSuccess.ShouldBeTrue();
        var imported = _state.Store.Data.Programs.Single();
        var page = _context.Render<ProgramsPage>();
        page.Find("[data-filter=mine]").Click();

        // Act
        page.Find($"[data-session='{imported.Sessions[0].Id}'] .library-start").Click();

        // Assert
        page.Find("[role=dialog] select").GetAttribute("value").ShouldBe("Basic-Fit");
        _state.Settings.CurrentGym.ShouldBe("One Air");

        // Act
        page.Find("[role=dialog] .primary-button").Click();

        // Assert
        page.WaitForAssertion(() => _state.Store.Data.ActiveWorkout!.DefaultGym.ShouldBe("Basic-Fit"));
        _state.Store.Data.ActiveWorkout!.ExerciseGyms.Values.ShouldAllBe(gym => gym == "Basic-Fit");
        _state.Store.Data.ActiveWorkout.Session!.Id.ShouldBe(imported.Sessions[0].Id);
    }

    [Fact]
    public async Task Workout_FailedOptionalAddition_RetainsOfferAndCoreCounts()
    {
        // Arrange
        await _state.Store.InitializeAsync();
        await _state.Workouts.StartAsync(_state.Workouts.GetRecommendedProgram("One Air")!.Sessions[0], "One Air");
        var page = _context.Render<WorkoutPage>();
        _repository.Fail = true;

        // Act
        page.Find(".add-optional-abs").Click();

        // Assert
        page.Find(".optional-abs").ShouldNotBeNull();
        page.Find(".workout-completion").TextContent.ShouldContain("0 / 20");
        _state.Store.Data.ActiveWorkout!.Session!.Exercises.Count.ShouldBe(5);
        page.Find(".notice").TextContent.ShouldContain("L’enregistrement a échoué");
    }

    [Fact]
    public async Task Workout_ExplicitSessionGym_ChangesDefaultWithoutChangingExistingMachineOrSettings()
    {
        // Arrange
        await _state.Store.InitializeAsync();
        await _state.Workouts.StartAsync(_state.Workouts.GetRecommendedProgram("One Air")!.Sessions[0], "One Air");
        var firstId = _state.Store.Data.ActiveWorkout!.Session!.Exercises[0].ExerciseId;
        await _state.Workouts.UpdateSetAsync(firstId, 0, new TrainingSet { Weight = "40", Reps = "10" });
        var page = _context.Render<WorkoutPage>();

        // Act
        page.Find(".workout-page > .gym-field select").Change("Basic-Fit");

        // Assert
        _state.Store.Data.ActiveWorkout!.DefaultGym.ShouldBe("Basic-Fit");
        _state.Store.Data.ActiveWorkout.ExerciseGyms[firstId].ShouldBe("One Air");
        _state.Settings.CurrentGym.ShouldBe("One Air");
        _state.Workouts.GetSets(firstId)[0].Weight.ShouldBe("40");
    }

    [Fact]
    public async Task ProgramSharing_Export_ContainsOnlyTrainingDefinitionsAndNoLongerOffersWeek()
    {
        // Arrange
        await _state.Store.InitializeAsync();
        await _state.Workouts.UseGymProgramWeekAsync("One Air");
        var page = _context.Render<ProgramSharing>();
        page.InvokeAsync(() => page.Instance.OpenExport()).GetAwaiter().GetResult();

        // Assert
        page.Find(".program-sharing").TextContent.ShouldNotContain("Ma semaine");
        page.FindAll("[data-share-program=react-week-plan]").ShouldBeEmpty();
        page.Find(".export-programs").HasAttribute("disabled").ShouldBeTrue();

        // Act
        page.Find("[data-share-program=gym-one-air]").Change(true);
        page.Find(".export-programs").Click();

        // Assert
        page.WaitForAssertion(() => _files.Shared.ShouldNotBeNull());
        var package = _codec.Decode(_files.Shared!);
        package.Programs.Single().Sessions.Count.ShouldBe(4);
        _files.Shared!.ShouldNotContain("activeWorkout");
        _files.Shared!.ShouldNotContain("history");
        _files.Shared!.ShouldNotContain("weight");
    }

    [Fact]
    public async Task ProgramSharing_ImportPreview_OnlyAddsAfterConfirmation()
    {
        // Arrange
        await _state.Store.InitializeAsync();
        _files.Picked = new ExportWorkoutProgramsUseCase(_codec).Execute([_state.Workouts.GetRecommendedProgram("One Air")!], _state.Exercises.All);
        var page = _context.Render<ProgramSharing>();
        var existing = _state.Store.Data.Programs.Count;

        // Act
        page.InvokeAsync(() => page.Instance.PickAsync()).GetAwaiter().GetResult();

        // Assert
        page.Find(".program-import-preview").TextContent.ShouldContain("1 programme(s)");
        _state.Store.Data.Programs.Count.ShouldBe(existing);

        // Act
        page.Find(".confirm-program-import").Click();

        // Assert
        page.WaitForAssertion(() => _state.Store.Data.Programs.Count.ShouldBe(existing + 1));
        _state.Workouts.WeekSessions.ShouldBeEmpty();
        page.FindAll(".program-import-preview").ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{}")]
    public void ProgramSharing_CancelledOrInvalidFile_DoesNotWrite(string? json)
    {
        // Arrange
        _files.Picked = json;
        _context.Render<ProgramsPage>();
        var page = _context.Render<ProgramSharing>();

        // Act
        page.InvokeAsync(() => page.Instance.PickAsync()).GetAwaiter().GetResult();

        // Assert
        _repository.Saves.ShouldBe(0);
        page.FindAll(".program-import-preview").ShouldBeEmpty();
    }

    [Fact]
    public async Task ProgramSharing_FailedImport_LeavesPreviewOpenAndDataIntact()
    {
        // Arrange
        await _state.Store.InitializeAsync();
        _files.Picked = new ExportWorkoutProgramsUseCase(_codec).Execute([_state.Workouts.GetRecommendedProgram("One Air")!], _state.Exercises.All);
        var page = _context.Render<ProgramSharing>();
        page.InvokeAsync(() => page.Instance.PickAsync()).GetAwaiter().GetResult();
        _repository.Fail = true;

        // Act
        page.Find(".confirm-program-import").Click();

        // Assert
        page.Find(".program-import-preview [role=alert]").TextContent.ShouldContain("L’enregistrement a échoué");
        _state.Store.Data.Programs.ShouldBeEmpty();
    }

    [Fact]
    public async Task ProgramSharing_PreviewBack_CancelsWithoutWriting()
    {
        // Arrange
        await _state.Store.InitializeAsync();
        _files.Picked = new ExportWorkoutProgramsUseCase(_codec).Execute([_state.Workouts.GetRecommendedProgram("One Air")!], _state.Exercises.All);
        var page = _context.Render<ProgramSharing>();
        page.InvokeAsync(() => page.Instance.PickAsync()).GetAwaiter().GetResult();

        // Act
        await page.InvokeAsync(() => _navigation.RequestBackAsync());

        // Assert
        page.FindAll(".program-import-preview").ShouldBeEmpty();
        _repository.Saves.ShouldBe(0);
    }

    [Fact]
    public async Task ProgramSharing_MultiplePrograms_ExportsBothGymProfiles()
    {
        // Arrange
        await _state.Store.InitializeAsync();
        var page = _context.Render<ProgramSharing>();
        page.InvokeAsync(() => page.Instance.OpenExport()).GetAwaiter().GetResult();

        // Act
        page.Find("[data-share-program=gym-one-air]").Change(true);
        page.Find("[data-share-program=gym-basic-fit]").Change(true);
        page.Find(".export-programs").Click();

        // Assert
        var package = _codec.Decode(_files.Shared!);
        package.Programs.Select(program => program.Gym).ShouldBe(new[] { "One Air", "Basic-Fit" });
        package.Programs.Sum(program => program.Sessions.Count).ShouldBe(8);
    }

    public void Dispose() => _context.Dispose();
    private sealed class Feedback : IWorkoutFeedback { public void NotifyRestCompleted() { } }
    private sealed class Files : IProgramFiles
    {
        public string? Picked { get; set; }
        public string? Shared { get; private set; }
        public Task<string?> PickProgramsAsync(CancellationToken cancellationToken = default) => Task.FromResult(Picked);
        public Task ShareProgramsAsync(string json, CancellationToken cancellationToken = default) { Shared = json; return Task.CompletedTask; }
        public string? PickedSession { get; set; }
        public string? SharedSessionJson { get; private set; }
        public string? SharedSessionName { get; private set; }
        public string? SharedText { get; private set; }
        public string? SharedTextTitle { get; private set; }
        public Task<string?> PickSessionAsync(CancellationToken cancellationToken = default) => Task.FromResult(PickedSession);
        public Task ShareSessionAsync(string json, string name, CancellationToken cancellationToken = default) { SharedSessionJson = json; SharedSessionName = name; return Task.CompletedTask; }
        public Task ShareTextAsync(string text, string title, CancellationToken cancellationToken = default) { SharedText = text; SharedTextTitle = title; return Task.CompletedTask; }
    }
    private sealed class Repository : IPerformanceDataRepository
    {
        private PerformanceData _data = new();
        public int Saves { get; private set; }
        public bool Fail { get; set; }
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(_data);
        public ValueTask SaveAsync(PerformanceData data, CancellationToken cancellationToken = default)
        { if (Fail) throw new IOException("test failure"); _data = data; Saves++; return ValueTask.CompletedTask; }
    }
}
