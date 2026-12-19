using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using CamMicIndicator.Core.Termination;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Threading;

namespace CamMicIndicator.Core.Platform;

/// <summary>
/// <see cref="IProcessTerminator"/> over <c>OpenProcess</c> + <c>TerminateProcess</c> (ATV-36), without administrator:
/// it only works on processes of the user that are not elevated. The start time is checked on the same handle that ends
/// the process, so a PID reused between the check and the request is never ended. No debug privilege, no code injection.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin P/Invoke wrapper over the Windows process API; the rules are in AppTerminator and AppTerminationGuard.")]
public sealed class Win32ProcessTerminator : IProcessTerminator
{
    private const uint StillActive = 259; // STILL_ACTIVE (STATUS_PENDING)
    private const uint ExitCode = 1;

    public TerminateResult Terminate(int processId, DateTime startTimeUtc, TimeSpan wait)
    {
        using var handle = PInvoke.OpenProcess_SafeHandle(
            PROCESS_ACCESS_RIGHTS.PROCESS_TERMINATE
                | PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION
                | PROCESS_ACCESS_RIGHTS.PROCESS_SYNCHRONIZE,
            bInheritHandle: false,
            (uint)processId);
        if (handle.IsInvalid)
        {
            return FromError(Marshal.GetLastPInvokeError(), whenInvalid: TerminateOutcome.NotRunning);
        }

        if (PInvoke.GetExitCodeProcess(handle, out var exitCode) && exitCode != StillActive)
        {
            return new TerminateResult(TerminateOutcome.NotRunning);
        }

        if (ReadStartTimeUtc(handle) != startTimeUtc)
        {
            // Another process now has this PID.
            return new TerminateResult(TerminateOutcome.NotRunning);
        }

        if (!PInvoke.TerminateProcess(handle, ExitCode))
        {
            return FromError(Marshal.GetLastPInvokeError(), whenInvalid: TerminateOutcome.Failed);
        }

        var milliseconds = (uint)Math.Clamp(wait.TotalMilliseconds, 0, uint.MaxValue - 1);
        return PInvoke.WaitForSingleObject(handle, milliseconds) == WAIT_EVENT.WAIT_OBJECT_0
            ? new TerminateResult(TerminateOutcome.Terminated)
            : new TerminateResult(TerminateOutcome.Requested);
    }

    private static DateTime? ReadStartTimeUtc(SafeHandle handle)
    {
        if (!PInvoke.GetProcessTimes(handle, out var creation, out _, out _, out _))
        {
            return null;
        }

        var fileTime = ((long)(uint)creation.dwHighDateTime << 32) | (uint)creation.dwLowDateTime;
        return fileTime > 0 ? DateTime.FromFileTimeUtc(fileTime) : null;
    }

    // ERROR_ACCESS_DENIED: elevated, protected or another user's process. ERROR_INVALID_PARAMETER on open: no such PID.
    private static TerminateResult FromError(int error, TerminateOutcome whenInvalid) => (WIN32_ERROR)error switch
    {
        WIN32_ERROR.ERROR_ACCESS_DENIED => new TerminateResult(TerminateOutcome.AccessDenied, error),
        WIN32_ERROR.ERROR_INVALID_PARAMETER => new TerminateResult(whenInvalid, whenInvalid == TerminateOutcome.Failed ? error : 0),
        _ => new TerminateResult(TerminateOutcome.Failed, error),
    };
}
