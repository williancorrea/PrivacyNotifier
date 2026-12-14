namespace PocDetection.Tests;

public class UsageEntryTests
{
    [Theory]
    [InlineData(100L, 0L, true)]
    [InlineData(100L, 200L, false)]
    [InlineData(0L, 0L, false)]
    [InlineData(0L, 200L, false)]
    public void Given_StartAndStopTimes_When_IsActive_Then_ActiveOnlyWithStartAndNoStop(long start, long stop, bool expected)
    {
        var entry = new UsageEntry(DeviceKind.Camera, "HKCU", "app", IsPackaged: true, start, stop);

        Assert.Equal(expected, entry.IsActive);
    }

    [Fact]
    public void Given_PackagedEntry_When_DisplayName_Then_ReturnsPackageFamilyName()
    {
        var entry = new UsageEntry(DeviceKind.Camera, "HKCU", "Microsoft.WindowsCamera_8wekyb3d8bbwe", IsPackaged: true, 1, 0);

        Assert.Equal("Microsoft.WindowsCamera_8wekyb3d8bbwe", entry.DisplayName);
    }

    [Fact]
    public void Given_Win32Entry_When_DisplayName_Then_ReturnsExecutableFileName()
    {
        var entry = new UsageEntry(DeviceKind.Microphone, "HKCU", @"C:\Program Files\App\app.exe", IsPackaged: false, 1, 0);

        Assert.Equal("app.exe", entry.DisplayName);
    }

    [Fact]
    public void Given_Entry_When_Key_Then_CombinesDeviceHiveAndAppId()
    {
        var entry = new UsageEntry(DeviceKind.Microphone, "HKLM", "app", IsPackaged: true, 1, 0);

        Assert.Equal("Microphone|HKLM|app", entry.Key);
    }
}

public class FileTimeTests
{
    private static readonly DateTime RecordedUtc = new(2026, 12, 14, 12, 30, 15, 123, DateTimeKind.Utc);

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MaxValue)]
    public void Given_InvalidFileTime_When_ToUtc_Then_ReturnsNull(long fileTime)
    {
        Assert.Null(FileTime.ToUtc(fileTime));
    }

    [Fact]
    public void Given_ValidFileTime_When_ToUtc_Then_ReturnsUtcDate()
    {
        Assert.Equal(RecordedUtc, FileTime.ToUtc(RecordedUtc.ToFileTimeUtc()));
    }

    [Fact]
    public void Given_ZeroFileTime_When_Format_Then_ReturnsZero()
    {
        Assert.Equal("0", FileTime.Format(0));
    }

    [Fact]
    public void Given_ValidFileTime_When_Format_Then_ReturnsLocalTimeWithMilliseconds()
    {
        var expected = RecordedUtc.ToLocalTime().ToString("HH:mm:ss.fff");

        Assert.Equal(expected, FileTime.Format(RecordedUtc.ToFileTimeUtc()));
    }

    [Fact]
    public void Given_ZeroFileTime_When_Latency_Then_ReturnsNotAvailable()
    {
        Assert.Equal("n/a", FileTime.Latency(RecordedUtc, 0));
    }

    [Fact]
    public void Given_ObservedAfterRecorded_When_Latency_Then_ReturnsElapsedMilliseconds()
    {
        var observedUtc = RecordedUtc.AddMilliseconds(250);

        Assert.Equal("250 ms", FileTime.Latency(observedUtc, RecordedUtc.ToFileTimeUtc()));
    }
}
