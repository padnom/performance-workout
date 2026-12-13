using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace Performance.ArchitectureTests;

/// <summary>Locks the "screaming" layout: code is grouped by feature, namespaces follow folders, routed pages are named *Page.</summary>
public sealed partial class ScreamingLayoutTests
{
    private static readonly string[] AppTopLevelFolders = ["Diagnostics", "Features", "Platforms", "Resources", "Shared", "wwwroot"];
    private static readonly string[] InfrastructureFolders = ["Backup", "Exercises", "Persistence", "Programs", "Sessions"];
    // Shared contracts kept at the Application root; WorkoutStateService*.cs goes once the App no longer injects it.
    private static readonly string[] ApplicationRootFiles = ["DependencyInjection.cs", "ITrainingCatalog.cs", "PerformanceData.cs", "WorkoutResult.cs"];
    private static readonly string[] TechnicalFolderNames = ["Services", "Models", "Interfaces", "Helpers", "Dtos", "Handlers", "Requests", "Utils"];

    [Fact]
    public void App_HasOnlyFeatureSharedAndPlatformFolders() =>
        TopLevelFolders("Performance.App").ShouldBe(AppTopLevelFolders, ignoreOrder: true,
            "Put new code under Features/<Feature>, Shared or Diagnostics, not in technical folders like Pages, Components or Services.");

    [Fact]
    public void Infrastructure_HasNoCodeAtItsRoot()
    {
        var root = ProjectDirectory("Performance.Infrastructure");
        Directory.EnumerateFiles(root, "*.cs").ShouldBeEmpty("Infrastructure code belongs in a feature folder.");
        TopLevelFolders("Performance.Infrastructure").ShouldBe(InfrastructureFolders, ignoreOrder: true);
    }

    [Fact]
    public void Domain_HasNoCodeAtItsRoot() =>
        Directory.EnumerateFiles(ProjectDirectory("Performance.Domain"), "*.cs").ShouldBeEmpty("Domain types belong in a feature folder.");

    [Fact]
    public void Application_KeepsOnlySharedContractsAtItsRoot() =>
        Directory.EnumerateFiles(ProjectDirectory("Performance.Application"), "*.cs")
            .Select(path => Path.GetFileName(path)!)
            .Where(name => !name.StartsWith("WorkoutStateService", StringComparison.Ordinal))
            .ShouldBe(ApplicationRootFiles, ignoreOrder: true,
                "Put new Application code in its feature folder (Application/<Feature>/<UseCase>) or Common, not at the root.");

    [Fact]
    public void Application_HasNoTechnicalTopLevelFolders() =>
        TopLevelFolders("Performance.Application").Intersect(TechnicalFolderNames, StringComparer.OrdinalIgnoreCase)
            .ShouldBeEmpty("Application folders are features (Sessions, Programs, ...) or Common, not technical layers.");

    [Fact]
    public void RoutedPages_LiveInAFeatureAndEndWithPage()
    {
        var appDirectory = ProjectDirectory("Performance.App");
        var offenders = SourceFiles(appDirectory, "*.razor")
            .Where(path => PageDirective().IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(appDirectory, path).Replace('\\', '/'))
            .Where(path => !path.StartsWith("Features/", StringComparison.Ordinal) || !path.EndsWith("Page.razor", StringComparison.Ordinal))
            .ToArray();

        offenders.ShouldBeEmpty("Routed components go in Features/<Feature>/<Name>Page.razor.");
    }

    [Theory]
    [InlineData("Performance.App", "Features")]
    [InlineData("Performance.App", "Shared")]
    [InlineData("Performance.App", "Diagnostics")]
    [InlineData("Performance.Infrastructure", "")]
    [InlineData("Performance.Application", "")]
    [InlineData("Performance.Domain", "")]
    public void Namespaces_FollowFolders(string project, string folder)
    {
        var projectDirectory = ProjectDirectory(project);
        var offenders = SourceFiles(Path.Combine(projectDirectory, folder), "*.cs")
            .Select(path => (path, declared: NamespaceDeclaration().Match(File.ReadAllText(path))))
            .Where(file => file.declared.Success)
            .Select(file => (file.path, declared: file.declared.Groups[1].Value, expected: ExpectedNamespace(project, projectDirectory, file.path)))
            .Where(file => file.declared != file.expected)
            .Select(file => $"{Path.GetRelativePath(projectDirectory, file.path)}: {file.declared} (expected {file.expected})")
            .ToArray();

        offenders.ShouldBeEmpty();
    }

    private static string ExpectedNamespace(string project, string projectDirectory, string path)
    {
        var relativeFolder = Path.GetRelativePath(projectDirectory, Path.GetDirectoryName(path)!);
        return relativeFolder == "." ? project : $"{project}.{relativeFolder.Replace(Path.DirectorySeparatorChar, '.')}";
    }

    private static string[] TopLevelFolders(string project) => Directory.EnumerateDirectories(ProjectDirectory(project))
        .Select(Path.GetFileName)
        .Where(name => name is not ("bin" or "obj"))
        .Select(name => name!)
        .ToArray();

    private static IEnumerable<string> SourceFiles(string directory, string pattern) =>
        Directory.EnumerateFiles(directory, pattern, SearchOption.AllDirectories)
            .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"));

    private static string ProjectDirectory(string project)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "Performance.slnx"))) return Path.Combine(directory.FullName, "src", project);
        throw new DirectoryNotFoundException("Performance.slnx not found above the test output directory.");
    }

    [GeneratedRegex(@"^\s*@page\s", RegexOptions.Multiline)]
    private static partial Regex PageDirective();

    [GeneratedRegex(@"^\s*namespace\s+([\w.]+)", RegexOptions.Multiline)]
    private static partial Regex NamespaceDeclaration();
}
