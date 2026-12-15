using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Tests.Domain;

public class DeviceUsageTests
{
    private static readonly DateTime Since = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Given_SameValues_When_Compare_Then_RecordsAreEqual()
    {
        var first = new DeviceUsage(DeviceKind.Camera, "c:\\app.exe", "App", Since, "MediaFoundation", 10);
        var second = new DeviceUsage(DeviceKind.Camera, "c:\\app.exe", "App", Since, "MediaFoundation", 10);

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Given_DifferentProcessId_When_Compare_Then_RecordsDiffer()
    {
        var first = new DeviceUsage(DeviceKind.Camera, "c:\\app.exe", "App", Since, "MediaFoundation", 10);
        var second = first with { ProcessId = 11 };

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Given_NoProcessId_When_Create_Then_ProcessIdIsNull()
    {
        var usage = new DeviceUsage(DeviceKind.Microphone, "c:\\app.exe", "App", Since, "WASAPI", null);

        Assert.Null(usage.ProcessId);
        Assert.Equal(DeviceKind.Microphone, usage.Kind);
        Assert.Equal("c:\\app.exe", usage.AppId);
        Assert.Equal("App", usage.DisplayName);
        Assert.Equal(Since, usage.SinceUtc);
        Assert.Equal("WASAPI", usage.Source);
    }

    [Fact]
    public void Given_NoPackageFamilyName_When_Create_Then_PackageFamilyNameIsNull()
    {
        var usage = new DeviceUsage(DeviceKind.Camera, "c:\\app.exe", "App", Since, "MediaFoundation", 10);

        Assert.Null(usage.PackageFamilyName);
    }

    [Fact]
    public void Given_DifferentPackageFamilyName_When_Compare_Then_RecordsDiffer()
    {
        var first = new DeviceUsage(DeviceKind.Camera, "c:\\app.exe", "App", Since, "MediaFoundation", 10, "Vendor.App_8wekyb3d8bbwe");
        var second = first with { PackageFamilyName = null };

        Assert.NotEqual(first, second);
        Assert.Equal("Vendor.App_8wekyb3d8bbwe", first.PackageFamilyName);
    }
}
