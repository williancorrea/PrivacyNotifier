using System.Globalization;

namespace CamMicIndicator.Core.Domain;

/// <summary>Builds the normalized <see cref="DeviceUsage.AppId"/>, so the same app always gets the same id.</summary>
public static class AppIds
{
    private const string ProtectedProcessPrefix = "pid:";

    /// <summary>
    /// Full executable path in lower case (invariant culture), with relative segments and separators normalized.
    /// </summary>
    /// <exception cref="ArgumentException">The path is empty or invalid.</exception>
    public static string FromExecutablePath(string executablePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);

        return Path.GetFullPath(executablePath).ToLowerInvariant();
    }

    /// <summary>
    /// Id of a process that is running but cannot be inspected (protected or from another session): <c>pid:&lt;n&gt;</c>.
    /// Its usage is kept, because hiding a usage is worse than showing a generic name (ATV-07).
    /// </summary>
    public static string ForProtectedProcess(int processId) =>
        string.Create(CultureInfo.InvariantCulture, $"{ProtectedProcessPrefix}{processId}");

    /// <summary>True when <paramref name="appId"/> was built by <see cref="ForProtectedProcess"/>; gives its PID.</summary>
    public static bool TryGetProtectedProcessId(string appId, out int processId)
    {
        ArgumentNullException.ThrowIfNull(appId);

        processId = 0;
        return appId.StartsWith(ProtectedProcessPrefix, StringComparison.Ordinal)
            && int.TryParse(
                appId.AsSpan(ProtectedProcessPrefix.Length),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out processId);
    }
}
