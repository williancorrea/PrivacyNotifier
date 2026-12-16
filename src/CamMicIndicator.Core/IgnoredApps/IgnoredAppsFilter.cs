using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.IgnoredApps;

/// <summary>
/// The ignore list of the settings (<see cref="AppSettings.IgnoredApps"/>) as the filter of the aggregator (ATV-21): a
/// usage is ignored when its exact app id is in the list, case ignored (<see cref="IgnoredAppList.AppIdComparer"/>).
/// </summary>
/// <remarks>
/// Thread-safe: it reads <see cref="ISettingsService.Current"/> on every call and keeps a lookup of the last list it
/// saw, rebuilt only when the list changes. The caller still runs <see cref="UsageStateAggregator.Refresh"/> after a
/// change of the list, so the usages already in progress get the new mark.
/// </remarks>
public sealed class IgnoredAppsFilter : IUsageFilter
{
    private readonly ISettingsService _settings;
    private Lookup _lookup = new([], new HashSet<string>(IgnoredAppList.AppIdComparer));

    public IgnoredAppsFilter(ISettingsService settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
    }

    public bool IsIgnored(DeviceUsage usage)
    {
        ArgumentNullException.ThrowIfNull(usage);

        var apps = _settings.Current.IgnoredApps;
        var lookup = Volatile.Read(ref _lookup);
        if (!ReferenceEquals(lookup.Apps, apps))
        {
            lookup = new Lookup(apps, apps.Select(a => a.AppId).ToHashSet(IgnoredAppList.AppIdComparer));
            Volatile.Write(ref _lookup, lookup);
        }

        return lookup.AppIds.Contains(usage.AppId);
    }

    // Immutable, so threads that race to rebuild it only do the same work twice.
    private sealed record Lookup(IReadOnlyList<IgnoredApp> Apps, HashSet<string> AppIds);
}
