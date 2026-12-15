using System.Globalization;
using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Detection.Camera;

/// <summary>
/// Camera usages (RF01, RF03) from the reports of an <see cref="ICameraActivitySource"/> (Media Foundation sensor
/// activity monitor in the app). Follows the <see cref="IDeviceUsageProvider"/> contract.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Only processes with <c>streaming = TRUE</c> are in use; the others only hold or query the camera.</item>
/// <item>One usage per process, even when it streams from several cameras; grouping by app is the aggregator's job
/// (ATV-09).</item>
/// <item>The app's own process is ignored.</item>
/// <item>Reports arrive on a Media Foundation thread and <see cref="IDeviceUsageProvider.UsageChanged"/> is raised
/// there. No exception goes back to the source (native code).</item>
/// <item>Media Foundation may not report a process killed while streaming, so the processes of the active usages are
/// checked every <c>livenessInterval</c> (by PID and start time); the usages of the ones that ended are removed and the
/// event is raised on the timer thread.</item>
/// <item><see cref="Stop"/> raises the event with an empty list, on the caller's thread, when there were usages.</item>
/// </list>
/// </remarks>
public sealed class CameraSensorProvider : IDeviceUsageProvider, IDisposable
{
    /// <summary>Value of <see cref="DeviceUsage.Source"/> for the usages of this provider.</summary>
    public const string SourceName = "MediaFoundation";

    /// <summary>Default interval of the check of the camera processes (≤ 5 s for a killed app, T07).</summary>
    public static readonly TimeSpan DefaultLivenessInterval = TimeSpan.FromSeconds(3);

    private readonly ICameraActivitySource _source;
    private readonly ProcessUsageBuilder _usages;
    private readonly IDebugLog _log;
    private readonly TimeProvider _time;
    private readonly int _ownProcessId;
    private readonly TimeSpan _livenessInterval;

    // Serializes Start/Stop/Dispose. Never taken by the report callback, so stopping the source cannot deadlock with
    // a report in flight.
    private readonly Lock _lifecycle = new();

    // Guards _started and serializes the processing of reports and the raising of the event.
    private readonly Lock _sync = new();

    private IReadOnlyList<DeviceUsage> _active = [];
    private ITimer? _livenessTimer;
    private bool _started;
    private bool _disposed;
    private volatile bool _isAvailable = true;

    public CameraSensorProvider(
        ICameraActivitySource source,
        IProcessInspector processes,
        IAppInfoResolver appInfo,
        IDebugLog log,
        TimeProvider time,
        int ownProcessId,
        TimeSpan livenessInterval)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(appInfo);
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _usages = new ProcessUsageBuilder(DeviceKind.Camera, SourceName, processes, appInfo, log, "streaming");
        _time = time ?? throw new ArgumentNullException(nameof(time));
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(livenessInterval, TimeSpan.Zero);
        _ownProcessId = ownProcessId;
        _livenessInterval = livenessInterval;
    }

    public event EventHandler<UsageChangedEventArgs>? UsageChanged;

    /// <summary>
    /// False when the last <see cref="Start"/> could not create the monitor (e.g. Windows "N" edition without Media
    /// Foundation): the camera is not watched. True before the first start and after a successful one.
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

                // Set before starting the source: its first report (usages already in progress) may arrive before
                // Start returns.
                _started = true;
            }

            try
            {
                _source.Start(OnReports);
                _isAvailable = true;
                _log.Write("Camera sensor activity monitor started.");
            }
            catch (Exception ex)
            {
                lock (_sync)
                {
                    _started = false;
                    Publish([]);
                }

                _isAvailable = false;
                _log.Write("Camera sensor activity monitor is not available; camera usage will not be detected.", ex);
                return;
            }

            lock (_sync)
            {
                // A handler of the first report may have stopped the provider already (the lock is reentrant).
                if (!_started)
                {
                    return;
                }

                _livenessTimer = _time.CreateTimer(
                    static state => ((CameraSensorProvider)state!).CheckProcesses(),
                    this,
                    _livenessInterval,
                    _livenessInterval);
            }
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
                // Released even when an event handler throws, so no COM object or MFStartup lease is left behind.
                _source.Dispose();
            }
        }
    }

    /// <summary>Stops the source, then clears the usages. Called under _lifecycle.</summary>
    private void StopCore()
    {
        lock (_sync)
        {
            if (!_started)
            {
                return;
            }

            // Reports and checks still in flight see _started = false and are dropped.
            _started = false;
        }

        // Null when a handler stops the provider during the first report, before Start creates the timer.
        _livenessTimer?.Dispose();
        _livenessTimer = null;
        try
        {
            _source.Stop();
            _log.Write("Camera sensor activity monitor stopped.");
        }
        catch (Exception ex)
        {
            _log.Write("Failed to stop the camera sensor activity monitor.", ex);
        }

        lock (_sync)
        {
            Publish([]);
        }
    }

    /// <summary>Called by the source on a Media Foundation thread.</summary>
    private void OnReports(IReadOnlyList<CameraReport> reports)
    {
        // Never let an exception (including one from an event handler) go back to the native caller.
        try
        {
            lock (_sync)
            {
                if (!_started)
                {
                    return;
                }

                LogReports(reports);
                Publish(ToUsages(reports));
            }
        }
        catch (Exception ex)
        {
            _log.Write("Failed to handle a camera activity report.", ex);
        }
    }

    /// <summary>Removes the usages of processes that ended. Called by the liveness timer.</summary>
    private void CheckProcesses()
    {
        // Never let an exception (including one from an event handler) escape on the timer thread.
        try
        {
            lock (_sync)
            {
                if (!_started || _active.Count == 0)
                {
                    return;
                }

                Publish(_usages.RemoveEnded(_active));
            }
        }
        catch (Exception ex)
        {
            _log.Write("Failed to check the processes using the camera.", ex);
        }
    }

    private List<DeviceUsage> ToUsages(IReadOnlyList<CameraReport> reports)
    {
        var streamingProcessIds = reports
            .SelectMany(r => r.Processes)
            .Where(p => p.Streaming && p.ProcessId != _ownProcessId)
            .Select(p => p.ProcessId);
        return _usages.Build(streamingProcessIds, _active, _time.GetUtcNow().UtcDateTime);
    }

    /// <summary>Replaces the active list and raises the event, only when the set of usages changed. Called under _sync.</summary>
    private void Publish(IReadOnlyList<DeviceUsage> usages)
    {
        if (DeviceUsageSet.AreEquivalent(_active, usages))
        {
            return;
        }

        Volatile.Write(ref _active, usages);
        LogUsages(usages);
        UsageChanged?.Invoke(this, new UsageChangedEventArgs(usages));
    }

    private void LogReports(IReadOnlyList<CameraReport> reports)
    {
        if (!_log.IsEnabled)
        {
            return;
        }

        if (reports.Count == 0)
        {
            _log.Write("Camera report: no camera activity.");
            return;
        }

        foreach (var report in reports)
        {
            var processes = report.Processes.Count == 0
                ? "no process"
                : string.Join(", ", report.Processes.Select(p => Invariant($"pid {p.ProcessId} streaming={p.Streaming}")));
            _log.Write($"Camera report: '{report.DeviceName}': {processes}.");
        }
    }

    private void LogUsages(IReadOnlyList<DeviceUsage> usages)
    {
        if (_log.IsEnabled)
        {
            _log.Write(_usages.DescribeChange(usages));
        }
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
