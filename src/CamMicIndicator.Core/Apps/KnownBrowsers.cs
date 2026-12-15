namespace CamMicIndicator.Core.Apps;

/// <summary>Browsers recognized by the executable file name (analysis, section 4.5).</summary>
public static class KnownBrowsers
{
    private static readonly HashSet<string> ExecutableNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome.exe",
        "msedge.exe",
        "firefox.exe",
        "brave.exe",
        "opera.exe",
    };

    /// <summary>True when the executable of <paramref name="executablePath"/> is a known browser.</summary>
    public static bool IsBrowser(string executablePath)
    {
        ArgumentNullException.ThrowIfNull(executablePath);

        return ExecutableNames.Contains(Path.GetFileName(executablePath));
    }
}
