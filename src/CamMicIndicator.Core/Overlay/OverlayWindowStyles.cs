namespace CamMicIndicator.Core.Overlay;

/// <summary>
/// Win32 values of the floating icon window (analysis, sections 5.1 and 5.2): a tool window that is never activated,
/// stays on top and is left out of the taskbar and of Alt+Tab. The P/Invoke calls live in the App (Win32Interop).
/// </summary>
public static class OverlayWindowStyles
{
    /// <summary><c>GWL_EXSTYLE</c>: index of the extended styles in <c>GetWindowLongPtr</c>/<c>SetWindowLongPtr</c>.</summary>
    public const int ExtendedStyleIndex = -20;

    /// <summary><c>WS_EX_TOPMOST</c>.</summary>
    public const long Topmost = 0x0000_0008;

    /// <summary><c>WS_EX_TRANSPARENT</c>: with <see cref="Layered"/>, mouse input goes to the window under it (click-through).</summary>
    public const long Transparent = 0x0000_0020;

    /// <summary><c>WS_EX_TOOLWINDOW</c>: no taskbar button and no Alt+Tab entry.</summary>
    public const long ToolWindow = 0x0000_0080;

    /// <summary><c>WS_EX_APPWINDOW</c>: forces a taskbar button; removed from the overlay.</summary>
    public const long AppWindow = 0x0004_0000;

    /// <summary><c>WS_EX_LAYERED</c>: already set by WPF on a transparent window (<c>AllowsTransparency</c>).</summary>
    public const long Layered = 0x0008_0000;

    /// <summary><c>WS_EX_NOACTIVATE</c>: showing or clicking the window does not take the focus (RNF04).</summary>
    public const long NoActivate = 0x0800_0000;

    /// <summary><c>WM_MOUSEACTIVATE</c>: sent when a click would activate the window.</summary>
    public const int MouseActivateMessage = 0x0021;

    /// <summary><c>MA_NOACTIVATE</c>: answer to <see cref="MouseActivateMessage"/>; the click arrives, the focus stays.</summary>
    public const int MouseActivateNoActivate = 3;

    /// <summary>
    /// Adds the overlay styles to the current extended styles and removes <see cref="AppWindow"/>; every other style
    /// (e.g. <c>WS_EX_LAYERED</c> of a transparent WPF window) is kept.
    /// </summary>
    public static long ToOverlay(long extendedStyle) =>
        (extendedStyle | ToolWindow | NoActivate | Topmost) & ~AppWindow;

    /// <summary>
    /// Turns click-through on (<see cref="Transparent"/> and <see cref="Layered"/>) or off (<see cref="Transparent"/>
    /// removed) without recreating the window (ATV-20). <see cref="Layered"/> is never removed: WPF draws the transparent
    /// window through it.
    /// </summary>
    public static long WithClickThrough(long extendedStyle, bool enabled) =>
        enabled ? extendedStyle | Transparent | Layered : extendedStyle & ~Transparent;
}
