namespace CamMicIndicator.Core.Apps;

/// <summary>
/// Turns a <see cref="Domain.DeviceUsage.AppId"/> into the name shown to the user (tooltip, panel, toasts). Implemented
/// by <see cref="AppInfoResolver"/>; the providers call it outside the UI thread, so the usages arrive already named.
/// </summary>
public interface IAppInfoResolver
{
    /// <summary>
    /// The app of <paramref name="appId"/>. Never throws for missing, protected or corrupted files, and the name is never
    /// empty.
    /// </summary>
    /// <param name="appId">Normalized app id (see <see cref="Domain.AppIds"/>).</param>
    /// <param name="packageFamilyName">Package family name when the process is a packaged app; null otherwise.</param>
    /// <exception cref="ArgumentException"><paramref name="appId"/> is null or empty.</exception>
    AppInfo Resolve(string appId, string? packageFamilyName);
}

/// <summary>Result of <see cref="IAppInfoResolver.Resolve"/>.</summary>
/// <param name="DisplayName">Name shown to the user; for a browser it already carries the browser tab text.</param>
/// <param name="IsBrowser">True for a known browser: the device is used by one of its tabs.</param>
public sealed record AppInfo(string DisplayName, bool IsBrowser);
