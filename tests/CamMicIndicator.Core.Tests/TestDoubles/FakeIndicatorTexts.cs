using System.Globalization;
using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Deterministic texts for the floating icon tooltip and panel.</summary>
internal sealed class FakeIndicatorTexts : IIndicatorTexts
{
    public string Camera => "Camera";

    public string Microphone => "Microphone";

    public string ToolTipLine(string device, string apps) => $"{device}: {apps}";

    public string AppSince(string app, DateTime localSince) =>
        $"{app} (since {localSince.ToString("HH:mm", CultureInfo.InvariantCulture)})";

    public string Since(DateTime localSince) =>
        $"since {localSince.ToString("HH:mm", CultureInfo.InvariantCulture)}";

    public string IgnoredApp(string app) => $"{app} (ignored)";
}
