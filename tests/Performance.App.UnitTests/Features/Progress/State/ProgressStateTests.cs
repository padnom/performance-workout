using JetBrains.Annotations;
using Performance.App.Features.Progress.State;
using Performance.App.Shared.Data;
using Performance.App.Shared.Store;
using Performance.Application;
using Shouldly;
using Xunit;
using Performance.Application.Progress;

namespace Performance.App.UnitTests.Features.Progress.State;

[TestSubject(typeof(ProgressReducers))]
public sealed class ProgressStateTests
{
    private static readonly WorkoutProgressSummary EmptySummary = new(0, 0, 0, 0, [], []);

    private static ProgressView View(ProgressFilter filter, params ExerciseRecord[] records) =>
        new(filter with { ExerciseId = filter.ExerciseId ?? "bench", ExerciseGym = filter.ExerciseGym ?? "One Air" },
            EmptySummary, [new("bench", "Développé couché")], ["One Air"], [], records);

    private static ProgressState Reduce(ProgressState state, params object[] actions) =>
        actions.Aggregate(state, (current, action) => ProgressReducers.Create().Reduce(current, action));

    [Fact]
    public void Opened_StartsLoadingOnceThenKeepsTheLoadedView()
    {
        var loading = Reduce(ProgressState.Initial, new ProgressOpened());
        loading.Status.ShouldBe(LoadStatus.Loading);

        var loaded = Reduce(loading, new ProgressLoaded(loading.Request, View(loading.Filter)));
        Reduce(loaded, new ProgressOpened()).ShouldBeSameAs(loaded);
    }

    [Fact]
    public void Loaded_KeepsResolvedChoicesAndIgnoresAStaleFilter()
    {
        var state = Reduce(ProgressState.Initial, new ProgressOpened());
        var stale = state.Request;
        state = Reduce(state, new ProgressGymChanged("Basic-Fit"));

        Reduce(state, new ProgressLoaded(stale, View(state.Filter))).ShouldBeSameAs(state);
        Reduce(state, new ProgressLoadFailed(stale)).ShouldBeSameAs(state);

        var loaded = Reduce(state, new ProgressLoaded(state.Request, View(state.Filter)));
        loaded.Status.ShouldBe(LoadStatus.Loaded);
        loaded.Filter.ShouldBe(new ProgressFilter("Basic-Fit", "bench", "One Air"));
    }

    [Fact]
    public void Loaded_FromAnEarlierSaveIsIgnoredWhenALaterSaveReloads()
    {
        var state = Reduce(ProgressState.Initial, new ProgressOpened(), new PerformanceDataChanged());
        var first = state.Request;
        state = Reduce(state, new PerformanceDataChanged());

        // Same filter, but the first load finishing last must not overwrite the second one.
        var second = Reduce(state, new ProgressLoaded(state.Request, View(state.Filter)));
        Reduce(second, new ProgressLoaded(first, View(state.Filter with { Gym = "stale" }))).ShouldBeSameAs(second);
    }

    [Fact]
    public void UnchangedChoicesKeepTheSameState()
    {
        var state = ProgressState.Initial;
        Reduce(state, new ProgressGymChanged(""), new ProgressExerciseChanged("bench"), new ProgressSearchChanged("")).ShouldBeSameAs(state);
    }

    [Fact]
    public void Selectors_ClassifyTheInsightAndFilterRecords()
    {
        ProgressSelectors.Insight(EmptySummary).ShouldBe(ProgressInsight.NoData);
        var missing = new WorkoutProgressSummary(2, 4, 30, 0, [], [new("chest", 4), new("back", 0)]);
        ProgressSelectors.Insight(missing).ShouldBe(ProgressInsight.MissingAreas);
        ProgressSelectors.MissingAreas(missing).ShouldBe(["back"]);
        var light = missing with { Areas = [new("chest", 10), new("back", 2)] };
        ProgressSelectors.Insight(light).ShouldBe(ProgressInsight.LightAreas);
        ProgressSelectors.Insight(missing with { Areas = [new("chest", 4), new("back", 4)] }).ShouldBe(ProgressInsight.Even);

        var view = View(ProgressFilter.Default, new("Développé couché", "One Air", 60, 3), new("Curl", "One Air", 12, 2));
        ProgressSelectors.Records.Select((view, "CURL")).Select(record => record.ExerciseName).ShouldBe(["Curl"]);
        ProgressSelectors.Records.Select((view, "CURL")).ShouldBeSameAs(ProgressSelectors.Records.Select((view, "CURL")));
    }

    private sealed class FakeQueries : IProgressQueries
    {
        public List<ProgressFilter> Requests { get; } = [];
        public Exception? Failure { get; set; }

        public Task<ProgressView> LoadAsync(ProgressFilter filter, CancellationToken cancellationToken = default)
        {
            Requests.Add(filter);
            return Failure is null ? Task.FromResult(View(filter)) : Task.FromException<ProgressView>(Failure);
        }
    }

    private static (AppStore Store, FakeQueries Queries) CreateStore()
    {
        var queries = new FakeQueries();
        var store = new AppStore().AddFeature(ProgressReducers.Create());
        store.AddEffect(new LoadProgressEffect(store.Get<ProgressState>(), queries));
        return (store, queries);
    }

    [Fact]
    public void Effect_LoadsOnOpenAndOnEachFilterChange()
    {
        var (store, queries) = CreateStore();

        store.Dispatch(new ProgressOpened());
        store.Dispatch(new ProgressExerciseGymChanged("Basic-Fit"));

        queries.Requests.ShouldBe([ProgressFilter.Default, new ProgressFilter("", "bench", "Basic-Fit")]);
        store.Get<ProgressState>().Value.View!.ExerciseGym.ShouldBe("Basic-Fit");
    }

    [Fact]
    public void Effect_ReloadsOnSavedDataOnlyOnceThePageWasOpened()
    {
        var (store, queries) = CreateStore();

        store.Dispatch(new PerformanceDataChanged());
        queries.Requests.ShouldBeEmpty();

        store.Dispatch(new ProgressOpened());
        store.Dispatch(new PerformanceDataChanged());
        queries.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public void Effect_FailureSetsFailedStatus()
    {
        var (store, queries) = CreateStore();
        queries.Failure = new IOException("disk");

        store.Dispatch(new ProgressOpened());

        store.Get<ProgressState>().Value.Status.ShouldBe(LoadStatus.Failed);
    }
}
