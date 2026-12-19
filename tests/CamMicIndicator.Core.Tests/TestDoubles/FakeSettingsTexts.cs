using System.Globalization;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Deterministic settings window texts.</summary>
internal sealed class FakeSettingsTexts : ISettingsTexts
{
    public string IconSize(int size) => $"{size} px";

    public string IconOpacity(double opacity) => $"{Math.Round(opacity * 100).ToString(CultureInfo.InvariantCulture)}%";

    public string Version(string version) => $"Version {version}";

    public string Language(string language) => language.Length == 0 ? "System" : $"Language {language}";
}
