namespace PocLiveDetection;

internal enum LiveDevice
{
    Camera,
    Microphone,
}

/// <summary>
/// A process using a device right now, as reported by WASAPI (microphone) or Media Foundation (camera).
/// </summary>
internal sealed record LiveUsage(LiveDevice Device, string DeviceName, uint ProcessId, string ProcessPath)
{
    public string Key => $"{Device}|{DeviceName}|{ProcessId}";

    public string DisplayName => Path.GetFileName(ProcessPath);
}

internal static class LiveDiff
{
    public static (List<LiveUsage> Started, List<LiveUsage> Stopped) Compare(
        IEnumerable<LiveUsage> previous,
        IEnumerable<LiveUsage> current)
    {
        var before = previous.ToDictionary(u => u.Key, StringComparer.OrdinalIgnoreCase);
        var started = new List<LiveUsage>();
        foreach (var usage in current)
        {
            if (!before.Remove(usage.Key))
            {
                started.Add(usage);
            }
        }

        return (started, [.. before.Values]);
    }
}
