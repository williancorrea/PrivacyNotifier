using System.Collections.Concurrent;
using System.Globalization;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Apps;

/// <summary>
/// <see cref="IAppIconResolver{TImage}"/> for the app ids built by <see cref="AppIds"/> (ATV-23).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Packaged app: the logo of its manifest (<see cref="IPackageLogoReader"/>, <see cref="PackageLogoFiles"/>), then
/// the icon of its executable.</item>
/// <item>Other apps: the icon embedded in the executable.</item>
/// <item>Protected processes (<see cref="AppIds.ForProtectedProcess"/>) and apps without a readable icon: null, so the
/// UI shows the generic icon.</item>
/// <item>Loaded on the thread pool, never on the calling thread (the UI thread does not wait for the disk), once per
/// app and size, and cached in memory for the life of the app. Thread-safe.</item>
/// <item>Failures to read the package, the file or the image are logged and fall back to the next source: the task
/// never faults for them.</item>
/// <item>Only local files are read: nothing is fetched from the network (RNF03).</item>
/// </list>
/// </remarks>
/// <typeparam name="TImage">Image type of the UI; see <see cref="IAppIconLoader{TImage}"/>.</typeparam>
/// <param name="loader">Turns the executable and the logo files into images.</param>
/// <param name="packages">Reads the logo path of the packages.</param>
/// <param name="log">Debug log.</param>
public sealed class AppIconResolver<TImage>(
    IAppIconLoader<TImage> loader,
    IPackageLogoReader packages,
    IDebugLog log) : IAppIconResolver<TImage>
    where TImage : class
{
    private readonly IAppIconLoader<TImage> _loader = loader ?? throw new ArgumentNullException(nameof(loader));
    private readonly IPackageLogoReader _packages = packages ?? throw new ArgumentNullException(nameof(packages));
    private readonly IDebugLog _log = log ?? throw new ArgumentNullException(nameof(log));

    // Lazy makes sure each icon is loaded only once, even when the panel and a toast ask for it at the same time.
    private readonly ConcurrentDictionary<IconKey, Lazy<Task<TImage?>>> _cache = new();

    public Task<TImage?> GetIconAsync(string appId, string? packageFamilyName, int sizePx)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sizePx);

        if (AppIds.TryGetProtectedProcessId(appId, out _))
        {
            return Task.FromResult<TImage?>(null);
        }

        return _cache.GetOrAdd(
            new IconKey(appId, packageFamilyName, sizePx),
            static (key, resolver) => new Lazy<Task<TImage?>>(() => Task.Run(() => resolver.LoadUncached(key))),
            this).Value;
    }

    private TImage? LoadUncached(IconKey key)
    {
        var icon = (key.PackageFamilyName is null ? null : LoadPackageLogo(key.PackageFamilyName, key.SizePx))
            ?? LoadExecutableIcon(key.AppId, key.SizePx);
        _log.Write(Invariant($"App icon {(icon is null ? "not found, generic icon" : "loaded")} ({key.SizePx} px) [{key.AppId}]."));
        return icon;
    }

    private TImage? LoadPackageLogo(string packageFamilyName, int sizePx)
    {
        try
        {
            var logoPath = _packages.GetLogoPath(packageFamilyName);
            var file = string.IsNullOrWhiteSpace(logoPath) ? null : PackageLogoFiles.Resolve(logoPath, sizePx);
            return file is null ? null : _loader.LoadImageFile(file, sizePx);
        }
        catch (Exception ex)
        {
            _log.Write($"Failed to load the logo of package '{packageFamilyName}'; using the icon of the executable.", ex);
            return null;
        }
    }

    private TImage? LoadExecutableIcon(string path, int sizePx)
    {
        try
        {
            return _loader.LoadExecutableIcon(path, sizePx);
        }
        catch (Exception ex)
        {
            _log.Write($"Failed to load the icon of '{path}'; using the generic icon.", ex);
            return null;
        }
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private readonly record struct IconKey(string AppId, string? PackageFamilyName, int SizePx);
}
