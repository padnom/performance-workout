using Performance.Domain.Workouts;

namespace Performance.UI.Shared;

/// <summary>Maps the gym the user trains in to the colour theme applied on the app shell.</summary>
public static class GymTheme
{
    public const string Default = "all";

    public static string For(string? gym) => gym switch
    {
        "Basic-Fit" => "basic-fit",
        "One Air" => "one-air",
        _ => Default
    };

    /// <summary>Small gym mark shown in the header, or null when the gym has none.</summary>
    public static string? Logo(string? gym) => gym switch
    {
        "Basic-Fit" => "_content/Performance.UI/img/gyms/basic-fit.svg",
        "One Air" => "_content/Performance.UI/img/gyms/one-air.png",
        _ => null
    };

    /// <summary>The gym of the session in progress wins over the gym chosen in the settings.</summary>
    public static string CurrentGym(ActiveWorkout? active, string chosenGym) => active?.DefaultGym ?? chosenGym;
}
