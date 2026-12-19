namespace CamMicIndicator.Core.Settings;

/// <summary>A choice of the language of the settings window (ATV-35).</summary>
/// <param name="Language">One of <see cref="Localization.AppLanguages.Choices"/>.</param>
/// <param name="Text">Name shown in the list.</param>
public sealed record LanguageOption(string Language, string Text);
