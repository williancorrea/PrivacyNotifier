using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.IgnoredApps;

/// <summary>An app that used the camera or the microphone in this session.</summary>
/// <param name="AppId">Normalized app id (see <see cref="AppIds"/>).</param>
/// <param name="DisplayName">Name shown to the user.</param>
public sealed record SessionApp(string AppId, string DisplayName);

/// <summary>
/// The apps seen using a device since the app started, offered by the settings window to the ignore list (ATV-21). Kept
/// only in memory: nothing about the use of the devices is written to disk.
/// </summary>
/// <remarks>Thread-safe: <see cref="Record"/> runs on the aggregator's thread and <see cref="GetApps"/> on the UI thread.</remarks>
public sealed class SessionApps
{
    private readonly Lock _sync = new();
    private readonly Dictionary<string, SessionApp> _apps = new(IgnoredAppList.AppIdComparer);

    /// <summary>Remembers the apps of <paramref name="usages"/> (the last name of each app wins).</summary>
    public void Record(IEnumerable<DeviceUsage> usages)
    {
        ArgumentNullException.ThrowIfNull(usages);

        lock (_sync)
        {
            foreach (var usage in usages)
            {
                _apps[usage.AppId] = new SessionApp(usage.AppId, usage.DisplayName);
            }
        }
    }

    /// <summary>The apps seen so far, by name.</summary>
    public IReadOnlyList<SessionApp> GetApps()
    {
        lock (_sync)
        {
            return [.. _apps.Values
                .OrderBy(a => a.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(a => a.AppId, StringComparer.Ordinal)];
        }
    }
}
