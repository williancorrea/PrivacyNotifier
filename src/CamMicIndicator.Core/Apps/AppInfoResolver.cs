using System.Collections.Concurrent;
using System.Globalization;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Apps;

/// <summary>
/// <see cref="IAppInfoResolver"/> for the app ids built by <see cref="AppIds"/> (ATV-08).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Packaged app: display name of the package, then the readable part of the family name
/// (<c>Microsoft.WindowsCamera_8wekyb3d8bbwe</c> → <c>WindowsCamera</c>).</item>
/// <item>Other apps: <c>FileDescription</c>, then <c>ProductName</c>, then the file name without extension.</item>
/// <item>Known browsers (see <see cref="KnownBrowsers"/>) get the browser tab text.</item>
/// <item>Protected processes (<see cref="AppIds.ForProtectedProcess"/>) get the protected process text, without
/// reading anything.</item>
/// <item>Each app is resolved once and cached in memory; it is thread-safe, because the camera and microphone
/// providers call it from their own threads.</item>
/// <item>Failures to read the file or the package are logged and fall back to the next name: it never throws for them.</item>
/// </list>
/// </remarks>
/// <param name="files">Reads the version resource of the executables.</param>
/// <param name="packages">Reads the display name of the packages.</param>
/// <param name="texts">UI texts of the browser tab and of the protected process.</param>
/// <param name="log">Debug log.</param>
public sealed class AppInfoResolver(
    IFileVersionReader files,
    IPackageInfoReader packages,
    IAppNameTexts texts,
    IDebugLog log) : IAppInfoResolver
{
    // Package names that the package store could not resolve come back as resource references.
    private const string UnresolvedResourcePrefix = "ms-resource:";

    private readonly IFileVersionReader _files = files ?? throw new ArgumentNullException(nameof(files));
    private readonly IPackageInfoReader _packages = packages ?? throw new ArgumentNullException(nameof(packages));
    private readonly IAppNameTexts _texts = texts ?? throw new ArgumentNullException(nameof(texts));
    private readonly IDebugLog _log = log ?? throw new ArgumentNullException(nameof(log));

    // Lazy makes sure each app is read only once, even when two providers resolve it at the same time.
    private readonly ConcurrentDictionary<(string AppId, string? PackageFamilyName), Lazy<AppInfo>> _cache = new();

    public AppInfo Resolve(string appId, string? packageFamilyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appId);

        if (AppIds.TryGetProtectedProcessId(appId, out var processId))
        {
            return new AppInfo(_texts.ProtectedProcess(processId), IsBrowser: false);
        }

        return _cache.GetOrAdd(
            (appId, packageFamilyName),
            static (key, resolver) => new Lazy<AppInfo>(() => resolver.ResolveUncached(key.AppId, key.PackageFamilyName)),
            this).Value;
    }

    /// <summary>
    /// The readable part of a package family name: the name before the publisher id, after its last dot; null when
    /// nothing is left.
    /// </summary>
    internal static string? ReadableFamilyName(string packageFamilyName)
    {
        var name = packageFamilyName.Split('_')[0];
        var readable = name[(name.LastIndexOf('.') + 1)..].Trim();
        return readable.Length > 0 ? readable : null;
    }

    private AppInfo ResolveUncached(string appId, string? packageFamilyName)
    {
        var name = (packageFamilyName is null ? null : PackageDisplayName(packageFamilyName)) ?? FileDisplayName(appId);
        var isBrowser = KnownBrowsers.IsBrowser(appId);
        var info = new AppInfo(isBrowser ? _texts.BrowserTab(name) : name, isBrowser);
        _log.Write(Invariant($"App name resolved: '{info.DisplayName}' (browser={isBrowser}) [{appId}]."));
        return info;
    }

    private string? PackageDisplayName(string packageFamilyName) =>
        ReadPackageDisplayName(packageFamilyName) ?? ReadableFamilyName(packageFamilyName);

    private string? ReadPackageDisplayName(string packageFamilyName)
    {
        try
        {
            var name = _packages.GetDisplayName(packageFamilyName);
            return string.IsNullOrWhiteSpace(name) || name.StartsWith(UnresolvedResourcePrefix, StringComparison.OrdinalIgnoreCase)
                ? null
                : name.Trim();
        }
        catch (Exception ex)
        {
            _log.Write($"Failed to read the display name of package '{packageFamilyName}'; using its family name.", ex);
            return null;
        }
    }

    private string FileDisplayName(string appId)
    {
        var details = ReadFileVersion(appId);
        return FirstNonBlank(details?.FileDescription, details?.ProductName) ?? FileNameWithoutExtension(appId);
    }

    private FileVersionDetails? ReadFileVersion(string path)
    {
        try
        {
            return _files.Read(path);
        }
        catch (Exception ex)
        {
            _log.Write($"Failed to read the version resource of '{path}'; using the file name.", ex);
            return null;
        }
    }

    private static string? FirstNonBlank(string? first, string? second) =>
        !string.IsNullOrWhiteSpace(first) ? first.Trim()
        : !string.IsNullOrWhiteSpace(second) ? second.Trim()
        : null;

    private static string FileNameWithoutExtension(string appId)
    {
        var name = Path.GetFileNameWithoutExtension(appId);
        return string.IsNullOrWhiteSpace(name) ? appId : name;
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
