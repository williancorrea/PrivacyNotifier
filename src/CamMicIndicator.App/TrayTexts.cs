using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core;
using CamMicIndicator.Core.Tray;

namespace CamMicIndicator.App;

/// <summary><see cref="ITrayTexts"/> from the UI texts of <c>Strings.resx</c> (RNF09).</summary>
[ExcludeFromCodeCoverage(Justification = "Only formats the Strings.resx texts; the tooltip logic is in TrayToolTip.")]
internal sealed class TrayTexts : ITrayTexts
{
    public string Idle => string.Format(CultureInfo.CurrentCulture, Strings.TrayIdle, AppConstants.ProductName);

    public string Paused => Strings.TrayPaused;

    public string Camera(string apps) => string.Format(CultureInfo.CurrentCulture, Strings.TrayCamera, apps);

    public string Microphone(string apps) => string.Format(CultureInfo.CurrentCulture, Strings.TrayMicrophone, apps);
}
