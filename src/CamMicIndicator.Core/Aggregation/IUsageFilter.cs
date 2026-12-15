using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Aggregation;

/// <summary>
/// Decides which usages the <see cref="UsageStateAggregator"/> leaves out: the extension point of the ignore list
/// (ATV-21).
/// </summary>
/// <remarks>
/// Called under the aggregator's lock, on the providers' and the timer's threads: it must be thread-safe, fast and must
/// not call back into the aggregator. When the list changes, call <see cref="UsageStateAggregator.Refresh"/>. A filter
/// that throws is logged and the usage is kept, because hiding a usage is worse than showing an ignored one.
/// </remarks>
public interface IUsageFilter
{
    bool IsIgnored(DeviceUsage usage);
}

/// <summary>Keeps every usage; used until the ignore list exists (ATV-21).</summary>
public sealed class NoUsageFilter : IUsageFilter
{
    public static NoUsageFilter Instance { get; } = new();

    private NoUsageFilter()
    {
    }

    public bool IsIgnored(DeviceUsage usage) => false;
}
