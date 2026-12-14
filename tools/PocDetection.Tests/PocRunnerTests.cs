using PocDetection.Tests.Support;

namespace PocDetection.Tests;

public sealed class PocRunnerTests : IDisposable
{
    private const string CameraPackage = "Microsoft.WindowsCamera_8wekyb3d8bbwe";
    private const string RecorderPath = @"C:\Apps\recorder.exe";

    private static readonly DateTime ObservedUtc = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
    private static readonly long Before = ObservedUtc.AddMilliseconds(-80).ToFileTimeUtc();
    private static readonly long Earlier = ObservedUtc.AddSeconds(-30).ToFileTimeUtc();

    private readonly TestRegistry _registry = new();
    private readonly LineWriter _stdout = new();
    private readonly LineWriter _stderr = new();
    private readonly ManualResetEvent _cancel = new(initialState: false);

    public void Dispose()
    {
        _cancel.Dispose();
        _registry.Dispose();
    }

    private int Run(params string[] args) =>
        PocRunner.Run(args, _registry.Location, _cancel, _stdout, _stderr, useColors: false);

    private static UsageEntry Camera(long start, long stop) =>
        new(DeviceKind.Camera, "HKCU", CameraPackage, IsPackaged: true, start, stop);

    private static UsageEntry Microphone(long start, long stop) =>
        new(DeviceKind.Microphone, "HKLM", RecorderPath, IsPackaged: false, start, stop);

    [Fact]
    public void Given_UnknownArgument_When_Run_Then_ReturnsInvalidArgumentsAndPrintsUsage()
    {
        var exitCode = Run("--verbose");

        Assert.Equal(PocRunner.ExitInvalidArguments, exitCode);
        Assert.True(_stderr.Contains("Unknown argument '--verbose'."));
        Assert.True(_stderr.Contains("Usage: PocDetection"));
        Assert.Empty(_stdout.Lines);
    }

    [Fact]
    public void Given_HelpArgument_When_Run_Then_PrintsUsageAndReturnsOk()
    {
        var exitCode = Run("--help");

        Assert.Equal(PocRunner.ExitOk, exitCode);
        Assert.True(_stdout.Contains("Usage: PocDetection"));
    }

    [Fact]
    public void Given_OnceWithActiveEntries_When_Run_Then_PrintsThemAndExits()
    {
        _registry.SetTimes(TestRegistry.PackagedPath("webcam", CameraPackage), Earlier, 0);
        _registry.SetTimes(TestRegistry.Win32Path("microphone", RecorderPath), Earlier, 0, _registry.LocalMachine);
        _registry.SetTimes(TestRegistry.PackagedPath("microphone", "Old.App"), Earlier, Before);

        var exitCode = Run("--once");

        Assert.Equal(PocRunner.ExitOk, exitCode);
        Assert.True(_stdout.Contains("Initial read: 3 entries, 2 active."));
        Assert.True(_stdout.Contains($"* Camera     {CameraPackage} [HKCU, packaged] start="));
        Assert.True(_stdout.Contains($"* Microphone recorder.exe [HKLM, Win32: {RecorderPath}] start="));
        Assert.True(_stdout.Contains($"Active Camera: {CameraPackage}"));
        Assert.True(_stdout.Contains("Active Microphone: recorder.exe"));
        Assert.False(_stdout.Contains("Waiting for changes"));
    }

    [Fact]
    public void Given_OnceWithNothingActive_When_Run_Then_ReportsNoActiveApps()
    {
        var exitCode = Run("--once");

        Assert.Equal(PocRunner.ExitOk, exitCode);
        Assert.True(_stdout.Contains("Initial read: 0 entries, 0 active."));
        Assert.True(_stdout.Contains("Active Camera: none"));
        Assert.True(_stdout.Contains("Active Microphone: none"));
    }

    [Fact]
    public void Given_LogArgument_When_Run_Then_WritesTheOutputToTheFile()
    {
        var logPath = Path.Combine(Path.GetTempPath(), $"pocdetection-{Guid.NewGuid():N}.log");
        try
        {
            Run("--once", "--log", logPath);

            Assert.Contains(File.ReadAllLines(logPath), line => line.Contains("Initial read: 0 entries, 0 active."));
        }
        finally
        {
            File.Delete(logPath);
        }
    }

