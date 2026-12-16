using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.IgnoredApps;

/// <summary>Rules of the ignore list (RF12, ATV-21) shared by the filter, the panel and the settings window.</summary>
public static class IgnoredAppList
{
    /// <summary>
    /// App ids are compared without case: they are executable paths in lower case (<see cref="AppIds"/>), but a list
    /// edited by hand may differ only in case and must still match (L5).
    /// </summary>
    public static StringComparer AppIdComparer => StringComparer.OrdinalIgnoreCase;

    /// <summary>True when <paramref name="appId"/> is in <paramref name="apps"/>.</summary>
    public static bool Contains(IReadOnlyList<IgnoredApp> apps, string appId)
    {
        ArgumentNullException.ThrowIfNull(apps);
        ArgumentNullException.ThrowIfNull(appId);

        return apps.Any(a => AppIdComparer.Equals(a.AppId, appId));
    }

    /// <summary>
    /// True when the app can go into the list. A process that could not be inspected (<c>pid:&lt;n&gt;</c>) cannot: its id
    /// changes with every run, so it would ignore an unknown process later.
    /// </summary>
    public static bool CanIgnore(string appId)
    {
        ArgumentNullException.ThrowIfNull(appId);

        return !string.IsNullOrWhiteSpace(appId) && !AppIds.TryGetProtectedProcessId(appId, out _);
    }

    /// <summary>
    /// True for a known browser: ignoring it silences every tab and site opened in it, so the user is asked first.
    /// </summary>
    public static bool IsBrowser(string appId)
    {
        ArgumentNullException.ThrowIfNull(appId);

        return CanIgnore(appId) && KnownBrowsers.IsBrowser(appId);
    }
}
