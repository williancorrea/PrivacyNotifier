namespace CamMicIndicator.Core.Domain;

/// <summary>
/// A detection source (analysis, section 7.2): the camera provider (Media Foundation, ATV-05), the microphone provider
/// (WASAPI, ATV-06) or a future one. The aggregator (ATV-09) joins all of them.
/// </summary>
/// <remarks>
/// Contract:
/// <list type="bullet">
/// <item><see cref="UsageChanged"/> carries the <b>complete</b> list of this provider's active usages, never a diff.</item>
/// <item>It is raised only when that list really changed (see <see cref="DeviceUsageSet.AreEquivalent"/>), never twice
/// in a row with the same usages.</item>
/// <item>It is raised on a background thread of the provider (never the UI thread); handlers must not block and must
/// marshal to the UI themselves. Events of one provider are not raised concurrently.</item>
/// <item><see cref="GetActive"/> is thread-safe and returns the same list that the last event carried (empty before
/// <see cref="Start"/> and after <see cref="Stop"/>).</item>
/// <item><see cref="Start"/> does the initial read, so usages already in progress are reported; calling it again while
/// started does nothing. <see cref="Stop"/> releases the system resources (COM objects, callbacks) and can be followed
/// by a new <see cref="Start"/>.</item>
/// <item>A provider never throws from these members because of a failing system source: it logs the failure and
/// reports what it could read.</item>
/// </list>
/// </remarks>
public interface IDeviceUsageProvider
{
    event EventHandler<UsageChangedEventArgs>? UsageChanged;

    IReadOnlyList<DeviceUsage> GetActive();

    void Start();

    void Stop();
}

/// <summary>Complete list of a provider's active usages after a change.</summary>
public sealed class UsageChangedEventArgs(IReadOnlyList<DeviceUsage> active) : EventArgs
{
    public IReadOnlyList<DeviceUsage> Active { get; } = active ?? throw new ArgumentNullException(nameof(active));
}
