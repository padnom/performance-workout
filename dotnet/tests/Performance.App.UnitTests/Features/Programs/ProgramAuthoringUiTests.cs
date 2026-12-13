using Performance.Tests.Shared;
using Performance.App.UnitTests.Setup;
using Bunit;
using JetBrains.Annotations;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Performance.Application;
using Performance.Domain.Programs;
using Performance.Infrastructure.Exercises;
using Performance.Infrastructure.Programs;
using Shouldly;
using Xunit;
using Performance.App.Features.Programs;
using Performance.App.Features.Workouts.Rest;
using Performance.App.Shared;
using Performance.Application.Common.Persistence;
using Performance.Application.Programs.Sharing;

namespace Performance.App.UnitTests.Features.Programs;

[TestSubject(typeof(ProgramsPage))]
public sealed class ProgramAuthoringUiTests : IDisposable
{
    private readonly BunitContext _context = new();
    private readonly Repository _repository = new();
    private readonly AppNavigationService _navigation = new();
    private readonly Files _files = new();
    private readonly ApplicationClients _state;

    public ProgramAuthoringUiTests()
    {
        _state = TestApp.Register(_context.Services, _repository, new DefaultTrainingCatalog(), TimeProvider.System);
        _context.Services.AddSingleton(TimeProvider.System);
        _context.Services.AddSingleton(_navigation);
        _context.Services.AddSingleton<IWorkoutFeedback>(new Feedback());
        _context.Services.AddSingleton<IProgramFiles>(_files);
        _context.Services.AddSingleton<IProgramPackageCodec>(new JsonProgramPackageCodec());
        _context.Services.AddTransient<ImportWorkoutProgramsUseCase>();
        _context.Services.AddTransient<ExportWorkoutProgramsUseCase>();
    }

