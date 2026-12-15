using CamMicIndicator.Core.Detection.Microphone;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Threading;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Detection.Microphone;

public class AudioSessionProviderTests
{
    private const int OwnPid = 999;
    private const string AppPath = "C:\\Apps\\Rec.exe";
    private const string OtherPath = "C:\\Apps\\Other.exe";

    private static readonly DateTimeOffset Start = new(2026, 3, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(3);

    private readonly FakeAudioSessionSource _source = new();
    private readonly FakeProcessInspector _inspector = new();
    private readonly FakeAppInfoResolver _appInfo = new();
    private readonly RecordingDebugLog _log = new();
    private readonly ManualTimeProvider _time = new(Start);
    private readonly List<IReadOnlyList<DeviceUsage>> _events = [];
    private readonly List<ManualWorkerThread> _workers = [];
    private Exception? _workerInvokeFailure;

    private ManualWorkerThread Worker => _workers[^1];

    private AudioSessionProvider Create(IDebugLog? log = null)
    {
        var provider = new AudioSessionProvider(_source, _inspector, _appInfo, log ?? _log, _time, OwnPid, Interval, CreateWorker);
        provider.UsageChanged += (_, e) => _events.Add(e.Active);
        return provider;
    }

    private IWorkerThread CreateWorker()
    {
        var worker = new ManualWorkerThread { InvokeFailure = _workerInvokeFailure };
        _workers.Add(worker);
        return worker;
    }

    private static AudioSessionInfo Capture(
        int pid,
        AudioSessionStatus state = AudioSessionStatus.Active,
        bool systemSounds = false,
        string endpoint = "Mic 1") => new(endpoint, pid, state, systemSounds);

    private static string Joined(IEnumerable<string> messages) => string.Join("\n", messages);

    [Fact]
    public void Given_NullSource_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new AudioSessionProvider(null!, _inspector, _appInfo, _log, _time, OwnPid, Interval, CreateWorker));
    }

    [Fact]
    public void Given_NullInspector_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new AudioSessionProvider(_source, null!, _appInfo, _log, _time, OwnPid, Interval, CreateWorker));
    }

    [Fact]
    public void Given_NullAppInfo_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new AudioSessionProvider(_source, _inspector, null!, _log, _time, OwnPid, Interval, CreateWorker));
    }

    [Fact]
    public void Given_NullLog_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new AudioSessionProvider(_source, _inspector, _appInfo, null!, _time, OwnPid, Interval, CreateWorker));
    }

    [Fact]
    public void Given_NullTimeProvider_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new AudioSessionProvider(_source, _inspector, _appInfo, _log, null!, OwnPid, Interval, CreateWorker));
    }

    [Fact]
    public void Given_NullWorkerFactory_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new AudioSessionProvider(_source, _inspector, _appInfo, _log, _time, OwnPid, Interval, null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_NonPositiveSafetyInterval_When_Constructed_Then_ThrowsArgumentOutOfRangeException(int seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new AudioSessionProvider(_source, _inspector, _appInfo, _log, _time, OwnPid, TimeSpan.FromSeconds(seconds), CreateWorker));
    }

    [Fact]
    public void Given_NewProvider_When_Inspected_Then_IsAvailableAndEmptyAndNothingStarted()
    {
        using var provider = Create();

        Assert.True(provider.IsAvailable);
        Assert.Empty(provider.GetActive());
        Assert.Equal(0, _source.StartCount);
        Assert.Empty(_workers);
    }

    [Fact]
    public void Given_PublicConstants_When_Read_Then_HaveExpectedValues()
    {
        Assert.Equal(TimeSpan.FromSeconds(3), AudioSessionProvider.DefaultSafetyInterval);
        Assert.Equal("WASAPI", AudioSessionProvider.SourceName);
    }

    [Fact]
    public void Given_OneActiveSession_When_Started_Then_ReportsOneUsageWithPid()
    {
        _inspector.SetRunning(10, AppPath);
        _appInfo.SetName("c:\\apps\\rec.exe", "Recorder");
        _source.Sessions = [Capture(10)];
        using var provider = Create();

        provider.Start();

        var usage = Assert.Single(provider.GetActive());
        Assert.Equal(DeviceKind.Microphone, usage.Kind);
        Assert.Equal(10, usage.ProcessId);
        Assert.Equal("Recorder", usage.DisplayName);
        Assert.Equal([("c:\\apps\\rec.exe", null)], _appInfo.Calls);
        Assert.Equal("WASAPI", usage.Source);
        Assert.Equal(Start.UtcDateTime, usage.SinceUtc);
        Assert.Single(_events);
        Assert.True(provider.IsAvailable);
    }

    [Theory]
    [InlineData(AudioSessionStatus.Inactive)]
    [InlineData(AudioSessionStatus.Expired)]
    public void Given_NotActiveSession_When_Started_Then_ReportsNoUsage(AudioSessionStatus state)
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10, state)];
        using var provider = Create();

        provider.Start();

        Assert.Empty(provider.GetActive());
        Assert.Empty(_events);
    }

    [Fact]
    public void Given_ActiveSystemSoundsSession_When_Started_Then_ReportsNoUsage()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10, systemSounds: true)];
        using var provider = Create();

        provider.Start();

        Assert.Empty(provider.GetActive());
    }

    [Fact]
    public void Given_ActiveSessionOfOwnProcess_When_Started_Then_IsIgnored()
    {
        _inspector.SetRunning(OwnPid, AppPath);
        _source.Sessions = [Capture(OwnPid)];
        using var provider = Create();

        provider.Start();

        Assert.Empty(provider.GetActive());
        Assert.Empty(_events);
    }

    [Fact]
    public void Given_TwoAppsOnTwoEndpoints_When_Started_Then_ReportsBoth()
    {
        _inspector.SetRunning(10, AppPath);
        _inspector.SetRunning(11, OtherPath);
        _source.Sessions = [Capture(10, endpoint: "Mic 1"), Capture(11, endpoint: "Mic 2")];
        using var provider = Create();

        provider.Start();

        Assert.Equal([10, 11], provider.GetActive().Select(u => u.ProcessId!.Value).Order());
    }

    [Fact]
    public void Given_SameProcessOnTwoEndpoints_When_Started_Then_ReportsOneUsage()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10, endpoint: "Mic 1"), Capture(10, endpoint: "Mic 2")];
        using var provider = Create();

        provider.Start();

        Assert.Single(provider.GetActive());
    }

    [Fact]
    public void Given_NotificationWithoutChange_When_ReadRuns_Then_DoesNotRaiseUsageChanged()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10)];
        using var provider = Create();
        provider.Start();

        _source.Notify();
        Worker.RunPending();

        Assert.Equal(2, _source.ReadCount);
        Assert.Single(_events);
    }

    [Fact]
    public void Given_NewSessionAfterNotification_When_ReadRuns_Then_RaisesUsageChanged()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [];
        using var provider = Create();
        provider.Start();

        _source.Sessions = [Capture(10)];
        _source.Notify();
        Worker.RunPending();

        Assert.Equal(10, Assert.Single(provider.GetActive()).ProcessId);
        Assert.Single(_events);
    }

    [Fact]
    public void Given_SessionDisappearsWithoutNotification_When_SafetyTimerTicks_Then_UsageIsRemoved()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10)];
        using var provider = Create();
        provider.Start();
        _source.Sessions = [];

        _time.Advance(Interval - TimeSpan.FromMilliseconds(1));
        Assert.Equal(0, Worker.PendingCount);
        _time.Advance(TimeSpan.FromMilliseconds(1));
        Worker.RunPending();

        Assert.Empty(provider.GetActive());
        Assert.Equal(2, _events.Count);
        Assert.Empty(_events[1]);
    }

    [Fact]
    public void Given_ReadSessionsThrows_When_ReadRuns_Then_KeepsUsagesAndLogs()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10)];
        using var provider = Create();
        provider.Start();
        _source.ThrowOnRead = new InvalidOperationException("boom");

        _source.Notify();
        Worker.RunPending();

        Assert.Equal(10, Assert.Single(provider.GetActive()).ProcessId);
        Assert.Single(_events);
        Assert.Contains("Failed to read the audio sessions", Joined(_log.Messages));
        Assert.Contains(_log.Exceptions, e => e.Message == "boom");
    }

    [Fact]
    public void Given_ReadSessionsThrows_When_Started_Then_DoesNotThrowAndHasNoUsages()
    {
        _source.ThrowOnRead = new InvalidOperationException("boom");
        using var provider = Create();

        provider.Start();

        Assert.Empty(provider.GetActive());
        Assert.True(provider.IsAvailable);
    }

    [Fact]
    public void Given_InspectorThrowsForOnePid_When_Started_Then_OtherProcessesAreStillReported()
    {
        _inspector.SetThrowing(10);
        _inspector.SetRunning(11, OtherPath);
        _source.Sessions = [Capture(10), Capture(11)];
        using var provider = Create();

        provider.Start();

        Assert.Equal(11, Assert.Single(provider.GetActive()).ProcessId);
        Assert.Contains("failed to inspect pid 10", Joined(_log.Messages));
    }

    [Fact]
    public void Given_ProcessNoLongerRunning_When_Started_Then_IsIgnoredAndLogged()
    {
        _source.Sessions = [Capture(10)];
        using var provider = Create();

        provider.Start();

        Assert.Empty(provider.GetActive());
        Assert.Contains("is capturing audio but no longer running", Joined(_log.Messages));
    }

    [Fact]
    public void Given_SeveralNotifications_When_ReadRuns_Then_ReadsOnlyOnce()
    {
        using var provider = Create();
        provider.Start();
        var readsAfterStart = _source.ReadCount;

        _source.Notify();
        _source.Notify();
        _source.Notify();

        Assert.Equal(1, Worker.PendingCount);
        Worker.RunPending();
        Assert.Equal(readsAfterStart + 1, _source.ReadCount);

        _source.Notify();
        Assert.Equal(1, Worker.PendingCount);
    }

    [Fact]
    public void Given_NotificationDuringSourceStart_When_Started_Then_ReadsAgainOnWorker()
    {
        _source.NotifyDuringStart = true;
        using var provider = Create();

        provider.Start();
        Worker.RunPending();

        Assert.Equal(2, _source.ReadCount);
    }

    [Fact]
    public void Given_NotificationAfterStop_When_Raised_Then_IsIgnored()
    {
        using var provider = Create();
        provider.Start();
        var worker = Worker;
        provider.Stop();

        _source.Notify();

        Assert.Equal(0, worker.PendingCount);
        Assert.Equal(1, _source.ReadCount);
    }

    [Fact]
    public void Given_ReadQueuedBeforeStop_When_WorkerRunsIt_Then_DoesNotReadSessions()
    {
        using var provider = Create();
        provider.Start();
        var worker = Worker;
        _source.Notify();
        provider.Stop();

        worker.RunPending();

        Assert.Equal(1, _source.ReadCount);
    }

    [Fact]
    public void Given_StopCalledDuringRead_When_ReadFinishes_Then_DoesNotPublishTheReadSessions()
    {
        _inspector.SetRunning(10, AppPath);
        using var provider = Create();
        provider.Start();
        _source.Sessions = [Capture(10)];
        _source.OnRead = provider.Stop;

        _source.Notify();
        Worker.RunPending();

        Assert.Empty(provider.GetActive());
        Assert.Empty(_events);
        Assert.Equal(1, _source.StopCount);
    }

    [Fact]
    public void Given_SourceStartThrows_When_Started_Then_IsUnavailableLoggedAndWorkerDisposed()
    {
        _source.ThrowOnStart = new InvalidOperationException("no audio service");
        using var provider = Create();

        provider.Start();

        Assert.False(provider.IsAvailable);
        Assert.Empty(provider.GetActive());
        Assert.True(Worker.IsDisposed);
        Assert.Equal(0, _time.ActiveTimerCount);
        Assert.Equal(0, _source.ReadCount);
        Assert.Contains("not available", Joined(_log.Messages));
        Assert.Contains(_log.Exceptions, e => e.Message == "no audio service");
    }

    [Fact]
    public void Given_WorkerInvokeThrows_When_Started_Then_IsUnavailableAndWorkerDisposed()
    {
        _workerInvokeFailure = new InvalidOperationException("worker failed");
        using var provider = Create();

        provider.Start();

        Assert.False(provider.IsAvailable);
        Assert.True(Worker.IsDisposed);
        Assert.Equal(0, _source.StartCount);
    }

    [Fact]
    public void Given_WorkerFactoryThrows_When_Started_Then_IsUnavailableAndDoesNotThrow()
    {
        using var provider = new AudioSessionProvider(
            _source,
            _inspector,
            _appInfo,
            _log,
            _time,
            OwnPid,
            Interval,
            () => throw new InvalidOperationException("no thread"));

        provider.Start();

        Assert.False(provider.IsAvailable);
        Assert.Contains(_log.Exceptions, e => e.Message == "no thread");
    }

    [Fact]
    public void Given_FailedStart_When_StartedAgainAndSucceeds_Then_IsAvailableAndReads()
    {
        _inspector.SetRunning(10, AppPath);
        _source.ThrowOnStart = new InvalidOperationException("no audio service");
        using var provider = Create();
        provider.Start();
        Assert.False(provider.IsAvailable);

        _source.ThrowOnStart = null;
        _source.Sessions = [Capture(10)];
        provider.Start();

        Assert.True(provider.IsAvailable);
        Assert.Equal(10, Assert.Single(provider.GetActive()).ProcessId);
        Assert.Equal(2, _workers.Count);
    }

    [Fact]
    public void Given_StartedProvider_When_StartedAgain_Then_IsNoOp()
    {
        using var provider = Create();
        provider.Start();

        provider.Start();

        Assert.Equal(1, _source.StartCount);
        Assert.Equal(1, _source.ReadCount);
        Assert.Single(_workers);
        Assert.Equal(1, _time.ActiveTimerCount);
    }

    [Fact]
    public void Given_NotStartedProvider_When_Stopped_Then_IsNoOp()
    {
        using var provider = Create();

        provider.Stop();

        Assert.Equal(0, _source.StopCount);
        Assert.Empty(_log.Messages);
    }

    [Fact]
    public void Given_StartedProvider_When_Stopped_Then_StopsEverythingAndKeepsSourceUndisposed()
    {
        using var provider = Create();
        provider.Start();

        provider.Stop();

        Assert.Equal(1, _source.StopCount);
        Assert.Equal(0, _source.DisposeCount);
        Assert.True(Worker.IsDisposed);
        Assert.Equal(0, _time.ActiveTimerCount);
        Assert.Contains("Audio session monitor stopped", Joined(_log.Messages));
    }

    [Fact]
    public void Given_ActiveUsage_When_Stopped_Then_PublishesEmptyListOnce()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10)];
        using var provider = Create();
        provider.Start();

        provider.Stop();
        provider.Stop();

        Assert.Empty(provider.GetActive());
        Assert.Equal(2, _events.Count);
        Assert.Empty(_events[1]);
    }

    [Fact]
    public void Given_NoUsage_When_Stopped_Then_RaisesNoEvent()
    {
        using var provider = Create();
        provider.Start();

        provider.Stop();

        Assert.Empty(_events);
    }

    [Fact]
    public void Given_StoppedProvider_When_StartedAgain_Then_ReadsAgain()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10)];
        using var provider = Create();
        provider.Start();
        provider.Stop();

        provider.Start();

        Assert.Equal(10, Assert.Single(provider.GetActive()).ProcessId);
        Assert.Equal(2, _source.StartCount);
        Assert.Equal(1, _time.ActiveTimerCount);
    }

    [Fact]
    public void Given_SourceStopThrows_When_Stopped_Then_LogsAndStillDisposesWorkerAndClearsUsages()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10)];
        _source.ThrowOnStop = new InvalidOperationException("stop failed");
        using var provider = Create();
        provider.Start();

        provider.Stop();

        Assert.Contains("Failed to stop the audio session monitor", Joined(_log.Messages));
        Assert.Contains(_log.Exceptions, e => e.Message == "stop failed");
        Assert.True(Worker.IsDisposed);
        Assert.Empty(provider.GetActive());
    }

    [Fact]
    public void Given_StartedProvider_When_Disposed_Then_StopsAndDisposesSource()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10)];
        var provider = Create();
        provider.Start();

        provider.Dispose();

        Assert.Equal(1, _source.StopCount);
        Assert.Equal(1, _source.DisposeCount);
        Assert.True(Worker.IsDisposed);
        Assert.Empty(provider.GetActive());
        Assert.Empty(_events[^1]);
    }

    [Fact]
    public void Given_DisposedProvider_When_DisposedAgain_Then_DisposesSourceOnce()
    {
        var provider = Create();
        provider.Start();
        provider.Dispose();

        provider.Dispose();

        Assert.Equal(1, _source.DisposeCount);
    }

    [Fact]
    public void Given_NeverStartedProvider_When_Disposed_Then_DisposesSourceWithoutStopping()
    {
        var provider = Create();

        provider.Dispose();

        Assert.Equal(0, _source.StopCount);
        Assert.Equal(1, _source.DisposeCount);
    }

    [Fact]
    public void Given_DisposedProvider_When_Started_Then_ThrowsObjectDisposedException()
    {
        var provider = Create();
        provider.Dispose();

        Assert.Throws<ObjectDisposedException>(provider.Start);
    }

    [Fact]
    public void Given_HandlerThrowsOnStop_When_Disposed_Then_StillDisposesSource()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10)];
        var provider = Create();
        provider.UsageChanged += (_, e) =>
        {
            if (e.Active.Count == 0)
            {
                throw new InvalidOperationException("handler failed");
            }
        };
        provider.Start();

        Assert.Throws<InvalidOperationException>(provider.Dispose);

        Assert.Equal(1, _source.DisposeCount);
    }

    [Fact]
    public void Given_HandlerThrows_When_Started_Then_DoesNotThrowAndLogs()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10)];
        using var provider = Create();
        provider.UsageChanged += (_, e) =>
        {
            if (e.Active.Count > 0)
            {
                throw new InvalidOperationException("handler failed");
            }
        };

        provider.Start();

        Assert.Contains("Failed to handle the audio sessions", Joined(_log.Messages));
        Assert.True(provider.IsAvailable);
    }

    [Fact]
    public void Given_ContinuousUsage_When_OtherProcessJoins_Then_KeepsSinceUtcOfExistingUsage()
    {
        _inspector.SetRunning(10, AppPath);
        _inspector.SetRunning(11, OtherPath);
        _source.Sessions = [Capture(10)];
        using var provider = Create();
        provider.Start();

        _time.Advance(TimeSpan.FromSeconds(10));
        _source.Sessions = [Capture(10), Capture(11)];
        Worker.RunPending();

        var usages = provider.GetActive().OrderBy(u => u.ProcessId).ToList();
        Assert.Equal(Start.UtcDateTime, usages[0].SinceUtc);
        Assert.Equal(Start.UtcDateTime.AddSeconds(10), usages[1].SinceUtc);
    }

    [Fact]
    public void Given_EnabledLog_When_SessionsChange_Then_LogsSessionsOnlyWhenTheyDiffer()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10), Capture(20, AudioSessionStatus.Inactive), Capture(30, systemSounds: true)];
        using var provider = Create();
        provider.Start();

        _source.Notify();
        Worker.RunPending();
        _source.Sessions = [];
        _source.Notify();
        Worker.RunPending();

        var lines = _log.Messages.Where(m => m.StartsWith("Audio sessions:", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, lines.Count);
        Assert.Contains("'Mic 1': pid 10 Active", lines[0]);
        Assert.Contains("pid 20 Inactive", lines[0]);
        Assert.Contains("pid 30 Active (system sounds)", lines[0]);
        Assert.Equal("Audio sessions: none.", lines[1]);
        Assert.Contains("Microphone usages changed (1 active)", Joined(_log.Messages));
    }

    [Fact]
    public void Given_DisabledLog_When_SessionsChange_Then_StillPublishesUsages()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10)];
        using var provider = Create(NullDebugLog.Instance);

        provider.Start();

        Assert.Single(provider.GetActive());
        Assert.Empty(_log.Messages);
    }

    [Fact]
    public void Given_RealWorkerThread_When_StartedNotifiedAndStopped_Then_ReadsOnWorkerAndPublishesEvents()
    {
        _inspector.SetRunning(10, AppPath);
        var changed = new TaskCompletionSource<IReadOnlyList<DeviceUsage>>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var provider = new AudioSessionProvider(_source, _inspector, _appInfo, _log, _time, OwnPid, Interval);
        provider.UsageChanged += (_, e) => changed.TrySetResult(e.Active);
        provider.Start();
        Assert.False(changed.Task.IsCompleted);

        _source.Sessions = [Capture(10)];
        _source.Notify();

        var usages = Waiting.For(changed.Task);
        Assert.Equal(10, Assert.Single(usages).ProcessId);
        provider.Stop();
        Assert.Empty(provider.GetActive());
    }

    [Fact]
    public void Given_NoSubscribers_When_UsageChanges_Then_UpdatesActiveWithoutThrowing()
    {
        _inspector.SetRunning(10, AppPath);
        _source.Sessions = [Capture(10)];
        using var provider = new AudioSessionProvider(_source, _inspector, _appInfo, _log, _time, OwnPid, Interval, CreateWorker);

        provider.Start();

        Assert.Single(provider.GetActive());
    }

    [Fact]
    public void Given_StopCalledByTheFirstRead_When_Started_Then_DoesNotThrow()
    {
        // Calling Stop from inside the first read (a misuse the remarks forbid for handlers) must not break the provider.
        using var provider = Create();
        _source.OnRead = provider.Stop;

        provider.Start();

        Assert.Equal(1, _source.StopCount);
        Assert.Empty(provider.GetActive());
    }
}
