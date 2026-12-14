using System.Globalization;
using System.Text;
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
/// <item><see cref="Stop"/> raises the event with an empty list, on the caller's thread, when there were usages.</item>
/// </list>
/// </remarks>
public sealed class CameraSensorProvider : IDeviceUsageProvider, IDisposable
{
    /// <summary>Value of <see cref="DeviceUsage.Source"/> for the usages of this provider.</summary>
    public const string SourceName = "MediaFoundation";

    private readonly ICameraActivitySource _source;
    private readonly IProcessInspector _processes;
    private readonly IDebugLog _log;
    private readonly TimeProvider _time;
    private readonly int _ownProcessId;

    // Serializes Start/Stop/Dispose. Never taken by the report callback, so stopping the source cannot deadlock with
    // a report in flight.
    private readonly Lock _lifecycle = new();

    // Guards _started and serializes the processing of reports and the raising of the event.
    private readonly Lock _sync = new();

    private IReadOnlyList<DeviceUsage> _active = [];
    private bool _started;
    private bool _disposed;
    private volatile bool _isAvailable = true;

    public CameraSensorProvider(
        ICameraActivitySource source,
        IProcessInspector processes,
        IDebugLog log,
        TimeProvider time,
        int ownProcessId)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _processes = processes ?? throw new ArgumentNullException(nameof(processes));
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _time = time ?? throw new ArgumentNullException(nameof(time));
        _ownProcessId = ownProcessId;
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

            // Reports still in flight see _started = false and are dropped.
            _started = false;
        }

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

    private List<DeviceUsage> ToUsages(IReadOnlyList<CameraReport> reports)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var previous = _active.ToDictionary(u => (u.AppId, u.ProcessId), u => u.SinceUtc);
        var seen = new HashSet<int>();
        var usages = new List<DeviceUsage>();

        var streamingProcesses = reports
            .SelectMany(r => r.Processes)
            .Where(p => p.Streaming && p.ProcessId != _ownProcessId);
        foreach (var process in streamingProcesses)
        {
            if (!seen.Add(process.ProcessId))
            {
                continue;
            }

            var usage = TryCreateUsage(process.ProcessId, now);
            if (usage is not null)
            {
                var sinceUtc = previous.GetValueOrDefault((usage.AppId, usage.ProcessId), now);
                usages.Add(usage with { SinceUtc = sinceUtc });
            }
        }

        return usages;
    }

    private DeviceUsage? TryCreateUsage(int processId, DateTime nowUtc)
    {
        try
        {
            var snapshot = _processes.Inspect(processId);
            var usage = ProcessUsages.FromSnapshot(DeviceKind.Camera, snapshot, SourceName, nowUtc);
            if (usage is null)
            {
                _log.Write(Invariant($"Camera: pid {processId} is streaming but no longer running; ignored."));
            }

            return usage;
        }
        catch (Exception ex)
        {
            _log.Write(Invariant($"Camera: failed to inspect pid {processId}; ignored."), ex);
            return null;
        }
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
        if (!_log.IsEnabled)
        {
            return;
        }

        var text = new StringBuilder(Invariant($"Camera usages changed ({usages.Count} active)"));
        foreach (var usage in usages)
        {
            text.Append(Invariant($"; {usage.DisplayName} (pid {usage.ProcessId}, since {usage.SinceUtc:HH:mm:ss.fff} UTC) [{usage.AppId}]"));
        }

        _log.Write(text.Append('.').ToString());
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
