using CamMicIndicator.Core.Diagnostics;

namespace CamMicIndicator.Core.Threading;

/// <summary>
/// Runs an action at a fixed interval only while started, e.g. the floating icon's topmost refresh, which must stop
/// while the icon is hidden (ATV-11). Without a running timer it costs nothing.
/// </summary>
/// <remarks>
/// The action runs on a timer thread (<see cref="TimeProvider"/>); it must marshal to the UI thread itself. A failing
/// action is logged and the next tick still runs. A tick already in flight when <see cref="Stop"/> is called is
/// skipped.
/// </remarks>
public sealed class RecurringAction : IDisposable
{
    private readonly Action _action;
    private readonly TimeSpan _interval;
    private readonly TimeProvider _time;
    private readonly IDebugLog _log;
    private readonly Lock _sync = new();

    private ITimer? _timer;

    // Incremented on every start, so a callback of a stopped timer is told apart from one of the current timer.
    private long _generation;
    private bool _disposed;

    public RecurringAction(Action action, TimeSpan interval, TimeProvider time, IDebugLog log)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(interval, TimeSpan.Zero);

        _action = action;
        _interval = interval;
        _time = time;
        _log = log;
    }

    /// <summary>True between <see cref="Start"/> and <see cref="Stop"/>.</summary>
    public bool IsRunning
    {
        get
        {
            lock (_sync)
            {
                return _timer is not null;
            }
        }
    }

    /// <summary>Runs the action every interval, the first time one interval from now. Does nothing when running.</summary>
    public void Start()
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_timer is not null)
            {
                return;
            }

            _generation++;
            _timer = _time.CreateTimer(OnTick, _generation, _interval, _interval);
        }
    }

    /// <summary>Stops the timer. Does nothing when stopped.</summary>
    public void Stop()
    {
        lock (_sync)
        {
            _timer?.Dispose();
            _timer = null;
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            Stop();
            _disposed = true;
        }
    }

    private void OnTick(object? state)
    {
        lock (_sync)
        {
            if (_timer is null || (long)state! != _generation)
            {
                return;
            }
        }

        try
        {
            _action();
        }
        catch (Exception exception)
        {
            _log.Write("Recurring action failed; it runs again on the next tick.", exception);
        }
    }
}
