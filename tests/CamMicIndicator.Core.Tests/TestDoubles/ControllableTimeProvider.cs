namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>
/// Time provider with a virtual monotonic clock (timestamps in milliseconds) and one-shot timers. The test moves the
/// clock with <see cref="Advance"/> (fires the due timers) or <see cref="AdvanceClockOnly"/> (fires nothing, like a
/// timer thread that is late), and can invoke the callback of every timer ever created, even a disposed one.
/// </summary>
internal sealed class ControllableTimeProvider : TimeProvider
{
    private readonly List<ControllableTimer> _timers = [];
    private long _now;

    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.Utc;

    public override long TimestampFrequency => 1000;

    /// <summary>Timers created and not disposed yet.</summary>
    public int ActiveTimerCount => _timers.Count(t => !t.IsDisposed);

    public override long GetTimestamp() => _now;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ControllableTimer(callback, state, _now + (long)dueTime.TotalMilliseconds);
        _timers.Add(timer);
        return timer;
    }

    /// <summary>Moves the clock and fires the timers that became due.</summary>
    public void Advance(TimeSpan amount)
    {
        AdvanceClockOnly(amount);
        foreach (var timer in _timers.ToList())
        {
            if (!timer.IsDisposed && !timer.Fired && timer.Due <= _now)
            {
                timer.Fired = true;
                timer.Invoke();
            }
        }
    }

    /// <summary>Moves the clock without firing any timer.</summary>
    public void AdvanceClockOnly(TimeSpan amount) => _now += (long)amount.TotalMilliseconds;

    /// <summary>Invokes the callback of every timer ever created, disposed or not (a tick already in flight).</summary>
    public void FireAll()
    {
        foreach (var timer in _timers.ToList())
        {
            timer.Invoke();
        }
    }

    private sealed class ControllableTimer(TimerCallback callback, object? state, long due) : ITimer
    {
        public long Due { get; } = due;

        public bool IsDisposed { get; private set; }

        public bool Fired { get; set; }

        public void Invoke() => callback(state);

        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose() => IsDisposed = true;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
