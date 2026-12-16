using System.Globalization;
using System.Text;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Aggregation;

/// <summary>
/// Joins the device usage providers into one usage state (analysis, sections 7.2 to 7.4): merges duplicates, marks the
/// apps of the ignore list, computes the <see cref="UsageState"/> and debounces the transitions.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Usages are merged by device and app (<see cref="DeviceUsage.Kind"/>, <see cref="DeviceUsage.AppId"/>):
/// helper processes of the same app and the same usage reported by two providers become one item.</item>
/// <item>Asymmetric debounce: a new usage is published after <c>startDelay</c> (short, so the total stays under 1 s,
/// RNF05), and every usage that started in that window goes in the same event; a usage that ends is kept for
/// <c>stopDelay</c> and is not stopped if it comes back in that time (no blinking, analysis 4.5).</item>
/// <item>The ignore list (<see cref="IUsageFilter"/>, ATV-21) only marks a usage (<see cref="DeviceUsage.IsIgnored"/>):
/// an ignored usage is published and counts in the state like any other, so the indicator never hides a device in use.
/// When the mark of a published usage changes (<see cref="Refresh"/>), an event without started or stopped usages
/// carries the new active list.</item>
/// <item>A usage seen for less than <c>startDelay</c> is still published (and stopped after <c>stopDelay</c>): a privacy
/// indicator must not hide a usage, however short.</item>
/// <item><see cref="Start"/> starts the providers and raises the initial event with the usages already in progress,
/// without debounce, even when nothing is in use (analysis 7.4, step 2). <see cref="Stop"/> stops them and raises the
/// event to <see cref="UsageState.Idle"/>, on the caller's thread, when something was in use.</item>
/// <item>Thread-safe: providers report on their own threads; changes and timer ticks are processed one at a time, and
/// <see cref="IUsageStateAggregator.StateChanged"/> is raised in order, never concurrently. Handlers must not call
/// <see cref="Start"/>, <see cref="Stop"/> or <see cref="Dispose"/>.</item>
/// <item>An exception of a handler raised from a provider's event or from the timer is logged; from <see cref="Start"/>,
/// <see cref="Stop"/> and <see cref="Refresh"/> it reaches the caller.</item>
/// <item>The providers are started and stopped, but not disposed, by the aggregator.</item>
/// </list>
/// </remarks>
public sealed class UsageStateAggregator : IUsageStateAggregator, IDisposable
{
    /// <summary>Default delay before a new usage is published (analysis 7.2: ~300 ms).</summary>
    public static readonly TimeSpan DefaultStartDelay = TimeSpan.FromMilliseconds(300);

    /// <summary>Default time a usage that ended is kept, to avoid blinking (analysis 7.4, step 6: ~1 s).</summary>
    public static readonly TimeSpan DefaultStopDelay = TimeSpan.FromSeconds(1);

    private readonly IDeviceUsageProvider[] _providers;
    private readonly EventHandler<UsageChangedEventArgs>[] _handlers;
    private readonly IUsageFilter _filter;
    private readonly IDebugLog _log;
    private readonly TimeProvider _time;
    private readonly TimeSpan _startDelay;
    private readonly TimeSpan _stopDelay;

    // Serializes Start/Stop/Dispose. Never taken by the provider events, so stopping a provider cannot deadlock with an
    // event in flight.
    private readonly Lock _lifecycle = new();

    // Guards the fields below and serializes the processing of changes and the raising of the event.
    private readonly Lock _sync = new();

    // Last list of each provider, by position in _providers.
    private readonly IReadOnlyList<DeviceUsage>[] _providerUsages;
    private readonly Dictionary<AppUsageKey, TrackedUsage> _tracked = [];
    private IReadOnlyList<DeviceUsage> _active = [];
    private int _state;
    private ITimer? _timer;
    private bool _started;
    private bool _initialized;

    // A published usage got or lost the ignore mark since the last event: the next evaluation publishes the active list.
    private bool _ignoreMarkChanged;
    private bool _disposed;

