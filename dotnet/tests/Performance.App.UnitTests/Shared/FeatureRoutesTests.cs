using Microsoft.AspNetCore.Components;
using Performance.App.Features.Exercises;
using Performance.App.Features.History;
using Performance.App.Features.Home;
using Performance.App.Features.Programs;
using Performance.App.Features.Progress;
using Performance.App.Features.Settings;
using Performance.App.Features.Workouts;
using Shouldly;
using Xunit;

namespace Performance.App.UnitTests.Shared;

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
