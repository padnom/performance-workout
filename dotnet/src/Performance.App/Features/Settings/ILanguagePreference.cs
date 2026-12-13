using System.Globalization;
using Performance.Application;
using Performance.Application.Settings;

namespace Performance.App.Features.Settings;

/// <summary>Language chosen in the settings ("auto", "fr" or "en"), kept on the device outside backups.</summary>
public interface ILanguagePreference
{
    string Value { get; set; }
}

public static class LanguagePreferenceExtensions
{
    /// <summary>Saves the choice and switches the displayed language at once.</summary>
    public static void Change(this ILanguagePreference preference, string value)
    {
        preference.Value = DisplayLanguage.Choices.Contains(value) ? value : DisplayLanguage.Auto;
        DisplayLanguage.Apply(preference.Value, CultureInfo.InstalledUICulture);
    }
}