    [Fact]
    public void CreateProgram_MultipleSessionsAndPrescriptions_SaveOneAtomicProgramWithFavoriteSessions()
    {
        // Arrange
        var page = OpenEditor();
        page.Find(".program-name").Change("Ma progression");
        page.Find(".program-description").Change("Deux séances personnelles");
        var firstExerciseId = AddFirstExercise(page, 0);
        var secondExerciseId = AddFirstExercise(page, 0);
        page.FindAll(".draft-exercise")[0].QuerySelector(".draft-sets")!.Change("3");
        page.FindAll(".draft-exercise")[0].QuerySelector(".draft-repetitions")!.Change("8–12");
        page.FindAll(".draft-exercise")[0].QuerySelector(".draft-rest")!.Change("2:00");
        page.FindAll(".move-exercise-down")[0].Click();
        page.Find(".draft-session-name").Change("Haut du corps");
        page.Find(".add-draft-session").Click();
        page.FindAll(".draft-session-name")[1].Change("Jambes");
        var legExerciseId = AddFirstExercise(page, 1);
        page.FindAll(".move-session-up")[1].Click();
        page.Find(".draft-favorite").Change(true);

        // Act
        page.Find(".save-program").Click();

        // Assert
        page.WaitForAssertion(() => _state.Store.Data.Programs.Count.ShouldBe(1));
        _repository.Saves.ShouldBe(1);
        var saved = _state.Store.Data.Programs.Single();
        saved.Name.ShouldBe("Ma progression");
        saved.Description.ShouldBe("Deux séances personnelles");
        saved.Sessions.Select(session => session.Name).ShouldBe(["Jambes", "Haut du corps"]);
        saved.Sessions[0].Exercises.Single().ExerciseId.ShouldBe(legExerciseId);
        saved.Sessions[1].Exercises.Select(plan => plan.ExerciseId).ShouldBe([secondExerciseId, firstExerciseId]);
        saved.Sessions[1].Exercises[1].Sets.ShouldBe(3);
        saved.Sessions[1].Exercises[1].RepTarget.ShouldBe("8–12");
        saved.Sessions[1].Exercises[1].Rest.ShouldBe("2:00");
        _state.Sessions.FavoriteSessionIds.OrderBy(id => id).ShouldBe(saved.Sessions.Select(session => session.Id).Order());
        page.FindAll(".program-editor").ShouldBeEmpty();
        page.Find($"[data-group='{saved.Id}'] h2").TextContent.ShouldBe("Ma progression");
        page.Find("[data-filter=favorites]").Click();
        page.FindAll(".library-group").Select(group => group.GetAttribute("data-group")).ShouldBe([saved.Id]);
        page.FindAll(".library-row").Select(row => row.GetAttribute("data-session")).ShouldBe(saved.Sessions.Select(session => session.Id));
        _state.Store.Data.ActiveWorkout.ShouldBeNull();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateProgram_CancelOrAndroidBack_DiscardsDraftWithoutSaving(bool back)
    {
        // Arrange
        var page = OpenEditor();
        page.Find(".program-name").Change("Brouillon");
        AddFirstExercise(page, 0);
        page.Find(".add-draft-session").Click();

        // Act
        if (back) await page.InvokeAsync(() => _navigation.RequestBackAsync());
        if (!back) page.Find(".cancel-program").Click();

        // Assert
        page.FindAll(".program-editor").ShouldBeEmpty();
        _repository.Saves.ShouldBe(0);
        _state.Store.Data.Programs.ShouldBeEmpty();
        page.Find(".programs-menu-toggle").Click();
        page.Find(".create-program").Click();
        page.Find(".program-name").GetAttribute("value").ShouldBe("");
        page.FindAll(".draft-session").Count.ShouldBe(1);
        page.FindAll(".draft-exercise").ShouldBeEmpty();
        page.Find(".draft-favorite").HasAttribute("checked").ShouldBeFalse();
    }

    [Fact]
    public void CreateProgram_InvalidNameEmptySessionAndRest_KeepDraftAndExplainCorrection()
    {
        // Arrange
        var page = OpenEditor();

        // Act
        page.Find(".save-program").Click();

        // Assert
        page.Find(".program-editor [role=alert]").TextContent.ShouldContain("nom de programme");
        page.Find(".program-name").Change("Valide");
        page.Find(".save-program").Click();
        page.Find(".program-editor [role=alert]").TextContent.ShouldContain("exercices dans chaque séance");
        AddFirstExercise(page, 0);
        page.Find(".draft-rest").Change("1:99");
        page.Find(".save-program").Click();
        page.Find(".program-editor [role=alert]").TextContent.ShouldContain("M:ss");
        page.Find(".draft-rest").Change(new string('0', 101) + ":15");
        page.Find(".save-program").Click();
        page.Find(".program-editor [role=alert]").TextContent.ShouldContain("100 caractères maximum");
        page.Find(".program-name").GetAttribute("value").ShouldBe("Valide");
        _repository.Saves.ShouldBe(0);
        _state.Store.Data.Programs.ShouldBeEmpty();
    }

    [Fact]
    public void CreateProgram_FailedSave_RetainsDraftAndCanRetryOnce()
    {
        // Arrange
        var page = OpenEditor();
        page.Find(".program-name").Change("À conserver");
        AddFirstExercise(page, 0);
        page.Find(".draft-favorite").Change(true);
        _repository.Fail = true;

        // Act
        page.Find(".save-program").Click();

        // Assert
        page.Find(".program-editor [role=alert]").TextContent.ShouldContain("L’enregistrement a échoué");
        page.Find(".program-name").GetAttribute("value").ShouldBe("À conserver");
        page.FindAll(".draft-exercise").Count.ShouldBe(1);
        _state.Store.Data.Programs.ShouldBeEmpty();
        _state.Sessions.FavoriteSessionIds.ShouldBeEmpty();
        _repository.Fail = false;
        page.Find(".save-program").Click();
        page.WaitForAssertion(() => _state.Store.Data.Programs.Count.ShouldBe(1));
        _repository.Saves.ShouldBe(1);
        _state.Sessions.FavoriteSessionIds.Single().ShouldBe(_state.Store.Data.Programs.Single().Sessions.Single().Id);
    }

    [Fact]
    public async Task CreateProgram_PendingSave_DisablesControlsAndPreventsDuplicateSubmissionOrBack()
    {
        // Arrange
        var page = OpenEditor();
        page.Find(".program-name").Change("Une seule copie");
        AddFirstExercise(page, 0);
        _repository.PendingSave = new(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        var save = page.Find(".save-program").ClickAsync(new());
        page.WaitForAssertion(() => page.Find(".save-program").HasAttribute("disabled").ShouldBeTrue());
        await page.Find(".save-program").ClickAsync(new());
        await page.InvokeAsync(() => _navigation.RequestBackAsync());

        // Assert
        page.Find(".program-editor").GetAttribute("aria-busy").ShouldBe("true");
        page.Find(".cancel-program").HasAttribute("disabled").ShouldBeTrue();
        page.Find(".program-editor-fields").HasAttribute("disabled").ShouldBeTrue();
        _state.Store.Data.Programs.ShouldBeEmpty();
        _repository.PendingSave.SetResult();
        await save;
        page.WaitForAssertion(() => _state.Store.Data.Programs.Count.ShouldBe(1));
        _repository.Saves.ShouldBe(1);
    }

    [Fact]
    public void CreateProgram_RemoveExercisesAndSession_UpdatesOnlyLocalDraft()
    {
        // Arrange
        var page = OpenEditor();
        var id = AddFirstExercise(page, 0);
        page.Find(".add-draft-session").Click();
        AddFirstExercise(page, 1);

        // Act
        page.FindAll(".remove-draft-exercise")[0].Click();
        page.FindAll(".remove-draft-session")[1].Click();

        // Assert
        page.FindAll(".draft-session").Count.ShouldBe(1);
        page.FindAll(".draft-exercise").ShouldBeEmpty();
        page.Find($"[data-add-exercise='{id}']").ShouldNotBeNull();
        page.Find(".remove-draft-session").HasAttribute("disabled").ShouldBeTrue();
        _state.Store.Data.Programs.ShouldBeEmpty();
        _repository.Saves.ShouldBe(0);
    }

    [Fact]
    public void CreateProgram_GymFilterSearchAndDuplicatePrevention_PreserveChoicesAndBoundResults()
    {
        // Arrange
        var page = OpenEditor();
        page.Find(".program-gym").Change("Toutes");
        var candidates = page.FindAll("[data-add-exercise]");

        // Assert
        candidates.Count.ShouldBeLessThanOrEqualTo(12);

        // Act
        var exercise = _state.Exercises.Visible.First(item => item.Variants.Any(variant => variant.Gym == "One Air")
            && !ProgramDraft.Compatible(item, "Basic-Fit"));
        page.Find(".draft-exercise-search").Input(exercise.Name);
        page.Find($"[data-add-exercise='{exercise.Id}']").Click();
        page.FindAll($"[data-add-exercise='{exercise.Id}']").ShouldBeEmpty();
        page.Find(".program-name").Change("One Air spécifique");
        page.Find(".program-gym").Change("Basic-Fit");
        page.Find(".save-program").Click();

        // Assert
        page.FindAll(".draft-exercise").Count.ShouldBe(1);
        page.Find(".program-editor [role=alert]").TextContent.ShouldContain("ne correspond pas");
        _repository.Saves.ShouldBe(0);
        page.Find(".program-gym").Change("Toutes");
        page.Find(".save-program").Click();
        page.WaitForAssertion(() => _state.Store.Data.Programs.Single().Gym.ShouldBe("Toutes"));
        _state.Sessions.FavoriteSessionIds.ShouldBeEmpty();
    }

    [Fact]
    public void Favorites_BuiltInSessionToggle_UpdatesFavoritesFilterAndKeepsSearch()
    {
        // Arrange
        var variant = ProgramFamilies.VisibleSessions(_state.Programs.Programs.Single(program => program.Id == "pull"))[0].Id;
        var page = _context.Render<ProgramsPage>();
        page.Find(".library-search").Input("pull");

        // Act
        page.Find($"[data-group=pull] [data-favorite-session='{variant}']").Click();

        // Assert
        page.WaitForAssertion(() => _state.Sessions.IsFavorite(variant).ShouldBeTrue());
        page.Find($"[data-favorite-session='{variant}']").GetAttribute("aria-pressed").ShouldBe("true");
        page.Find(".library-search").GetAttribute("value").ShouldBe("pull");

        // Act
        page.Find("[data-filter=favorites]").Click();

        // Assert
        page.FindAll(".library-group").Select(group => group.GetAttribute("data-group")).ShouldBe(["pull"]);
        page.FindAll(".library-row").Select(row => row.GetAttribute("data-session")).ShouldBe([variant]);

        // Act
        page.Find($"[data-group=pull] [data-favorite-session='{variant}']").Click();

        // Assert
        page.WaitForAssertion(() => _state.Sessions.FavoriteSessionIds.ShouldBeEmpty());
        page.FindAll(".library-group").ShouldBeEmpty();
        page.Find(".library-empty").ShouldNotBeNull();
    }

    [Fact]
    public void CreateProgram_NewFavoriteImmediatelyAppearsInSharing_ExportsWithoutPersonalFavorites()
    {
        // Arrange
        var page = OpenEditor();
        page.Find(".program-name").Change("Mon programme partageable");
        AddFirstExercise(page, 0);
        page.Find(".draft-favorite").Change(true);
        page.Find(".save-program").Click();
        page.WaitForAssertion(() => _state.Store.Data.Programs.Count.ShouldBe(1));
        var program = _state.Store.Data.Programs.Single();
        page.Find(".programs-menu-toggle").Click();
        page.Find(".open-program-sharing").Click();

        // Act
        page.Find($"[data-share-program='{program.Id}']").Change(true);
        page.Find(".export-programs").Click();

        // Assert
        page.WaitForAssertion(() => _files.Shared.ShouldNotBeNull());
        var package = new JsonProgramPackageCodec().Decode(_files.Shared!);
        package.Programs.Single().Name.ShouldBe("Mon programme partageable");
        package.Exercises.Count.ShouldBe(1);
        _files.Shared!.ShouldNotContain("favorite");
        _files.Shared!.ShouldNotContain("settings");
        _repository.Saves.ShouldBe(1);
    }

    [Fact]
    public async Task Favorites_CustomSessionRemoval_StaysInMySessionsWithPreviewAndStart()
    {
        // Arrange
        await _state.Store.InitializeAsync();
        var exercise = _state.Exercises.Visible.First(item => ProgramDraft.Compatible(item, "One Air"));
        var draft = new ProgramDraft { Name = "Mon programme" };
        draft.Sessions[0].Exercises.Add(new() { ExerciseId = exercise.Id });
        (await _state.Programs.CreateAsync(draft.ToProgram(), true)).IsSuccess.ShouldBeTrue();
        var program = _state.Store.Data.Programs.Single();
        var page = _context.Render<ProgramsPage>();

        page.Find("[data-filter=favorites]").Click();

        // Act
        page.Find($"[data-group='{program.Id}'] [data-favorite-session='{program.Sessions[0].Id}']").Click();

        // Assert
        page.WaitForAssertion(() => page.FindAll(".library-group").ShouldBeEmpty());
        page.Find("[data-filter=mine]").Click();
        page.Find($"[data-group='{program.Id}']").ShouldNotBeNull();
        page.Find($"[data-session='{program.Sessions[0].Id}'] .library-open").Click();
        page.Find(".start-preview h2").TextContent.ShouldBe(program.Sessions[0].Name);
        page.Find(".start-preview").TextContent.ShouldContain(exercise.Name);
        _state.Store.Data.ActiveWorkout.ShouldBeNull();
        page.Find(".start-preview .primary-button").Click();
        page.Find("[role=dialog] .primary-button").Click();
        page.WaitForAssertion(() => _state.Store.Data.ActiveWorkout!.Session!.Id.ShouldBe(program.Sessions[0].Id));
        _context.Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/workouts");
    }

    [Fact]
    public void Favorites_FailedToggle_KeepsPreviousFavoriteStateAndReportsFailure()
    {
        // Arrange
        var page = _context.Render<ProgramsPage>();
        var id = _state.Programs.Programs.Single(program => program.Id == "gym-one-air").Sessions[0].Id;
        _repository.Fail = true;

        // Act
        page.Find($"[data-group=gym-one-air] [data-favorite-session='{id}']").Click();

        // Assert
        page.Find(".favorite-error").TextContent.ShouldContain("L’enregistrement a échoué");
        _state.Sessions.IsFavorite(id).ShouldBeFalse();
        page.Find($"[data-group=gym-one-air] [data-favorite-session='{id}']").GetAttribute("aria-pressed").ShouldBe("false");
    }

    private IRenderedComponent<ProgramsPage> OpenEditor()
    {
        var page = _context.Render<ProgramsPage>();
        page.Find(".programs-menu-toggle").Click();
        page.Find(".create-program").Click();
        return page;
    }

    private static string AddFirstExercise(IRenderedComponent<ProgramsPage> page, int sessionIndex)
    {
        var button = page.FindAll(".draft-session")[sessionIndex].QuerySelector("[data-add-exercise]")!;
        var id = button.GetAttribute("data-add-exercise")!;
        button.Click();
        return id;
    }

    public void Dispose() => _context.Dispose();
    private sealed class Feedback : IWorkoutFeedback { public void NotifyRestCompleted() { } }
    private sealed class Files : IProgramFiles
    {
        public string? Shared { get; private set; }
        public Task<string?> PickProgramsAsync(CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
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
        public TaskCompletionSource? PendingSave { get; set; }
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(_data);
        public async ValueTask SaveAsync(PerformanceData data, CancellationToken cancellationToken = default)
        {
            if (Fail) throw new IOException("test failure");
            if (PendingSave is { } pending) await pending.Task;
            _data = data; Saves++;
        }
    }
}
