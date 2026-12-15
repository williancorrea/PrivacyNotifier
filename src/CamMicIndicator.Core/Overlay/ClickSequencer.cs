using CamMicIndicator.Core.Diagnostics;

namespace CamMicIndicator.Core.Overlay;

/// <summary>
/// Tells a click from a double click of the floating icon (ATV-14), so the first click of a double click does not open
/// and close the panel. A click waits for the double-click time of Windows; a second click inside it, and inside the
/// double-click area around the first one, makes a double click instead.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Register"/> and <see cref="Cancel"/> are called on the UI thread. <see cref="DoubleClicked"/> is raised on
/// the caller's thread; <see cref="Clicked"/> on a timer thread, or on the caller's thread when a new click ends the wait
/// of the previous one (too late or too far for a double click). Handlers marshal to the UI thread themselves; a failing
/// handler on the timer thread is logged.
/// </para>
/// <para>A click on its way when <see cref="Cancel"/> or <see cref="Dispose"/> is called is dropped.</para>
/// </remarks>
public sealed class ClickSequencer : IDisposable
{
    private readonly TimeSpan _doubleClickTime;
    private readonly PixelSize _doubleClickArea;
    private readonly TimeProvider _time;
    private readonly IDebugLog _log;
    private readonly Lock _sync = new();

    private ITimer? _timer;
    private PixelPoint _pendingAt;
    private long _pendingTimestamp;

    // Incremented whenever the pending click ends, so a callback of an old timer is told apart from the current one.
    private long _generation;
    private bool _disposed;

    /// <param name="doubleClickTime">Longest time between the two clicks of a double click (<c>GetDoubleClickTime</c>).</param>
    /// <param name="doubleClickArea">
    /// Rectangle, centered on the first click, that the second click must hit (<c>SM_CXDOUBLECLK</c>, <c>SM_CYDOUBLECLK</c>).
    /// </param>
    /// <param name="time">Clock and timers (fake in the tests).</param>
    /// <param name="log">Debug log for a failing click handler.</param>
    public ClickSequencer(TimeSpan doubleClickTime, PixelSize doubleClickArea, TimeProvider time, IDebugLog log)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(doubleClickTime, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfNegative(doubleClickArea.Width);
        ArgumentOutOfRangeException.ThrowIfNegative(doubleClickArea.Height);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);

        _doubleClickTime = doubleClickTime;
        _doubleClickArea = doubleClickArea;
        _time = time;
        _log = log;
    }

    /// <summary>A single click: the double-click time passed without a second click.</summary>
    public event EventHandler? Clicked;

    /// <summary>A double click.</summary>
    public event EventHandler? DoubleClicked;

    /// <summary>True while a click waits to know whether it is a double click.</summary>
    public bool IsPending
    {
        get
        {
            lock (_sync)
            {
                return _timer is not null;
            }
        }
    }

    /// <summary>A click (button released without a drag) at <paramref name="at"/>, in physical screen pixels.</summary>
    public void Register(PixelPoint at)
    {
        bool isDouble;
        bool endsPrevious;
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var hadPending = _timer is not null;
            isDouble = hadPending && IsSecondClick(at);
            endsPrevious = hadPending && !isDouble;
            EndPending();
            if (!isDouble)
            {
                _pendingAt = at;
                _pendingTimestamp = _time.GetTimestamp();
                _timer = _time.CreateTimer(OnTimer, _generation, _doubleClickTime, Timeout.InfiniteTimeSpan);
            }
        }

        // The previous click was too late or too far to make a double click: it was a click of its own.
        if (endsPrevious)
        {
            Clicked?.Invoke(this, EventArgs.Empty);
        }

        if (isDouble)
        {
            DoubleClicked?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Drops the click that is waiting, e.g. when a drag starts. Does nothing when none is.</summary>
    public void Cancel()
    {
        lock (_sync)
        {
            EndPending();
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            EndPending();
            _disposed = true;
        }
    }

    private bool IsSecondClick(PixelPoint at) =>
        _time.GetElapsedTime(_pendingTimestamp) <= _doubleClickTime
        && Math.Abs(at.X - _pendingAt.X) <= _doubleClickArea.Width / 2
        && Math.Abs(at.Y - _pendingAt.Y) <= _doubleClickArea.Height / 2;

    private void EndPending()
    {
        _timer?.Dispose();
        _timer = null;
        _generation++;
    }

    private void OnTimer(object? state)
    {
        lock (_sync)
        {
            if (_timer is null || (long)state! != _generation)
            {
                return;
            }

            EndPending();
        }

        try
        {
            Clicked?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            _log.Write("Floating icon click handler failed.", exception);
        }
    }
}
