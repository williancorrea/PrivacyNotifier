using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Termination;

/// <summary>
/// The processes the app never ends (ATV-36): itself, the idle and system processes (PID 0 and 4), a process it could not
/// identify (no executable path or start time) and the critical executables of Windows in <c>%SystemRoot%\System32</c>,
/// compared by full path, not only by name, so a <c>svchost.exe</c> elsewhere is not taken for the real one.
/// </summary>
public sealed class AppTerminationGuard
{
    private const int SystemProcessId = 4;

    private static readonly string[] CriticalExecutables =
    [
        "csrss.exe", "wininit.exe", "winlogon.exe", "lsass.exe", "services.exe", "smss.exe", "svchost.exe", "dwm.exe",
        "explorer.exe", "audiodg.exe", "fontdrvhost.exe",
    ];

    private readonly int _ownProcessId;
    private readonly HashSet<string> _criticalPaths;

    /// <param name="ownProcessId">PID of the indicator itself.</param>
    /// <param name="systemDirectory">The <c>System32</c> folder, e.g. <c>Environment.SystemDirectory</c>.</param>
    public AppTerminationGuard(int ownProcessId, string systemDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(systemDirectory);

        _ownProcessId = ownProcessId;
        _criticalPaths = new HashSet<string>(
            CriticalExecutables.Select(name => Normalize(Path.Combine(systemDirectory, name))),
            StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>True when the inspected, running process may be ended.</summary>
    public bool IsAllowed(ProcessSnapshot process)
    {
        ArgumentNullException.ThrowIfNull(process);

        return process.ProcessId > SystemProcessId
            && process.ProcessId != _ownProcessId
            && process is { Status: ProcessStatus.Running, StartTimeUtc: not null, ExecutablePath: { Length: > 0 } path }
            && !_criticalPaths.Contains(Normalize(path));
    }

    private static string Normalize(string path) => Path.GetFullPath(path);
}
