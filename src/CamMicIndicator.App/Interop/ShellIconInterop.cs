using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace CamMicIndicator.App.Interop;

/// <summary>
/// P/Invoke of the app icons (ATV-23): extracts the icon embedded in an executable and releases it. The cache and the
/// fallbacks are in <see cref="Core.Apps.AppIconResolver{TImage}"/>.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin P/Invoke wrapper over shell32 and user32; the rules are in AppIconResolver.")]
internal static partial class ShellIconInterop
{
    private const string Shell32 = "shell32.dll";
    private const string User32 = "user32.dll";

    private const int SuccessHResult = 0; // S_OK; S_FALSE (1) means the file has no icon
    private const ushort MaxIconSize = ushort.MaxValue;

    /// <summary>
    /// The first icon of <paramref name="path"/> with <paramref name="sizePx"/> pixels, or 0 when the file has none or
    /// cannot be read (<paramref name="hresult"/> tells why). The caller owns the handle and must call
    /// <see cref="DestroyIcon"/>.
    /// </summary>
    public static nint ExtractIcon(string path, int sizePx, out int hresult)
    {
        // The low word is the size of the large icon; the small one is not asked for (null pointer, size 0).
        var size = (uint)Math.Clamp(sizePx, 1, MaxIconSize);
        hresult = SHDefExtractIcon(path, 0, 0, out var icon, 0, size);
        if (hresult == SuccessHResult)
        {
            return icon;
        }

        if (icon != 0)
        {
            DestroyIcon(icon);
        }

        return 0;
    }

    /// <summary>Releases an icon handle (<c>HICON</c>).</summary>
    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DestroyIcon(nint hIcon);

    [LibraryImport(Shell32, EntryPoint = "SHDefExtractIconW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int SHDefExtractIcon(
        string pszIconFile,
        int iIndex,
        uint uFlags,
        out nint phiconLarge,
        nint phiconSmall,
        uint nIconSize);
}
