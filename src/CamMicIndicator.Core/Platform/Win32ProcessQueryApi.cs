using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Threading;

namespace CamMicIndicator.Core.Platform;

/// <summary>
/// <see cref="IProcessQueryApi"/> over <c>OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION)</c>, which also works for
/// elevated processes when the app runs without administrator (<c>Process.MainModule</c> does not).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin P/Invoke wrapper over the Windows process API; the logic is in ProcessInspector.")]
internal sealed class Win32ProcessQueryApi : IProcessQueryApi
{
    public IQueriedProcess? Open(int processId, out ProcessOpenFailure failure)
    {
        var handle = PInvoke.OpenProcess_SafeHandle(
            PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION,
            bInheritHandle: false,
            (uint)processId);
        if (!handle.IsInvalid)
        {
            failure = ProcessOpenFailure.None;
            return new QueriedProcess(handle);
        }

        var error = (WIN32_ERROR)Marshal.GetLastPInvokeError();
        handle.Dispose();
        failure = error == WIN32_ERROR.ERROR_ACCESS_DENIED ? ProcessOpenFailure.AccessDenied : ProcessOpenFailure.NotFound;
        return null;
    }

    private sealed class QueriedProcess(SafeFileHandle handle) : IQueriedProcess
    {
        private const uint StillActive = 259; // STILL_ACTIVE (STATUS_PENDING)
        private const int MaxPath = 32 * 1024;

        // PACKAGE_FAMILY_NAME_MAX_LENGTH (64 + 1 + 13) plus the terminating null, with room to spare.
        private const int PackageFamilyNameLength = 128;

        public bool HasExited() => PInvoke.GetExitCodeProcess(handle, out var exitCode) && exitCode != StillActive;

        public DateTime? ReadStartTimeUtc()
        {
            if (!PInvoke.GetProcessTimes(handle, out var creation, out _, out _, out _))
            {
                return null;
            }

            var fileTime = ((long)(uint)creation.dwHighDateTime << 32) | (uint)creation.dwLowDateTime;
            return fileTime > 0 ? DateTime.FromFileTimeUtc(fileTime) : null;
        }

        public string? ReadImagePath()
        {
            var buffer = new char[MaxPath];
            var size = (uint)buffer.Length;
            return PInvoke.QueryFullProcessImageName(handle, PROCESS_NAME_FORMAT.PROCESS_NAME_WIN32, buffer, ref size)
                ? new string(buffer, 0, (int)size)
                : null;
        }

        public string? ReadPackageFamilyName()
        {
            // APPMODEL_ERROR_NO_PACKAGE for processes that are not packaged apps; any error means "no package".
            Span<char> buffer = stackalloc char[PackageFamilyNameLength];
            var length = (uint)buffer.Length;
            if (PInvoke.GetPackageFamilyName(handle, ref length, buffer) != WIN32_ERROR.ERROR_SUCCESS || length <= 1)
            {
                return null;
            }

            // The returned length counts the terminating null.
            return new string(buffer[..((int)length - 1)]);
        }

        public void Dispose() => handle.Dispose();
    }
}
