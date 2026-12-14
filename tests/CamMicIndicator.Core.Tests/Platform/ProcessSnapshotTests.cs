using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Tests.Platform;

public class ProcessSnapshotTests
{
    private static readonly DateTime StartTime = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Given_RunningProcess_When_Created_Then_ExposesAllFields()
    {
        var snapshot = new ProcessSnapshot(42, ProcessStatus.Running, StartTime, @"C:\Apps\Cam.exe", "Contoso.Cam_8wekyb3d8bbwe");

        Assert.Equal(42, snapshot.ProcessId);
        Assert.Equal(ProcessStatus.Running, snapshot.Status);
        Assert.Equal(StartTime, snapshot.StartTimeUtc);
        Assert.Equal(@"C:\Apps\Cam.exe", snapshot.ExecutablePath);
        Assert.Equal("Contoso.Cam_8wekyb3d8bbwe", snapshot.PackageFamilyName);
    }

    [Fact]
    public void Given_SameValues_When_Compared_Then_SnapshotsAreEqual()
    {
        var first = new ProcessSnapshot(7, ProcessStatus.AccessDenied, null, null, null);
        var second = new ProcessSnapshot(7, ProcessStatus.AccessDenied, null, null, null);

        Assert.Equal(first, second);
        Assert.NotEqual(first, second with { Status = ProcessStatus.NotRunning });
    }
}
