using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.App.Interop;

/// <summary>
/// P/Invoke of the App windows (ATV-11, ATV-13, ATV-14, ATV-20): overlay styles, click-through, display affinity, topmost,
/// window position, cursor, monitors and the double-click settings; and the restart after an update (ATV-29). The values and the rules are in
/// <see cref="OverlayWindowStyles"/>, <see cref="ScreenCaptureExclusion"/> and <see cref="IconPlacement"/>.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin P/Invoke wrapper over user32, shcore and kernel32; the rules are in OverlayWindowStyles, ScreenCaptureExclusion and IconPlacement.")]
internal static partial class Win32Interop
{
    /// <summary><c>WM_SETTINGCHANGE</c>: sent to the top-level windows when a system setting changes.</summary>
    public const int SettingChangeMessage = 0x001A;

    /// <summary><c>WM_DISPLAYCHANGE</c>: sent to the top-level windows when the resolution or the monitors change.</summary>
    public const int DisplayChangeMessage = 0x007E;

    /// <summary><c>SPI_SETWORKAREA</c>: <c>wParam</c> of <see cref="SettingChangeMessage"/> when the work area changed.</summary>
    public const int WorkAreaChangedSetting = 0x002F;

    private const string User32 = "user32.dll";
    private const string Shcore = "shcore.dll";
    private const string Kernel32 = "kernel32.dll";

    private const uint RestartNoCrash = 0x1; // RESTART_NO_CRASH
    private const uint RestartNoHang = 0x2; // RESTART_NO_HANG
    private const uint RestartNoReboot = 0x8; // RESTART_NO_REBOOT

    private static readonly nint HwndTopmost = -1; // HWND_TOPMOST

    private const uint AllowSetForegroundAny = uint.MaxValue; // ASFW_ANY

    private const uint SwpNoSize = 0x0001; // SWP_NOSIZE
    private const uint SwpNoMove = 0x0002; // SWP_NOMOVE
    private const uint SwpNoZOrder = 0x0004; // SWP_NOZORDER
    private const uint SwpNoActivate = 0x0010; // SWP_NOACTIVATE

    private const uint MonitorInfoPrimary = 0x0001; // MONITORINFOF_PRIMARY
    private const int MonitorDpiEffective = 0; // MDT_EFFECTIVE_DPI
    private const double DefaultDpi = 96;

    private const int GetMinMaxInfoMessage = 0x0024; // WM_GETMINMAXINFO
    private const int NonClientDestroyMessage = 0x0082; // WM_NCDESTROY
    private const int WindowProcIndex = -4; // GWLP_WNDPROC

    // Window procedure of WPF that the subclass of TryRemoveMinimumTrackSize forwards to.
    private static nint s_previousWindowProc;

    // MINMAXINFO: ptReserved, ptMaxSize and ptMaxPosition (3 POINTs of 8 bytes) come before ptMinTrackSize.
    private const int MinTrackSizeOffset = 24;

    private const int SmallIconWidthMetric = 49; // SM_CXSMICON
    private const int DefaultSmallIconSize = 16;

    private const int DoubleClickWidthMetric = 36; // SM_CXDOUBLECLK
    private const int DoubleClickHeightMetric = 37; // SM_CYDOUBLECLK
    private const int DefaultDoubleClickArea = 4;
    private const uint DefaultDoubleClickTime = 500;

    /// <summary>
    /// Adds the overlay extended styles (<see cref="OverlayWindowStyles.ToOverlay"/>). Returns false with the Win32
    /// error when the styles could not be read or written.
    /// </summary>
    public static bool TryApplyOverlayStyles(nint window, out int error)
    {
        var current = GetExtendedStyle(window, out error);
        if (error != 0)
        {
            return false;
        }

        var overlay = OverlayWindowStyles.ToOverlay(current);
        if (overlay == current)
        {
            return true;
        }

        SetExtendedStyle(window, overlay, out error);
        return error == 0;
    }

