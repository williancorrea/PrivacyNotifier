using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.App;

/// <summary><see cref="IIndicatorTexts"/> from the UI texts of <c>Strings.resx</c> (RNF09).</summary>
[ExcludeFromCodeCoverage(Justification = "Only formats the Strings.resx texts; the tooltip and panel logic is in DeviceAppGroups.")]
internal sealed class IndicatorTexts : IIndicatorTexts
{
    public string Camera => Strings.IndicatorCamera;

    public string Microphone => Strings.IndicatorMicrophone;

    public string ToolTipLine(string device, string apps) =>
        string.Format(CultureInfo.CurrentCulture, Strings.IndicatorToolTipLine, device, apps);

    public string AppSince(string app, DateTime localSince) =>
        string.Format(CultureInfo.CurrentCulture, Strings.IndicatorAppSince, app, localSince);

    public string Since(DateTime localSince) =>
        string.Format(CultureInfo.CurrentCulture, Strings.IndicatorSince, localSince);

    public string IgnoredApp(string app) =>
        string.Format(CultureInfo.CurrentCulture, Strings.IndicatorIgnoredApp, app);
}
