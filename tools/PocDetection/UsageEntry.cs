namespace PocDetection;

internal enum DeviceKind
{
    Camera,
    Microphone,

    /// <summary>Windows Graphics Capture with the yellow border (graphicsCaptureProgrammatic).</summary>
    ScreenCapture,

    /// <summary>Windows Graphics Capture without the border (graphicsCaptureWithoutBorder).</summary>
    ScreenCaptureNoBorder,
}

/// <summary>
/// Overview of one capability key of the consent store, used to discover capabilities (ATV-02).
/// </summary>
internal sealed record CapabilitySummary(string Hive, string Capability, int Entries, int Active, long LatestStartFileTime);

/// <summary>
/// One app entry under CapabilityAccessManager\ConsentStore\&lt;capability&gt;.
/// </summary>
internal sealed record UsageEntry(
    DeviceKind Device,
    string Hive,
    string AppId,
    bool IsPackaged,
    long StartFileTime,
    long StopFileTime)
{
    /// <summary>
    /// An app is using the device right now when it has a start time and no stop time.
    /// </summary>
    public bool IsActive => StartFileTime > 0 && StopFileTime == 0;

    public string Key => $"{Device}|{Hive}|{AppId}";

    public string DisplayName => IsPackaged ? AppId : Path.GetFileName(AppId);
}

internal static class FileTime
{
    private static readonly long MaxFileTime = DateTime.MaxValue.ToFileTimeUtc();

    public static DateTime? ToUtc(long fileTime) =>
        fileTime > 0 && fileTime <= MaxFileTime ? DateTime.FromFileTimeUtc(fileTime) : null;

    public static string Format(long fileTime) =>
        ToUtc(fileTime)?.ToLocalTime().ToString("HH:mm:ss.fff") ?? "0";

    public static string FormatDate(long fileTime) =>
        ToUtc(fileTime)?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "never";

    /// <summary>
    /// Time between the moment Windows recorded the value and the moment the PoC noticed it.
    /// </summary>
    public static string Latency(DateTime observedUtc, long fileTime)
    {
        var recordedUtc = ToUtc(fileTime);
        return recordedUtc is null ? "n/a" : $"{(observedUtc - recordedUtc.Value).TotalMilliseconds:0} ms";
    }
}
