using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.Overlay;

/// <summary>When the floating icon is on the screen (RF11).</summary>
public static class FloatingIconVisibility
{
    /// <summary>With the default settings: visible while the camera or the microphone is in use.</summary>
    public static bool ShouldShow(UsageState state) => state != UsageState.Idle;

    /// <summary>
    /// Visible when the user wants the floating icon (<see cref="AppSettings.ShowFloatingIcon"/>) and either something is
    /// in use or the mode is <see cref="FloatingIconMode.Always"/> (gray while nothing is in use; ATV-20).
    /// </summary>
    public static bool ShouldShow(UsageState state, AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return settings.ShowFloatingIcon
            && (state != UsageState.Idle || settings.FloatingIconMode == FloatingIconMode.Always);
    }
}
