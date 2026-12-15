namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>
/// UTC time provider whose clock only moves when the test advances it. Timers created through it fire, on the thread
/// that calls <see cref="Advance"/>, when the clock passes their due time.
/// </summary>
internal sealed class ManualTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    private readonly List<ManualTimer> _timers = [];
    private DateTimeOffset _utcNow = utcNow;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    /// <summary>Timers created and not disposed yet.</summary>
    public int ActiveTimerCount => _timers.Count;

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(this, callback, state);
        timer.Change(dueTime, period);
        _timers.Add(timer);
        return timer;
    }

    public void Advance(TimeSpan amount)
    {
        _utcNow += amount;
        foreach (var timer in _timers.ToList())
        {
            timer.FireDue(_utcNow);
        }
    }

    private sealed class ManualTimer(ManualTimeProvider owner, TimerCallback callback, object? state) : ITimer
    {
        private DateTimeOffset? _due;
        private TimeSpan _period;

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            _due = dueTime == Timeout.InfiniteTimeSpan ? null : owner._utcNow + dueTime;
            _period = period;
            return true;
        }

        public void FireDue(DateTimeOffset now)
        {
            while (_due is { } due && due <= now && owner._timers.Contains(this))
            {
                _due = _period > TimeSpan.Zero ? due + _period : null;
                callback(state);
            }
        }

        public void Dispose() => owner._timers.Remove(this);

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
