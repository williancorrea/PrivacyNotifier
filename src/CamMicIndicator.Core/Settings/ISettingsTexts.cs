namespace CamMicIndicator.Core.Settings;

/// <summary>Texts of the settings window that carry a value (Strings.resx in the App; RNF09).</summary>
public interface ISettingsTexts
{
    /// <summary>Size of the floating icon, e.g. "40 px".</summary>
    string IconSize(int size);

    /// <summary>Opacity of the floating icon, e.g. "90%".</summary>
    string IconOpacity(double opacity);

    /// <summary>Version line of the "Sobre" (About) section, e.g. "Versão 1.0.0" (version 1.0.0).</summary>
    string Version(string version);

    /// <summary>
    /// A choice of the language (ATV-35): the name of the language in itself, e.g. "English", or "Igual ao Windows" (same
    /// as Windows) for <see cref="Localization.AppLanguages.System"/>.
    /// </summary>
    string Language(string language);
}
