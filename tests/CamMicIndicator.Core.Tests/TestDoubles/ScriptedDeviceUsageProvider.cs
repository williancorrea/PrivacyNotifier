using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>
/// Provider with no contract logic: <see cref="Raise"/> always raises the event, it can throw from Start/Stop, and it can
/// raise the event through a handler captured at Start, even after the aggregator unsubscribed (an event in flight).
/// </summary>
internal sealed class ScriptedDeviceUsageProvider : IDeviceUsageProvider, IDisposable
{
    private EventHandler<UsageChangedEventArgs>? _captured;

    public event EventHandler<UsageChangedEventArgs>? UsageChanged;

    public IReadOnlyList<DeviceUsage> Active { get; set; } = [];

    public int StartCount { get; private set; }

    public int StopCount { get; private set; }

    public int DisposeCount { get; private set; }

    public Exception? ThrowOnStart { get; set; }

    public Exception? ThrowOnStop { get; set; }

    public IReadOnlyList<DeviceUsage> GetActive() => Active;

    public void Start()
    {
        StartCount++;
        _captured = UsageChanged;
        if (ThrowOnStart is not null)
        {
            throw ThrowOnStart;
        }
    }

    public void Stop()
    {
        StopCount++;
        if (ThrowOnStop is not null)
        {
            throw ThrowOnStop;
        }
    }

    /// <summary>Sets the active list and raises the event to the current subscribers.</summary>
    public void Raise(params DeviceUsage[] usages)
    {
        Active = usages;
        UsageChanged?.Invoke(this, new UsageChangedEventArgs(usages));
    }

    /// <summary>Raises the event through the handlers present at the last Start, whatever the current subscribers.</summary>
    public void RaiseStale(params DeviceUsage[] usages) =>
        _captured?.Invoke(this, new UsageChangedEventArgs(usages));

    public void Dispose() => DisposeCount++;
}
