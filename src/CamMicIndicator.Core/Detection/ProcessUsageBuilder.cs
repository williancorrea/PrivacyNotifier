using System.Globalization;
using System.Text;
using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Detection;

/// <summary>
/// Builds a provider's list of usages from the processes the system reports for a device; shared by the camera and
/// microphone providers.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>One usage per process: repeated PIDs (e.g. a process on two devices) are reported once.</item>
/// <item>The <see cref="DeviceUsage.DisplayName"/> comes from the <see cref="IAppInfoResolver"/>, on the provider's
/// thread, so the usages arrive already named (ATV-08).</item>
/// <item>A process that is no longer running, or that cannot be inspected because the inspector throws, is logged and
/// left out.</item>
/// <item>A usage already in the previous list keeps its <see cref="DeviceUsage.SinceUtc"/>.</item>
/// <item>The start time of each process of the last list is kept, so <see cref="RemoveEnded"/> does not take a reused
/// PID for the process that used the device.</item>
/// <item>Not thread-safe: the provider calls it under its own lock.</item>
/// </list>
/// </remarks>
/// <param name="kind">Device of the usages.</param>
/// <param name="source">Value of <see cref="DeviceUsage.Source"/>.</param>
/// <param name="processes">Resolves each PID to its executable.</param>
/// <param name="appInfo">Gives the name shown to the user of each app.</param>
/// <param name="log">Debug log.</param>
/// <param name="activity">What the process is doing with the device, for the debug log (e.g. <c>"streaming"</c>).</param>
public sealed class ProcessUsageBuilder(
    DeviceKind kind,
    string source,
    IProcessInspector processes,
    IAppInfoResolver appInfo,
    IDebugLog log,
    string activity)
{
    private readonly string _source = source ?? throw new ArgumentNullException(nameof(source));
    private readonly IProcessInspector _processes = processes ?? throw new ArgumentNullException(nameof(processes));
    private readonly IAppInfoResolver _appInfo = appInfo ?? throw new ArgumentNullException(nameof(appInfo));
    private readonly IDebugLog _log = log ?? throw new ArgumentNullException(nameof(log));
    private readonly string _activity = activity ?? throw new ArgumentNullException(nameof(activity));

    // Start time of the processes of the last list built, by PID.
    private Dictionary<int, DateTime?> _startTimes = [];

    /// <summary>The usages of <paramref name="processIds"/>, in order, without repeated PIDs.</summary>
    public List<DeviceUsage> Build(IEnumerable<int> processIds, IReadOnlyList<DeviceUsage> previous, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(processIds);
        ArgumentNullException.ThrowIfNull(previous);

        var since = previous.ToDictionary(u => (u.AppId, u.ProcessId), u => u.SinceUtc);
        var seen = new HashSet<int>();
        var startTimes = new Dictionary<int, DateTime?>();
        var usages = new List<DeviceUsage>();
        foreach (var processId in processIds)
        {
            if (!seen.Add(processId))
            {
                continue;
            }

            var (usage, startTimeUtc) = TryCreateUsage(processId, nowUtc);
            if (usage is not null)
            {
                startTimes[processId] = startTimeUtc;
                var sinceUtc = since.GetValueOrDefault((usage.AppId, usage.ProcessId), nowUtc);
                usages.Add(usage with { SinceUtc = sinceUtc });
            }
        }

        _startTimes = startTimes;
        return usages;
    }

    /// <summary>
    /// <paramref name="usages"/> without the ones whose process is no longer running (e.g. an app killed while using the
    /// device, when the system does not report it). A process that cannot be checked keeps its usage.
    /// </summary>
    public List<DeviceUsage> RemoveEnded(IReadOnlyList<DeviceUsage> usages)
    {
        ArgumentNullException.ThrowIfNull(usages);

        var running = new List<DeviceUsage>(usages.Count);
        foreach (var usage in usages)
        {
            if (usage.ProcessId is not { } processId || IsStillRunning(processId))
            {
                running.Add(usage);
            }
            else
            {
                _log.Write(Invariant($"{kind}: pid {processId} is no longer running; usage removed [{usage.AppId}]."));
            }
        }

        return running;
    }

    /// <summary>Debug log line for a new list of usages, e.g. <c>"Camera usages changed (1 active); ..."</c>.</summary>
    public string DescribeChange(IReadOnlyList<DeviceUsage> usages)
    {
        ArgumentNullException.ThrowIfNull(usages);

        var text = new StringBuilder(Invariant($"{kind} usages changed ({usages.Count} active)"));
        foreach (var usage in usages)
        {
            text.Append(Invariant($"; {usage.DisplayName} (pid {usage.ProcessId}, since {usage.SinceUtc:HH:mm:ss.fff} UTC) [{usage.AppId}]"));
        }

        return text.Append('.').ToString();
    }

    private (DeviceUsage? Usage, DateTime? StartTimeUtc) TryCreateUsage(int processId, DateTime nowUtc)
    {
        try
        {
            var snapshot = _processes.Inspect(processId);
            var usage = ProcessUsages.FromSnapshot(kind, snapshot, _source, nowUtc);
            if (usage is null)
            {
                _log.Write(Invariant($"{kind}: pid {processId} is {_activity} but no longer running; ignored."));
                return (null, snapshot.StartTimeUtc);
            }

            var app = _appInfo.Resolve(usage.AppId, usage.PackageFamilyName);
            return (usage with { DisplayName = app.DisplayName }, snapshot.StartTimeUtc);
        }
        catch (Exception ex)
        {
            _log.Write(Invariant($"{kind}: failed to inspect pid {processId}; ignored."), ex);
            return (null, null);
        }
    }

    private bool IsStillRunning(int processId)
    {
        try
        {
            return _processes.IsRunning(processId, _startTimes.GetValueOrDefault(processId));
        }
        catch (Exception ex)
        {
            _log.Write(Invariant($"{kind}: failed to check whether pid {processId} is running; usage kept."), ex);
            return true;
        }
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
