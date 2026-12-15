using CamMicIndicator.Core.Detection;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Detection;

public class ProcessUsageBuilderTests
{
    private const string AppPath = "C:\\Apps\\Rec.exe";
    private const string OtherPath = "C:\\Apps\\Other.exe";

    private static readonly DateTime Now = new(2026, 3, 4, 10, 0, 0, DateTimeKind.Utc);

    private readonly FakeProcessInspector _inspector = new();
    private readonly FakeAppInfoResolver _appInfo = new();
    private readonly RecordingDebugLog _log = new();

    private ProcessUsageBuilder Create() =>
        new(DeviceKind.Microphone, "WASAPI", _inspector, _appInfo, _log, "capturing audio");

    [Fact]
    public void Given_NullSource_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ProcessUsageBuilder(DeviceKind.Microphone, null!, _inspector, _appInfo, _log, "capturing audio"));
    }

    [Fact]
    public void Given_NullInspector_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ProcessUsageBuilder(DeviceKind.Microphone, "WASAPI", null!, _appInfo, _log, "capturing audio"));
    }

    [Fact]
    public void Given_NullAppInfo_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ProcessUsageBuilder(DeviceKind.Microphone, "WASAPI", _inspector, null!, _log, "capturing audio"));
    }

    [Fact]
    public void Given_PackagedProcess_When_Built_Then_PassesAppIdAndFamilyNameToResolverAndUsesItsName()
    {
        _inspector.SetRunning(10, AppPath, null, "Contoso.Recorder_abc");
        _inspector.SetRunning(11, OtherPath);
        _appInfo.SetName("c:\\apps\\rec.exe", "Contoso Recorder");

        var usages = Create().Build([10, 11], [], Now);

        Assert.Equal("Contoso Recorder", usages[0].DisplayName);
        Assert.Equal("other.exe", usages[1].DisplayName);
        Assert.Equal([("c:\\apps\\rec.exe", "Contoso.Recorder_abc"), ("c:\\apps\\other.exe", null)], _appInfo.Calls);
    }

    [Fact]
    public void Given_NotRunningProcess_When_Built_Then_DoesNotCallResolver()
    {
        _inspector.SetRunning(11, OtherPath);

        var usages = Create().Build([10, 11], [], Now);

        Assert.Equal(11, Assert.Single(usages).ProcessId);
        Assert.Equal([("c:\\apps\\other.exe", null)], _appInfo.Calls);
    }

    [Fact]
    public void Given_NullLog_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ProcessUsageBuilder(DeviceKind.Microphone, "WASAPI", _inspector, _appInfo, null!, "capturing audio"));
    }

    [Fact]
    public void Given_NullActivity_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ProcessUsageBuilder(DeviceKind.Microphone, "WASAPI", _inspector, _appInfo, _log, null!));
    }

    [Fact]
    public void Given_NullArguments_When_Built_Then_ThrowsArgumentNullException()
    {
        var builder = Create();

        Assert.Throws<ArgumentNullException>(() => builder.Build(null!, [], Now));
        Assert.Throws<ArgumentNullException>(() => builder.Build([], null!, Now));
    }

    [Fact]
    public void Given_RunningProcesses_When_Built_Then_ReturnsUsagesInOrder()
    {
        _inspector.SetRunning(10, AppPath);
        _inspector.SetRunning(11, OtherPath);

        var usages = Create().Build([11, 10], [], Now);

        Assert.Equal([11, 10], usages.Select(u => u.ProcessId!.Value));
        Assert.All(usages, u =>
        {
            Assert.Equal(DeviceKind.Microphone, u.Kind);
            Assert.Equal("WASAPI", u.Source);
            Assert.Equal(Now, u.SinceUtc);
        });
    }

    [Fact]
    public void Given_RepeatedPids_When_Built_Then_ReportsEachOnce()
    {
        _inspector.SetRunning(10, AppPath);

        var usages = Create().Build([10, 10, 10], [], Now);

        Assert.Single(usages);
        Assert.Equal(1, _inspector.InspectCount);
    }

    [Fact]
    public void Given_NotRunningProcess_When_Built_Then_IsSkippedAndLogged()
    {
        var usages = Create().Build([10], [], Now);

        Assert.Empty(usages);
        Assert.Contains("Microphone: pid 10 is capturing audio but no longer running; ignored.", _log.Messages);
    }

    [Fact]
    public void Given_InspectorThrows_When_Built_Then_IsSkippedAndLoggedWithException()
    {
        _inspector.SetThrowing(10);
        _inspector.SetRunning(11, OtherPath);

        var usages = Create().Build([10, 11], [], Now);

        Assert.Equal(11, Assert.Single(usages).ProcessId);
        Assert.Contains("Microphone: failed to inspect pid 10; ignored.", _log.Messages);
        Assert.Single(_log.Exceptions);
    }

    [Fact]
    public void Given_AccessDeniedProcess_When_Built_Then_KeepsUsageWithProtectedIdentity()
    {
        _inspector.SetAccessDenied(10);
        _appInfo.SetName("pid:10", "Resolved protected");

        var usage = Assert.Single(Create().Build([10], [], Now));

        Assert.Equal(AppIds.ForProtectedProcess(10), usage.AppId);
        Assert.Equal("Resolved protected", usage.DisplayName);
    }

    [Fact]
    public void Given_PreviousUsageOfSameProcess_When_Built_Then_KeepsItsSinceUtc()
    {
        _inspector.SetRunning(10, AppPath);
        _inspector.SetRunning(11, OtherPath);
        var earlier = Now.AddMinutes(-5);
        var previous = Create().Build([10], [], earlier);

        var usages = Create().Build([10, 11], previous, Now);

        Assert.Equal(earlier, usages[0].SinceUtc);
        Assert.Equal(Now, usages[1].SinceUtc);
    }

    [Fact]
    public void Given_PreviousUsageOfOtherProcess_When_Built_Then_UsesNow()
    {
        _inspector.SetRunning(10, AppPath);
        _inspector.SetRunning(11, AppPath);
        var previous = Create().Build([10], [], Now.AddMinutes(-5));

        var usages = Create().Build([11], previous, Now);

        Assert.Equal(Now, Assert.Single(usages).SinceUtc);
    }

    [Fact]
    public void Given_NullUsages_When_Described_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Create().DescribeChange(null!));
    }

    [Fact]
    public void Given_NoUsages_When_Described_Then_ReportsZeroActive()
    {
        Assert.Equal("Microphone usages changed (0 active).", Create().DescribeChange([]));
    }

    [Fact]
    public void Given_Usages_When_Described_Then_ListsEachOne()
    {
        _inspector.SetRunning(10, AppPath);
        _inspector.SetRunning(11, OtherPath);
        _appInfo.SetName(AppIds.FromExecutablePath(AppPath), "Rec.exe");
        _appInfo.SetName(AppIds.FromExecutablePath(OtherPath), "Other.exe");
        var builder = Create();
        var usages = builder.Build([10, 11], [], Now.AddMilliseconds(123));

        var text = builder.DescribeChange(usages);

        Assert.Equal(
            $"Microphone usages changed (2 active); Rec.exe (pid 10, since 10:00:00.123 UTC) [{AppIds.FromExecutablePath(AppPath)}]; " +
            $"Other.exe (pid 11, since 10:00:00.123 UTC) [{AppIds.FromExecutablePath(OtherPath)}].",
            text);
    }

    [Fact]
    public void Given_NullUsages_When_RemoveEnded_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Create().RemoveEnded(null!));
    }

    [Fact]
    public void Given_UsageWithoutProcessId_When_RemoveEnded_Then_KeepsItWithoutChecking()
    {
        var usage = new DeviceUsage(DeviceKind.Microphone, "x", "X", Now, "WASAPI", null);

        var result = Create().RemoveEnded([usage]);

        Assert.Equal(usage, Assert.Single(result));
        Assert.Empty(_inspector.IsRunningCalls);
    }

    [Fact]
    public void Given_RunningProcess_When_RemoveEnded_Then_KeepsUsage()
    {
        _inspector.SetRunning(10, AppPath);
        var builder = Create();
        var usages = builder.Build([10], [], Now);

        var result = builder.RemoveEnded(usages);

        Assert.Equal(usages, result);
        Assert.Empty(_log.Messages);
    }

    [Fact]
    public void Given_EndedProcess_When_RemoveEnded_Then_RemovesUsageAndLogs()
    {
        _inspector.SetRunning(10, AppPath);
        _inspector.SetRunning(11, OtherPath);
        var builder = Create();
        var usages = builder.Build([10, 11], [], Now);
        _inspector.Remove(10);

        var result = builder.RemoveEnded(usages);

        Assert.Equal(11, Assert.Single(result).ProcessId);
        Assert.Contains(
            $"Microphone: pid 10 is no longer running; usage removed [{AppIds.FromExecutablePath(AppPath)}].",
            _log.Messages);
    }

    [Fact]
    public void Given_IsRunningThrows_When_RemoveEnded_Then_KeepsUsageAndLogsException()
    {
        _inspector.SetRunning(10, AppPath);
        var builder = Create();
        var usages = builder.Build([10], [], Now);
        _inspector.SetIsRunningThrowing(10);

        var result = builder.RemoveEnded(usages);

        Assert.Single(result);
        Assert.Contains("Microphone: failed to check whether pid 10 is running; usage kept.", _log.Messages);
        Assert.Single(_log.Exceptions);
    }

    [Fact]
    public void Given_BuiltUsages_When_RemoveEnded_Then_PassesTheCapturedStartTime()
    {
        var started = Now.AddMinutes(-30);
        _inspector.SetRunning(10, AppPath, started);
        var builder = Create();
        var usages = builder.Build([10], [], Now);

        builder.RemoveEnded(usages);

        Assert.Equal((10, (DateTime?)started), Assert.Single(_inspector.IsRunningCalls));
    }

    [Fact]
    public void Given_UsageNotBuiltByTheBuilder_When_RemoveEnded_Then_PassesNullStartTime()
    {
        _inspector.SetRunning(10, AppPath);
        var usage = new DeviceUsage(DeviceKind.Microphone, "x", "X", Now, "WASAPI", 10);

        Create().RemoveEnded([usage]);

        Assert.Equal((10, (DateTime?)null), Assert.Single(_inspector.IsRunningCalls));
    }

    [Fact]
    public void Given_NewBuild_When_RemoveEnded_Then_UsesStartTimesOfTheLastBuild()
    {
        var first = Now.AddMinutes(-30);
        var second = Now.AddMinutes(-10);
        _inspector.SetRunning(10, AppPath, first);
        var builder = Create();
        builder.Build([10], [], Now);
        _inspector.SetRunning(10, AppPath, second);
        var usages = builder.Build([10], [], Now);

        builder.RemoveEnded(usages);

        Assert.Equal((10, (DateTime?)second), Assert.Single(_inspector.IsRunningCalls));
    }

    [Fact]
    public void Given_PackagedProcess_When_Built_Then_UsageCarriesPackageFamilyName()
    {
        _inspector.SetRunning(10, AppPath, Now, "Vendor.App_8wekyb3d8bbwe");

        var usage = Assert.Single(Create().Build([10], [], Now));

        Assert.Equal("Vendor.App_8wekyb3d8bbwe", usage.PackageFamilyName);
    }
}
