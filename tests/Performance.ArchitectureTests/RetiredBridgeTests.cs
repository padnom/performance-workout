using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace Performance.ArchitectureTests;

/// <summary>
/// The old UI facade and its result type are gone: the UI and the tests call the feature clients
/// (IWorkoutsClient, ISessionsClient…) and the store, and read <c>Result&lt;T&gt;</c>. Nothing may bring them back.
/// </summary>
public sealed partial class RetiredBridgeTests
{
    [Theory]
    [InlineData("apps")]
    [InlineData("src")]
    [InlineData("tests")]
    public void NoFileReferencesTheRetiredBridge(string folder) =>
        FilesReferencingTheBridge(folder).ShouldBeEmpty(
            "Call the feature clients or IPerformanceStore and return Result<T>; the bridge and WorkoutResult were removed.");

    private static string[] FilesReferencingTheBridge(string folder)
    {
        var root = Path.Combine(SolutionDirectory(), folder);
        var self = Path.Combine("Performance.ArchitectureTests", nameof(RetiredBridgeTests) + ".cs");
        return Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".cs", StringComparison.Ordinal) || path.EndsWith(".razor", StringComparison.Ordinal))
            .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .Where(path => !path.EndsWith(self, StringComparison.Ordinal))
            .Where(path => RetiredNames().IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    private static string SolutionDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "Performance.slnx"))) return directory.FullName;
        throw new DirectoryNotFoundException("Performance.slnx not found above the test output directory.");
    }

    [GeneratedRegex(@"\b(WorkoutStateService|WorkoutResult|ToWorkoutResult)\b")]
    private static partial Regex RetiredNames();
}
