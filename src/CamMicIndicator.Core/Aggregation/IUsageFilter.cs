using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Aggregation;

/// <summary>
/// Decides which usages the <see cref="UsageStateAggregator"/> marks as ignored (<see cref="DeviceUsage.IsIgnored"/>): the
/// extension point of the ignore list (ATV-21).
/// </summary>
/// <remarks>
/// <para>
/// An ignored usage is still published, so the floating icon, the panel and the tray keep showing it; only the toasts
/// leave it out. Hiding a usage would defeat the purpose of a privacy indicator.
/// </para>
/// <para>
/// Called under the aggregator's lock, on the providers' and the timer's threads: it must be thread-safe, fast and must
/// not call back into the aggregator. When the list changes, call <see cref="UsageStateAggregator.Refresh"/>. A filter
/// that throws is logged and the usage is not marked, so its toasts are kept.
/// </para>
/// </remarks>
public interface IUsageFilter
{
    bool IsIgnored(DeviceUsage usage);
}

/// <summary>Marks no usage as ignored.</summary>
public sealed class NoUsageFilter : IUsageFilter
{
    public static NoUsageFilter Instance { get; } = new();

    private NoUsageFilter()
    {
    }

    public bool IsIgnored(DeviceUsage usage) => false;
}
