using CamMicIndicator.Core.Detection;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Tests.Detection;

public class ProcessUsagesTests
{
    private static readonly DateTime Since = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [Fact]
    public void Given_RunningWithPath_When_FromSnapshot_Then_ReturnsUsageFromPath()
    {
        var snapshot = new ProcessSnapshot(42, ProcessStatus.Running, null, "C:\\Apps\\Cam.EXE", null);

        var usage = ProcessUsages.FromSnapshot(DeviceKind.Camera, snapshot, "Src", Since);

        Assert.Equal(new DeviceUsage(DeviceKind.Camera, "c:\\apps\\cam.exe", "Cam.EXE", Since, "Src", 42), usage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Given_RunningWithoutPath_When_FromSnapshot_Then_FallsBackToProtectedIdentity(string? path)
    {
        var snapshot = new ProcessSnapshot(7, ProcessStatus.Running, null, path, null);

        var usage = ProcessUsages.FromSnapshot(DeviceKind.Microphone, snapshot, "Src", Since);

        Assert.Equal(new DeviceUsage(DeviceKind.Microphone, "pid:7", "PID 7", Since, "Src", 7), usage);
    }

    [Fact]
    public void Given_NotRunning_When_FromSnapshot_Then_ReturnsNull()
    {
        var snapshot = new ProcessSnapshot(7, ProcessStatus.NotRunning, null, null, null);

        Assert.Null(ProcessUsages.FromSnapshot(DeviceKind.Camera, snapshot, "Src", Since));
    }

    [Fact]
    public void Given_AccessDenied_When_FromSnapshot_Then_ReturnsPidUsage()
    {
        var snapshot = new ProcessSnapshot(1234, ProcessStatus.AccessDenied, null, null, null);

        var usage = ProcessUsages.FromSnapshot(DeviceKind.Camera, snapshot, "Src", Since);

        Assert.NotNull(usage);
        Assert.Equal("pid:1234", usage.AppId);
        Assert.Equal("PID 1234", usage.DisplayName);
        Assert.Equal(1234, usage.ProcessId);
    }

    [Fact]
    public void Given_NullSnapshot_When_FromSnapshot_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ProcessUsages.FromSnapshot(DeviceKind.Camera, null!, "Src", Since));
    }

    [Fact]
    public void Given_KindAndSource_When_FromSnapshot_Then_PassesThemThrough()
    {
        var snapshot = new ProcessSnapshot(1, ProcessStatus.AccessDenied, null, null, null);

        var usage = ProcessUsages.FromSnapshot(DeviceKind.Microphone, snapshot, "WASAPI", Since);

        Assert.NotNull(usage);
        Assert.Equal(DeviceKind.Microphone, usage.Kind);
        Assert.Equal("WASAPI", usage.Source);
        Assert.Equal(Since, usage.SinceUtc);
    }

    [Fact]
    public void Given_PackagedApp_When_FromSnapshot_Then_CopiesPackageFamilyName()
    {
        var snapshot = new ProcessSnapshot(42, ProcessStatus.Running, null, "C:\\Apps\\Cam.exe", "Vendor.App_8wekyb3d8bbwe");

        var usage = ProcessUsages.FromSnapshot(DeviceKind.Camera, snapshot, "Src", Since);

        Assert.Equal("Vendor.App_8wekyb3d8bbwe", usage!.PackageFamilyName);
    }

    [Fact]
    public void Given_AccessDenied_When_FromSnapshot_Then_PackageFamilyNameIsNull()
    {
        var snapshot = new ProcessSnapshot(1, ProcessStatus.AccessDenied, null, null, "Ignored_8wekyb3d8bbwe");

        var usage = ProcessUsages.FromSnapshot(DeviceKind.Camera, snapshot, "Src", Since);

        Assert.Null(usage!.PackageFamilyName);
    }
}
