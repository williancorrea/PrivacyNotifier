namespace CamMicIndicator.Core.Overlay;

/// <summary>
/// Hiding the floating icon from screen recordings and screen sharing (RF13; ATV-20):
/// <c>SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE)</c>, available since Windows 10 2004 (build 19041). On older
/// builds the option is disabled: <c>WDA_MONITOR</c> is never used instead, because it draws a black box in the capture,
/// which gives the icon away. The P/Invoke call lives in the App (Win32Interop).
/// </summary>
public static class ScreenCaptureExclusion
{
    /// <summary>First Windows build with <see cref="ExcludeFromCaptureAffinity"/> (Windows 10 2004).</summary>
    public const int MinimumBuild = 19041;

    /// <summary><c>WDA_NONE</c>: the window shows up in captures.</summary>
    public const uint NoAffinity = 0x0000_0000;

    /// <summary><c>WDA_EXCLUDEFROMCAPTURE</c>: the window is left out of captures, which show what is under it.</summary>
    public const uint ExcludeFromCaptureAffinity = 0x0000_0011;

    /// <summary>True when Windows supports <see cref="ExcludeFromCaptureAffinity"/>.</summary>
    /// <param name="windowsVersion">
    /// The real version of Windows (<see cref="Environment.OSVersion"/>, which .NET reads with <c>RtlGetVersion</c>).
    /// </param>
    public static bool IsSupported(Version windowsVersion)
    {
        ArgumentNullException.ThrowIfNull(windowsVersion);

        return windowsVersion.Major > 10 || (windowsVersion.Major == 10 && windowsVersion.Build >= MinimumBuild);
    }

    /// <summary>The display affinity for the option: excluded only when it is on and Windows supports it.</summary>
    public static uint AffinityFor(bool hideFromScreenCapture, bool isSupported) =>
        hideFromScreenCapture && isSupported ? ExcludeFromCaptureAffinity : NoAffinity;
}
