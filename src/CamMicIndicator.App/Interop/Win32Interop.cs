using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.App.Interop;

/// <summary>
/// P/Invoke of the App windows (ATV-11, ATV-13): overlay styles, topmost, window position, cursor and monitors. The
/// values and the rules are in <see cref="OverlayWindowStyles"/> and <see cref="IconPlacement"/>.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin P/Invoke wrapper over user32 and shcore; the rules are in OverlayWindowStyles and IconPlacement.")]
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

    private static readonly nint HwndTopmost = -1; // HWND_TOPMOST

    private const uint SwpNoSize = 0x0001; // SWP_NOSIZE
    private const uint SwpNoMove = 0x0002; // SWP_NOMOVE
    private const uint SwpNoZOrder = 0x0004; // SWP_NOZORDER
    private const uint SwpNoActivate = 0x0010; // SWP_NOACTIVATE

    private const uint MonitorInfoPrimary = 0x0001; // MONITORINFOF_PRIMARY
    private const int MonitorDpiEffective = 0; // MDT_EFFECTIVE_DPI
    private const double DefaultDpi = 96;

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
    /// Puts the window back on top of the other topmost windows without moving, resizing or activating it. Returns false
    /// with the Win32 error on failure.
    /// </summary>
    public static bool TryBringToTopmost(nint window, out int error)
    {
        var done = SetWindowPos(window, HwndTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
        error = done ? 0 : Marshal.GetLastPInvokeError();
        return done;
    }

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
