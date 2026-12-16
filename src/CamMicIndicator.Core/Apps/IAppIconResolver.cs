namespace CamMicIndicator.Core.Apps;

/// <summary>
/// The icon of an app, for the panel of the floating icon and the toasts (ATV-23; analysis, section 7.2). Implemented
/// by <see cref="AppIconResolver{TImage}"/>; <typeparamref name="TImage"/> is the image type of the UI (a frozen WPF
/// bitmap in the App), because Core does not depend on WPF.
/// </summary>
/// <typeparam name="TImage">Image type; it must be safe to use from any thread (e.g. frozen).</typeparam>
public interface IAppIconResolver<TImage>
    where TImage : class
{
    /// <summary>
    /// The icon of <paramref name="appId"/> with <paramref name="sizePx"/> physical pixels, loaded outside the calling
    /// thread and cached in memory. Completes with null when the app has no icon that can be read (missing file,
    /// protected process): the caller shows the generic icon then. The task never faults for those cases.
    /// </summary>
    /// <param name="appId">Normalized app id (see <see cref="Domain.AppIds"/>).</param>
    /// <param name="packageFamilyName">Package family name when the app is packaged; null otherwise.</param>
    /// <param name="sizePx">Width and height in physical pixels (already adjusted to the DPI).</param>
    /// <exception cref="ArgumentException"><paramref name="appId"/> is null or empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sizePx"/> is not positive.</exception>
    Task<TImage?> GetIconAsync(string appId, string? packageFamilyName, int sizePx);
}

/// <summary>
/// Turns files into images of the UI (ATV-23). Implemented by the App over the shell and WPF; tests use a fake. Called
/// outside the UI thread; it may throw, and <see cref="AppIconResolver{TImage}"/> logs the failure.
/// </summary>
/// <typeparam name="TImage">Image type; it must be safe to use from any thread (e.g. frozen).</typeparam>
public interface IAppIconLoader<TImage>
    where TImage : class
{
    /// <summary>
    /// The icon embedded in the executable at <paramref name="executablePath"/>, or null when it has none. Every
    /// native handle used to read it is released before returning.
    /// </summary>
    TImage? LoadExecutableIcon(string executablePath, int sizePx);

    /// <summary>An image file (e.g. the PNG logo of a package) decoded to <paramref name="sizePx"/> pixels.</summary>
    TImage? LoadImageFile(string imagePath, int sizePx);
}
