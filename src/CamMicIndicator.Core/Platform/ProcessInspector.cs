using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Threading;

namespace CamMicIndicator.Core.Platform;

/// <summary>
/// Real <see cref="IProcessInspector"/>: opens processes only with <c>PROCESS_QUERY_LIMITED_INFORMATION</c>, which
/// also works for elevated processes when the app runs without administrator (<c>Process.MainModule</c> does not).
/// </summary>
/// <remarks>
/// Minimal version created for ATV-05 (executable path, start time, still running). ATV-07 adds the package family
/// name, the cache by (PID, start time) and its tests.
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "Thin P/Invoke wrapper over OpenProcess/QueryFullProcessImageName; completed in ATV-07.")]
public sealed class ProcessInspector : IProcessInspector
{
    private const int MaxPath = 32 * 1024;
    private const uint StillActive = 259; // STILL_ACTIVE (STATUS_PENDING)

    public ProcessSnapshot Inspect(int processId)
    {
        using var handle = Open(processId, out var status);
        if (handle is null)
        {
            return new ProcessSnapshot(processId, status, null, null, null);
        }

        if (!IsActive(handle))
        {
            return new ProcessSnapshot(processId, ProcessStatus.NotRunning, null, null, null);
        }

        var startTimeUtc = ReadStartTime(handle);
        var path = ReadImagePath(handle);
        return path is null
            ? new ProcessSnapshot(processId, ProcessStatus.AccessDenied, startTimeUtc, null, null)
            : new ProcessSnapshot(processId, ProcessStatus.Running, startTimeUtc, path, null);
    }

    public bool IsRunning(int processId, DateTime? startTimeUtc)
    {
        using var handle = Open(processId, out var status);
        if (handle is null)
        {
            // A process that exists but cannot be opened is still running.
            return status == ProcessStatus.AccessDenied;
        }

        return IsActive(handle) && (startTimeUtc is null || ReadStartTime(handle) == startTimeUtc);
    }

    /// <summary>The process handle, or null with the reason (no such process, or access denied).</summary>
    private static SafeFileHandle? Open(int processId, out ProcessStatus status)
    {
        status = ProcessStatus.Running;
        if (processId <= 0)
        {
            status = ProcessStatus.NotRunning;
            return null;
        }

        var handle = PInvoke.OpenProcess_SafeHandle(
            PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION,
            bInheritHandle: false,
            (uint)processId);
        if (!handle.IsInvalid)
        {
            return handle;
        }

        var error = (WIN32_ERROR)Marshal.GetLastPInvokeError();
        handle.Dispose();
        status = error == WIN32_ERROR.ERROR_ACCESS_DENIED ? ProcessStatus.AccessDenied : ProcessStatus.NotRunning;
        return null;
    }

    private static bool IsActive(SafeFileHandle handle) =>
        !PInvoke.GetExitCodeProcess(handle, out var exitCode) || exitCode == StillActive;

    private static DateTime? ReadStartTime(SafeFileHandle handle)
    {
        if (!PInvoke.GetProcessTimes(handle, out var creation, out _, out _, out _))
        {
            return null;
        }

        var fileTime = ((long)(uint)creation.dwHighDateTime << 32) | (uint)creation.dwLowDateTime;
        return fileTime > 0 ? DateTime.FromFileTimeUtc(fileTime) : null;
    }

    private static string? ReadImagePath(SafeFileHandle handle)
    {
        var buffer = new char[MaxPath];
        var size = (uint)buffer.Length;
        return PInvoke.QueryFullProcessImageName(handle, PROCESS_NAME_FORMAT.PROCESS_NAME_WIN32, buffer, ref size)
            ? new string(buffer, 0, (int)size)
            : null;
    }
}
