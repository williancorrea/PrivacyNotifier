using CamMicIndicator.Core.Detection.Camera;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Detection.Camera;

public class CameraSensorProviderTests
{
    private const int OwnPid = 999;
    private static readonly TimeSpan LivenessInterval = TimeSpan.FromSeconds(3);
    private const string CamPath = "C:\\Apps\\Cam.exe";
    private const string OtherPath = "C:\\Apps\\Other.exe";

    private static readonly DateTimeOffset Start = new(2026, 3, 4, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeCameraActivitySource _source = new();
    private readonly FakeProcessInspector _inspector = new();
    private readonly FakeAppInfoResolver _appInfo = new();
    private readonly RecordingDebugLog _log = new();
    private readonly ManualTimeProvider _time = new(Start);
    private readonly List<IReadOnlyList<DeviceUsage>> _events = [];

    private CameraSensorProvider Create(IDebugLog? log = null)
    {
        var provider = new CameraSensorProvider(_source, _inspector, _appInfo, log ?? _log, _time, OwnPid, LivenessInterval);
        provider.UsageChanged += (_, e) => _events.Add(e.Active);
        return provider;
    }

    private static CameraReport Camera(string name, params CameraProcess[] processes) => new(name, processes);

    private static CameraProcess Streaming(int pid) => new(pid, true);

    private static CameraProcess Holding(int pid) => new(pid, false);

    private static string Joined(IEnumerable<string> messages) => string.Join("\n", messages);

    [Fact]
    public void Given_NullSource_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new CameraSensorProvider(null!, _inspector, _appInfo, _log, _time, OwnPid, LivenessInterval));
    }

    [Fact]
    public void Given_NullInspector_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new CameraSensorProvider(_source, null!, _appInfo, _log, _time, OwnPid, LivenessInterval));
    }

    [Fact]
    public void Given_NullAppInfo_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new CameraSensorProvider(_source, _inspector, null!, _log, _time, OwnPid, LivenessInterval));
    }

    [Fact]
    public void Given_NullLog_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new CameraSensorProvider(_source, _inspector, _appInfo, null!, _time, OwnPid, LivenessInterval));
    }

    [Fact]
    public void Given_NullTimeProvider_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new CameraSensorProvider(_source, _inspector, _appInfo, _log, null!, OwnPid, LivenessInterval));
    }

    [Fact]
    public void Given_NewProvider_When_Inspected_Then_IsAvailableAndEmpty()
    {
        using var provider = Create();

        Assert.True(provider.IsAvailable);
        Assert.Empty(provider.GetActive());
        Assert.Equal(0, _source.StartCount);
    }

    [Fact]
    public void Given_StreamingProcess_When_Reported_Then_RaisesOneCameraUsage()
    {
        _inspector.SetRunning(10, CamPath);
        _appInfo.SetName("c:\\apps\\cam.exe", "Camera App");
        using var provider = Create();
        provider.Start();

        _source.Report(Camera("Cam 1", Streaming(10)));

        var usage = Assert.Single(provider.GetActive());
        Assert.Equal(DeviceKind.Camera, usage.Kind);
        Assert.Equal(CameraSensorProvider.SourceName, usage.Source);
        Assert.Equal("MediaFoundation", usage.Source);
        Assert.Equal(10, usage.ProcessId);
        Assert.Equal("c:\\apps\\cam.exe", usage.AppId);
        Assert.Equal("Camera App", usage.DisplayName);
        Assert.Equal([("c:\\apps\\cam.exe", null)], _appInfo.Calls);
        Assert.Equal(Start.UtcDateTime, usage.SinceUtc);
        Assert.Same(provider.GetActive(), Assert.Single(_events));
    }

    [Fact]
    public void Given_NonStreamingProcessOnly_When_Reported_Then_NoUsageAndNoEvent()
    {
        _inspector.SetRunning(10, CamPath);
        using var provider = Create();
        provider.Start();

        _source.Report(Camera("Cam 1", Holding(10)));

        Assert.Empty(provider.GetActive());
        Assert.Empty(_events);
        Assert.Equal(0, _inspector.InspectCount);
    }

    [Fact]
    public void Given_ActiveUsage_When_EmptyReport_Then_ClearsAndRaisesEmptyEvent()
    {
        _inspector.SetRunning(10, CamPath);
        using var provider = Create();
        provider.Start();
        _source.Report(Camera("Cam 1", Streaming(10)));

        _source.Report();

        Assert.Empty(provider.GetActive());
        Assert.Equal(2, _events.Count);
        Assert.Empty(_events[1]);
    }

    [Fact]
    public void Given_IdenticalReports_When_ReportedTwice_Then_RaisesOnlyOneEvent()
    {
        _inspector.SetRunning(10, CamPath);
        using var provider = Create();
        provider.Start();

        _source.Report(Camera("Cam 1", Streaming(10)));
        _source.Report(Camera("Cam 1", Streaming(10)));

        Assert.Single(_events);
    }

    [Fact]
    public void Given_TwoCamerasWithDifferentProcesses_When_Reported_Then_ListsAll()
    {
        _inspector.SetRunning(10, CamPath);
        _inspector.SetRunning(20, OtherPath);
        using var provider = Create();
        provider.Start();

        _source.Report(Camera("Cam 1", Streaming(10)), Camera("Cam 2", Streaming(20)));

        Assert.Equal([10, 20], provider.GetActive().Select(u => u.ProcessId).Order().Select(p => p ?? -1));
        Assert.Single(_events);
        Assert.Equal(provider.GetActive(), _events[0]);
    }

    [Fact]
    public void Given_OwnProcessStreaming_When_Reported_Then_IsIgnored()
    {
        _inspector.SetRunning(OwnPid, CamPath);
        using var provider = Create();
        provider.Start();

        _source.Report(Camera("Cam 1", Streaming(OwnPid)));

        Assert.Empty(provider.GetActive());
        Assert.Empty(_events);
        Assert.Equal(0, _inspector.InspectCount);
    }

    [Fact]
    public void Given_InspectorThrowsForOneProcess_When_Reported_Then_IgnoresItAndKeepsOthers()
    {
        _inspector.SetThrowing(10);
        _inspector.SetRunning(20, OtherPath);
        using var provider = Create();
        provider.Start();

        _source.Report(Camera("Cam 1", Streaming(10), Streaming(20)));

        var usage = Assert.Single(provider.GetActive());
        Assert.Equal(20, usage.ProcessId);
        var exception = Assert.Single(_log.Exceptions);
        Assert.IsType<InvalidOperationException>(exception);
        Assert.Contains("failed to inspect pid 10", Joined(_log.Messages));
    }

    [Fact]
    public void Given_StartThrows_When_Started_Then_IsUnavailableAndLogged()
    {
        var failure = new InvalidOperationException("No Media Foundation.");
        _source.ThrowOnStart = failure;
        using var provider = Create();

        provider.Start();

        Assert.False(provider.IsAvailable);
        Assert.Contains(failure, _log.Exceptions);
        Assert.Contains("not available", Joined(_log.Messages));
        Assert.Empty(provider.GetActive());
    }

    [Fact]
    public void Given_FailedStart_When_StartedAgainSuccessfully_Then_IsAvailableAgain()
    {
        _source.ThrowOnStart = new InvalidOperationException("No Media Foundation.");
        using var provider = Create();
        provider.Start();
        _source.ThrowOnStart = null;

        provider.Start();

        Assert.True(provider.IsAvailable);
        Assert.Equal(2, _source.StartCount);
    }

    [Fact]
    public void Given_StartedProvider_When_StartedAgain_Then_StartsSourceOnce()
    {
        using var provider = Create();

        provider.Start();
        provider.Start();

        Assert.Equal(1, _source.StartCount);
    }

    [Fact]
    public void Given_DisposedProvider_When_Started_Then_ThrowsObjectDisposedException()
    {
        var provider = Create();
        provider.Dispose();

        Assert.Throws<ObjectDisposedException>(provider.Start);
    }

    [Fact]
    public void Given_InitialReportDuringStart_When_Started_Then_PublishesUsageInProgress()
    {
        _inspector.SetRunning(10, CamPath);
        _source.InitialReports = [Camera("Cam 1", Streaming(10))];
        using var provider = Create();

        provider.Start();

        Assert.Equal(10, Assert.Single(provider.GetActive()).ProcessId);
        Assert.Single(_events);
    }

    [Fact]
    public void Given_StartFailsAfterInitialReport_When_Started_Then_ClearsUsages()
    {
        _inspector.SetRunning(10, CamPath);
        _source.InitialReports = [Camera("Cam 1", Streaming(10))];
        _source.ThrowOnStart = new InvalidOperationException("Start failed.");
        using var provider = Create();

        provider.Start();

        Assert.False(provider.IsAvailable);
        Assert.Empty(provider.GetActive());
        Assert.Equal(2, _events.Count);
        Assert.Empty(_events[1]);
    }

    [Fact]
    public void Given_NotStarted_When_Stopped_Then_DoesNothing()
    {
        using var provider = Create();

        provider.Stop();

        Assert.Equal(0, _source.StopCount);
        Assert.Empty(_events);
    }

    [Fact]
    public void Given_ActiveUsage_When_Stopped_Then_RaisesEmptyEventAndClears()
    {
        _inspector.SetRunning(10, CamPath);
        using var provider = Create();
        provider.Start();
        _source.Report(Camera("Cam 1", Streaming(10)));

        provider.Stop();

        Assert.Equal(1, _source.StopCount);
        Assert.Empty(provider.GetActive());
        Assert.Equal(2, _events.Count);
        Assert.Empty(_events[1]);
    }

    [Fact]
    public void Given_NoUsages_When_Stopped_Then_DoesNotRaiseEvent()
    {
        using var provider = Create();
        provider.Start();

        provider.Stop();

        Assert.Equal(1, _source.StopCount);
        Assert.Empty(_events);
        Assert.Empty(provider.GetActive());
    }

    [Fact]
    public void Given_SourceStopThrows_When_Stopped_Then_LogsSwallowsAndClearsUsages()
    {
        var failure = new InvalidOperationException("Stop failed.");
        _inspector.SetRunning(10, CamPath);
        _source.ThrowOnStop = failure;
        using var provider = Create();
        provider.Start();
        _source.Report(Camera("Cam 1", Streaming(10)));

        provider.Stop();

        Assert.Contains(failure, _log.Exceptions);
        Assert.Empty(provider.GetActive());
        Assert.Empty(_events[^1]);
    }

    [Fact]
    public void Given_StoppedProvider_When_LateReportArrives_Then_ItIsDropped()
    {
        _inspector.SetRunning(10, CamPath);
        using var provider = Create();
        provider.Start();
        provider.Stop();

        _source.Report(Camera("Cam 1", Streaming(10)));

        Assert.Empty(provider.GetActive());
        Assert.Empty(_events);
    }

    [Fact]
    public void Given_StoppedProvider_When_StartedAgain_Then_NextReportRaisesEventAgain()
    {
        _inspector.SetRunning(10, CamPath);
        using var provider = Create();
        provider.Start();
        _source.Report(Camera("Cam 1", Streaming(10)));
        provider.Stop();

        provider.Start();
        _source.Report(Camera("Cam 1", Streaming(10)));

        Assert.Equal(2, _source.StartCount);
        Assert.Equal(10, Assert.Single(provider.GetActive()).ProcessId);
        Assert.Equal(3, _events.Count);
    }

    [Fact]
    public void Given_StartedProvider_When_Disposed_Then_StopsAndDisposesSourceOnce()
    {
        var provider = Create();
        provider.Start();

        provider.Dispose();
        provider.Dispose();

        Assert.Equal(1, _source.StopCount);
        Assert.Equal(1, _source.DisposeCount);
    }

    [Fact]
    public void Given_HandlerThrowsOnEmptyList_When_Disposed_Then_SourceIsStillDisposed()
    {
        var failure = new InvalidOperationException("Handler failed.");
        _inspector.SetRunning(10, CamPath);
        var provider = Create();
        provider.UsageChanged += (_, e) =>
        {
            if (e.Active.Count == 0)
            {
                throw failure;
            }
        };
        provider.Start();
        _source.Report(Camera("Cam 1", Streaming(10)));

        var thrown = Assert.Throws<InvalidOperationException>(provider.Dispose);

        Assert.Same(failure, thrown);
        Assert.Equal(1, _source.StopCount);
        Assert.Equal(1, _source.DisposeCount);
        Assert.Empty(provider.GetActive());
    }

    [Fact]
    public void Given_NotStartedProvider_When_Disposed_Then_DisposesSourceWithoutStopping()
    {
        var provider = Create();

        provider.Dispose();

        Assert.Equal(0, _source.StopCount);
        Assert.Equal(1, _source.DisposeCount);
    }

    [Fact]
    public void Given_SameProcessOnTwoCameras_When_Reported_Then_CountsOnce()
    {
        _inspector.SetRunning(10, CamPath);
        using var provider = Create();
        provider.Start();

        _source.Report(Camera("Cam 1", Streaming(10)), Camera("Cam 2", Streaming(10)));

        Assert.Single(provider.GetActive());
        Assert.Equal(1, _inspector.InspectCount);
    }

    [Fact]
    public void Given_SameProcessNotStreamingThenStreaming_When_Reported_Then_IsCounted()
    {
        _inspector.SetRunning(10, CamPath);
        using var provider = Create();
        provider.Start();

        _source.Report(Camera("Cam 1", Holding(10)), Camera("Cam 2", Streaming(10)));

        Assert.Equal(10, Assert.Single(provider.GetActive()).ProcessId);
    }

    [Fact]
    public void Given_ProcessNotRunning_When_Reported_Then_IgnoredAndLogged()
    {
        using var provider = Create();
        provider.Start();

        _source.Report(Camera("Cam 1", Streaming(10)));

        Assert.Empty(provider.GetActive());
        Assert.Contains("pid 10 is streaming but no longer running", Joined(_log.Messages));
    }

    [Fact]
    public void Given_AccessDeniedProcess_When_Reported_Then_KeepsUsageWithPidIdentity()
    {
        _inspector.SetAccessDenied(10);
        _appInfo.SetName("pid:10", "Resolved protected");
        using var provider = Create();
        provider.Start();

        _source.Report(Camera("Cam 1", Streaming(10)));

        var usage = Assert.Single(provider.GetActive());
        Assert.Equal("pid:10", usage.AppId);
        Assert.Equal("Resolved protected", usage.DisplayName);
    }

    [Fact]
    public void Given_OngoingUsage_When_TimeAdvancesAndReportRepeats_Then_KeepsSinceUtc()
    {
        _inspector.SetRunning(10, CamPath);
        _inspector.SetRunning(20, OtherPath);
        using var provider = Create();
        provider.Start();
        _source.Report(Camera("Cam 1", Streaming(10)));
        _time.Advance(TimeSpan.FromMinutes(5));

        _source.Report(Camera("Cam 1", Streaming(10)), Camera("Cam 2", Streaming(20)));

        var active = provider.GetActive();
        Assert.Equal(Start.UtcDateTime, active.Single(u => u.ProcessId == 10).SinceUtc);
        Assert.Equal(Start.UtcDateTime.AddMinutes(5), active.Single(u => u.ProcessId == 20).SinceUtc);
    }

    [Fact]
    public void Given_HandlerThrows_When_ReportDelivered_Then_ExceptionIsLoggedAndDoesNotEscape()
    {
        var failure = new InvalidOperationException("Handler failed.");
        _inspector.SetRunning(10, CamPath);
        using var provider = Create();
        var thrown = false;
        provider.UsageChanged += (_, _) =>
        {
            if (!thrown)
            {
                thrown = true;
                throw failure;
            }
        };
        provider.Start();

        _source.Report(Camera("Cam 1", Streaming(10)));

        Assert.Contains(failure, _log.Exceptions);
        Assert.Contains("Failed to handle a camera activity report", Joined(_log.Messages));
    }

    [Fact]
    public void Given_DisabledLog_When_ReportsDelivered_Then_ProviderStillWorks()
    {
        _inspector.SetRunning(10, CamPath);
        using var provider = Create(NullDebugLog.Instance);
        provider.Start();

        _source.Report(Camera("Cam 1", Streaming(10)));
        _source.Report();

        Assert.Empty(provider.GetActive());
        Assert.Equal(2, _events.Count);
    }

    [Fact]
    public void Given_EmptyReportList_When_Reported_Then_LogsNoCameraActivity()
    {
        using var provider = Create();
        provider.Start();

        _source.Report();

        Assert.Contains("Camera report: no camera activity.", _log.Messages);
    }

    [Fact]
    public void Given_CameraWithoutProcesses_When_Reported_Then_LogsNoProcess()
    {
        using var provider = Create();
        provider.Start();

        _source.Report(Camera("Cam 1"));

        Assert.Contains("Camera report: 'Cam 1': no process.", _log.Messages);
    }

    [Fact]
    public void Given_CameraWithProcesses_When_Reported_Then_LogsProcessesAndUsageChange()
    {
        _inspector.SetRunning(10, CamPath);
        _appInfo.SetName("c:\\apps\\cam.exe", "Cam.exe");
        using var provider = Create();
        provider.Start();

        _source.Report(Camera("Cam 1", Streaming(10), Holding(11)));

        var log = Joined(_log.Messages);
        Assert.Contains("Camera report: 'Cam 1': pid 10 streaming=True, pid 11 streaming=False.", log);
        Assert.Contains("Camera usages changed (1 active); Cam.exe (pid 10, since 10:00:00.000 UTC) [c:\\apps\\cam.exe].", log);
    }

    [Fact]
    public void Given_NoSubscribers_When_UsageChanges_Then_UpdatesActiveWithoutThrowing()
    {
        _inspector.SetRunning(10, CamPath);
        using var provider = new CameraSensorProvider(_source, _inspector, _appInfo, _log, _time, OwnPid, LivenessInterval);
        provider.Start();

        _source.Report(Camera("Cam 1", Streaming(10)));

        Assert.Single(provider.GetActive());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_NonPositiveLivenessInterval_When_Constructed_Then_ThrowsArgumentOutOfRangeException(int seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CameraSensorProvider(_source, _inspector, _appInfo, _log, _time, OwnPid, TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void Given_DefaultLivenessInterval_When_Read_Then_IsThreeSeconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(3), CameraSensorProvider.DefaultLivenessInterval);
    }

    [Fact]
    public void Given_StartedProvider_When_Inspected_Then_LivenessTimerIsCreated()
    {
        using var provider = Create();

        Assert.Equal(0, _time.ActiveTimerCount);
        provider.Start();

        Assert.Equal(1, _time.ActiveTimerCount);
    }

    [Fact]
    public void Given_SourceFailsToStart_When_Started_Then_NoLivenessTimerIsCreated()
    {
        _source.ThrowOnStart = new InvalidOperationException("Start failed.");
        using var provider = Create();

        provider.Start();

        Assert.Equal(0, _time.ActiveTimerCount);
    }

    [Fact]
    public void Given_HandlerStopsDuringFirstReport_When_Started_Then_NoLivenessTimerIsLeft()
    {
        _inspector.SetRunning(10, CamPath);
        _source.InitialReports = [Camera("Cam 1", Streaming(10))];
        using var provider = Create();
        provider.UsageChanged += (_, e) =>
        {
            if (e.Active.Count > 0)
            {
                provider.Stop();
            }
        };

        provider.Start();

        Assert.Equal(0, _time.ActiveTimerCount);
        Assert.Equal(1, _source.StopCount);
        Assert.Empty(provider.GetActive());
        Assert.Equal(2, _events.Count);
        Assert.Empty(_events[1]);
    }

    [Fact]
    public void Given_NoActiveUsages_When_LivenessIntervalElapses_Then_NothingIsChecked()
    {
        using var provider = Create();
        provider.Start();

        _time.Advance(LivenessInterval);

        Assert.Empty(_inspector.IsRunningCalls);
        Assert.Empty(_events);
    }

    [Fact]
    public void Given_ProcessStillRunning_When_LivenessIntervalElapses_Then_KeepsUsageWithoutEvent()
    {
        _inspector.SetRunning(10, CamPath);
        using var provider = Create();
        provider.Start();
        _source.Report(Camera("Cam 1", Streaming(10)));

        _time.Advance(LivenessInterval);

        Assert.Single(provider.GetActive());
        Assert.Single(_events);
        Assert.Single(_inspector.IsRunningCalls);
    }

    [Fact]
    public void Given_ProcessEnded_When_LivenessIntervalElapses_Then_RemovesUsageAndRaisesOneEvent()
    {
        _inspector.SetRunning(10, CamPath);
        _inspector.SetRunning(11, OtherPath);
        using var provider = Create();
        provider.Start();
        _source.Report(Camera("Cam 1", Streaming(10), Streaming(11)));
        _events.Clear();
        _inspector.Remove(10);

        _time.Advance(LivenessInterval);

        Assert.Equal(11, Assert.Single(provider.GetActive()).ProcessId);
        var raised = Assert.Single(_events);
        Assert.Equal(11, Assert.Single(raised).ProcessId);
        Assert.Contains("Camera: pid 10 is no longer running; usage removed [c:\\apps\\cam.exe].", _log.Messages);
    }

    [Fact]
    public void Given_HandlerThrowsDuringCheck_When_LivenessIntervalElapses_Then_ExceptionIsLogged()
    {
        var failure = new InvalidOperationException("Handler failed.");
        _inspector.SetRunning(10, CamPath);
        using var provider = Create();
        provider.Start();
        _source.Report(Camera("Cam 1", Streaming(10)));
        provider.UsageChanged += (_, _) => throw failure;
        _inspector.Remove(10);

        _time.Advance(LivenessInterval);

        Assert.Contains("Failed to check the processes using the camera.", _log.Messages);
        Assert.Contains(failure, _log.Exceptions);
    }

    [Fact]
    public void Given_StoppedProvider_When_LivenessIntervalElapses_Then_NothingIsChecked()
    {
        _inspector.SetRunning(10, CamPath);
        using var provider = Create();
        provider.Start();
        _source.Report(Camera("Cam 1", Streaming(10)));
        provider.Stop();
        _events.Clear();

        _time.Advance(LivenessInterval * 3);

        Assert.Equal(0, _time.ActiveTimerCount);
        Assert.Empty(_inspector.IsRunningCalls);
        Assert.Empty(_events);
    }

    [Fact]
    public void Given_DisposedProvider_When_LivenessIntervalElapses_Then_TimerIsGone()
    {
        var provider = Create();
        provider.Start();

        provider.Dispose();

        Assert.Equal(0, _time.ActiveTimerCount);
    }

    [Fact]
    public void Given_CheckInFlightWhenStopped_When_CheckRuns_Then_ItIsDropped()
    {
        var time = new CapturingTimeProvider(Start);
        _inspector.SetRunning(10, CamPath);
        using var provider = new CameraSensorProvider(_source, _inspector, _appInfo, _log, time, OwnPid, LivenessInterval);
        provider.Start();
        _source.Report(Camera("Cam 1", Streaming(10)));
        provider.Stop();

        time.FireLast();

        Assert.Empty(_inspector.IsRunningCalls);
        Assert.Empty(provider.GetActive());
    }

    /// <summary>Time provider that keeps the last timer callback, so a test can run it after the timer was disposed.</summary>
    private sealed class CapturingTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private TimerCallback? _callback;
        private object? _state;

        public override DateTimeOffset GetUtcNow() => utcNow;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            _callback = callback;
            _state = state;
            return new NoopTimer();
        }

        public void FireLast() => (_callback ?? throw new InvalidOperationException("No timer was created.")).Invoke(_state);

        private sealed class NoopTimer : ITimer
        {
            public bool Change(TimeSpan dueTime, TimeSpan period) => true;

            public void Dispose()
            {
            }

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
