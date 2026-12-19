using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.Localization;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.App;

/// <summary><see cref="ISettingsTexts"/> from the UI texts of <c>Strings.resx</c> (RNF09).</summary>
[ExcludeFromCodeCoverage(Justification = "Only formats the Strings.resx texts; the settings logic is in SettingsViewModel.")]
internal sealed class SettingsTexts : ISettingsTexts
{
    public string IconSize(int size) =>
        string.Format(CultureInfo.CurrentCulture, Strings.SettingsIconSizeValue, size);

    public string IconOpacity(double opacity) =>
        string.Format(CultureInfo.CurrentCulture, Strings.SettingsIconOpacityValue, opacity);

    public string Version(string version) =>
        string.Format(CultureInfo.CurrentCulture, Strings.SettingsAboutVersion, version);

    public string Language(string language) => language switch
    {
        AppLanguages.Portuguese => Strings.SettingsLanguagePortuguese,
        AppLanguages.English => Strings.SettingsLanguageEnglish,
        AppLanguages.Spanish => Strings.SettingsLanguageSpanish,
        _ => Strings.SettingsLanguageSystem,
    };
}
