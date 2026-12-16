using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Aggregation;

public class UsageStateAggregatorTests
{
    private static readonly DateTimeOffset Epoch = new(2026, 3, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan StartDelay = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan StopDelay = TimeSpan.FromSeconds(1);

    private readonly FakeDeviceUsageProvider _micProvider = new();
    private readonly FakeDeviceUsageProvider _camProvider = new();
    private readonly ManualTimeProvider _time = new(Epoch);
    private readonly RecordingDebugLog _log = new();
    private readonly List<UsageStateChangedEventArgs> _events = [];

    private static TimeSpan Ms(int milliseconds) => TimeSpan.FromMilliseconds(milliseconds);

    private static DeviceUsage Usage(
        DeviceKind kind,
        string appId,
        string? name = null,
        int? pid = 1,
        string source = "Fake",
        int sinceSeconds = 0) =>
        new(kind, appId, name ?? appId, Epoch.UtcDateTime.AddSeconds(sinceSeconds), source, pid);

    private static DeviceUsage Mic(string appId = "mic-app", string? name = null, int? pid = 1, string source = "Fake", int sinceSeconds = 0) =>
        Usage(DeviceKind.Microphone, appId, name, pid, source, sinceSeconds);

    private static DeviceUsage Cam(string appId = "cam-app", string? name = null, int? pid = 2, string source = "Fake", int sinceSeconds = 0) =>
        Usage(DeviceKind.Camera, appId, name, pid, source, sinceSeconds);

    private static void AssertUsages(IReadOnlyList<DeviceUsage> actual, params DeviceUsage[] expected) =>
        Assert.Equal<IEnumerable<DeviceUsage>>(expected, actual);

    private UsageStateAggregator Create(
        TimeSpan? startDelay = null,
        TimeSpan? stopDelay = null,
        IUsageFilter? filter = null,
        IDebugLog? log = null,
        TimeProvider? time = null,
        IEnumerable<IDeviceUsageProvider>? providers = null)
    {
        var aggregator = new UsageStateAggregator(
            providers ?? [_micProvider, _camProvider],
            filter ?? NoUsageFilter.Instance,
            log ?? _log,
            time ?? _time,
            startDelay ?? StartDelay,
            stopDelay ?? StopDelay);
        aggregator.StateChanged += (_, e) => _events.Add(e);
        return aggregator;
    }

    /// <summary>Creates and starts an aggregator with nothing in use, then forgets the initial event.</summary>
    private UsageStateAggregator CreateStarted(TimeSpan? startDelay = null, TimeSpan? stopDelay = null, IUsageFilter? filter = null, IDebugLog? log = null)
    {
        var aggregator = Create(startDelay, stopDelay, filter, log);
        aggregator.Start();
        _events.Clear();
        return aggregator;
    }

    // ---- Constructor ----------------------------------------------------------------------------------------

    [Fact]
    public void Given_NullProviders_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => new UsageStateAggregator(null!, NoUsageFilter.Instance, _log, _time, StartDelay, StopDelay));
    }

    [Fact]
    public void Given_NullProviderEntry_When_Constructed_Then_ThrowsArgumentException()
    {
        var error = Assert.Throws<ArgumentException>(
            () => new UsageStateAggregator([_micProvider, null!], NoUsageFilter.Instance, _log, _time, StartDelay, StopDelay));

        Assert.Equal("providers", error.ParamName);
    }

    [Fact]
    public void Given_NullFilter_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => new UsageStateAggregator([_micProvider], null!, _log, _time, StartDelay, StopDelay));
    }

    [Fact]
    public void Given_NullLog_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => new UsageStateAggregator([_micProvider], NoUsageFilter.Instance, null!, _time, StartDelay, StopDelay));
    }

    [Fact]
    public void Given_NullTime_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => new UsageStateAggregator([_micProvider], NoUsageFilter.Instance, _log, null!, StartDelay, StopDelay));
    }

    [Fact]
    public void Given_NegativeStartDelay_When_Constructed_Then_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new UsageStateAggregator([_micProvider], NoUsageFilter.Instance, _log, _time, Ms(-1), StopDelay));
    }

    [Fact]
    public void Given_NegativeStopDelay_When_Constructed_Then_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new UsageStateAggregator([_micProvider], NoUsageFilter.Instance, _log, _time, StartDelay, Ms(-1)));
    }

    [Fact]
    public void Given_ZeroDelays_When_Constructed_Then_IsAccepted()
    {
        var aggregator = new UsageStateAggregator([_micProvider], NoUsageFilter.Instance, _log, _time, TimeSpan.Zero, TimeSpan.Zero);

        Assert.Equal(UsageState.Idle, aggregator.State);
    }

    [Fact]
    public void Given_NoProviders_When_StartedAndStopped_Then_RaisesInitialEventOnly()
    {
        var aggregator = Create(providers: []);

        aggregator.Start();
        aggregator.Stop();

        var initial = Assert.Single(_events);
        Assert.True(initial.IsInitial);
    }

    [Fact]
    public void Given_DefaultDelays_When_Read_Then_MatchTheAnalysis()
    {
        Assert.Equal(Ms(300), UsageStateAggregator.DefaultStartDelay);
        Assert.Equal(TimeSpan.FromSeconds(1), UsageStateAggregator.DefaultStopDelay);
    }

    [Fact]
    public void Given_NotStarted_When_ReadStateAndActive_Then_IdleAndEmpty()
    {
        var aggregator = Create();

        Assert.Equal(UsageState.Idle, aggregator.State);
        Assert.Empty(aggregator.GetActive());
        Assert.Empty(_events);
        Assert.Equal(0, _time.ActiveTimerCount);
    }

    // ---- A1..A10 --------------------------------------------------------------------------------------------

    // Case A1 of the activity (ATV-09).
    [Fact]
    public void Given_IdleAndMicStarts_When_StartDelayElapses_Then_PublishesMicrophone()
    {
        var aggregator = CreateStarted();
        var mic = Mic();

        _micProvider.SetActive(mic);
        _time.Advance(Ms(299));

        Assert.Empty(_events);
        Assert.Equal(UsageState.Idle, aggregator.State);

        _time.Advance(Ms(1));

        var e = Assert.Single(_events);
        Assert.Equal(UsageState.Idle, e.Previous);
        Assert.Equal(UsageState.Microphone, e.Current);
        Assert.False(e.IsInitial);
        AssertUsages(e.Started, mic);
        AssertUsages(e.Active, mic);
        Assert.Empty(e.Stopped);
        Assert.Equal(UsageState.Microphone, aggregator.State);
        AssertUsages(aggregator.GetActive(), mic);
    }

    // Case A2 of the activity (ATV-09).
    [Fact]
    public void Given_MicInUseAndCameraStarts_When_StartDelayElapses_Then_PublishesBoth()
    {
        var aggregator = CreateStarted();
        var mic = Mic();
        var cam = Cam(sinceSeconds: 1);
        _micProvider.SetActive(mic);
        _time.Advance(StartDelay);
        _events.Clear();

        _camProvider.SetActive(cam);
        _time.Advance(Ms(299));
        Assert.Empty(_events);
        _time.Advance(Ms(1));

        var e = Assert.Single(_events);
        Assert.Equal(UsageState.Microphone, e.Previous);
        Assert.Equal(UsageState.Camera | UsageState.Microphone, e.Current);
        AssertUsages(e.Started, cam);
        AssertUsages(e.Active, mic, cam);
        Assert.Empty(e.Stopped);
        Assert.Equal(UsageState.Both, aggregator.State);
    }

    // Case A3 of the activity (ATV-09).
    [Fact]
    public void Given_BothInUseAndMicStops_When_StopDelayElapses_Then_PublishesCameraWithMicStopped()
    {
        var aggregator = CreateStarted();
        var mic = Mic();
        var cam = Cam(sinceSeconds: 1);
        _micProvider.SetActive(mic);
        _camProvider.SetActive(cam);
        _time.Advance(StartDelay);
        _events.Clear();

        _micProvider.SetActive();
        _time.Advance(Ms(999));
        Assert.Empty(_events);
        Assert.Equal(UsageState.Both, aggregator.State);
        _time.Advance(Ms(1));

        var e = Assert.Single(_events);
        Assert.Equal(UsageState.Both, e.Previous);
        Assert.Equal(UsageState.Camera, e.Current);
        AssertUsages(e.Active, cam);
        AssertUsages(e.Stopped, mic);
        Assert.Empty(e.Started);
    }

    // Case A4 of the activity (ATV-09).
    [Fact]
    public void Given_OnlyCameraInUseAndItStops_When_StopDelayElapses_Then_PublishesIdleAfterOneSecond()
    {
        var aggregator = CreateStarted();
        var cam = Cam();
        _camProvider.SetActive(cam);
        _time.Advance(StartDelay);
        _events.Clear();

        _camProvider.SetActive();
        _time.Advance(Ms(999));
        Assert.Empty(_events);
        Assert.Equal(UsageState.Camera, aggregator.State);
        _time.Advance(Ms(1));

        var e = Assert.Single(_events);
        Assert.Equal(UsageState.Camera, e.Previous);
        Assert.Equal(UsageState.Idle, e.Current);
        Assert.Empty(e.Active);
        AssertUsages(e.Stopped, cam);
        Assert.Empty(aggregator.GetActive());
    }

    // Case A5 of the activity (ATV-09).
    [Fact]
    public void Given_MicStopsAndComesBackWithin200Ms_When_TimePasses_Then_NoEventIsRaised()
    {
        var aggregator = CreateStarted();
        var mic = Mic();
        _micProvider.SetActive(mic);
        _time.Advance(StartDelay);
        _events.Clear();

        _micProvider.SetActive();
        _time.Advance(Ms(200));
        _micProvider.SetActive(mic);
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Empty(_events);
        Assert.Equal(UsageState.Microphone, aggregator.State);
        AssertUsages(aggregator.GetActive(), mic);
    }

    // Case A6 of the activity (ATV-09).
    [Fact]
    public void Given_TwoAppsOnMicAndOneStops_When_StopDelayElapses_Then_StillMicrophoneWithOneApp()
    {
        var aggregator = CreateStarted();
        var first = Mic("app-a", sinceSeconds: 0, pid: 10);
        var second = Mic("app-b", sinceSeconds: 1, pid: 11);
        _micProvider.SetActive(first, second);
        _time.Advance(StartDelay);
        _events.Clear();

        _micProvider.SetActive(first);
        _time.Advance(StopDelay);

        var e = Assert.Single(_events);
        Assert.Equal(UsageState.Microphone, e.Previous);
        Assert.Equal(UsageState.Microphone, e.Current);
        AssertUsages(e.Active, first);
        AssertUsages(e.Stopped, second);
        Assert.Empty(e.Started);
        AssertUsages(aggregator.GetActive(), first);
    }

    // Case A7 of the activity (ATV-09).
    [Fact]
    public void Given_SameAppReportedByTwoProviders_When_Published_Then_OneItemWithLowestPid()
    {
        var other = new FakeDeviceUsageProvider();
        var aggregator = Create(providers: [_micProvider, other]);
        aggregator.Start();
        _events.Clear();
        var fromFirst = Mic("shared-app", name: "first", pid: 40, source: "WASAPI");
        var fromSecond = Mic("shared-app", name: "second", pid: 30, source: "Other");

        _micProvider.SetActive(fromFirst);
        other.SetActive(fromSecond);
        _time.Advance(StartDelay);

        var e = Assert.Single(_events);
        AssertUsages(e.Started, fromSecond);
        AssertUsages(e.Active, fromSecond);
    }

    // Case A7 of the activity (ATV-09).
    [Fact]
    public void Given_SameAppReportedByTwoProviders_When_OneHasOlderSince_Then_OlderIsTheRepresentative()
    {
        var other = new FakeDeviceUsageProvider();
        var aggregator = Create(providers: [_micProvider, other]);
        aggregator.Start();
        _events.Clear();
        var newer = Mic("shared-app", name: "newer", pid: 1, source: "A", sinceSeconds: 5);
        var older = Mic("shared-app", name: "older", pid: 99, source: "B", sinceSeconds: 0);

        _micProvider.SetActive(newer);
        other.SetActive(older);
        _time.Advance(StartDelay);

        AssertUsages(Assert.Single(_events).Active, older);
    }

    // Case A7 of the activity (ATV-09).
    [Fact]
    public void Given_SameAppAndDeviceOnTwoProviders_When_OneStops_Then_UsageContinuesWithoutEvent()
    {
        var other = new FakeDeviceUsageProvider();
        var aggregator = Create(providers: [_micProvider, other]);
        aggregator.Start();
        var fromFirst = Mic("shared-app", pid: 10, source: "A");
        var fromSecond = Mic("shared-app", pid: 20, source: "B");
        _micProvider.SetActive(fromFirst);
        other.SetActive(fromSecond);
        _time.Advance(StartDelay);
        _events.Clear();

        _micProvider.SetActive();
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Empty(_events);
        AssertUsages(aggregator.GetActive(), fromFirst);
    }

    // Case A7 of the activity (ATV-09).
    [Fact]
    public void Given_SameAppOnDifferentDevices_When_Published_Then_BothItemsAreKept()
    {
        var aggregator = CreateStarted();
        var mic = Mic("shared-app", sinceSeconds: 0);
        var cam = Cam("shared-app", sinceSeconds: 1);

        _micProvider.SetActive(mic);
        _camProvider.SetActive(cam);
        _time.Advance(StartDelay);

        AssertUsages(aggregator.GetActive(), mic, cam);
    }

    // Case A8 of the activity (ATV-09).
    [Fact]
    public void Given_MicStarts_When_ExactlyStartDelayElapsed_Then_EventIsPublishedAtThatInstant()
    {
        CreateStarted();

        _micProvider.SetActive(Mic());
        _time.Advance(StartDelay - Ms(1));
        Assert.Empty(_events);
        _time.Advance(Ms(1));

        Assert.Single(_events);
    }

    // Case A8 of the activity (ATV-09).
    [Fact]
    public void Given_MicAndCameraStartWithinTheWindow_When_OldestIsDue_Then_OneEventCarriesBoth()
    {
        var aggregator = CreateStarted();
        var mic = Mic(sinceSeconds: 0);
        var cam = Cam(sinceSeconds: 1);

        _micProvider.SetActive(mic);
        _time.Advance(Ms(100));
        _camProvider.SetActive(cam);
        _time.Advance(Ms(199));
        Assert.Empty(_events);
        _time.Advance(Ms(1));

        var e = Assert.Single(_events);
        Assert.Equal(UsageState.Idle, e.Previous);
        Assert.Equal(UsageState.Both, e.Current);
        AssertUsages(e.Started, mic, cam);
        AssertUsages(e.Active, mic, cam);

        _time.Advance(TimeSpan.FromSeconds(5));
        Assert.Single(_events);
        Assert.Equal(UsageState.Both, aggregator.State);
    }

    // Case A9 of the activity (ATV-09).
    [Fact]
    public void Given_CameraAlreadyInUse_When_Started_Then_InitialEventIsRaisedSynchronously()
    {
        var cam = Cam();
        _camProvider.SetActive(cam);
        var aggregator = Create();

        aggregator.Start();

        var e = Assert.Single(_events);
        Assert.True(e.IsInitial);
        Assert.Equal(UsageState.Idle, e.Previous);
        Assert.Equal(UsageState.Camera, e.Current);
        AssertUsages(e.Started, cam);
        AssertUsages(e.Active, cam);
        Assert.Empty(e.Stopped);
        Assert.Equal(UsageState.Camera, aggregator.State);
        AssertUsages(aggregator.GetActive(), cam);
        Assert.Equal(1, _time.ActiveTimerCount);
    }

    // Case A9 of the activity (ATV-09).
    [Fact]
    public void Given_NothingInUse_When_Started_Then_InitialEventIsIdleToIdle()
    {
        var aggregator = Create();

        aggregator.Start();

        var e = Assert.Single(_events);
        Assert.True(e.IsInitial);
        Assert.Equal(UsageState.Idle, e.Previous);
        Assert.Equal(UsageState.Idle, e.Current);
        Assert.Empty(e.Active);
        Assert.Empty(e.Started);
        Assert.Empty(e.Stopped);
        Assert.Equal(UsageState.Idle, aggregator.State);
    }

    // Case A9 of the activity (ATV-09).
    [Fact]
    public void Given_ProvidersWithUsagesAtStart_When_Started_Then_StartedIsSortedAndStartsProviders()
    {
        var newer = Mic("late", sinceSeconds: 5);
        var older = Cam("early", sinceSeconds: 1);
        _micProvider.SetActive(newer);
        _camProvider.SetActive(older);
        var aggregator = Create();

        aggregator.Start();

        var e = Assert.Single(_events);
        AssertUsages(e.Started, older, newer);
        Assert.Equal(UsageState.Both, e.Current);
        Assert.Equal(1, _micProvider.StartCount);
        Assert.Equal(1, _camProvider.StartCount);
        Assert.Equal(UsageState.Both, aggregator.State);
    }

    // Case A10 of the activity (ATV-09).
    [Fact]
    public void Given_ConcurrentChangesFromManyThreads_When_Reported_Then_StateIsConsistent()
    {
        const int Workers = 8;
        const int Rounds = 40;
        var providers = Enumerable.Range(0, Workers).Select(_ => new FakeDeviceUsageProvider()).ToArray();
        var aggregator = new UsageStateAggregator(providers, NoUsageFilter.Instance, _log, _time, TimeSpan.Zero, TimeSpan.Zero);
        var raised = new List<UsageStateChangedEventArgs>();
        var inHandler = 0;
        var overlapped = false;
        aggregator.StateChanged += (_, e) =>
        {
            if (Interlocked.Increment(ref inHandler) > 1)
            {
                overlapped = true;
            }

            raised.Add(e);
            Interlocked.Decrement(ref inHandler);
        };
        aggregator.Start();

        var errors = new System.Collections.Concurrent.ConcurrentQueue<Exception>();
        using var barrier = new Barrier(Workers);
        var threads = Enumerable.Range(0, Workers).Select(index => new Thread(() =>
        {
            try
            {
                var kind = index < Workers / 2 ? DeviceKind.Microphone : DeviceKind.Camera;
                var usage = Usage(kind, $"app-{index}", pid: 100 + index);
                barrier.SignalAndWait();
                for (var round = 0; round < Rounds; round++)
                {
                    if (round % 2 == 0)
                    {
                        providers[index].SetActive(usage);
                    }
                    else
                    {
                        providers[index].SetActive();
                    }

                    _ = aggregator.State;
                    _ = aggregator.GetActive();
                }

                if (index % 2 == 0)
                {
                    providers[index].SetActive(usage);
                }
            }
            catch (Exception ex)
            {
                errors.Enqueue(ex);
            }
        })).ToList();

        threads.ForEach(t => t.Start());
        foreach (var thread in threads)
        {
            Assert.True(thread.Join(Waiting.FailureGuard), "A worker thread did not finish in time.");
        }

        _time.Advance(Ms(1));

        Assert.Empty(errors);
        Assert.False(overlapped, "StateChanged was raised concurrently.");
        Assert.Equal(UsageState.Both, aggregator.State);
        Assert.Equal(
            new[] { "app-0", "app-2", "app-4", "app-6" },
            aggregator.GetActive().Select(u => u.AppId).Order(StringComparer.Ordinal));

        var previous = UsageState.Idle;
        foreach (var e in raised)
        {
            Assert.Equal(previous, e.Previous);
            previous = e.Current;
        }

        AssertUsages(raised[^1].Active, [.. aggregator.GetActive()]);
        Assert.Equal(aggregator.State, raised[^1].Current);
    }

    // ---- Debounce details -----------------------------------------------------------------------------------

    [Fact]
    public void Given_PublishedUsageChangesPid_When_Reported_Then_NoEventAndActiveKeepsLastEventValues()
    {
        var aggregator = CreateStarted();
        var first = Mic(pid: 10);
        _micProvider.SetActive(first);
        _time.Advance(StartDelay);
        _events.Clear();

        _micProvider.SetActive(Mic(pid: 11));
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Empty(_events);
        AssertUsages(aggregator.GetActive(), first);
    }

    [Fact]
    public void Given_PublishedUsageChangesOnlyDisplayName_When_Reported_Then_NoEvent()
    {
        var scripted = new ScriptedDeviceUsageProvider();
        var aggregator = Create(providers: [scripted]);
        aggregator.Start();
        var original = Mic(name: "Old name");
        scripted.Raise(original);
        _time.Advance(StartDelay);
        _events.Clear();

        scripted.Raise(Mic(name: "New name"));
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Empty(_events);
        AssertUsages(aggregator.GetActive(), original);
    }

    [Fact]
    public void Given_UsageSeenForLessThanStartDelay_When_Ended_Then_StillPublishedAndStoppedAfterStopDelay()
    {
        var aggregator = CreateStarted();
        var mic = Mic();
        _micProvider.SetActive(mic);
        _time.Advance(Ms(100));
        _micProvider.SetActive();

        _time.Advance(Ms(200));

        var started = Assert.Single(_events);
        AssertUsages(started.Started, mic);
        Assert.Equal(UsageState.Microphone, aggregator.State);

        _time.Advance(Ms(799));
        Assert.Single(_events);
        _time.Advance(Ms(1));

        Assert.Equal(2, _events.Count);
        var stopped = _events[1];
        Assert.Equal(UsageState.Idle, stopped.Current);
        AssertUsages(stopped.Stopped, mic);
    }

    [Fact]
    public void Given_PendingUsageEndedForStopDelayBeforePublish_When_Evaluated_Then_DroppedAndLogged()
    {
        var aggregator = CreateStarted(startDelay: Ms(300), stopDelay: Ms(100));
        _micProvider.SetActive(Mic(name: "Quick App"));
        _time.Advance(Ms(50));
        _micProvider.SetActive();

        _time.Advance(Ms(100));
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Empty(_events);
        Assert.Equal(UsageState.Idle, aggregator.State);
        Assert.Contains(_log.Messages, m => m.Contains("Quick App", StringComparison.Ordinal) && m.Contains("not shown", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_DisabledLog_When_UsageIsDropped_Then_NothingIsWritten()
    {
        var log = new SwitchableDebugLog(isEnabled: false);
        CreateStarted(startDelay: Ms(300), stopDelay: Ms(100), log: log);
        _micProvider.SetActive(Mic());
        _time.Advance(Ms(50));
        _micProvider.SetActive();

        _time.Advance(Ms(100));

        Assert.Empty(_events);
        Assert.Empty(log.Messages);
    }

    [Fact]
    public void Given_StopHeldAndNewStartArrives_When_TimeAdvances_Then_BothDeadlinesAreHonoured()
    {
        var aggregator = CreateStarted();
        var mic = Mic(sinceSeconds: 0);
        var cam = Cam(sinceSeconds: 1);
        _micProvider.SetActive(mic);
        _time.Advance(StartDelay);
        _events.Clear();

        _time.Advance(Ms(100));
        _micProvider.SetActive();
        _time.Advance(Ms(100));
        _camProvider.SetActive(cam);

        _time.Advance(Ms(299));
        Assert.Empty(_events);
        _time.Advance(Ms(1));

        var camEvent = Assert.Single(_events);
        Assert.Equal(UsageState.Microphone, camEvent.Previous);
        Assert.Equal(UsageState.Both, camEvent.Current);
        AssertUsages(camEvent.Started, cam);
        Assert.Empty(camEvent.Stopped);

        _time.Advance(Ms(599));
        Assert.Single(_events);
        _time.Advance(Ms(1));

        Assert.Equal(2, _events.Count);
        var micEvent = _events[1];
        Assert.Equal(UsageState.Both, micEvent.Previous);
        Assert.Equal(UsageState.Camera, micEvent.Current);
        AssertUsages(micEvent.Stopped, mic);
        Assert.Equal(UsageState.Camera, aggregator.State);
    }

    [Fact]
    public void Given_PendingAndGoneUsagesWithShortStopDelay_When_Scheduled_Then_EarliestDueWins()
    {
        // The stop deadline of the gone usage (150 ms) comes before its start deadline (300 ms).
        var aggregator = CreateStarted(startDelay: Ms(300), stopDelay: Ms(100));
        var published = Cam();
        _camProvider.SetActive(published);
        _time.Advance(Ms(300));
        _events.Clear();
        _micProvider.SetActive(Mic());
        _time.Advance(Ms(50));
        _micProvider.SetActive();

        _time.Advance(Ms(100));

        Assert.Empty(_events);
        AssertUsages(aggregator.GetActive(), published);
    }

    [Fact]
    public void Given_ManyStartsAndStops_When_Published_Then_ListsAreSortedBySinceKindAndAppId()
    {
        var aggregator = CreateStarted();
        var camLate = Cam("cam-b", sinceSeconds: 5);
        var micEarly = Mic("mic-b", sinceSeconds: 1);
        var micSameTimeUpper = Mic("B", sinceSeconds: 5);
        var micSameTimeLower = Mic("a", sinceSeconds: 5);

        _micProvider.SetActive(micSameTimeLower, micEarly, micSameTimeUpper);
        _camProvider.SetActive(camLate);
        _time.Advance(StartDelay);

        var e = Assert.Single(_events);
        AssertUsages(e.Started, micEarly, camLate, micSameTimeUpper, micSameTimeLower);
        AssertUsages(e.Active, micEarly, camLate, micSameTimeUpper, micSameTimeLower);

        _events.Clear();
        _micProvider.SetActive(micEarly);
        _camProvider.SetActive();
        _time.Advance(StopDelay);

        AssertUsages(Assert.Single(_events).Stopped, camLate, micSameTimeUpper, micSameTimeLower);
        Assert.Equal(UsageState.Microphone, aggregator.State);
    }

    // ---- Stop / Start / Dispose ----------------------------------------------------------------------------

    [Fact]
    public void Given_PublishedUsages_When_Stopped_Then_RaisesIdleWithEverythingStoppedAndReleasesResources()
    {
        var aggregator = CreateStarted();
        var mic = Mic(sinceSeconds: 0);
        var cam = Cam(sinceSeconds: 1);
        _micProvider.SetActive(mic);
        _camProvider.SetActive(cam);
        _time.Advance(StartDelay);
        _events.Clear();

        aggregator.Stop();

        var e = Assert.Single(_events);
        Assert.False(e.IsInitial);
        Assert.Equal(UsageState.Both, e.Previous);
        Assert.Equal(UsageState.Idle, e.Current);
        Assert.Empty(e.Active);
        Assert.Empty(e.Started);
        AssertUsages(e.Stopped, mic, cam);
        Assert.Equal(UsageState.Idle, aggregator.State);
        Assert.Empty(aggregator.GetActive());
        Assert.Equal(1, _micProvider.StopCount);
        Assert.Equal(1, _camProvider.StopCount);
        Assert.Equal(0, _time.ActiveTimerCount);
    }

    [Fact]
    public void Given_HeldUsage_When_Stopped_Then_HeldUsageIsReportedAsStopped()
    {
        var aggregator = CreateStarted();
        var mic = Mic();
        _micProvider.SetActive(mic);
        _time.Advance(StartDelay);
        _micProvider.SetActive();
        _events.Clear();

        aggregator.Stop();

        AssertUsages(Assert.Single(_events).Stopped, mic);
    }

    [Fact]
    public void Given_OnlyPendingUsage_When_Stopped_Then_NoEventIsRaised()
    {
        var aggregator = CreateStarted();
        _micProvider.SetActive(Mic());

        aggregator.Stop();
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Empty(_events);
        Assert.Equal(UsageState.Idle, aggregator.State);
    }

    [Fact]
    public void Given_Stopped_When_ProvidersRaiseEvents_Then_AreIgnored()
    {
        var scripted = new ScriptedDeviceUsageProvider();
        var aggregator = Create(providers: [scripted]);
        aggregator.Start();
        aggregator.Stop();
        _events.Clear();

        scripted.Raise(Mic());
        scripted.RaiseStale(Mic());
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Empty(_events);
        Assert.Equal(UsageState.Idle, aggregator.State);
        Assert.Empty(aggregator.GetActive());
    }

    [Fact]
    public void Given_StaleTimerTick_When_AggregatorIsStopped_Then_TickIsIgnored()
    {
        var time = new CapturingTimeProvider(Epoch);
        var aggregator = Create(time: time);
        aggregator.Start();
        aggregator.Stop();
        _events.Clear();

        time.FireAll();

        Assert.Empty(_events);
        Assert.Equal(1, time.DisposedTimerCount);
        Assert.Empty(_log.Exceptions);
    }

    [Fact]
    public void Given_Stopped_When_StartedAgain_Then_RaisesANewInitialEvent()
    {
        var aggregator = Create();
        aggregator.Start();
        aggregator.Stop();
        _events.Clear();
        var cam = Cam();
        _camProvider.SetActive(cam);

        aggregator.Start();

        var e = Assert.Single(_events);
        Assert.True(e.IsInitial);
        Assert.Equal(UsageState.Camera, e.Current);
        AssertUsages(e.Started, cam);
        Assert.Equal(2, _camProvider.StartCount);
        Assert.Equal(1, _time.ActiveTimerCount);
    }

    [Fact]
    public void Given_Started_When_StartedAgain_Then_DoesNothing()
    {
        var aggregator = Create();
        aggregator.Start();

        aggregator.Start();

        Assert.Single(_events);
        Assert.Equal(1, _micProvider.StartCount);
        Assert.Equal(1, _time.ActiveTimerCount);
    }

    [Fact]
    public void Given_NotStarted_When_Stopped_Then_DoesNothing()
    {
        var aggregator = Create();

        aggregator.Stop();

        Assert.Empty(_events);
        Assert.Equal(0, _micProvider.StopCount);
    }

    [Fact]
    public void Given_Started_When_Disposed_Then_StopsAndDoesNotDisposeProviders()
    {
        var scripted = new ScriptedDeviceUsageProvider();
        var aggregator = Create(providers: [scripted]);
        aggregator.Start();
        scripted.Raise(Mic());
        _time.Advance(StartDelay);
        _events.Clear();

        aggregator.Dispose();

        var e = Assert.Single(_events);
        Assert.Equal(UsageState.Idle, e.Current);
        Assert.Equal(1, scripted.StopCount);
        Assert.Equal(0, scripted.DisposeCount);
        Assert.Equal(0, _time.ActiveTimerCount);
    }

    [Fact]
    public void Given_Disposed_When_DisposedAgain_Then_DoesNothing()
    {
        var aggregator = Create();
        aggregator.Start();
        aggregator.Dispose();
        _events.Clear();

        aggregator.Dispose();

        Assert.Empty(_events);
        Assert.Equal(1, _micProvider.StopCount);
    }

    [Fact]
    public void Given_Disposed_When_Started_Then_ThrowsObjectDisposedException()
    {
        var aggregator = Create();
        aggregator.Dispose();

        Assert.Throws<ObjectDisposedException>(aggregator.Start);
        Assert.Equal(0, _micProvider.StartCount);
    }

    [Fact]
    public void Given_NeverStarted_When_Disposed_Then_RaisesNothing()
    {
        var aggregator = Create();

        aggregator.Dispose();

        Assert.Empty(_events);
    }

    [Fact]
    public void Given_TimerCreationFails_When_StartedAndThenStopped_Then_StartThrowsAndStopIsSafe()
    {
        var time = new CapturingTimeProvider(Epoch) { ThrowOnCreateTimer = new InvalidOperationException("No timer.") };
        var aggregator = Create(time: time);

        Assert.Throws<InvalidOperationException>(aggregator.Start);
        aggregator.Stop();

        Assert.Equal(1, _micProvider.StopCount);
        Assert.Empty(_events);
    }

    // ---- Refresh and filter ---------------------------------------------------------------------------------

    [Fact]
    public void Given_NotStarted_When_Refreshed_Then_DoesNothing()
    {
        var filter = new DelegateUsageFilter(_ => false);
        var aggregator = Create(filter: filter);

        aggregator.Refresh();

        Assert.Empty(_events);
        Assert.Equal(0, filter.CallCount);
    }

    [Fact]
    public void Given_StoppedAfterStart_When_Refreshed_Then_DoesNothing()
    {
        var filter = new DelegateUsageFilter(_ => false);
        var aggregator = Create(filter: filter);
        aggregator.Start();
        aggregator.Stop();
        _events.Clear();

        aggregator.Refresh();

        Assert.Empty(_events);
    }

    [Fact]
    public void Given_PublishedUsageNowIgnored_When_Refreshed_Then_PublishesMarkedUsageWithoutStartOrStop()
    {
        var ignored = false;
        var filter = new DelegateUsageFilter(_ => ignored);
        var aggregator = CreateStarted(filter: filter);
        var mic = Mic();
        _micProvider.SetActive(mic);
        _time.Advance(StartDelay);
        _events.Clear();

        ignored = true;
        aggregator.Refresh();

        var e = Assert.Single(_events);
        Assert.Empty(e.Started);
        Assert.Empty(e.Stopped);
        AssertUsages(e.Active, mic with { IsIgnored = true });
        Assert.Equal(UsageState.Microphone, e.Current);
        Assert.Equal(UsageState.Microphone, aggregator.State);
    }

    [Fact]
    public void Given_PublishedIgnoredUsageNowAllowed_When_Refreshed_Then_PublishesUnmarkedUsageWithoutStartOrStop()
    {
        var ignored = true;
        var filter = new DelegateUsageFilter(_ => ignored);
        var aggregator = CreateStarted(filter: filter);
        var mic = Mic();
        _micProvider.SetActive(mic);
        _time.Advance(StartDelay);
        _events.Clear();

        ignored = false;
        aggregator.Refresh();

        var e = Assert.Single(_events);
        Assert.Empty(e.Started);
        Assert.Empty(e.Stopped);
        AssertUsages(e.Active, mic);
    }

    [Fact]
    public void Given_IgnoredUsage_When_Reported_Then_IsPublishedMarkedAndCountsInTheState()
    {
        var filter = new DelegateUsageFilter(u => u.AppId == "mic-app");
        var aggregator = CreateStarted(filter: filter);
        var mic = Mic();

        _micProvider.SetActive(mic);
        _time.Advance(StartDelay);

        var e = Assert.Single(_events);
        AssertUsages(e.Started, mic with { IsIgnored = true });
        Assert.Equal(UsageState.Microphone, aggregator.State);
        Assert.Contains(_log.Messages, m => m.Contains("Microphone, ignored", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_UsageNotYetPublished_When_MarkChangesAndRefreshed_Then_RaisesNoExtraEvent()
    {
        var ignored = false;
        var filter = new DelegateUsageFilter(_ => ignored);
        var aggregator = CreateStarted(filter: filter);
        var mic = Mic();
        _micProvider.SetActive(mic);

        ignored = true;
        aggregator.Refresh();
        Assert.Empty(_events);
        _time.Advance(StartDelay);

        var e = Assert.Single(_events);
        AssertUsages(e.Started, mic with { IsIgnored = true });
    }

    [Fact]
    public void Given_PublishedUsage_When_RefreshedWithSameMark_Then_RaisesNoEvent()
    {
        var filter = new DelegateUsageFilter(_ => true);
        var aggregator = CreateStarted(filter: filter);
        _micProvider.SetActive(Mic());
        _time.Advance(StartDelay);
        _events.Clear();

        aggregator.Refresh();

        Assert.Empty(_events);
    }

    [Fact]
    public void Given_MarkChangedThenAggregatorRestarted_When_Started_Then_MarkChangeIsForgotten()
    {
        var ignored = false;
        var filter = new DelegateUsageFilter(_ => ignored);
        var aggregator = CreateStarted(filter: filter);
        _micProvider.SetActive(Mic());
        _time.Advance(StartDelay);
        ignored = true;
        aggregator.Refresh();
        aggregator.Stop();
        _micProvider.SetActive();
        aggregator.Start();
        _events.Clear();

        aggregator.Refresh();
        _time.Advance(StopDelay);

        Assert.Empty(_events);
    }

    [Fact]
    public void Given_FilterThatThrows_When_UsageReported_Then_UsageIsPublishedUnmarkedAndFailureLogged()
    {
        var filter = new DelegateUsageFilter(_ => throw new InvalidOperationException("Filter failed."));
        var aggregator = CreateStarted(filter: filter);
        var mic = Mic();

        _micProvider.SetActive(mic);
        _time.Advance(StartDelay);

        var e = Assert.Single(_events);
        AssertUsages(e.Started, mic);
        Assert.False(e.Started[0].IsIgnored);
        Assert.Equal(UsageState.Microphone, aggregator.State);
        Assert.Contains(_log.Exceptions, ex => ex.Message == "Filter failed.");
        Assert.Contains(_log.Messages, m => m.Contains("Usage filter failed", StringComparison.Ordinal));
    }

    // ---- Provider failures ----------------------------------------------------------------------------------

    [Fact]
    public void Given_ProviderThatThrowsOnStart_When_Started_Then_LogsAndStartsTheOthers()
    {
        var failing = new ScriptedDeviceUsageProvider { ThrowOnStart = new InvalidOperationException("Start failed.") };
        var aggregator = Create(providers: [failing, _micProvider]);
        var mic = Mic();
        _micProvider.SetActive(mic);

        aggregator.Start();

        Assert.Equal(1, failing.StartCount);
        Assert.Equal(1, _micProvider.StartCount);
        var e = Assert.Single(_events);
        AssertUsages(e.Started, mic);
        Assert.Contains(_log.Exceptions, ex => ex.Message == "Start failed.");
        Assert.Contains(_log.Messages, m => m.Contains("Failed to start the usage provider", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_ProviderThatThrowsOnStop_When_Stopped_Then_LogsAndStopsTheOthers()
    {
        var failing = new ScriptedDeviceUsageProvider { ThrowOnStop = new InvalidOperationException("Stop failed.") };
        var aggregator = Create(providers: [failing, _micProvider]);
        aggregator.Start();

        aggregator.Stop();

        Assert.Equal(1, failing.StopCount);
        Assert.Equal(1, _micProvider.StopCount);
        Assert.Contains(_log.Exceptions, ex => ex.Message == "Stop failed.");
        Assert.Contains(_log.Messages, m => m.Contains("Failed to stop the usage provider", StringComparison.Ordinal));
    }

    // ---- Handler exceptions ---------------------------------------------------------------------------------

    [Fact]
    public void Given_HandlerThatThrows_When_RaisedFromProviderEvent_Then_IsLoggedAndNotPropagated()
    {
        var aggregator = CreateStarted(startDelay: TimeSpan.Zero, stopDelay: TimeSpan.Zero);
        aggregator.StateChanged += (_, _) => throw new InvalidOperationException("Handler failed.");

        _micProvider.SetActive(Mic());

        Assert.Equal(UsageState.Microphone, aggregator.State);
        Assert.Contains(_log.Exceptions, ex => ex.Message == "Handler failed.");
        Assert.Contains(_log.Messages, m => m.Contains("Failed to handle a usage change", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_HandlerThatThrows_When_RaisedFromTimer_Then_IsLoggedAndNotPropagated()
    {
        var aggregator = CreateStarted();
        aggregator.StateChanged += (_, _) => throw new InvalidOperationException("Handler failed.");
        _micProvider.SetActive(Mic());

        _time.Advance(StartDelay);

        Assert.Equal(UsageState.Microphone, aggregator.State);
        Assert.Contains(_log.Exceptions, ex => ex.Message == "Handler failed.");
        Assert.Contains(_log.Messages, m => m.Contains("Failed to publish a debounced usage change", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_HandlerThatThrows_When_RaisedFromStart_Then_PropagatesToCaller()
    {
        var aggregator = Create();
        aggregator.StateChanged += (_, _) => throw new InvalidOperationException("Handler failed.");

        var error = Assert.Throws<InvalidOperationException>(aggregator.Start);

        Assert.Equal("Handler failed.", error.Message);
    }

    [Fact]
    public void Given_HandlerThatThrows_When_RaisedFromStop_Then_PropagatesToCaller()
    {
        var aggregator = CreateStarted();
        _micProvider.SetActive(Mic());
        _time.Advance(StartDelay);
        aggregator.StateChanged += (_, _) => throw new InvalidOperationException("Handler failed.");

        var error = Assert.Throws<InvalidOperationException>(aggregator.Stop);

        Assert.Equal("Handler failed.", error.Message);
        Assert.Equal(1, _micProvider.StopCount);
    }

    [Fact]
    public void Given_HandlerThatThrows_When_RaisedFromRefresh_Then_PropagatesToCaller()
    {
        var ignored = false;
        var filter = new DelegateUsageFilter(_ => ignored);
        var aggregator = CreateStarted(stopDelay: TimeSpan.Zero, filter: filter);
        _micProvider.SetActive(Mic());
        _time.Advance(StartDelay);
        aggregator.StateChanged += (_, _) => throw new InvalidOperationException("Handler failed.");
        ignored = true;

        var error = Assert.Throws<InvalidOperationException>(aggregator.Refresh);

        Assert.Equal("Handler failed.", error.Message);
    }

    [Fact]
    public void Given_NoStateChangedSubscriber_When_StateChanges_Then_StillUpdatesState()
    {
        var aggregator = new UsageStateAggregator([_micProvider], NoUsageFilter.Instance, _log, _time, TimeSpan.Zero, TimeSpan.Zero);
        aggregator.Start();

        _micProvider.SetActive(Mic());

        Assert.Equal(UsageState.Microphone, aggregator.State);
    }

    // ---- Log ------------------------------------------------------------------------------------------------

    [Fact]
    public void Given_EnabledLog_When_StateChanges_Then_WritesInitialAndTransitionTexts()
    {
        var aggregator = Create();
        aggregator.Start();
        var mic = Mic(name: "Zoom");
        _micProvider.SetActive(mic);
        _time.Advance(StartDelay);
        _micProvider.SetActive();
        _time.Advance(StopDelay);

        Assert.Equal(
            [
                "Usage state Idle -> Idle (initial); 0 active; started: none; stopped: none.",
                "Usage state Idle -> Microphone; 1 active; started: Zoom (Microphone); stopped: none.",
                "Usage state Microphone -> Idle; 0 active; started: none; stopped: Zoom (Microphone).",
            ],
            _log.Messages);
    }

    [Fact]
    public void Given_DisabledLog_When_StateChanges_Then_NothingIsWritten()
    {
        var log = new SwitchableDebugLog(isEnabled: false);
        var aggregator = Create(log: log);
        aggregator.Start();
        _micProvider.SetActive(Mic());
        _time.Advance(StartDelay);
        aggregator.Stop();

        Assert.Equal(3, _events.Count);
        Assert.Empty(log.Messages);
    }
}
