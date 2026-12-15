using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Aggregation;

/// <summary>
/// The single source of truth of what is in use (analysis, section 7.2): the icon, the tray and the notifications only
/// subscribe to it.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><see cref="StateChanged"/> is raised on a background thread (a provider's or the timer's, never the UI
/// thread); handlers must not block and must marshal to the UI themselves. Events are never raised concurrently and
/// arrive in order.</item>
/// <item>An event is raised only when the set of active apps changed, never twice in a row with the same apps; the
/// exception is the initial event of each start, raised even when nothing is in use.</item>
/// <item><see cref="State"/> and <see cref="GetActive"/> are thread-safe and match the last event.</item>
/// </list>
/// </remarks>
public interface IUsageStateAggregator
{
    event EventHandler<UsageStateChangedEventArgs>? StateChanged;

    /// <summary>State of the last event; <see cref="UsageState.Idle"/> before the first one.</summary>
    UsageState State { get; }

    /// <summary>Active usages of the last event, one per app and device, oldest first.</summary>
    IReadOnlyList<DeviceUsage> GetActive();
}

/// <summary>A transition of the usage state (analysis, section 7.3).</summary>
/// <param name="previous">State before the transition.</param>
/// <param name="current">State after the transition.</param>
/// <param name="active">Every active usage after the transition, one per app and device, oldest first.</param>
/// <param name="started">Usages that started in this transition (for the "started" toast, ATV-17).</param>
/// <param name="stopped">Usages that stopped in this transition, as they were last seen (for the "stopped" toast).</param>
/// <param name="isInitial">
/// True for the first event of a start: the usages already in progress when the app started (analysis 7.4, step 2).
/// </param>
public sealed class UsageStateChangedEventArgs(
    UsageState previous,
    UsageState current,
    IReadOnlyList<DeviceUsage> active,
    IReadOnlyList<DeviceUsage> started,
    IReadOnlyList<DeviceUsage> stopped,
    bool isInitial) : EventArgs
{
    public UsageState Previous { get; } = previous;

    public UsageState Current { get; } = current;

    public IReadOnlyList<DeviceUsage> Active { get; } = active ?? throw new ArgumentNullException(nameof(active));

    public IReadOnlyList<DeviceUsage> Started { get; } = started ?? throw new ArgumentNullException(nameof(started));

    public IReadOnlyList<DeviceUsage> Stopped { get; } = stopped ?? throw new ArgumentNullException(nameof(stopped));

    public bool IsInitial { get; } = isInitial;
}
