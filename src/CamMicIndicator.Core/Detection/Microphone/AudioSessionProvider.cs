using System.Globalization;
using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Platform;
using CamMicIndicator.Core.Threading;

namespace CamMicIndicator.Core.Detection.Microphone;

/// <summary>
/// Microphone usages (RF02, RF03) from the audio capture sessions of an <see cref="IAudioSessionSource"/> (WASAPI in
/// the app). Follows the <see cref="IDeviceUsageProvider"/> contract.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Usage = session in the active state, on any capture endpoint. The "System Sounds" session and the app's own
/// process are ignored.</item>
/// <item>One usage per process, even when it captures from several microphones; grouping by app is the aggregator's
/// job (ATV-09).</item>
/// <item>The source and the reads run on a dedicated MTA worker thread, never on the UI thread.
/// <see cref="IDeviceUsageProvider.UsageChanged"/> is raised there.</item>
/// <item>A notification of the source only schedules a read on the worker (several notifications in a row become one
/// read). A safety read runs every <c>safetyInterval</c>, for notifications that never come (e.g. a process killed
/// while capturing): every read inspects the processes again, so the usage of a process that ended is removed.</item>
/// <item><see cref="Start"/> does the first read before returning. <see cref="Stop"/> raises the event with an empty
/// list, on the caller's thread, when there were usages. Event handlers must not call <see cref="Stop"/>.</item>
/// </list>
/// </remarks>
public sealed class AudioSessionProvider : IDeviceUsageProvider, IDisposable
{
    /// <summary>Value of <see cref="DeviceUsage.Source"/> for the usages of this provider.</summary>
    public const string SourceName = "WASAPI";

    /// <summary>Default interval of the safety read (the analysis asks for 2 to 5 seconds).</summary>
    public static readonly TimeSpan DefaultSafetyInterval = TimeSpan.FromSeconds(3);

    private const string WorkerThreadName = "CamMicIndicator.Microphone";

    private readonly IAudioSessionSource _source;
    private readonly ProcessUsageBuilder _usages;
    private readonly IDebugLog _log;
    private readonly TimeProvider _time;
    private readonly int _ownProcessId;
    private readonly TimeSpan _safetyInterval;
    private readonly Func<IWorkerThread> _createWorker;

    // Serializes Start/Stop/Dispose.
    private readonly Lock _lifecycle = new();

    // Guards _started and serializes the publication of usages and the raising of the event.
    private readonly Lock _sync = new();

    private IReadOnlyList<DeviceUsage> _active = [];
    private IReadOnlyList<AudioSessionInfo> _lastSessions = [];
    private IWorkerThread? _worker;
    private ITimer? _safetyTimer;
    private int _readPending;
    private bool _started;
    private bool _disposed;
    private volatile bool _isAvailable = true;

    public AudioSessionProvider(
        IAudioSessionSource source,
        IProcessInspector processes,
        IAppInfoResolver appInfo,
        IDebugLog log,
        TimeProvider time,
        int ownProcessId,
        TimeSpan safetyInterval)
        : this(source, processes, appInfo, log, time, ownProcessId, safetyInterval, () => new MtaWorkerThread(WorkerThreadName, log))
    {
    }

