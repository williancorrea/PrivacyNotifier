using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>
/// Provider driven by the test: no COM, registry or real processes. Follows the <see cref="IDeviceUsageProvider"/>
/// contract (complete list, event only on a real change), but raises the event synchronously on the calling thread.
/// </summary>
internal sealed class FakeDeviceUsageProvider : IDeviceUsageProvider
{
    private readonly Lock _gate = new();
    private IReadOnlyList<DeviceUsage> _active = [];
    private IReadOnlyList<DeviceUsage> _pending = [];

    public event EventHandler<UsageChangedEventArgs>? UsageChanged;

    public bool IsStarted { get; private set; }

    public int StartCount { get; private set; }

    public int StopCount { get; private set; }

    public IReadOnlyList<DeviceUsage> GetActive()
    {
        lock (_gate)
        {
            return _active;
        }
    }

    /// <summary>Starts like a real provider: the usages set before <see cref="Start"/> are reported by the initial read.</summary>
    public void Start()
    {
        if (IsStarted)
        {
            return;
        }

        IsStarted = true;
        StartCount++;
        Publish(_pending);
    }

    public void Stop()
    {
        if (!IsStarted)
        {
            return;
        }

        IsStarted = false;
        StopCount++;
        Publish([]);
    }

    /// <summary>Simulates what the system reports now; raises <see cref="UsageChanged"/> only if the list changed.</summary>
    public void SetActive(params DeviceUsage[] usages)
    {
        _pending = usages;
        if (IsStarted)
        {
            Publish(usages);
        }
    }

    private void Publish(IReadOnlyList<DeviceUsage> usages)
    {
        lock (_gate)
        {
            if (DeviceUsageSet.AreEquivalent(_active, usages))
            {
                return;
            }

            _active = usages;
        }

        UsageChanged?.Invoke(this, new UsageChangedEventArgs(usages));
    }
}
