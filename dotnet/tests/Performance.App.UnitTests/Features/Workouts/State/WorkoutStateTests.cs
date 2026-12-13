using Performance.App.UnitTests.Setup;
using System.Collections.Immutable;
using JetBrains.Annotations;
using Performance.App.Features.Workouts.State;
using Performance.App.Shared.Data;
using Performance.App.Shared.Store;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using Shouldly;
using Xunit;
using static Performance.App.Resources.Text;

namespace Performance.App.UnitTests.Features.Workouts.State;

[TestSubject(typeof(WorkoutReducers))]
public sealed class WorkoutStateTests
{
    private static readonly Exercise Squat = new() { Id = "squat", Name = "Squat", Tags = ["Quadriceps"] };
    private static readonly Exercise Crunch = new() { Id = "crunch", Name = "Crunch", Tags = ["Abdominaux"] };
    private static readonly Exercise Plank = new() { Id = "plank", Name = "Gainage", Tags = ["Abdominaux"] };

    private static readonly WorkoutView View = new(
        new ActiveWorkout
        {
            Session = new WorkoutSession
            {
                Id = "s", Name = "Jambes", Exercises = [new WorkoutExercise { ExerciseId = "squat", Order = 0 }],
                OptionalExercises = [new WorkoutExercise { ExerciseId = "crunch" }, new WorkoutExercise { ExerciseId = "plank" }],
            },
            RestExerciseId = "squat",
        },
        [Squat, Crunch, Plank], [Squat, Crunch, Plank],
        ImmutableDictionary<string, WorkoutCardView>.Empty.Add("squat", new WorkoutCardView("One Air",
            [new TrainingSet { Weight = "50", Reps = "10" }, new TrainingSet { Weight = "", Reps = "" }], [], [], 90, 50)),
        "One Air", false);

    private static WorkoutState Reduce(WorkoutState state, params object[] actions) =>
        actions.Aggregate(state, (current, action) => WorkoutReducers.Create().Reduce(current, action));

    private static readonly WorkoutState Loaded = WorkoutState.Initial with { Status = LoadStatus.Loaded, View = View };

    [Fact]
    public void PageCommands_RunOneAtATimeAndReportTheirOutcome()
    {
        var finish = new WorkoutFinished();
        var state = Reduce(Loaded, finish, new WorkoutCancelled());
        state.PageOperation.ShouldBe(finish.Operation);

        Reduce(state, new WorkoutCommandCompleted(Guid.NewGuid(), true, "", null)).ShouldBeSameAs(state);
        var done = Reduce(state, new WorkoutCommandCompleted(finish.Operation, false, "Erreur", null));
        done.IsBusy.ShouldBeFalse();
        done.LastOutcome.ShouldBe(new WorkoutOutcome(finish.Operation, false));
        done.Message.ShouldBe("Erreur");
    }

    [Fact]
    public void CardCommands_RunOneAtATimePerCard_ButSetValuesAreAlwaysSaved()
    {
        var add = new WorkoutSetAdded("squat");
        var state = Reduce(Loaded, add, new WorkoutSetRemoved("squat", 1), new WorkoutSetAdded("crunch"));
        state.Running.Count.ShouldBe(2);
        state.IsCardBusy("squat").ShouldBeTrue();
        state.IsBusy.ShouldBeFalse("A card command does not lock the page.");

        var first = new WorkoutSetValueChanged("squat", 0, TrainingSetField.Reps, "1", "One Air");
        var second = new WorkoutSetValueChanged("squat", 0, TrainingSetField.Reps, "12", "One Air");
        state = Reduce(state, first, second, new WorkoutGymChanged("Basic-Fit"));
        state.IsRunning(first.Operation).ShouldBeTrue();
        state.IsRunning(second.Operation).ShouldBeTrue();
        state.IsBusy.ShouldBeTrue();

        var updated = View with { CurrentGym = "Basic-Fit" };
        var done = Reduce(state, new WorkoutCommandCompleted(add.Operation, true, "", updated));
        done.IsRunning(add.Operation).ShouldBeFalse();
        done.LastOutcome.ShouldBeNull("Only page commands report an outcome.");
        done.View.ShouldBeSameAs(updated);
        done.Request.ShouldBe(state.Request + 1);
    }

    [Fact]
    public async Task ADoubleTap_RunsTheCommandOnce()
    {
        var (store, gateway) = CreateStore();
        store.Dispatch(new WorkoutOpened());
        gateway.Pending = new TaskCompletionSource<string?>();
        store.Dispatch(new WorkoutSetAdded("squat"));
        store.Dispatch(new WorkoutSetAdded("squat"));
        store.Dispatch(new WorkoutFinished());
        store.Dispatch(new WorkoutFinished());
        gateway.Pending.SetResult(null);

        await Eventually.Until(() => store.Get<WorkoutState>().Value is { Running.IsEmpty: true, PageOperation: null });
        gateway.Calls.ShouldBe(["WorkoutSetAdded", "WorkoutFinished"]);
    }

