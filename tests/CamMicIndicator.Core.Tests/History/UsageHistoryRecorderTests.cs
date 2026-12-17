using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.History;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.History;

public sealed class UsageHistoryRecorderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTime Since = new(2026, 12, 17, 11, 0, 0, DateTimeKind.Utc);

    private readonly RecordingDebugLog _log = new();
    private readonly InMemoryUsageHistoryStore _store = new();
    private readonly ManualTimeProvider _time = new(Now);

    private static AppSettings Enabled(int days = 30) => new() { HistoryEnabled = true, HistoryRetentionDays = days };

    private static DeviceUsage Usage(string appId, DeviceKind kind = DeviceKind.Camera, DateTime? since = null) =>
        new(kind, appId, "Name of " + appId, since ?? Since, "Test", 1);

    private static UsageStateChangedEventArgs Change(IReadOnlyList<DeviceUsage> active, IReadOnlyList<DeviceUsage> stopped) =>
        new(UsageState.Idle, UsageState.Idle, active, [], stopped, false);

    private UsageHistoryRecorder Create(ISettingsService settings) => new(settings, _store, _log, _time);

    [Fact]
    public void Given_NullArguments_When_Constructing_Then_ThrowsArgumentNullException()
    {
        var settings = new FakeSettingsService(AppSettings.Default);

        Assert.Throws<ArgumentNullException>(() => new UsageHistoryRecorder(null!, _store, _log, _time));
        Assert.Throws<ArgumentNullException>(() => new UsageHistoryRecorder(settings, null!, _log, _time));
        Assert.Throws<ArgumentNullException>(() => new UsageHistoryRecorder(settings, _store, null!, _time));
        Assert.Throws<ArgumentNullException>(() => new UsageHistoryRecorder(settings, _store, _log, null!));
    }

    [Fact]
    public void Given_NullChange_When_OnStateChanged_Then_ThrowsArgumentNullException()
    {
        using var recorder = Create(new FakeSettingsService(AppSettings.Default));

        Assert.Throws<ArgumentNullException>(() => recorder.OnStateChanged(null!));
    }

    [Fact]
    public void Given_RetentionInterval_When_Read_Then_IsOneHour()
    {
        Assert.Equal(TimeSpan.FromHours(1), UsageHistoryRecorder.RetentionInterval);
    }

    [Fact]
    public void Given_StoreWithoutRecords_When_Constructing_Then_DoesNotApplyRetention()
    {
        using var recorder = Create(new FakeSettingsService(Enabled()));

        Assert.Empty(_store.Cutoffs);
    }

    [Fact]
    public void Given_StoreWithRecords_When_Constructing_Then_AppliesRetentionOfTheSettings()
    {
        _store.HasRecordsOverride = true;

        using var recorder = Create(new FakeSettingsService(Enabled(days: 7)));

        Assert.Equal([Now.UtcDateTime.AddDays(-7)], _store.Cutoffs);
    }

    [Fact]
    public void Given_HistoryDisabled_When_UsageStops_Then_WritesNothing()
    {
        using var recorder = Create(new FakeSettingsService(AppSettings.Default));

        recorder.OnStateChanged(Change([], [Usage("a")]));

        Assert.Equal(0, _store.AppendCalls);
        Assert.Empty(_store.Cutoffs);
    }

    [Fact]
    public void Given_HistoryEnabled_When_UsagesStop_Then_RecordsEachFromSinceToNow()
    {
        using var recorder = Create(new FakeSettingsService(Enabled()));
        var camera = Usage("cam", DeviceKind.Camera);
        var microphone = Usage("mic", DeviceKind.Microphone, Since.AddMinutes(10));

        recorder.OnStateChanged(Change([], [camera, microphone]));

        Assert.Equal(1, _store.AppendCalls);
        Assert.Equal(
            [
                new UsageRecord(DeviceKind.Camera, "cam", "Name of cam", Since, Now.UtcDateTime),
                new UsageRecord(DeviceKind.Microphone, "mic", "Name of mic", Since.AddMinutes(10), Now.UtcDateTime),
            ],
            _store.Records);
    }

    [Fact]
    public void Given_HistoryEnabled_When_NothingStopped_Then_WritesNothing()
    {
        using var recorder = Create(new FakeSettingsService(Enabled()));

        recorder.OnStateChanged(Change([Usage("a")], []));

        Assert.Equal(0, _store.AppendCalls);
        Assert.Empty(_store.Cutoffs);
    }

    [Fact]
    public void Given_FirstStoppedUsage_When_Recorded_Then_AppliesRetentionOnce()
    {
        using var recorder = Create(new FakeSettingsService(Enabled(days: 90)));

        recorder.OnStateChanged(Change([], [Usage("a")]));
        recorder.OnStateChanged(Change([], [Usage("b")]));

        Assert.Equal([Now.UtcDateTime.AddDays(-90)], _store.Cutoffs);
    }

    [Fact]
    public void Given_SimulatedTime_When_UsagesStopAcrossHours_Then_RetentionRunsAtMostOncePerHour()
    {
        using var recorder = Create(new FakeSettingsService(Enabled()));
        recorder.OnStateChanged(Change([], [Usage("a")]));
        Assert.Single(_store.Cutoffs);

        _time.Advance(TimeSpan.FromMinutes(59));
        recorder.OnStateChanged(Change([], [Usage("b")]));
        Assert.Single(_store.Cutoffs);

        _time.Advance(TimeSpan.FromMinutes(1));
        recorder.OnStateChanged(Change([], [Usage("c")]));
        Assert.Equal(2, _store.Cutoffs.Count);
        Assert.Equal(Now.UtcDateTime.AddHours(1).AddDays(-30), _store.Cutoffs[1]);
    }

    [Fact]
    public void Given_OldRecords_When_RetentionRuns_Then_RemovesThemFromTheStore()
    {
        _store.Seed(new UsageRecord(DeviceKind.Camera, "old", "Old", Since.AddDays(-60), Since.AddDays(-59)));
        using var recorder = Create(new FakeSettingsService(Enabled()));

        Assert.Empty(_store.Records);
    }

    [Fact]
    public void Given_HistoryOff_When_TurnedOn_Then_AppliesRetentionAndLogs()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        using var recorder = Create(settings);

        settings.Update(s => s with { HistoryEnabled = true });

        Assert.Single(_store.Cutoffs);
        Assert.Contains(_log.Messages, m => m == "History enabled=True.");
    }

    [Fact]
    public void Given_HistoryOn_When_TurnedOff_Then_LogsWithoutRetention()
    {
        var settings = new FakeSettingsService(Enabled());
        using var recorder = Create(settings);

        settings.Update(s => s with { HistoryEnabled = false });

        Assert.Empty(_store.Cutoffs);
        Assert.Contains(_log.Messages, m => m == "History enabled=False.");
    }

    [Fact]
    public void Given_RetentionChanged_When_SettingsChange_Then_AppliesNewRetention()
    {
        var settings = new FakeSettingsService(Enabled(days: 30));
        using var recorder = Create(settings);

        settings.Update(s => s with { HistoryRetentionDays = 7 });

        Assert.Equal([Now.UtcDateTime.AddDays(-7)], _store.Cutoffs);
    }

    [Fact]
    public void Given_OtherSettingChanged_When_SettingsChange_Then_DoesNothing()
    {
        var settings = new FakeSettingsService(Enabled());
        using var recorder = Create(settings);

        settings.Update(s => s with { IconSize = 50 });

        Assert.Empty(_store.Cutoffs);
        Assert.Empty(_log.Messages);
    }

    [Fact]
    public void Given_ActiveUsagesAndHistoryOn_When_Dispose_Then_RecordsThemOnceWithClosingTime()
    {
        var recorder = Create(new FakeSettingsService(Enabled()));
        recorder.OnStateChanged(Change([Usage("a"), Usage("b", DeviceKind.Microphone)], []));
        _time.Advance(TimeSpan.FromMinutes(5));

        recorder.Dispose();
        recorder.Dispose();

        Assert.Equal(1, _store.AppendCalls);
        Assert.Equal(2, _store.Records.Count);
        Assert.All(_store.Records, r => Assert.Equal(Now.UtcDateTime.AddMinutes(5), r.EndUtc));
        Assert.Contains(_log.Messages, m => m == "History: 2 usage(s) in progress recorded on exit.");
    }

    [Fact]
    public void Given_ActiveUsagesAndHistoryOff_When_Dispose_Then_WritesNothing()
    {
        var recorder = Create(new FakeSettingsService(AppSettings.Default));
        recorder.OnStateChanged(Change([Usage("a")], []));

        recorder.Dispose();

        Assert.Equal(0, _store.AppendCalls);
    }

    [Fact]
    public void Given_NoActiveUsages_When_Dispose_Then_WritesNothing()
    {
        var recorder = Create(new FakeSettingsService(Enabled()));

        recorder.Dispose();

        Assert.Equal(0, _store.AppendCalls);
    }

    [Fact]
    public void Given_Disposed_When_StateChangedOrSettingsChange_Then_Ignored()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        var recorder = Create(settings);
        recorder.Dispose();
        settings.Update(s => s with { HistoryEnabled = true });

        recorder.OnStateChanged(Change([], [Usage("a")]));

        Assert.Equal(0, _store.AppendCalls);
        Assert.Empty(_store.Cutoffs);
    }

    [Fact]
    public void Given_SettingsServiceKeepingHandlers_When_ChangedAfterDispose_Then_RetentionIsNotApplied()
    {
        var settings = new StickySettingsService(AppSettings.Default);
        var recorder = Create(settings);
        recorder.Dispose();

        settings.Raise(AppSettings.Default, Enabled());

        Assert.Empty(_store.Cutoffs);
    }

    /// <summary>Settings service that keeps its handlers after unsubscribe, to simulate a change racing with Dispose.</summary>
    private sealed class StickySettingsService(AppSettings initial) : ISettingsService
    {
        private EventHandler<SettingsChangedEventArgs>? _handlers;

        public event EventHandler<SettingsChangedEventArgs>? SettingsChanged
        {
            add => _handlers += value;
            remove
            {
                // Intentionally keeps the handler.
            }
        }

        public AppSettings Current { get; } = initial;

        public void Update(Func<AppSettings, AppSettings> change) => throw new NotSupportedException();

        public bool Flush() => true;

        public void Raise(AppSettings previous, AppSettings current) =>
            _handlers?.Invoke(this, new SettingsChangedEventArgs(previous, current));
    }
}
