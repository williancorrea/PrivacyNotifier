using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.IgnoredApps;
using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Termination;

/// <summary>
/// "Forçar encerramento..." (force close) in the panel (ATV-36): ends the processes that the providers reported for one
/// app, after the user confirms. Each distinct PID is ended once, and only if it is still the same app (same executable)
/// and started before its usage was seen, so a reused PID is never ended. The guard refuses the indicator itself and the
/// critical processes of Windows. The usage stays visible until the providers see it end.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="TerminateAsync"/> asks for the confirmation on the calling thread (the UI) and waits for the processes on
/// the thread pool, so the UI never blocks.
/// </para>
/// <para>
/// With several processes, the outcome shown is the most important one: <see cref="TerminateOutcome.Failed"/>, then
/// <see cref="TerminateOutcome.AccessDenied"/>, <see cref="TerminateOutcome.Refused"/>,
/// <see cref="TerminateOutcome.Requested"/>, <see cref="TerminateOutcome.Terminated"/> and
/// <see cref="TerminateOutcome.NotRunning"/>.
/// </para>
/// </remarks>
public sealed class AppTerminator
{
    /// <summary>How long a process is given to end after the request (the request itself is asynchronous in Windows).</summary>
    public static readonly TimeSpan DefaultWait = TimeSpan.FromSeconds(2);

    private static readonly TerminateOutcome[] Priority =
    [
        TerminateOutcome.Failed,
        TerminateOutcome.AccessDenied,
        TerminateOutcome.Refused,
        TerminateOutcome.Requested,
        TerminateOutcome.Terminated,
        TerminateOutcome.NotRunning,
    ];

    private static readonly IReadOnlyDictionary<int, TerminateResult> NoProcesses = new Dictionary<int, TerminateResult>();

    private readonly IProcessInspector _inspector;
    private readonly IProcessTerminator _terminator;
    private readonly AppTerminationGuard _guard;
    private readonly IAppTerminationConfirmation _confirmation;
    private readonly IDebugLog _log;
    private readonly TimeSpan _wait;

    /// <param name="inspector">Reads the executable and the start time of each process.</param>
    /// <param name="terminator">Ends a process.</param>
    /// <param name="guard">The processes that are never ended.</param>
    /// <param name="confirmation">Asks the user first.</param>
    /// <param name="log">Debug log.</param>
    /// <param name="wait">How long each process is given to end (see <see cref="DefaultWait"/>).</param>
    public AppTerminator(
        IProcessInspector inspector,
        IProcessTerminator terminator,
        AppTerminationGuard guard,
        IAppTerminationConfirmation confirmation,
        IDebugLog log,
        TimeSpan wait)
    {
        ArgumentNullException.ThrowIfNull(inspector);
        ArgumentNullException.ThrowIfNull(terminator);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(confirmation);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentOutOfRangeException.ThrowIfLessThan(wait, TimeSpan.Zero);

        _inspector = inspector;
        _terminator = terminator;
        _guard = guard;
        _confirmation = confirmation;
        _log = log;
        _wait = wait;
    }

    /// <summary>True when the panel offers "Forçar encerramento..." for the app: not a process that could not be inspected.</summary>
    public static bool CanTerminate(string appId)
    {
        ArgumentNullException.ThrowIfNull(appId);

        return appId.Length > 0 && !AppIds.TryGetProtectedProcessId(appId, out _);
    }

    /// <summary>
    /// Asks the user and ends the processes of <paramref name="appId"/> among <paramref name="active"/> (the active usages
    /// of the aggregator).
    /// </summary>
    public async Task<TerminationReport> TerminateAsync(string appId, string displayName, IReadOnlyList<DeviceUsage> active)
    {
        ArgumentNullException.ThrowIfNull(appId);
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentNullException.ThrowIfNull(active);

        if (!CanTerminate(appId))
        {
            _log.Write($"Force close refused for '{appId}': the process could not be inspected.");
            return Report(displayName, TerminateOutcome.Refused, NoProcesses);
        }

        // The earliest time each process was seen using a device: the process must have started before it.
        var processes = active
            .Where(u => u.ProcessId is not null && IgnoredAppList.AppIdComparer.Equals(u.AppId, appId))
            .GroupBy(u => u.ProcessId!.Value)
            .ToDictionary(g => g.Key, g => g.Min(u => u.SinceUtc));
        if (processes.Count == 0)
        {
            _log.Write($"Force close of '{appId}': no usage in progress.");
            return Report(displayName, TerminateOutcome.NotRunning, NoProcesses);
        }

        var processIds = processes.Keys.Order().ToList();
        if (!_confirmation.ConfirmTerminate(displayName, processIds, IgnoredAppList.IsBrowser(appId)))
        {
            _log.Write($"Force close of '{appId}' cancelled by the user.");
            return Report(displayName, TerminateOutcome.Cancelled, NoProcesses);
        }

        var results = await Task.Run(() => processIds.ToDictionary(pid => pid, pid => TerminateOne(appId, pid, processes[pid])))
            .ConfigureAwait(false);
        var outcome = Priority.First(o => results.Values.Any(r => r.Outcome == o));
        _log.Write($"Force close of '{appId}': {outcome}.");
        return Report(displayName, outcome, results);
    }

    private static TerminationReport Report(
        string displayName,
        TerminateOutcome outcome,
        IReadOnlyDictionary<int, TerminateResult> results) =>
        new(displayName, outcome, results);

    private TerminateResult TerminateOne(string appId, int processId, DateTime firstSeenUtc)
    {
        var result = Check(appId, processId, firstSeenUtc, out var startTimeUtc)
            ?? _terminator.Terminate(processId, startTimeUtc, _wait);
        _log.Write($"Force close of pid {processId} ('{appId}'): {result.Outcome} (Win32 error {result.Win32Error}).");
        return result;
    }

    /// <summary>A result when the process must not be ended; null when it may, with its start time.</summary>
    private TerminateResult? Check(string appId, int processId, DateTime firstSeenUtc, out DateTime startTimeUtc)
    {
        startTimeUtc = default;
        var process = _inspector.Inspect(processId);
        switch (process.Status)
        {
            case ProcessStatus.NotRunning:
                return new TerminateResult(TerminateOutcome.NotRunning);
            case ProcessStatus.AccessDenied:
                return new TerminateResult(TerminateOutcome.AccessDenied);
        }

        if (!_guard.IsAllowed(process))
        {
            return new TerminateResult(TerminateOutcome.Refused);
        }

        // Another executable, or a process younger than the usage: the PID was reused after the app ended.
        startTimeUtc = process.StartTimeUtc!.Value;
        var isSameApp = IgnoredAppList.AppIdComparer.Equals(AppIds.FromExecutablePath(process.ExecutablePath!), appId);
        return isSameApp && startTimeUtc <= firstSeenUtc ? null : new TerminateResult(TerminateOutcome.NotRunning);
    }
}
