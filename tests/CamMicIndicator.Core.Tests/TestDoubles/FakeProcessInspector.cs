using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Process inspector backed by a dictionary; unknown PIDs are reported as not running.</summary>
internal sealed class FakeProcessInspector : IProcessInspector
{
    private readonly Dictionary<int, ProcessSnapshot> _snapshots = [];
    private readonly HashSet<int> _throwing = [];
    private readonly HashSet<int> _isRunningThrowing = [];
    private readonly List<(int ProcessId, DateTime? StartTimeUtc)> _isRunningCalls = [];

    public int InspectCount { get; private set; }

    public void SetRunning(int processId, string executablePath) =>
        _snapshots[processId] = new ProcessSnapshot(processId, ProcessStatus.Running, null, executablePath, null);

    public IReadOnlyList<(int ProcessId, DateTime? StartTimeUtc)> IsRunningCalls => _isRunningCalls;

    public void SetRunning(int processId, string executablePath, DateTime? startTimeUtc, string? packageFamilyName = null) =>
        _snapshots[processId] = new ProcessSnapshot(processId, ProcessStatus.Running, startTimeUtc, executablePath, packageFamilyName);

    /// <summary>Makes the process unknown again (not running).</summary>
    public void Remove(int processId) => _snapshots.Remove(processId);

    public void SetIsRunningThrowing(int processId) => _isRunningThrowing.Add(processId);

    public void SetAccessDenied(int processId) =>
        _snapshots[processId] = new ProcessSnapshot(processId, ProcessStatus.AccessDenied, null, null, null);

    public void SetThrowing(int processId) => _throwing.Add(processId);

    public ProcessSnapshot Inspect(int processId)
    {
        InspectCount++;
        if (_throwing.Contains(processId))
        {
            throw new InvalidOperationException($"Inspection of pid {processId} failed.");
        }

        return _snapshots.TryGetValue(processId, out var snapshot)
            ? snapshot
            : new ProcessSnapshot(processId, ProcessStatus.NotRunning, null, null, null);
    }

    public bool IsRunning(int processId, DateTime? startTimeUtc)
    {
        _isRunningCalls.Add((processId, startTimeUtc));
        if (_isRunningThrowing.Contains(processId))
        {
            throw new InvalidOperationException($"Check of pid {processId} failed.");
        }

        return _snapshots.TryGetValue(processId, out var snapshot) && snapshot.Status != ProcessStatus.NotRunning;
    }
}
