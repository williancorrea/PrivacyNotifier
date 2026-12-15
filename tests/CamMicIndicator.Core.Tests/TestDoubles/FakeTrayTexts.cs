using CamMicIndicator.Core.Tray;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Deterministic tray texts for the tooltip tests.</summary>
internal sealed class FakeTrayTexts : ITrayTexts
{
    public string Idle => "Idle";

    public string Paused => "Paused";

    public string Camera(string apps) => $"Camera: {apps}";

    public string Microphone(string apps) => $"Microphone: {apps}";
}
