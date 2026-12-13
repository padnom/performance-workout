using System.Reflection;
using System.Text.RegularExpressions;
using Performance.Application;
using Performance.Domain.Exercises;
using Performance.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Performance.ArchitectureTests;

/// <summary>Locks the Clean Architecture dependency rule: dependencies point inward, toward Domain.</summary>
public sealed class LayerDependencyTests
{
    private static readonly Assembly Domain = typeof(Exercise).Assembly;
    private static readonly Assembly Application = typeof(WorkoutStateService).Assembly;
    private static readonly Assembly Infrastructure = typeof(JsonPerformanceDataRepository).Assembly;

    [Fact]
    public void Domain_DependsOnNoOtherLayer() =>
        ProjectReferences(Domain).ShouldBeEmpty();

    [Fact]
    public void Application_DependsOnlyOnDomain() =>
        ProjectReferences(Application).ShouldBe(["Performance.Domain"]);

    [Fact]
    public void Infrastructure_DependsOnlyOnInnerLayers() =>
        ProjectReferences(Infrastructure).ShouldBe(["Performance.Application", "Performance.Domain"], ignoreOrder: true);

    [Fact]
    public void App_UsesInfrastructureOnlyInItsCompositionRoot()
    {
        var appDirectory = Path.Combine(SolutionDirectory(), "src", "Performance.App");
        var infrastructureTypes = Infrastructure.GetExportedTypes().Select(type => type.Name).ToArray();
        var pattern = new Regex($@"\bPerformance\.Infrastructure\b|\b({string.Join('|', infrastructureTypes)})\b");

        var offenders = Directory.EnumerateFiles(appDirectory, "*.*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".cs", StringComparison.Ordinal) || path.EndsWith(".razor", StringComparison.Ordinal))
            .Where(path => !IsBuildOutput(path) && Path.GetFileName(path) != "MauiProgram.cs")
            .Where(path => pattern.IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(appDirectory, path))
            .ToArray();

        offenders.ShouldBeEmpty("Only MauiProgram.cs may wire Infrastructure types into the app.");
    }

    private static string[] ProjectReferences(Assembly assembly) => assembly.GetReferencedAssemblies()
        .Select(reference => reference.Name!)
        .Where(name => name.StartsWith("Performance.", StringComparison.Ordinal))
        .Order(StringComparer.Ordinal)
        .ToArray();

    private static bool IsBuildOutput(string path) =>
        path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj");

    private static string SolutionDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "Performance.slnx"))) return directory.FullName;
        throw new DirectoryNotFoundException("Performance.slnx not found above the test output directory.");
    }
}