    /// <summary>
    /// Turns click-through on or off in place (<see cref="OverlayWindowStyles.WithClickThrough"/>), without recreating the
    /// window. Returns false with the Win32 error when the styles could not be read or written.
    /// </summary>
    public static bool TrySetClickThrough(nint window, bool enabled, out int error)
    {
        var current = GetExtendedStyle(window, out error);
        if (error != 0)
        {
            return false;
        }

        var updated = OverlayWindowStyles.WithClickThrough(current, enabled);
        if (updated == current)
        {
            return true;
        }

        SetExtendedStyle(window, updated, out error);
        return error == 0;
    }

    /// <summary>
    /// Sets the display affinity of the window (<see cref="ScreenCaptureExclusion.AffinityFor"/>): left out of screen
    /// captures or shown in them. Returns false with the Win32 error on failure.
    /// </summary>
    public static bool TrySetDisplayAffinity(nint window, uint affinity, out int error)
    {
        var done = SetWindowDisplayAffinity(window, affinity);
        error = done ? 0 : Marshal.GetLastPInvokeError();
        return done;
    }

    /// <summary>
    /// Puts the window back on top of the other topmost windows without moving, resizing or activating it. Returns false
    /// with the Win32 error on failure.
    /// </summary>
    public static bool TryBringToTopmost(nint window, out int error)
    {
        var done = SetWindowPos(window, HwndTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
        error = done ? 0 : Marshal.GetLastPInvokeError();
        return done;
    }

    /// <summary>
    /// Brings the window to the foreground, which gives it the keyboard. Windows only allows it right after an input of
    /// the user in this process, e.g. a click. Returns false when it was refused (Windows gives no error code).
    /// </summary>
    public static bool TrySetForeground(nint window) => SetForegroundWindow(window);

    /// <summary>Moves the window to a point in physical screen pixels, without resizing, reordering or activating it.</summary>
    public static bool TryMoveWindow(nint window, PixelPoint topLeft, out int error)
    {
        var done = SetWindowPos(window, 0, topLeft.X, topLeft.Y, 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate);
        error = done ? 0 : Marshal.GetLastPInvokeError();
        return done;
    }

    /// <summary>Rectangle of the window in physical screen pixels.</summary>
    public static bool TryGetWindowRect(nint window, out PixelRect rect, out int error)
    {
        var done = GetWindowRect(window, out var native);
        error = done ? 0 : Marshal.GetLastPInvokeError();
        rect = done ? native.ToPixelRect() : default;
        return done;
    }

    /// <summary>Cursor position in physical screen pixels.</summary>
    public static bool TryGetCursorPosition(out PixelPoint position, out int error)
    {
        var done = GetCursorPos(out var native);
        error = done ? 0 : Marshal.GetLastPInvokeError();
        position = done ? new PixelPoint(native.X, native.Y) : default;
        return done;
    }

    /// <summary>
    /// The connected monitors, with their bounds, work areas and effective DPI. A monitor whose information cannot be
    /// read is left out; one whose DPI cannot be read counts as 96 DPI.
    /// </summary>
    public static unsafe IReadOnlyList<MonitorInfo> GetMonitors()
    {
        var handles = new List<nint>();
        var list = GCHandle.Alloc(handles);
        try
        {
            _ = EnumDisplayMonitors(0, 0, &CollectMonitor, GCHandle.ToIntPtr(list));
        }
        finally
        {
            list.Free();
        }

        var monitors = new List<MonitorInfo>(handles.Count);
        foreach (var handle in handles)
        {
            var info = new MonitorInfoEx { Size = sizeof(MonitorInfoEx) };
            if (!GetMonitorInfo(handle, ref info))
            {
                continue;
            }

            var scale = GetDpiForMonitor(handle, MonitorDpiEffective, out var dpiX, out _) == 0 && dpiX > 0
                ? dpiX / DefaultDpi
                : 1.0;
            monitors.Add(new MonitorInfo(
                new string(info.Device),
                info.Monitor.ToPixelRect(),
                info.Work.ToPixelRect(),
                scale,
                (info.Flags & MonitorInfoPrimary) != 0));
        }

        return monitors;
    }

    // Runs inside EnumDisplayMonitors: only collects the handle, because an exception here would end the process.
    [UnmanagedCallersOnly]
    private static unsafe int CollectMonitor(nint monitor, nint deviceContext, NativeRect* clip, nint data)
    {
        if (GCHandle.FromIntPtr(data).Target is List<nint> handles)
        {
            handles.Add(monitor);
        }

        return 1;
    }

    // GetWindowLongPtr and SetWindowLongPtr only exist in the 64-bit user32; the 32-bit one has the *Long versions.
    // A return of zero is a failure only when the last error is set (the generated code clears it before the call).
    private static long GetExtendedStyle(nint window, out int error)
    {
        var style = Environment.Is64BitProcess
            ? (long)GetWindowLongPtr(window, OverlayWindowStyles.ExtendedStyleIndex)
            : GetWindowLong(window, OverlayWindowStyles.ExtendedStyleIndex);
        error = style == 0 ? Marshal.GetLastPInvokeError() : 0;
        return style;
    }

    private static void SetExtendedStyle(nint window, long style, out int error)
    {
        var previous = Environment.Is64BitProcess
            ? (long)SetWindowLongPtr(window, OverlayWindowStyles.ExtendedStyleIndex, (nint)style)
            : SetWindowLong(window, OverlayWindowStyles.ExtendedStyleIndex, unchecked((int)style));
        error = previous == 0 ? Marshal.GetLastPInvokeError() : 0;
    }

    /// <summary>
    /// Lets the window be smaller than the minimum track size of Windows, so SizeToContent fits the content. WPF copies
    /// <c>MINMAXINFO.ptMinTrackSize</c> into its own limits in its window procedure, and its message hooks run too late,
    /// so a native subclass placed in front of the WPF procedure sets it to 1x1 px before WPF reads it. A 1x1 resize then
    /// makes WPF read the new value before the first layout; WPF sizes the window to its content again afterwards.
    /// Only one window can use it (the floating icon); the subclass removes itself on <c>WM_NCDESTROY</c>.
    /// </summary>
    public static unsafe bool TryRemoveMinimumTrackSize(nint window, out int error)
    {
        if (s_previousWindowProc != 0)
        {
            throw new InvalidOperationException("The minimum track size is already removed from another window.");
        }

        delegate* unmanaged<nint, uint, nint, nint, nint> procedure = &NoMinimumTrackSizeProc;
        Marshal.SetLastPInvokeError(0);
        s_previousWindowProc = SetWindowProc(window, (nint)procedure);
        if (s_previousWindowProc == 0)
        {
            error = Marshal.GetLastPInvokeError();
            return false;
        }

        var done = SetWindowPos(window, 0, 0, 0, 1, 1, SwpNoMove | SwpNoZOrder | SwpNoActivate);
        error = done ? 0 : Marshal.GetLastPInvokeError();
        return done;
    }

    [UnmanagedCallersOnly]
    private static nint NoMinimumTrackSizeProc(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        var previous = s_previousWindowProc;
        if (msg == GetMinMaxInfoMessage)
        {
            Marshal.WriteInt32(lParam, MinTrackSizeOffset, 1);
            Marshal.WriteInt32(lParam, MinTrackSizeOffset + sizeof(int), 1);
        }
        else if (msg == NonClientDestroyMessage)
        {
            // Puts the WPF procedure back before the window goes away.
            SetWindowProc(hWnd, previous);
            s_previousWindowProc = 0;
        }

        return CallWindowProc(previous, hWnd, msg, wParam, lParam);
    }

    private static nint SetWindowProc(nint window, nint procedure) => Environment.Is64BitProcess
        ? SetWindowLongPtr(window, WindowProcIndex, procedure)
        : SetWindowLong(window, WindowProcIndex, (int)procedure);

    [LibraryImport(User32, EntryPoint = "CallWindowProcW")]
    private static partial nint CallWindowProc(nint lpPrevWndFunc, nint hWnd, uint msg, nint wParam, nint lParam);

    /// <summary>
    /// Small icon size of the system DPI (<c>SM_CXSMICON</c>), in pixels: the size the shell uses for the tray icons.
    /// </summary>
    public static int GetSmallIconSize()
    {
        var size = GetSystemMetrics(SmallIconWidthMetric);
        return size > 0 ? size : DefaultSmallIconSize;
    }

    /// <summary>Longest time between the two clicks of a double click, from the mouse settings of Windows.</summary>
    public static TimeSpan GetDoubleClickTime()
    {
        var milliseconds = GetDoubleClickTimeNative();
        return TimeSpan.FromMilliseconds(milliseconds > 0 ? milliseconds : DefaultDoubleClickTime);
    }

    /// <summary>
    /// Rectangle, centered on the first click, that the second click of a double click must hit, in pixels of the
    /// system DPI (<c>SM_CXDOUBLECLK</c>, <c>SM_CYDOUBLECLK</c>).
    /// </summary>
    public static PixelSize GetDoubleClickArea()
    {
        var width = GetSystemMetrics(DoubleClickWidthMetric);
        var height = GetSystemMetrics(DoubleClickHeightMetric);
        return new PixelSize(
            width > 0 ? width : DefaultDoubleClickArea,
            height > 0 ? height : DefaultDoubleClickArea);
    }

    [LibraryImport(User32)]
    private static partial int GetSystemMetrics(int nIndex);

    /// <summary>
    /// Lets any process take the foreground (<c>ASFW_ANY</c>). Called by a second instance opened by the user, which is
    /// the foreground process, so the running instance can bring its settings window to the front (ATV-19).
    /// </summary>
    public static bool TryAllowAnyProcessToSetForeground(out int error)
    {
        var allowed = AllowSetForegroundWindow(AllowSetForegroundAny);
        error = allowed ? 0 : Marshal.GetLastPInvokeError();
        return allowed;
    }

    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowDisplayAffinity(nint hWnd, uint dwAffinity);

    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllowSetForegroundWindow(uint dwProcessId);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint hWnd);

