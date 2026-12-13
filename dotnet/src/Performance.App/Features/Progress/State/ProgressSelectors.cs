using Performance.App.Features.Workouts;
using Performance.App.Shared.Store;
using Performance.Application;
using Performance.Application.Progress;

namespace Performance.App.Features.Progress.State;

public enum ProgressInsight
{
    NoData,
    MissingAreas,
    LightAreas,
    Even,
}

/// <summary>Pure projections of <see cref="ProgressState"/> for the page.</summary>
public static class ProgressSelectors
{
    public static IReadOnlyList<string> MissingAreas(WorkoutProgressSummary summary) =>
        summary.Areas.Where(item => item.Count == 0).Select(item => item.Name).ToArray();

    public static IReadOnlyList<string> LightAreas(WorkoutProgressSummary summary)
    {
        var maximum = summary.Areas.Select(area => area.Count).DefaultIfEmpty(0).Max();
        return summary.Areas.Where(item => item.Count > 0 && item.Count < maximum * .35).Take(3).Select(item => item.Name).ToArray();
    }

    public static ProgressInsight Insight(WorkoutProgressSummary summary) =>
        summary.Sessions == 0 ? ProgressInsight.NoData
        : MissingAreas(summary).Count > 0 ? ProgressInsight.MissingAreas
        : LightAreas(summary).Count > 0 ? ProgressInsight.LightAreas
        : ProgressInsight.Even;

    public static decimal BestCurveWeight(ProgressView view) => view.Curve.SelectMany(entry => entry.Performance.Sets)
        .Select(set => WorkoutUi.Number(set.Weight)).DefaultIfEmpty(0).Max();

    /// <summary>Records whose exercise name contains the search text (memoized on view and search).</summary>
    public static readonly Selector<(ProgressView View, string Search), IReadOnlyList<ExerciseRecord>> Records = Selector.Create(
        ((ProgressView View, string Search) input) => (IReadOnlyList<ExerciseRecord>)input.View.Records
            .Where(record => record.ExerciseName.Contains(input.Search, StringComparison.CurrentCultureIgnoreCase)).ToArray());
}
