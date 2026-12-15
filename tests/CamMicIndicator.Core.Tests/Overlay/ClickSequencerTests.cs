using CamMicIndicator.Core.Overlay;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class ClickSequencerTests
{
    private static readonly TimeSpan DoubleClickTime = TimeSpan.FromMilliseconds(500);
    private static readonly PixelSize Area = new(4, 6);
    private static readonly PixelPoint Origin = new(100, 100);

    private readonly ControllableTimeProvider _time = new();
    private readonly RecordingDebugLog _log = new();
    private readonly ClickSequencer _sequencer;
    private int _clicks;
    private int _doubleClicks;

    public ClickSequencerTests()
    {
        _sequencer = new ClickSequencer(DoubleClickTime, Area, _time, _log);
        _sequencer.Clicked += (_, _) => _clicks++;
        _sequencer.DoubleClicked += (_, _) => _doubleClicks++;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_NonPositiveDoubleClickTime_When_Created_Then_Throws(int milliseconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ClickSequencer(TimeSpan.FromMilliseconds(milliseconds), Area, _time, _log));
    }

    [Fact]
    public void Given_NegativeAreaWidth_When_Created_Then_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ClickSequencer(DoubleClickTime, new PixelSize(-1, 4), _time, _log));
    }

    [Fact]
    public void Given_NegativeAreaHeight_When_Created_Then_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ClickSequencer(DoubleClickTime, new PixelSize(4, -1), _time, _log));
    }

    [Fact]
    public void Given_NullTime_When_Created_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new ClickSequencer(DoubleClickTime, Area, null!, _log));
    }

    [Fact]
    public void Given_NullLog_When_Created_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new ClickSequencer(DoubleClickTime, Area, _time, null!));
    }

    [Fact]
    public void Given_ZeroSizedArea_When_Created_Then_Succeeds()
    {
        using var sequencer = new ClickSequencer(DoubleClickTime, new PixelSize(0, 0), _time, _log);

        Assert.False(sequencer.IsPending);
    }

    [Fact]
    public void Given_SingleClick_When_TimeElapses_Then_RaisesClickedOnlyAfterwards()
    {
        _sequencer.Register(Origin);

        Assert.True(_sequencer.IsPending);
        _time.Advance(DoubleClickTime - TimeSpan.FromMilliseconds(1));
        Assert.Equal(0, _clicks);
        Assert.True(_sequencer.IsPending);

        _time.Advance(TimeSpan.FromMilliseconds(1));

        Assert.Equal(1, _clicks);
        Assert.Equal(0, _doubleClicks);
        Assert.False(_sequencer.IsPending);
    }

    [Fact]
    public void Given_SecondClickInTimeAndArea_When_Register_Then_RaisesDoubleClickedOnly()
    {
        _sequencer.Register(Origin);
        _time.Advance(TimeSpan.FromMilliseconds(100));

        _sequencer.Register(new PixelPoint(101, 101));
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(1, _doubleClicks);
        Assert.Equal(0, _clicks);
        Assert.False(_sequencer.IsPending);
        Assert.Equal(0, _time.ActiveTimerCount);
    }

    [Fact]
    public void Given_SecondClickAtExactLimits_When_Register_Then_IsDoubleClick()
    {
        _sequencer.Register(Origin);
        _time.AdvanceClockOnly(DoubleClickTime);

        _sequencer.Register(new PixelPoint(102, 103));

        Assert.Equal(1, _doubleClicks);
        Assert.Equal(0, _clicks);
    }

    [Fact]
    public void Given_SecondClickAtNegativeLimits_When_Register_Then_IsDoubleClick()
    {
        _sequencer.Register(Origin);

        _sequencer.Register(new PixelPoint(98, 97));

        Assert.Equal(1, _doubleClicks);
    }

    [Fact]
    public void Given_SecondClickTooFarInX_When_Register_Then_FirstClickedAndSecondPending()
    {
        _sequencer.Register(Origin);

        _sequencer.Register(new PixelPoint(103, 100));

        Assert.Equal(1, _clicks);
        Assert.Equal(0, _doubleClicks);
        Assert.True(_sequencer.IsPending);
    }

    [Fact]
    public void Given_SecondClickTooFarInY_When_Register_Then_FirstClickedAndSecondPending()
    {
        _sequencer.Register(Origin);

        _sequencer.Register(new PixelPoint(100, 104));

        Assert.Equal(1, _clicks);
        Assert.Equal(0, _doubleClicks);
        Assert.True(_sequencer.IsPending);
    }

    [Fact]
    public void Given_SecondClickTooFarAndThenTimeElapses_When_Advance_Then_SecondClickedToo()
    {
        _sequencer.Register(Origin);
        _sequencer.Register(new PixelPoint(200, 200));

        _time.Advance(DoubleClickTime);

        Assert.Equal(2, _clicks);
        Assert.False(_sequencer.IsPending);
    }

    [Fact]
    public void Given_SecondClickTooLateBeforeTimerRuns_When_Register_Then_FirstClickedAndSecondPending()
    {
        _sequencer.Register(Origin);
        _time.AdvanceClockOnly(DoubleClickTime + TimeSpan.FromMilliseconds(1));

        _sequencer.Register(Origin);

        Assert.Equal(1, _clicks);
        Assert.Equal(0, _doubleClicks);
        Assert.True(_sequencer.IsPending);
    }

    [Fact]
    public void Given_OldTimerCallback_When_Fired_Then_IgnoredByGeneration()
    {
        _sequencer.Register(Origin);
        _sequencer.Register(new PixelPoint(200, 200));
        Assert.Equal(1, _clicks);

        _time.FireAll();

        Assert.Equal(2, _clicks);
    }

    [Fact]
    public void Given_PendingClick_When_Cancel_Then_DroppedAndNoClicked()
    {
        _sequencer.Register(Origin);

        _sequencer.Cancel();
        _time.FireAll();
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.False(_sequencer.IsPending);
        Assert.Equal(0, _clicks);
    }

    [Fact]
    public void Given_NothingPending_When_Cancel_Then_DoesNothing()
    {
        _sequencer.Cancel();

        Assert.False(_sequencer.IsPending);
        Assert.Equal(0, _clicks);
        Assert.Equal(0, _doubleClicks);
    }

    [Fact]
    public void Given_PendingClick_When_Dispose_Then_DroppedAndRegisterThrows()
    {
        _sequencer.Register(Origin);

        _sequencer.Dispose();
        _time.FireAll();

        Assert.Equal(0, _clicks);
        Assert.False(_sequencer.IsPending);
        Assert.Throws<ObjectDisposedException>(() => _sequencer.Register(Origin));
    }

    [Fact]
    public void Given_ThrowingClickedHandler_When_TimerFires_Then_LogsAndDoesNotPropagate()
    {
        using var sequencer = new ClickSequencer(DoubleClickTime, Area, _time, _log);
        sequencer.Clicked += (_, _) => throw new InvalidOperationException("boom");
        sequencer.Register(Origin);

        var exception = Record.Exception(() => _time.Advance(DoubleClickTime));

        Assert.Null(exception);
        Assert.Single(_log.Exceptions);
        Assert.IsType<InvalidOperationException>(_log.Exceptions[0]);
    }

    [Fact]
    public void Given_NoHandlers_When_ClicksAreRegistered_Then_DoesNotThrow()
    {
        using var sequencer = new ClickSequencer(DoubleClickTime, Area, _time, _log);

        var exception = Record.Exception(() =>
        {
            sequencer.Register(Origin);
            sequencer.Register(new PixelPoint(200, 200));
            sequencer.Register(new PixelPoint(200, 200));
            sequencer.Register(Origin);
            _time.Advance(DoubleClickTime);
        });

        Assert.Null(exception);
    }
}
