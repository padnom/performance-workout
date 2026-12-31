using Microsoft.AspNetCore.Components;
using Performance.UI.Features.Exercises;
using Performance.UI.Features.History;
using Performance.UI.Features.Home;
using Performance.UI.Features.Programs;
using Performance.UI.Features.Progress;
using Performance.UI.Features.Settings;
using Performance.UI.Features.Workouts;
using Shouldly;
using Xunit;

namespace Performance.UI.UnitTests.Shared;

/// <summary>Each page is reached at "/" + its feature folder name, so the URL says which feature it belongs to.</summary>
public sealed class FeatureRoutesTests
{
    public static TheoryData<Type, string> Pages => new()
    {
        { typeof(HomePage), "/" },
        { typeof(WorkoutPage), "/workouts" },
        { typeof(ProgramsPage), "/programs" },
        { typeof(ProgressPage), "/progress" },
        { typeof(HistoryPage), "/history" },
        { typeof(ExercisesPage), "/exercises" },
        { typeof(SettingsPage), "/settings" },
    };

    [Theory]
    [MemberData(nameof(Pages))]
    public void Page_IsRoutedUnderItsFeatureName(Type page, string route)
    {
        page.GetCustomAttributes(typeof(RouteAttribute), false).Cast<RouteAttribute>().Select(attribute => attribute.Template)
            .ShouldBe([route]);
        if (route != "/") page.Namespace!.Split('.').Last().ToLowerInvariant().ShouldBe(route.TrimStart('/'));
    }
}