    [Fact]
    public void AFailedCommand_ShowsItsErrorAndTheSavedWorkout()
    {
        var (store, gateway) = CreateStore();
        store.Dispatch(new WorkoutOpened());
        gateway.Error = "";
        var pick = new WorkoutExercisePicked("crunch", null);
        store.Dispatch(pick);

        var state = store.Get<WorkoutState>().Value;
        state.LastOutcome.ShouldBe(new WorkoutOutcome(pick.Operation, false));
        state.Message.ShouldBe(Performance.App.Features.Workouts.WorkoutUi.Error(null));
        state.View.ShouldBe(View);
    }

    [Fact]
    public void Loads_OnOpenAndOnChange_DroppingStaleResults()
    {
        var (store, gateway) = CreateStore();
        store.Dispatch(new PerformanceDataChanged());
        gateway.Loads.ShouldBe(0);
        store.Dispatch(new WorkoutOpened());
        store.Dispatch(new PerformanceDataChanged());
        gateway.Loads.ShouldBe(2);
        store.Get<WorkoutState>().Value.Status.ShouldBe(LoadStatus.Loaded);

        var stale = Reduce(Loaded with { Request = 3 }, new WorkoutLoaded(2, WorkoutView.Empty));
        stale.View.ShouldBeSameAs(View);
        Reduce(Loaded with { Request = 3 }, new WorkoutLoadFailed(2)).Status.ShouldBe(LoadStatus.Loaded);
    }

    [Fact]
    public void Opening_ClearsWhatTheLastVisitLeft()
    {
        var state = Loaded with { Message = "old", LastOutcome = new(Guid.NewGuid(), true) };
        var opened = Reduce(state, new WorkoutOpened());
        opened.Message.ShouldBe("");
        opened.LastOutcome.ShouldBeNull();
        opened.Status.ShouldBe(LoadStatus.Loaded);
    }

    [Fact]
    public void ExpiredRest_SaysWhenItIsDone_AndOtherwiseKeepsTheMessage()
    {
        var (store, gateway) = CreateStore();
        store.Dispatch(new WorkoutOpened());
        gateway.Rest = new RestCompletion(false, null);
        store.Dispatch(new WorkoutRestExpired(DateTimeOffset.UnixEpoch));
        store.Get<WorkoutState>().Value.Message.ShouldBe("");

        gateway.Rest = new RestCompletion(true, null);
        store.Dispatch(new WorkoutRestExpired(DateTimeOffset.UnixEpoch));
        store.Get<WorkoutState>().Value.Message.ShouldBe(T("Workout.RestDone"));
    }

    [Fact]
    public void Selectors_CountSetsAndHideExercisesAlreadyInTheSession()
    {
        WorkoutSelectors.CompletedSets(View).ShouldBe(1);
        WorkoutSelectors.TotalSets(View).ShouldBe(2);
        WorkoutSelectors.RestExerciseName(View).ShouldBe("Squat");
        WorkoutSelectors.OptionalAreAbs(View).ShouldBeTrue();
        WorkoutSelectors.Available(View, "").Select(exercise => exercise.Id).ShouldBe(["crunch", "plank"]);
        WorkoutSelectors.Available(View, "abdo").Select(exercise => exercise.Id).ShouldBe(["crunch", "plank"]);
        WorkoutSelectors.Available(View, "gain").Select(exercise => exercise.Id).ShouldBe(["plank"]);
        WorkoutSelectors.AddedNames(View).ShouldBe(["squat"]);
    }

    private sealed class FakeGateway : IWorkoutsGateway
    {
        public int Loads { get; private set; }
        public List<string> Calls { get; } = [];
        public TaskCompletionSource<string?>? Pending { get; set; }
        public string? Error { get; set; }
        public RestCompletion Rest { get; set; } = new(true, null);

        public Task<WorkoutView> LoadAsync(CancellationToken cancellationToken = default) { Loads++; return Task.FromResult(View); }
        public WorkoutView Snapshot() => View;
        public Task<string?> ExecuteAsync(WorkoutCommand command, CancellationToken cancellationToken = default)
        {
            Calls.Add(command.GetType().Name);
            return Pending?.Task ?? Task.FromResult(Error);
        }
        public Task<RestCompletion> CompleteRestAsync(DateTimeOffset deadline, CancellationToken cancellationToken = default) => Task.FromResult(Rest);
    }

    private sealed class Services(IWorkoutsGateway gateway) : IServiceProvider
    {
        public object? GetService(Type serviceType) => serviceType == typeof(IWorkoutsGateway) ? gateway : null;
    }

    private static (AppStore Store, FakeGateway Gateway) CreateStore()
    {
        var gateway = new FakeGateway();
        return (new AppStore().AddWorkout(new Services(gateway)), gateway);
    }
}
