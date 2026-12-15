namespace CamMicIndicator.Core.Platform;

/// <summary>
/// Inspects the processes reported by the providers (PID → executable, package, still running). Implemented by
/// <see cref="ProcessInspector"/>; tests use a fake.
/// </summary>
public interface IProcessInspector
{
    /// <summary>Reads what can be read about the process. Never throws for a missing or protected process.</summary>
    ProcessSnapshot Inspect(int processId);

    /// <summary>
    /// True when the process is still running. With <paramref name="startTimeUtc"/>, it must also be the same process
    /// (same start time), so a reused PID is not taken for the old process.
    /// </summary>
    bool IsRunning(int processId, DateTime? startTimeUtc);
}

/// <summary>Result of <see cref="IProcessInspector.Inspect"/>.</summary>
public enum ProcessStatus
{
    /// <summary>Running and inspected: <see cref="ProcessSnapshot.ExecutablePath"/> is set.</summary>
    Running,

    /// <summary>No process with this PID.</summary>
    NotRunning,

    /// <summary>Running, but it could not be inspected (protected process or another session).</summary>
    AccessDenied,
}

/// <summary>What was read about one process.</summary>
/// <param name="ProcessId">The inspected PID.</param>
/// <param name="Status">Whether the process exists and could be inspected.</param>
/// <param name="StartTimeUtc">Process start time; with the PID, identifies the process. Null when unknown.</param>
/// <param name="ExecutablePath">Full executable path; set only when <paramref name="Status"/> is Running.</param>
/// <param name="PackageFamilyName">Package family name of a packaged app; null for other processes.</param>
public sealed record ProcessSnapshot(
    int ProcessId,
    ProcessStatus Status,
    DateTime? StartTimeUtc,
    string? ExecutablePath,
    string? PackageFamilyName);