    [Fact]
    public async Task Given_WatchMode_When_AppStartsUsingCamera_Then_PrintsTheChangeUntilCancelled()
    {
        _registry.CreateKey(TestRegistry.CapabilityPath("webcam"));
        var run = Task.Run(() => Run("--poll", "0.1"));

        Assert.True(_stdout.WaitFor(@"Watching HKCU\webcam"));
        _registry.SetTimes(TestRegistry.PackagedPath("webcam", CameraPackage), TestRegistry.FileTimeAgo(TimeSpan.Zero), 0);
        Assert.True(_stdout.WaitFor($"+ Camera     {CameraPackage}"));
        _cancel.Set();

        Assert.Equal(PocRunner.ExitOk, await run.WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.True(_stdout.Contains("Change detected by"));
        Assert.True(_stdout.Contains($"Active Camera: {CameraPackage}"));
        Assert.True(_stdout.Contains("PocDetection stopped."));
    }

    [Fact]
    public void Given_EquivalentReads_When_Report_Then_PrintsNothing()
    {
        var writer = new LineWriter();
        using var output = new Output(writer, useColors: false, logPath: null);

        PocRunner.Report(output, @"HKCU\webcam", 3, [Camera(Before, 0)], [Camera(Before, 0)], ObservedUtc);

        Assert.Empty(writer.Lines);
    }

    [Fact]
    public void Given_ChangeFoundByNotification_When_Report_Then_NamesTheKey()
    {
        var writer = new LineWriter();
        using var output = new Output(writer, useColors: false, logPath: null);

        PocRunner.Report(output, @"HKCU\webcam", 3, [], [Camera(Before, 0)], ObservedUtc);

        Assert.True(writer.Contains(@"Change detected by notification on HKCU\webcam, read in 3 ms"));
        Assert.True(writer.Contains($"+ Camera     {CameraPackage} [HKCU, packaged] start="));
        Assert.True(writer.Contains("latency=80 ms"));
        Assert.True(writer.Contains($"Active Camera: {CameraPackage}"));
    }

    [Fact]
    public void Given_ChangeFoundByPoll_When_Report_Then_FlagsTheMissedNotification()
    {
        var writer = new LineWriter();
        using var output = new Output(writer, useColors: false, logPath: null);

        PocRunner.Report(output, ConsentStoreWatcher.PollTrigger, 4, [], [Camera(Before, 0)], ObservedUtc);

        Assert.True(writer.Contains("Change detected by POLL (notification missed?), read in 4 ms"));
    }

    [Fact]
    public void Given_EveryKindOfChange_When_Report_Then_PrintsEachWithItsSymbol()
    {
        var writer = new LineWriter();
        using var output = new Output(writer, useColors: false, logPath: null);
        var other = new UsageEntry(DeviceKind.Camera, "HKCU", "Other.App", IsPackaged: true, Earlier, 0);
        var brief = new UsageEntry(DeviceKind.Camera, "HKCU", "Brief.App", IsPackaged: true, Earlier, Before);
        var removed = new UsageEntry(DeviceKind.Camera, "HKCU", "Removed.App", IsPackaged: true, Earlier, 0);

        PocRunner.Report(
            output,
            @"HKCU\webcam",
            1,
            [Camera(Earlier, 0), Microphone(Earlier, 0), other, removed],
            [Camera(Before, 0), Microphone(Earlier, Before), other, brief],
            ObservedUtc);

        Assert.True(writer.Contains($"~ Camera     {CameraPackage} [HKCU, packaged] start="));
        Assert.True(writer.Contains("(stopped and started again)"));
        Assert.True(writer.Contains($"- Microphone recorder.exe [HKLM, Win32: {RecorderPath}] stop="));
        Assert.True(writer.Contains("! Camera     Brief.App [HKCU, packaged] start="));
        Assert.True(writer.Contains("(started and stopped between two reads)"));
        Assert.True(writer.Contains("x Camera     Removed.App [HKCU, packaged] entry removed from the registry"));
        Assert.False(writer.Contains("Other.App [HKCU"));
        Assert.True(writer.Contains("Active Microphone: none"));
    }
}