    /// <summary>
    /// Asks the Restart Manager to open the app again with <paramref name="commandLine"/> after an installer closed it to
    /// update it (ATV-29). Crashes, hangs and reboots never restart it. Returns the HRESULT (0 on success).
    /// </summary>
    public static int RegisterRestartAfterUpdate(string commandLine) =>
        RegisterApplicationRestart(commandLine, RestartNoCrash | RestartNoHang | RestartNoReboot);

    [LibraryImport(Kernel32, StringMarshalling = StringMarshalling.Utf16)]
    private static partial int RegisterApplicationRestart(string pwzCommandline, uint dwFlags);

    [LibraryImport(User32, EntryPoint = "GetDoubleClickTime")]
    private static partial uint GetDoubleClickTimeNative();

    [LibraryImport(User32, EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static partial nint GetWindowLongPtr(nint hWnd, int nIndex);

    [LibraryImport(User32, EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static partial nint SetWindowLongPtr(nint hWnd, int nIndex, nint dwNewLong);

    [LibraryImport(User32, EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static partial int GetWindowLong(nint hWnd, int nIndex);

    [LibraryImport(User32, EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static partial int SetWindowLong(nint hWnd, int nIndex, int dwNewLong);

    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint hWnd, out NativeRect lpRect);

    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetCursorPos(out NativePoint lpPoint);

    [LibraryImport(User32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool EnumDisplayMonitors(
        nint hdc,
        nint lprcClip,
        delegate* unmanaged<nint, nint, NativeRect*, nint, int> lpfnEnum,
        nint dwData);

    [LibraryImport(User32, EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorInfo(nint hMonitor, ref MonitorInfoEx lpmi);

    [LibraryImport(Shcore)]
    private static partial int GetDpiForMonitor(nint hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public readonly PixelRect ToPixelRect() => PixelRect.FromEdges(Left, Top, Right, Bottom);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    // MONITORINFOEXW: szDevice holds CCHDEVICENAME (32) characters.
    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct MonitorInfoEx
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
        public fixed char Device[32];
    }
}
