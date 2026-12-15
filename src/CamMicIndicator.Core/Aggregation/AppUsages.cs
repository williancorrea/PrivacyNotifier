using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Aggregation;

/// <summary>Identity of a usage in the aggregator: one app on one device (helper processes and sources merged).</summary>
internal readonly record struct AppUsageKey(DeviceKind Kind, string AppId)
{
    public static AppUsageKey Of(DeviceUsage usage) => new(usage.Kind, usage.AppId);
}

/// <summary>Merges the usages of the providers into one usage per app and device (analysis, section 4.5).</summary>
internal static class AppUsages
{
    /// <summary>
    /// One usage per <see cref="AppUsageKey"/>. The representative is the oldest usage (then the lowest PID, then the
    /// source in ordinal order), so the result does not depend on the order of the providers or of their lists.
    /// </summary>
    public static Dictionary<AppUsageKey, DeviceUsage> Merge(IEnumerable<DeviceUsage> usages)
    {
        ArgumentNullException.ThrowIfNull(usages);

        var merged = new Dictionary<AppUsageKey, DeviceUsage>();
        foreach (var usage in usages)
        {
            var key = AppUsageKey.Of(usage);
            if (!merged.TryGetValue(key, out var kept) || Precedes(usage, kept))
            {
                merged[key] = usage;
            }
        }

        return merged;
    }

    /// <summary>Oldest first, then by device and app, so the tooltip list is stable.</summary>
    public static List<DeviceUsage> Sort(IEnumerable<DeviceUsage> usages) =>
        [.. usages
            .OrderBy(u => u.SinceUtc)
            .ThenBy(u => u.Kind)
            .ThenBy(u => u.AppId, StringComparer.Ordinal)];

    private static bool Precedes(DeviceUsage candidate, DeviceUsage kept)
    {
        var bySince = candidate.SinceUtc.CompareTo(kept.SinceUtc);
        if (bySince != 0)
        {
            return bySince < 0;
        }

        var byProcess = (candidate.ProcessId ?? int.MaxValue).CompareTo(kept.ProcessId ?? int.MaxValue);
        if (byProcess != 0)
        {
            return byProcess < 0;
        }

        return string.CompareOrdinal(candidate.Source, kept.Source) < 0;
    }
}
