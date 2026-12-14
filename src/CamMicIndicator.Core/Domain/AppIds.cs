namespace CamMicIndicator.Core.Domain;

/// <summary>Builds the normalized <see cref="DeviceUsage.AppId"/>, so the same app always gets the same id.</summary>
public static class AppIds
{
    /// <summary>
    /// Full executable path in lower case (invariant culture), with relative segments and separators normalized.
    /// </summary>
    /// <exception cref="ArgumentException">The path is empty or invalid.</exception>
    public static string FromExecutablePath(string executablePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);

        return Path.GetFullPath(executablePath).ToLowerInvariant();
    }
}
