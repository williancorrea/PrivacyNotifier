using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Usage filter decided by a delegate the test can change; counts the calls.</summary>
internal sealed class DelegateUsageFilter(Func<DeviceUsage, bool> isIgnored) : IUsageFilter
{
    private int _callCount;

    public Func<DeviceUsage, bool> IsIgnoredFunc { get; set; } = isIgnored;

    public int CallCount => Volatile.Read(ref _callCount);

    public bool IsIgnored(DeviceUsage usage)
    {
        Interlocked.Increment(ref _callCount);
        return IsIgnoredFunc(usage);
    }
}
