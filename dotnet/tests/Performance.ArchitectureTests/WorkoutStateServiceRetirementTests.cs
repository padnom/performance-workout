using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace Performance.ArchitectureTests;

/// <summary>
/// Ratchet for retiring <c>WorkoutStateService</c>: App files may only use it if they are listed here, and the list only shrinks.
/// When a feature moves to the application clients, remove its files from <see cref="StillAllowed"/> in the same PR.
/// </summary>
public sealed partial class WorkoutStateServiceRetirementTests
{
    private static readonly string[] StillAllowed =
    [
        "Features/Exercises/ExerciseEditor.razor",
        "Features/Exercises/ExercisesPage.razor",
        "Features/History/SessionHistory.razor",
        "Features/History/State/WorkoutStateHistoryGateway.cs",
        "Features/Home/Dashboard.razor",
        "Features/Home/HomePage.razor",
        "Features/Home/SessionStart.razor",
        "Features/Programs/ProgramEditor.razor",
        "Features/Programs/ProgramLibrary.razor",
        "Features/Programs/ProgramSharing.razor",
        "Features/Programs/ProgramsPage.razor",
        "Features/Progress/State/WorkoutStateProgressQueries.cs",
        "Features/Sessions/CategoryManager.razor",
        "Features/Sessions/SessionSharer.cs",
        "Features/Settings/SettingsPage.razor",
        "Features/Workouts/Rest/RestNotificationCoordinator.cs",
        "Features/Workouts/WorkoutExerciseCard.razor",
        "Features/Workouts/WorkoutPage.razor",
        "Shared/Data/PerformanceDataBridge.cs",
        "Shared/GymTheme.cs",
        "Shared/Layout/MainLayout.razor",
        "Shared/StoreRegistration.cs",
    ];

    [Fact]
    public void NoNewAppFileUsesWorkoutStateService() =>
        FilesUsingTheService().Except(StillAllowed, StringComparer.Ordinal).ShouldBeEmpty(
            "New code calls the feature clients (IWorkoutsClient, ISessionsClient…) or the store, not WorkoutStateService.");

    [Fact]
    public void FilesThatStoppedUsingWorkoutStateServiceLeaveTheList() =>
        StillAllowed.Except(FilesUsingTheService(), StringComparer.Ordinal).ShouldBeEmpty(
            "These files no longer use WorkoutStateService: remove them from StillAllowed so they cannot go back.");

    private static string[] FilesUsingTheService()
    {
        var appDirectory = AppDirectory();
        return Directory.EnumerateFiles(appDirectory, "*.*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".cs", StringComparison.Ordinal) || path.EndsWith(".razor", StringComparison.Ordinal))
            .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .Where(path => ServiceName().IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(appDirectory, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    private static string AppDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "Performance.slnx"))) return Path.Combine(directory.FullName, "src", "Performance.App");
        throw new DirectoryNotFoundException("Performance.slnx not found above the test output directory.");
    }

    [GeneratedRegex(@"\bWorkoutStateService\b")]
    private static partial Regex ServiceName();
}