    /// <summary>Lets the tests run the worker's work on their own terms.</summary>
    internal AudioSessionProvider(
        IAudioSessionSource source,
        IProcessInspector processes,
        IAppInfoResolver appInfo,
        IDebugLog log,
        TimeProvider time,
        int ownProcessId,
        TimeSpan safetyInterval,
        Func<IWorkerThread> createWorker)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(appInfo);
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _time = time ?? throw new ArgumentNullException(nameof(time));
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(safetyInterval, TimeSpan.Zero);
        _createWorker = createWorker ?? throw new ArgumentNullException(nameof(createWorker));
        _ownProcessId = ownProcessId;
        _safetyInterval = safetyInterval;
        _usages = new ProcessUsageBuilder(DeviceKind.Microphone, SourceName, processes, appInfo, log, "capturing audio");
    }

    public event EventHandler<UsageChangedEventArgs>? UsageChanged;

    /// <summary>
    /// False when the last <see cref="Start"/> could not set up the WASAPI notifications (e.g. the Windows Audio
    /// service is not running): the microphone is not watched. True before the first start and after a successful one.
    /// </summary>
    public bool IsAvailable => _isAvailable;

    public IReadOnlyList<DeviceUsage> GetActive() => Volatile.Read(ref _active);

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

                _started = true;
            }

            _readPending = 0;
            _lastSessions = [];
            IWorkerThread? worker = null;
            try
            {
                // Published before starting the source: its first notification may arrive before Start returns.
                worker = _createWorker();
                Volatile.Write(ref _worker, worker);
                worker.Invoke(() => _source.Start(RequestRead));
            }
            catch (Exception ex)
            {
                lock (_sync)
                {
                    _started = false;
                }

                Volatile.Write(ref _worker, null);
                worker?.Dispose();
                _isAvailable = false;
                _log.Write("Audio session notifications are not available; microphone usage will not be detected.", ex);
                return;
            }

            _isAvailable = true;
            _log.Write(Invariant($"Audio session monitor started (safety read every {_safetyInterval.TotalSeconds:0.###} s)."));
            worker.Invoke(Read);
            _safetyTimer = _time.CreateTimer(
                static state => ((AudioSessionProvider)state!).RequestRead(),
                this,
                _safetyInterval,
                _safetyInterval);
        }
    }

    public void Stop()
    {
        lock (_lifecycle)
        {
            StopCore();
        }
    }

    public void Dispose()
    {
        lock (_lifecycle)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            try
            {
                StopCore();
            }
            finally
            {
                // Already stopped on the worker by StopCore; releases whatever is left even when a handler throws.
                _source.Dispose();
            }
        }
    }

    /// <summary>Stops the timer, the source and the worker, then clears the usages. Called under _lifecycle.</summary>
    private void StopCore()
    {
        lock (_sync)
        {
            if (!_started)
            {
                return;
            }

            // Reads still queued see _started = false and do nothing.
            _started = false;
        }

        _safetyTimer?.Dispose();
        _safetyTimer = null;
        var worker = Interlocked.Exchange(ref _worker, null)!;
        try
        {
            worker.Invoke(_source.Stop);
            _log.Write("Audio session monitor stopped.");
        }
        catch (Exception ex)
        {
            _log.Write("Failed to stop the audio session monitor.", ex);
        }
        finally
        {
            worker.Dispose();
        }

        lock (_sync)
        {
            Publish([]);
        }
    }

    /// <summary>
    /// Schedules a read on the worker; a read already scheduled and not started yet covers this request. Called by the
    /// source (system threads) and by the safety timer.
    /// </summary>
    private void RequestRead()
    {
        var worker = Volatile.Read(ref _worker);
        if (worker is null || Interlocked.Exchange(ref _readPending, 1) == 1)
        {
            return;
        }

        worker.Post(Read);
    }

    /// <summary>Reads the sessions and publishes the usages. Runs on the worker thread.</summary>
    private void Read()
    {
        // Cleared before reading: a notification that arrives during the read schedules another one.
        Volatile.Write(ref _readPending, 0);

        // Never let an exception (including one from an event handler) stop the worker or reach Start.
        try
        {
            if (!IsStarted() || !TryReadSessions(out var sessions))
            {
                return;
            }

            lock (_sync)
            {
                if (!_started)
                {
                    return;
                }

                LogSessions(sessions);
                Publish(ToUsages(sessions));
            }
        }
        catch (Exception ex)
        {
            _log.Write("Failed to handle the audio sessions.", ex);
        }
    }

    private bool IsStarted()
    {
        lock (_sync)
        {
            return _started;
        }
    }

    /// <summary>Reads the sessions; on failure the current usages are kept until the next read.</summary>
    private bool TryReadSessions(out IReadOnlyList<AudioSessionInfo> sessions)
    {
        try
        {
            sessions = _source.ReadSessions();
            return true;
        }
        catch (Exception ex)
        {
            _log.Write("Failed to read the audio sessions; the current microphone usages are kept.", ex);
            sessions = [];
            return false;
        }
    }

    private List<DeviceUsage> ToUsages(IReadOnlyList<AudioSessionInfo> sessions)
    {
        var capturingProcessIds = sessions
            .Where(s => s.State == AudioSessionStatus.Active && !s.IsSystemSounds && s.ProcessId != _ownProcessId)
            .Select(s => s.ProcessId);
        return _usages.Build(capturingProcessIds, _active, _time.GetUtcNow().UtcDateTime);
    }

    /// <summary>Replaces the active list and raises the event, only when the set of usages changed. Called under _sync.</summary>
    private void Publish(IReadOnlyList<DeviceUsage> usages)
    {
        if (DeviceUsageSet.AreEquivalent(_active, usages))
        {
            return;
        }

        Volatile.Write(ref _active, usages);
        if (_log.IsEnabled)
        {
            _log.Write(_usages.DescribeChange(usages));
        }

        UsageChanged?.Invoke(this, new UsageChangedEventArgs(usages));
    }

    /// <summary>Logs the sessions when they differ from the previous read, so the safety read does not flood the log.</summary>
    private void LogSessions(IReadOnlyList<AudioSessionInfo> sessions)
    {
        if (!_log.IsEnabled || sessions.SequenceEqual(_lastSessions))
        {
            return;
        }

        _lastSessions = sessions;
        if (sessions.Count == 0)
        {
            _log.Write("Audio sessions: none.");
            return;
        }

        var text = string.Join(
            "; ",
            sessions.Select(s => Invariant($"'{s.EndpointName}': pid {s.ProcessId} {s.State}{(s.IsSystemSounds ? " (system sounds)" : "")}")));
        _log.Write($"Audio sessions: {text}.");
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
