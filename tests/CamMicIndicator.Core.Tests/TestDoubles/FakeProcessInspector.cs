using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Process inspector backed by a dictionary; unknown PIDs are reported as not running.</summary>
internal sealed class FakeProcessInspector : IProcessInspector
{
    private readonly Dictionary<int, ProcessSnapshot> _snapshots = [];
    private readonly HashSet<int> _throwing = [];

    public int InspectCount { get; private set; }

    public void SetRunning(int processId, string executablePath) =>
        _snapshots[processId] = new ProcessSnapshot(processId, ProcessStatus.Running, null, executablePath, null);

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

    public bool IsRunning(int processId, DateTime? startTimeUtc) =>
        _snapshots.TryGetValue(processId, out var snapshot) && snapshot.Status != ProcessStatus.NotRunning;
}