    /// <param name="providers">Detection sources (camera, microphone).</param>
    /// <param name="filter">Ignore list (ATV-21); <see cref="NoUsageFilter.Instance"/> marks no usage.</param>
    /// <param name="log">Debug log.</param>
    /// <param name="time">Clock and timer.</param>
    /// <param name="startDelay">Delay before a new usage is published (<see cref="DefaultStartDelay"/>).</param>
    /// <param name="stopDelay">Time a usage that ended is kept (<see cref="DefaultStopDelay"/>).</param>
    public UsageStateAggregator(
        IEnumerable<IDeviceUsageProvider> providers,
        IUsageFilter filter,
        IDebugLog log,
        TimeProvider time,
        TimeSpan startDelay,
        TimeSpan stopDelay)
    {
        ArgumentNullException.ThrowIfNull(providers);
        _providers = [.. providers];
        if (_providers.Any(p => p is null))
        {
            throw new ArgumentException("The provider list contains a null provider.", nameof(providers));
        }

        _filter = filter ?? throw new ArgumentNullException(nameof(filter));
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _time = time ?? throw new ArgumentNullException(nameof(time));
        ArgumentOutOfRangeException.ThrowIfLessThan(startDelay, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(stopDelay, TimeSpan.Zero);
        _startDelay = startDelay;
        _stopDelay = stopDelay;

        _providerUsages = new IReadOnlyList<DeviceUsage>[_providers.Length];
        Array.Fill(_providerUsages, []);
        _handlers = new EventHandler<UsageChangedEventArgs>[_providers.Length];
        for (var i = 0; i < _providers.Length; i++)
        {
            var index = i;
            _handlers[i] = (_, e) => OnUsageChanged(index, e);
        }
    }

    public event EventHandler<UsageStateChangedEventArgs>? StateChanged;

    public UsageState State => (UsageState)Volatile.Read(ref _state);

    public IReadOnlyList<DeviceUsage> GetActive() => Volatile.Read(ref _active);

    /// <summary>Starts the providers and raises the initial event. Calling it again while started does nothing.</summary>
    public void Start()
    {
        lock (_lifecycle)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            lock (_sync)
            {
                if (_started)
                {
                    return;
                }

                // Changes reported while the providers start are stored and published by the initial event.
                _started = true;
            }

            for (var i = 0; i < _providers.Length; i++)
            {
                _providers[i].UsageChanged += _handlers[i];
                StartProvider(_providers[i]);
            }

            lock (_sync)
            {
                for (var i = 0; i < _providers.Length; i++)
                {
                    _providerUsages[i] = _providers[i].GetActive();
                }

                _timer = _time.CreateTimer(
                    static state => ((UsageStateAggregator)state!).OnTimer(),
                    this,
                    Timeout.InfiniteTimeSpan,
                    Timeout.InfiniteTimeSpan);
                PublishInitial(_time.GetUtcNow());
            }
        }
    }

    /// <summary>Stops the providers and raises the event to <see cref="UsageState.Idle"/> when something was in use.</summary>
    public void Stop()
    {
        lock (_lifecycle)
        {
            StopCore();
        }
    }

    /// <summary>
    /// Applies the filter again to the usages being reported, e.g. after the ignore list changed (ATV-21). When the mark
    /// of a published usage changes, an event without started or stopped usages carries the new active list at once;
    /// the usages themselves keep running and raise no start or stop.
    /// </summary>
    public void Refresh()
    {
        lock (_sync)
        {
            if (!_initialized)
            {
                return;
            }

            Update(_time.GetUtcNow());
        }
    }

