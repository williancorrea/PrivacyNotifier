using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Resources;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.Localization;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.App;

/// <summary><see cref="ISettingsTexts"/> from the UI texts of <c>Strings.resx</c> and the names of <c>LanguageNames.resx</c> (RNF09).</summary>
[ExcludeFromCodeCoverage(Justification = "Only formats the Strings.resx texts; the settings logic is in SettingsViewModel.")]
internal sealed class SettingsTexts : ISettingsTexts
{
    /// <summary>The names of the languages, each one in the language itself (the same in every translation).</summary>
    private static readonly ResourceManager LanguageNames =
        new("CamMicIndicator.App.Resources.LanguageNames", typeof(SettingsTexts).Assembly);

    public string IconSize(int size) =>
        string.Format(CultureInfo.CurrentCulture, Strings.SettingsIconSizeValue, size);

    public string IconOpacity(double opacity) =>
        string.Format(CultureInfo.CurrentCulture, Strings.SettingsIconOpacityValue, opacity);

    public string Version(string version) =>
        string.Format(CultureInfo.CurrentCulture, Strings.SettingsAboutVersion, version);

    public string Language(string language) => language == AppLanguages.System
        ? Strings.SettingsLanguageSystem
        : LanguageNames.GetString(language, CultureInfo.InvariantCulture)
            ?? throw new ArgumentException($"LanguageNames.resx has no name for the language '{language}'.", nameof(language));
}
