using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.App.Interop;

/// <summary>P/Invoke of the App windows (ATV-11). The values and the style rule are in <see cref="OverlayWindowStyles"/>.</summary>
[ExcludeFromCodeCoverage(Justification = "Thin P/Invoke wrapper over user32; the style rule is in OverlayWindowStyles.")]
internal static partial class Win32Interop
{
    private const string User32 = "user32.dll";

    private static readonly nint HwndTopmost = -1; // HWND_TOPMOST

    private const uint SwpNoSize = 0x0001; // SWP_NOSIZE
    private const uint SwpNoMove = 0x0002; // SWP_NOMOVE
    private const uint SwpNoActivate = 0x0010; // SWP_NOACTIVATE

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
}
