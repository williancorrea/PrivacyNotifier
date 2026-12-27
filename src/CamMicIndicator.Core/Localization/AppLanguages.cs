namespace CamMicIndicator.Core.Localization;

/// <summary>
/// The languages of the interface (ATV-35; RNF09): Portuguese (Brazil), the neutral language of the resources, and its
/// translations (<c>Strings.*.resx</c> in the App). The setting <see cref="Settings.AppSettings.Language"/> holds one of
/// <see cref="Choices"/>; empty means "the same as Windows".
/// </summary>
/// <remarks>
/// A new language also needs its name in <c>LanguageNames.resx</c>, the <c>SatelliteResourceLanguages</c> of the App and
/// the texts of the package (<c>installer/msix</c>).
/// </remarks>
public static class AppLanguages
{
    /// <summary>Follow the display language of Windows (the default).</summary>
    public const string System = "";

    private const string BrazilianPortuguese = "pt-BR";

    private const string EuropeanPortuguese = "pt-PT";

    private const string English = "en";

    private const string NorwegianBokmal = "nb";

    private const string SimplifiedChinese = "zh-Hans";

    private const string TraditionalChinese = "zh-Hant";

    /// <summary>
    /// The choices of the settings window: "same as Windows" first, then the languages in the order of their own names
    /// (Latin script, then the other scripts).
    /// </summary>
    public static IReadOnlyList<string> Choices { get; } =
    [
        System,
        "id", "cs", "da", "de", English, "es", "fr", "it", "hu", "nl", NorwegianBokmal, "pl", BrazilianPortuguese,
        EuropeanPortuguese, "ro", "fi", "sv", "vi", "tr",
        "ru", "uk", "he", "ar", "ko", "ja", SimplifiedChinese, TraditionalChinese,
    ];

    public static bool IsChoice(string? language) =>
        language is not null && Choices.Contains(language, StringComparer.Ordinal);

    /// <summary>
    /// The culture of the interface: the chosen language, or the one of Windows, in any region, when the app has it. Any
    /// other Windows language gets English, the most widely understood one.
    /// </summary>
    /// <param name="setting">The saved choice (see <see cref="Choices"/>); an unknown value means "same as Windows".</param>
    /// <param name="windowsLanguage">Culture name of the Windows display language, e.g. <c>"en-US"</c>.</param>
    public static string Resolve(string? setting, string? windowsLanguage)
    {
        if (IsChoice(setting) && setting!.Length > 0)
        {
            return setting;
        }

        var subtags = (windowsLanguage ?? string.Empty).ToLowerInvariant().Split('-');
        return subtags[0] switch
        {
            "pt" => subtags is ["pt"] or ["pt", "br"] ? BrazilianPortuguese : EuropeanPortuguese,
            "zh" => IsTraditionalChinese(subtags) ? TraditionalChinese : SimplifiedChinese,
            // Windows calls it "nb"; "no" is the macrolanguage and "nn" (Nynorsk) is closer to Bokmål than to English.
            "no" or "nn" => NorwegianBokmal,
            { Length: > 0 } neutral when IsChoice(neutral) => neutral,
            _ => English,
        };
    }

    // The script when the culture name has it (zh-Hant-TW); otherwise the regions that write in traditional characters.
    private static bool IsTraditionalChinese(string[] subtags) =>
        subtags.Contains("hant")
        || (!subtags.Contains("hans") && subtags.Any(s => s is "tw" or "hk" or "mo"));
}
