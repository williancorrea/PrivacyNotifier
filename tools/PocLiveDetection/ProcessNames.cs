using Windows.Win32;
using Windows.Win32.System.Threading;

namespace PocLiveDetection;

internal static class ProcessNames
{
    private const int MaxPath = 1024;

    /// <summary>
    /// Full image path of a process, using only PROCESS_QUERY_LIMITED_INFORMATION (works for elevated processes too).
    /// </summary>
    public static string Resolve(uint processId)
    {
        using var handle = PInvoke.OpenProcess_SafeHandle(
            PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION,
            bInheritHandle: false,
            processId);
        if (handle.IsInvalid)
        {
            return $"pid {processId} (cannot open process)";
        }

        Span<char> buffer = stackalloc char[MaxPath];
        var size = (uint)buffer.Length;
        return PInvoke.QueryFullProcessImageName(handle, PROCESS_NAME_FORMAT.PROCESS_NAME_WIN32, buffer, ref size)
            ? new string(buffer[..(int)size])
            : $"pid {processId} (cannot read image name)";
    }
}
