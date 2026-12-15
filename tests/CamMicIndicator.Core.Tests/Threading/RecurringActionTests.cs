using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Tests.TestDoubles;
using CamMicIndicator.Core.Threading;

namespace CamMicIndicator.Core.Tests.Threading;

public sealed class RecurringActionTests
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly ManualTimeProvider _time = new(Now);
    private readonly RecordingDebugLog _log = new();
    private int _calls;

    private RecurringAction Create(Action? action = null, TimeProvider? time = null) =>
        new(action ?? (() => _calls++), Interval, time ?? _time, _log);

    [Fact]
    public void Given_NullAction_When_Constructed_Then_ThrowsArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => new RecurringAction(null!, Interval, _time, _log));

    [Fact]
    public void Given_NullTime_When_Constructed_Then_ThrowsArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => new RecurringAction(() => { }, Interval, null!, _log));

    [Fact]
    public void Given_NullLog_When_Constructed_Then_ThrowsArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => new RecurringAction(() => { }, Interval, _time, (IDebugLog)null!));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_NonPositiveInterval_When_Constructed_Then_ThrowsArgumentOutOfRangeException(int seconds) =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RecurringAction(() => { }, TimeSpan.FromSeconds(seconds), _time, _log));

    [Fact]
    public void Given_NewInstance_When_ReadIsRunning_Then_ReturnsFalse()
    {
        using var sut = Create();

        Assert.False(sut.IsRunning);
        Assert.Equal(0, _time.ActiveTimerCount);
    }

    [Fact]
    public void Given_Started_When_ReadIsRunning_Then_ReturnsTrue()
    {
        using var sut = Create();

        sut.Start();

        Assert.True(sut.IsRunning);
    }

    [Fact]
    public void Given_Started_When_Stopped_Then_IsRunningIsFalse()
    {
        using var sut = Create();
        sut.Start();

        sut.Stop();

        Assert.False(sut.IsRunning);
        Assert.Equal(0, _time.ActiveTimerCount);
    }

    [Fact]
    public void Given_Started_When_TimeAdvancesLessThanInterval_Then_ActionDoesNotRun()
    {
        using var sut = Create();
        sut.Start();

        _time.Advance(Interval - TimeSpan.FromMilliseconds(1));

        Assert.Equal(0, _calls);
    }

    [Fact]
    public void Given_Started_When_IntervalElapses_Then_ActionRunsOnce()
    {
        using var sut = Create();
        sut.Start();

        _time.Advance(Interval);

        Assert.Equal(1, _calls);
    }

    [Fact]
    public void Given_Started_When_SeveralIntervalsElapse_Then_ActionRunsEachInterval()
    {
        using var sut = Create();
        sut.Start();

        _time.Advance(Interval);
        _time.Advance(Interval);
        _time.Advance(Interval);

        Assert.Equal(3, _calls);
    }

    [Fact]
    public void Given_Stopped_When_TimeAdvances_Then_ActionDoesNotRun()
    {
        using var sut = Create();
        sut.Start();
        _time.Advance(Interval);

        sut.Stop();
        _time.Advance(Interval * 3);

        Assert.Equal(1, _calls);
    }

    [Fact]
    public void Given_Started_When_StartedAgain_Then_OnlyOneTimerRuns()
    {
        using var sut = Create();
        sut.Start();

        sut.Start();
        _time.Advance(Interval);

        Assert.Equal(1, _time.ActiveTimerCount);
        Assert.Equal(1, _calls);
    }

    [Fact]
    public void Given_NotStarted_When_Stopped_Then_NothingHappens()
    {
        using var sut = Create();

        sut.Stop();

        Assert.False(sut.IsRunning);
    }

    [Fact]
    public void Given_StartedAndStopped_When_StartedAgain_Then_ActionRunsAgain()
    {
        using var sut = Create();
        sut.Start();
        sut.Stop();

        sut.Start();
        _time.Advance(Interval);

        Assert.True(sut.IsRunning);
        Assert.Equal(1, _calls);
    }

    [Fact]
    public void Given_CallbackOfStoppedTimer_When_RestartedAndFired_Then_OnlyCurrentTimerRuns()
    {
        var capturing = new CapturingTimeProvider(Now);
        using var sut = Create(time: capturing);
        sut.Start();
        sut.Stop();
        sut.Start();

        capturing.FireAll();

        Assert.Equal(1, _calls);
    }

    [Fact]
    public void Given_CallbackInFlight_When_StoppedBeforeItRuns_Then_ActionIsSkipped()
    {
        var capturing = new CapturingTimeProvider(Now);
        using var sut = Create(time: capturing);
        sut.Start();
        sut.Stop();

        capturing.FireAll();

        Assert.Equal(0, _calls);
    }

    [Fact]
    public void Given_ActionThrows_When_TickRuns_Then_ExceptionIsLoggedAndNextTickStillRuns()
    {
        var failure = new InvalidOperationException("boom");
        using var sut = Create(() =>
        {
            _calls++;
            if (_calls == 1)
            {
                throw failure;
            }
        });
        sut.Start();

        _time.Advance(Interval);
        _time.Advance(Interval);

        Assert.Equal(2, _calls);
        Assert.Single(_log.Messages);
        Assert.Contains("failed", _log.Messages[0]);
        Assert.Same(failure, Assert.Single(_log.Exceptions));
        Assert.True(sut.IsRunning);
    }

    [Fact]
    public void Given_Started_When_Disposed_Then_TimerStopsAndActionDoesNotRun()
    {
        var sut = Create();
        sut.Start();

        sut.Dispose();
        _time.Advance(Interval * 2);

        Assert.False(sut.IsRunning);
        Assert.Equal(0, _time.ActiveTimerCount);
        Assert.Equal(0, _calls);
    }

    [Fact]
    public void Given_Disposed_When_Started_Then_ThrowsObjectDisposedException()
    {
        var sut = Create();
        sut.Dispose();

        Assert.Throws<ObjectDisposedException>(sut.Start);
    }

    [Fact]
    public void Given_Disposed_When_StoppedOrDisposedAgain_Then_DoesNotThrow()
    {
        var sut = Create();
        sut.Dispose();

        var exception = Record.Exception(() =>
        {
            sut.Stop();
            sut.Dispose();
        });

        Assert.Null(exception);
    }
}
