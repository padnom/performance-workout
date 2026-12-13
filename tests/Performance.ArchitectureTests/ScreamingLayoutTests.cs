using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace Performance.ArchitectureTests;

/// <summary>Locks the "screaming" layout: code is grouped by feature, namespaces follow folders, routed pages are named *Page.</summary>
public sealed partial class ScreamingLayoutTests
{
    private static readonly string[] UiTopLevelFolders = ["Diagnostics", "Features", "Resources", "Shared", "wwwroot"];
    private static readonly string[] MobileTopLevelFolders = ["Diagnostics", "Features", "Platforms", "Resources", "wwwroot"];
    private static readonly string[] MobileRootFiles = ["App.xaml", "App.xaml.cs", "MainPage.xaml", "MainPage.xaml.cs", "MauiProgram.cs", "Performance.Mobile.csproj"];
    private static readonly string[] InfrastructureFolders = ["Backup", "Exercises", "Persistence", "Programs", "Sessions"];
    // Shared contracts kept at the Application root.
    private static readonly string[] ApplicationRootFiles = ["DependencyInjection.cs", "ITrainingCatalog.cs", "PerformanceData.cs"];
    private static readonly string[] TechnicalFolderNames = ["Services", "Models", "Interfaces", "Helpers", "Dtos", "Handlers", "Requests", "Utils"];

    [Fact]
    public void Ui_HasOnlyFeatureAndSharedFolders() =>
        TopLevelFolders("Performance.UI").ShouldBe(UiTopLevelFolders, ignoreOrder: true,
            "Put new code under Features/<Feature>, Shared or Diagnostics, not in technical folders like Pages, Components or Services.");

    [Fact]
    public void Mobile_HostHoldsOnlyTheMauiShell() =>
        TopLevelFolders("Performance.Mobile").ShouldBe(MobileTopLevelFolders, ignoreOrder: true,
            "The host keeps Platforms, Resources (icon, splash), wwwroot/index.html and the Maui adapters in matching Features/<Feature> folders; Blazor code belongs in Performance.UI.");

    [Fact]
    public void Mobile_RootHoldsOnlyTheShellFiles() =>
        Directory.EnumerateFiles(ProjectDirectory("Performance.Mobile"))
            .Select(path => Path.GetFileName(path)!)
            .ShouldBe(MobileRootFiles, ignoreOrder: true, "Put new host code in Features/<Feature>, Diagnostics or Platforms.");

    [Fact]
    public void Mobile_ContainsNoRazorComponents() =>
        SourceFiles(ProjectDirectory("Performance.Mobile"), "*.razor").ShouldBeEmpty("Razor components belong in Performance.UI.");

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
            .ShouldBe(ApplicationRootFiles, ignoreOrder: true,
                "Put new Application code in its feature folder (Application/<Feature>/<UseCase>) or Common, not at the root.");

    [Fact]
    public void Application_HasNoTechnicalTopLevelFolders() =>
        TopLevelFolders("Performance.Application").Intersect(TechnicalFolderNames, StringComparer.OrdinalIgnoreCase)
            .ShouldBeEmpty("Application folders are features (Sessions, Programs, ...) or Common, not technical layers.");

    [Fact]
    public void RoutedPages_LiveInAFeatureAndEndWithPage()
    {
        var appDirectory = ProjectDirectory("Performance.UI");
        var offenders = SourceFiles(appDirectory, "*.razor")
            .Where(path => PageDirective().IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(appDirectory, path).Replace('\\', '/'))
            .Where(path => !path.StartsWith("Features/", StringComparison.Ordinal) || !path.EndsWith("Page.razor", StringComparison.Ordinal))
            .ToArray();

        offenders.ShouldBeEmpty("Routed components go in Features/<Feature>/<Name>Page.razor.");
    }

    [Theory]
    [InlineData("Performance.UI", "Features")]
    [InlineData("Performance.UI", "Shared")]
    [InlineData("Performance.UI", "Diagnostics")]
    [InlineData("Performance.Mobile", "Features")]
    [InlineData("Performance.Mobile", "Diagnostics")]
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
            if (File.Exists(Path.Combine(directory.FullName, "Performance.slnx"))) return Path.Combine(directory.FullName, project == "Performance.Mobile" ? "apps" : "src", project);
        throw new DirectoryNotFoundException("Performance.slnx not found above the test output directory.");
    }

    [GeneratedRegex(@"^\s*@page\s", RegexOptions.Multiline)]
    private static partial Regex PageDirective();

    [GeneratedRegex(@"^\s*namespace\s+([\w.]+)", RegexOptions.Multiline)]
    private static partial Regex NamespaceDeclaration();
}