    /// <summary>Stops the aggregator for good; the providers are not disposed.</summary>
    public void Dispose()
    {
        lock (_lifecycle)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            StopCore();
        }
    }

    private void StartProvider(IDeviceUsageProvider provider)
    {
        try
        {
            provider.Start();
        }
        catch (Exception ex)
        {
            // Providers do not throw by contract; one that does must not keep the others from starting.
            _log.Write($"Failed to start the usage provider {provider.GetType().Name}.", ex);
        }
    }

    /// <summary>Unsubscribes and stops the providers, then clears the usages. Called under _lifecycle.</summary>
    private void StopCore()
    {
        lock (_sync)
        {
            if (!_started)
            {
                return;
            }

            // Changes and timer ticks still in flight see _started = false and are dropped.
            _started = false;
            _initialized = false;
            _ignoreMarkChanged = false;
            _timer?.Dispose();
            _timer = null;
        }

        for (var i = 0; i < _providers.Length; i++)
        {
            _providers[i].UsageChanged -= _handlers[i];
            StopProvider(_providers[i]);
        }

        lock (_sync)
        {
            var stopped = _tracked.Values.Where(t => t.IsPublished).Select(t => t.Usage).ToList();
            _tracked.Clear();
            Array.Fill(_providerUsages, []);
            if (stopped.Count > 0)
            {
                Publish([], stopped, isInitial: false);
            }
        }
    }

    private void StopProvider(IDeviceUsageProvider provider)
    {
        try
        {
            provider.Stop();
        }
        catch (Exception ex)
        {
            // Logged so the remaining providers are still stopped.
            _log.Write($"Failed to stop the usage provider {provider.GetType().Name}.", ex);
        }
    }

    /// <summary>Called by a provider, on its own thread.</summary>
    private void OnUsageChanged(int index, UsageChangedEventArgs e)
    {
        // Never let an exception (including one from a StateChanged handler) go back to the provider.
        try
        {
            lock (_sync)
            {
                if (!_started)
                {
                    return;
                }

                _providerUsages[index] = e.Active;
                if (_initialized)
                {
                    Update(_time.GetUtcNow());
                }
            }
        }
        catch (Exception ex)
        {
            _log.Write("Failed to handle a usage change of a provider.", ex);
        }
    }

    /// <summary>Called by the debounce timer.</summary>
    private void OnTimer()
    {
        // Never let an exception (including one from a StateChanged handler) escape on the timer thread.
        try
        {
            lock (_sync)
            {
                if (_initialized)
                {
                    Evaluate(_time.GetUtcNow());
                }
            }
        }
        catch (Exception ex)
        {
            _log.Write("Failed to publish a debounced usage change.", ex);
        }
    }

    /// <summary>Publishes, without debounce, the usages already in progress. Called under _sync.</summary>
    private void PublishInitial(DateTimeOffset now)
    {
        _initialized = true;
        Track(now);
        var started = new List<DeviceUsage>(_tracked.Count);
        foreach (var tracked in _tracked.Values)
        {
            tracked.IsPublished = true;
            started.Add(tracked.Usage);
        }

        Publish(started, [], isInitial: true);
    }

    /// <summary>Tracks the current usages of the providers, then publishes what is due. Called under _sync.</summary>
    private void Update(DateTimeOffset now)
    {
        Track(now);
        Evaluate(now);
    }

    /// <summary>Marks the usages that appeared, came back or ended. Called under _sync.</summary>
    private void Track(DateTimeOffset now)
    {
        var current = AppUsages.Merge(_providerUsages.SelectMany(u => u));
        foreach (var (key, reported) in current)
        {
            var usage = Mark(reported);
            if (_tracked.TryGetValue(key, out var tracked))
            {
                if (tracked.IsPublished && tracked.Usage.IsIgnored != usage.IsIgnored)
                {
                    _ignoreMarkChanged = true;
                }

                tracked.See(usage);
            }
            else
            {
                _tracked[key] = new TrackedUsage(usage, now);
            }
        }

        foreach (var (key, tracked) in _tracked)
        {
            if (!current.ContainsKey(key))
            {
                tracked.MarkGone(now);
            }
        }
    }

    /// <summary>
    /// Publishes the starts and stops that are due and schedules the timer for the next one. Called under _sync.
    /// </summary>
    private void Evaluate(DateTimeOffset now)
    {
        // All pending starts go together as soon as the oldest is due: camera and microphone starting together become
        // one transition, and none waits longer than the start delay.
        var startsDue = _tracked.Values.Any(t => !t.IsPublished && now - t.FirstSeen >= _startDelay);
        var started = new List<DeviceUsage>();
        var stopped = new List<DeviceUsage>();
        foreach (var (key, tracked) in _tracked.ToList())
        {
            if (tracked.HasEnded(now, _stopDelay))
            {
                _tracked.Remove(key);
                if (tracked.IsPublished)
                {
                    stopped.Add(tracked.Usage);
                }
                else
                {
                    LogDropped(tracked.Usage);
                }
            }
            else if (!tracked.IsPublished && startsDue)
            {
                tracked.IsPublished = true;
                started.Add(tracked.Usage);
            }
        }

        ScheduleTimer(now);
        if (started.Count > 0 || stopped.Count > 0 || _ignoreMarkChanged)
        {
            Publish(started, stopped, isInitial: false);
        }
    }

    /// <summary>Arms the timer for the next start or stop that is due, or disarms it. Called under _sync.</summary>
    private void ScheduleTimer(DateTimeOffset now)
    {
        DateTimeOffset? next = null;
        foreach (var tracked in _tracked.Values)
        {
            next = Earliest(next, tracked.NextDue(_startDelay, _stopDelay));
        }

        var dueTime = next is { } nextDue
            ? TimeSpan.FromTicks(Math.Max((nextDue - now).Ticks, 0))
            : Timeout.InfiniteTimeSpan;
        // Evaluate only runs while initialized, and the timer exists for all that time (StopCore clears both together).
        _timer!.Change(dueTime, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Replaces the active list and state and raises the event. Called under _sync.</summary>
    private void Publish(IReadOnlyList<DeviceUsage> started, IReadOnlyList<DeviceUsage> stopped, bool isInitial)
    {
        _ignoreMarkChanged = false;
        var previous = State;
        var active = AppUsages.Sort(_tracked.Values.Where(t => t.IsPublished).Select(t => t.Usage));
        var current = UsageStates.FromUsages(active);
        Volatile.Write(ref _active, active);
        Volatile.Write(ref _state, (int)current);

        var args = new UsageStateChangedEventArgs(
            previous,
            current,
            active,
            AppUsages.Sort(started),
            AppUsages.Sort(stopped),
            isInitial);
        LogTransition(args);
        StateChanged?.Invoke(this, args);
    }

    /// <summary>The usage with the ignore mark of the filter; the providers never set it.</summary>
    private DeviceUsage Mark(DeviceUsage usage)
    {
        var isIgnored = IsIgnored(usage);
        return usage.IsIgnored == isIgnored ? usage : usage with { IsIgnored = isIgnored };
    }

    private bool IsIgnored(DeviceUsage usage)
    {
        try
        {
            return _filter.IsIgnored(usage);
        }
        catch (Exception ex)
        {
            _log.Write($"Usage filter failed for '{usage.AppId}'; the usage is not marked as ignored.", ex);
            return false;
        }
    }

    private void LogDropped(DeviceUsage usage)
    {
        if (_log.IsEnabled)
        {
            _log.Write($"{usage.Kind} usage of '{usage.DisplayName}' ended for the stop delay before it was published; not shown.");
        }
    }

    private void LogTransition(UsageStateChangedEventArgs args)
    {
        if (!_log.IsEnabled)
        {
            return;
        }

        var text = new StringBuilder($"Usage state {args.Previous} -> {args.Current}");
        if (args.IsInitial)
        {
            text.Append(" (initial)");
        }

        text.Append(CultureInfo.InvariantCulture, $"; {args.Active.Count} active; started: {Describe(args.Started)}; stopped: {Describe(args.Stopped)}.");
        _log.Write(text.ToString());
    }

    /// <summary>The earliest of two optional times; null only when both are null.</summary>
    private static DateTimeOffset? Earliest(DateTimeOffset? first, DateTimeOffset? second)
    {
        if (first is not { } a)
        {
            return second;
        }

        if (second is not { } b)
        {
            return a;
        }

        return a <= b ? a : b;
    }

    private static string Describe(IReadOnlyList<DeviceUsage> usages) =>
        usages.Count == 0
            ? "none"
            : string.Join(", ", usages.Select(u => u.IsIgnored ? $"{u.DisplayName} ({u.Kind}, ignored)" : $"{u.DisplayName} ({u.Kind})"));

    /// <summary>A usage followed by the debounce. Only used under _sync.</summary>
    private sealed class TrackedUsage(DeviceUsage usage, DateTimeOffset firstSeen)
    {
        /// <summary>Last value reported (or the last one seen, after the usage ended).</summary>
        public DeviceUsage Usage { get; private set; } = usage;

        /// <summary>When the usage appeared; kept when it comes back before it is published.</summary>
        public DateTimeOffset FirstSeen { get; } = firstSeen;

        /// <summary>When the usage stopped being reported; null while it is reported.</summary>
        public DateTimeOffset? GoneSince { get; private set; }

        /// <summary>True once a published event carried the usage as started.</summary>
        public bool IsPublished { get; set; }

        public void See(DeviceUsage current)
        {
            Usage = current;
            GoneSince = null;
        }

        public void MarkGone(DateTimeOffset now) => GoneSince ??= now;

        public bool HasEnded(DateTimeOffset now, TimeSpan stopDelay) => now - GoneSince >= stopDelay;

        /// <summary>When the debounce must look at this usage again; null when nothing is pending.</summary>
        public DateTimeOffset? NextDue(TimeSpan startDelay, TimeSpan stopDelay)
        {
            DateTimeOffset? startDue = IsPublished ? null : FirstSeen + startDelay;
            return Earliest(startDue, GoneSince + stopDelay);
        }
    }
}
