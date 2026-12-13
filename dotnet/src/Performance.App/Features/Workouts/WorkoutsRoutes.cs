namespace Performance.App.Features.Workouts;

/// <summary>Routes of the Workouts feature: the URL segment is the feature's name, like its folder.</summary>
public static class WorkoutsRoutes
{
    public const string Page = "/workouts";

    /// <summary>Query flag that opens the exercise picker when the workout page loads (free workout).</summary>
    public const string AddExerciseFlag = "add=1";

    public const string PageWithExercisePicker = Page + "?" + AddExerciseFlag;
}
