namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>
/// Time provider whose timers never fire by themselves: the test fires the captured callbacks, even those of disposed
/// timers (a tick in flight), or makes timer creation fail.
/// </summary>
internal sealed class CapturingTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    private readonly List<(TimerCallback Callback, object? State)> _callbacks = [];

    public Exception? ThrowOnCreateTimer { get; set; }

    public int DisposedTimerCount { get; private set; }

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => utcNow;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        if (ThrowOnCreateTimer is not null)
        {
            throw ThrowOnCreateTimer;
        }

        _callbacks.Add((callback, state));
        return new CapturedTimer(this);
    }

    /// <summary>Invokes every callback ever captured.</summary>
    public void FireAll()
    {
        foreach (var (callback, state) in _callbacks.ToList())
        {
            callback(state);
        }
    }

    private sealed class CapturedTimer(CapturingTimeProvider owner) : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose() => owner.DisposedTimerCount++;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
