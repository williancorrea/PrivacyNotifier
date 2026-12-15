using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Overlay;

/// <summary>When the floating icon is on the screen.</summary>
public static class FloatingIconVisibility
{
    /// <summary>
    /// Provisional rule of ATV-11: visible while the camera or the microphone is in use. The "always visible" mode
    /// (<c>FloatingIconMode.Always</c>) comes with the visual states (ATV-12).
    /// </summary>
    public static bool ShouldShow(UsageState state) => state != UsageState.Idle;
}
