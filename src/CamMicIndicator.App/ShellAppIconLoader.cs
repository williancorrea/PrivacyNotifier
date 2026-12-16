using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using CamMicIndicator.App.Interop;
using CamMicIndicator.Core.Apps;

namespace CamMicIndicator.App;

/// <summary>
/// <see cref="IAppIconLoader{TImage}"/> with frozen WPF bitmaps (ATV-23): the icon of an executable comes from the
/// shell (<c>SHDefExtractIcon</c>) and its <c>HICON</c> is released right after the copy; image files (package logos)
/// are decoded by WPF at the size asked. The bitmaps are frozen, so the panel uses them on the UI thread although they
/// are loaded on the thread pool.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin wrapper over the shell and the WPF imaging; the fallbacks and the cache are in AppIconResolver.")]
internal sealed class ShellAppIconLoader : IAppIconLoader<BitmapSource>
{
    public BitmapSource? LoadExecutableIcon(string executablePath, int sizePx)
    {
        if (!File.Exists(executablePath))
        {
            return null;
        }

        var icon = ShellIconInterop.ExtractIcon(executablePath, sizePx, out _);
        if (icon == 0)
        {
            return null;
        }

        try
        {
            // WIC copies the pixels of the icon, so the handle can be released at once.
            var bitmap = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            bitmap.Freeze();
            return bitmap;
        }
        finally
        {
            ShellIconInterop.DestroyIcon(icon);
        }
    }

    public BitmapSource? LoadImageFile(string imagePath, int sizePx)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new Uri(imagePath, UriKind.Absolute);
        image.DecodePixelWidth = sizePx;
        // Reads the whole file now and closes it: nothing stays locked inside the package folder.
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        image.EndInit();
        image.Freeze();
        return image;
    }
}
