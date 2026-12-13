using JetBrains.Annotations;
using Performance.App.Features.Exercises.State;
using Performance.App.Shared.Data;
using Performance.App.Shared.Store;
using Performance.Domain.Exercises;
using Shouldly;
using Xunit;

namespace Performance.App.UnitTests.Features.Exercises.State;

[TestSubject(typeof(ExercisesReducers))]
public sealed class ExercisesStateTests
{
    private static Exercise Exercise(string id, string name, string gym = "One Air", params string[] tags) =>
        new() { Id = id, Name = name, Tags = tags, Variants = [new GymVariant { Gym = gym }] };

    private static readonly ExercisesView View = new(
        [Exercise("bench", "Développé couché", "One Air", "chest"), Exercise("row", "Rowing", "Basic-Fit", "back")], "One Air");

    private static ExercisesState Reduce(ExercisesState state, params object[] actions) =>
        actions.Aggregate(state, (current, action) => ExercisesReducers.Create().Reduce(current, action));

    [Fact]
    public void Editor_OpensSavesOnceAndClosesWithASavedNotice()
    {
        var exercise = Exercise("bench", "Développé couché");
        var saving = Reduce(ExercisesState.Initial, new ExerciseEditorOpened(), new ExerciseSaveRequested(exercise));
        saving.Editor.ShouldBe(new ExerciseEditor(true, true, ""));

        Reduce(saving, new ExerciseSaveRequested(exercise)).ShouldBeSameAs(saving);
        Reduce(saving, new ExerciseEditorClosed()).ShouldBeSameAs(saving);

        var saved = Reduce(saving, new ExerciseSaved());
        saved.Editor.ShouldBe(ExerciseEditor.Closed);
        saved.Saved.ShouldBeTrue();
        Reduce(saved, new ExerciseEditorOpened()).Saved.ShouldBeFalse();
    }

    [Fact]
    public void Editor_RejectionAndFailureKeepTheDialogOpenWithAMessage()
    {
        var open = Reduce(ExercisesState.Initial, new ExerciseEditorOpened());
        Reduce(open, new ExerciseEditorRejected("Nom requis")).Editor.ShouldBe(new ExerciseEditor(true, false, "Nom requis"));

        var failed = Reduce(open, new ExerciseSaveRequested(Exercise("x", "X")), new ExerciseSaveFailed("DuplicateExercise"));
        failed.Editor.Open.ShouldBeTrue();
        failed.Editor.Saving.ShouldBeFalse();
        failed.Editor.Message.ShouldNotBeEmpty();
    }

    [Fact]
    public void SaveRequest_WithoutAnOpenDialogIsIgnored() =>
        Reduce(ExercisesState.Initial, new ExerciseSaveRequested(Exercise("x", "X"))).ShouldBeSameAs(ExercisesState.Initial);

    [Fact]
    public void Selectors_FilterByGymAndSearchAndFindSimilarNames()
    {
        ExercisesSelectors.Filtered.Select((View, "", "")).Count.ShouldBe(2);
        ExercisesSelectors.Filtered.Select((View, "Basic-Fit", "")).Select(exercise => exercise.Id).ShouldBe(["row"]);
        ExercisesSelectors.Filtered.Select((View, "", "chest")).Select(exercise => exercise.Id).ShouldBe(["bench"]);

        ExercisesSelectors.Similar(View, "developpe couche", null).Select(exercise => exercise.Id).ShouldBe(["bench"]);
        ExercisesSelectors.Similar(View, "developpe couche", "bench").ShouldBeEmpty();
        ExercisesSelectors.Similar(View, "Dé", null).ShouldBeEmpty();
    }

    private sealed class FakeGateway : IExercisesGateway
    {
        public int Loads { get; private set; }
        public List<Exercise> Saved { get; } = [];
        public string? Error { get; set; }

        public Task<ExercisesView> LoadAsync(CancellationToken cancellationToken = default) { Loads++; return Task.FromResult(View); }
        public Task<string?> SaveAsync(Exercise exercise, CancellationToken cancellationToken = default)
        {
            Saved.Add(exercise);
            return Task.FromResult(Error);
        }
    }

    private sealed class Services(IExercisesGateway gateway) : IServiceProvider
    {
        public object? GetService(Type serviceType) => serviceType == typeof(IExercisesGateway) ? gateway : null;
    }

    [Fact]
    public void Effects_LoadOnOpenReloadOnSaveAndSaveTheDialog()
    {
        var gateway = new FakeGateway();
        var store = new AppStore().AddExercises(new Services(gateway));

        store.Dispatch(new PerformanceDataChanged());
        gateway.Loads.ShouldBe(0);
        store.Dispatch(new ExercisesOpened());
        store.Get<ExercisesState>().Value.View.ShouldBeSameAs(View);

        store.Dispatch(new ExerciseSaveRequested(Exercise("ignored", "Closed dialog")));
        gateway.Saved.ShouldBeEmpty();

        store.Dispatch(new ExerciseEditorOpened());
        store.Dispatch(new ExerciseSaveRequested(Exercise("new", "Curl")));
        gateway.Saved.Select(exercise => exercise.Id).ShouldBe(["new"]);
        store.Get<ExercisesState>().Value.Saved.ShouldBeTrue();
    }

    [Fact]
    public void Effects_SaveErrorKeepsTheDialogOpen()
    {
        var gateway = new FakeGateway { Error = "DuplicateExercise" };
        var store = new AppStore().AddExercises(new Services(gateway));

        store.Dispatch(new ExerciseEditorOpened());
        store.Dispatch(new ExerciseSaveRequested(Exercise("new", "Curl")));

        store.Get<ExercisesState>().Value.Editor.Open.ShouldBeTrue();
        store.Get<ExercisesState>().Value.Editor.Saving.ShouldBeFalse();
    }
}
