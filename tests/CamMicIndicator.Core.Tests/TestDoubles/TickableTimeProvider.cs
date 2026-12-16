namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>
/// UTC clock set by the test, with one-shot timers that can be rescheduled with <c>Change</c>. <see cref="Advance"/> moves
/// the clock and fires the due timers; <see cref="TickTimer.Fire"/> invokes a callback directly (stale or late ticks).
/// </summary>
internal sealed class TickableTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    private DateTimeOffset _utcNow = utcNow;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    /// <summary>Every timer ever created, in creation order.</summary>
    public List<TickTimer> Timers { get; } = [];

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new TickTimer(this, callback, state);
        timer.Change(dueTime, period);
        Timers.Add(timer);
        return timer;
    }

    /// <summary>Moves the clock without firing any timer (a timer thread that runs late).</summary>
    public void MoveClock(TimeSpan amount) => _utcNow += amount;

    /// <summary>Moves the clock and fires every armed timer that became due.</summary>
    public void Advance(TimeSpan amount)
    {
        _utcNow += amount;
        foreach (var timer in Timers.ToList())
        {
            if (timer.DueAt is { } due && due <= _utcNow && !timer.IsDisposed)
            {
                timer.Fire();
            }
        }
    }

    internal sealed class TickTimer(TickableTimeProvider owner, TimerCallback callback, object? state) : ITimer
    {
        /// <summary>When the timer fires; null when disarmed.</summary>
        public DateTimeOffset? DueAt { get; private set; }

        /// <summary>The last due time given to <c>Change</c>.</summary>
        public TimeSpan LastDueTime { get; private set; }

        public bool IsDisposed { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            LastDueTime = dueTime;
            DueAt = dueTime == Timeout.InfiniteTimeSpan ? null : owner._utcNow + dueTime;
            return true;
        }

        /// <summary>One-shot: disarms, then runs the callback, even if it is not due or was disposed.</summary>
        public void Fire()
        {
            DueAt = null;
            callback(state);
        }

        public void Dispose() => IsDisposed = true;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
