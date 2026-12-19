using CamMicIndicator.Core.Platform;
using CamMicIndicator.Core.Termination;

namespace CamMicIndicator.Core.Tests.Termination;

public sealed class AppTerminationGuardTests
{
    private const string SystemDirectory = @"C:\Windows\System32";
    private const int OwnProcessId = 500;
    private static readonly DateTime Start = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    private static AppTerminationGuard NewGuard() => new(OwnProcessId, SystemDirectory);

    private static ProcessSnapshot Running(int pid, string? path) =>
        new(pid, ProcessStatus.Running, Start, path, null);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Given_BlankSystemDirectory_When_Constructed_Then_Throws(string? directory)
    {
        Assert.ThrowsAny<ArgumentException>(() => new AppTerminationGuard(1, directory!));
    }

    [Fact]
    public void Given_NullProcess_When_IsAllowed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => NewGuard().IsAllowed(null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(-1)]
    [InlineData(OwnProcessId)]
    public void Given_ReservedOrOwnProcessId_When_IsAllowed_Then_ReturnsFalse(int pid)
    {
        Assert.False(NewGuard().IsAllowed(Running(pid, @"C:\Apps\app.exe")));
    }

    [Theory]
    [InlineData(ProcessStatus.NotRunning)]
    [InlineData(ProcessStatus.AccessDenied)]
    public void Given_ProcessNotInspectable_When_IsAllowed_Then_ReturnsFalse(ProcessStatus status)
    {
        var process = new ProcessSnapshot(1000, status, Start, @"C:\Apps\app.exe", null);

        Assert.False(NewGuard().IsAllowed(process));
    }

    [Fact]
    public void Given_NoStartTime_When_IsAllowed_Then_ReturnsFalse()
    {
        var process = new ProcessSnapshot(1000, ProcessStatus.Running, null, @"C:\Apps\app.exe", null);

        Assert.False(NewGuard().IsAllowed(process));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Given_NoExecutablePath_When_IsAllowed_Then_ReturnsFalse(string? path)
    {
        Assert.False(NewGuard().IsAllowed(Running(1000, path)));
    }

    [Theory]
    [InlineData("csrss.exe")]
    [InlineData("wininit.exe")]
    [InlineData("winlogon.exe")]
    [InlineData("lsass.exe")]
    [InlineData("services.exe")]
    [InlineData("smss.exe")]
    [InlineData("svchost.exe")]
    [InlineData("dwm.exe")]
    [InlineData("explorer.exe")]
    [InlineData("audiodg.exe")]
    [InlineData("fontdrvhost.exe")]
    public void Given_CriticalExecutableInSystemDirectory_When_IsAllowed_Then_ReturnsFalse(string name)
    {
        Assert.False(NewGuard().IsAllowed(Running(1000, $@"C:\Windows\System32\{name}")));
    }

    [Fact]
    public void Given_CriticalExecutableWithDifferentCase_When_IsAllowed_Then_ReturnsFalse()
    {
        Assert.False(NewGuard().IsAllowed(Running(1000, @"c:\WINDOWS\system32\SvcHost.EXE")));
    }

    [Fact]
    public void Given_PathWithDotSegmentsIntoSystemDirectory_When_IsAllowed_Then_ReturnsFalse()
    {
        Assert.False(NewGuard().IsAllowed(Running(1000, @"C:\Windows\Temp\..\System32\svchost.exe")));
    }

    [Fact]
    public void Given_CriticalNameOutsideSystemDirectory_When_IsAllowed_Then_ReturnsTrue()
    {
        Assert.True(NewGuard().IsAllowed(Running(1000, @"C:\Tools\svchost.exe")));
    }

    [Fact]
    public void Given_NormalApp_When_IsAllowed_Then_ReturnsTrue()
    {
        Assert.True(NewGuard().IsAllowed(Running(1000, @"C:\Apps\Teams\teams.exe")));
    }
}
