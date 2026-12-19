namespace CamMicIndicator.Core.Localization;

/// <summary>
/// The languages of the interface (ATV-35; RNF09): Portuguese (Brazil), the neutral language of the resources, English
/// and Spanish. The setting <see cref="Settings.AppSettings.Language"/> holds one of <see cref="Choices"/>; empty means
/// "the same as Windows".
/// </summary>
public static class AppLanguages
{
    /// <summary>Follow the display language of Windows (the default).</summary>
    public const string System = "";

    public const string Portuguese = "pt-BR";

    public const string English = "en";

    public const string Spanish = "es";

    /// <summary>The choices of the settings window, "same as Windows" first.</summary>
    public static IReadOnlyList<string> Choices { get; } = [System, Portuguese, English, Spanish];

    public static bool IsChoice(string? language) =>
        language is not null && Choices.Contains(language, StringComparer.Ordinal);

    /// <summary>
    /// The culture of the interface: the chosen language, or the one of Windows when it is Portuguese, English or
    /// Spanish (any region: Portuguese always uses the Brazilian texts). Any other Windows language gets English, the
    /// most widely understood of the three.
    /// </summary>
    /// <param name="setting">The saved choice (see <see cref="Choices"/>); an unknown value means "same as Windows".</param>
    /// <param name="windowsLanguage">Culture name of the Windows display language, e.g. <c>"en-US"</c>.</param>
    public static string Resolve(string? setting, string? windowsLanguage)
    {
        if (IsChoice(setting) && setting!.Length > 0)
        {
            return setting;
        }

        var language = windowsLanguage ?? string.Empty;
        var separator = language.IndexOf('-', StringComparison.Ordinal);
        var neutral = (separator < 0 ? language : language[..separator]).ToLowerInvariant();
        return neutral switch
        {
            "pt" => Portuguese,
            "es" => Spanish,
            _ => English,
        };
    }
}
