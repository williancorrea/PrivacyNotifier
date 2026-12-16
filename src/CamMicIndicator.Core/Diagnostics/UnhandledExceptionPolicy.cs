namespace CamMicIndicator.Core.Diagnostics;

/// <summary>
/// Decides what the app does with exceptions nobody caught (ATV-18): log them and keep the app alive when possible.
/// </summary>
/// <remarks>
/// An exception on the UI thread is handled (the app keeps running) unless more than <c>maxFailures</c> of them happen
/// within <c>window</c>: then the app is broken in a loop and is allowed to close, instead of spinning and filling the
/// log. An unobserved task exception never closes the app. An exception on any other thread always ends the process
/// (.NET rule); it is only logged. All methods are thread-safe.
/// </remarks>
public sealed class UnhandledExceptionPolicy
{
    /// <summary>UI thread exceptions tolerated within <see cref="DefaultWindow"/>.</summary>
    public const int DefaultMaxFailures = 5;

    /// <summary>Period in which <see cref="DefaultMaxFailures"/> UI thread exceptions are tolerated.</summary>
    public static readonly TimeSpan DefaultWindow = TimeSpan.FromMinutes(1);

    private readonly IDebugLog _log;
    private readonly TimeProvider _time;
    private readonly int _maxFailures;
    private readonly TimeSpan _window;
    private readonly Queue<DateTimeOffset> _recentFailures = new();
    private readonly Lock _sync = new();

    public UnhandledExceptionPolicy(IDebugLog log, TimeProvider time, int maxFailures, TimeSpan window)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxFailures, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(window, TimeSpan.Zero);

        _log = log;
        _time = time;
        _maxFailures = maxFailures;
        _window = window;
    }

    /// <summary>
    /// An exception reached the dispatcher of the UI thread. Returns true when it is handled and the app keeps running;
    /// false when there were too many of them in a short time and the app should close.
    /// </summary>
    public bool OnUiThreadException(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        int count;
        lock (_sync)
        {
            var now = _time.GetUtcNow();
            while (_recentFailures.Count > 0 && now - _recentFailures.Peek() >= _window)
            {
                _recentFailures.Dequeue();
            }

            _recentFailures.Enqueue(now);
            count = _recentFailures.Count;
        }

        if (count > _maxFailures)
        {
            _log.Write($"Unhandled exception on the UI thread ({count} within {_window}); closing the app.", exception);
            return false;
        }

        _log.Write($"Unhandled exception on the UI thread ({count} within {_window}); the app keeps running.", exception);
        return true;
    }

    /// <summary>A faulted task was collected without anyone reading its exception. The app keeps running.</summary>
    public void OnUnobservedTaskException(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        _log.Write("Unobserved task exception; the app keeps running.", exception);
    }

    /// <summary>
    /// An exception escaped a thread other than the UI thread (<see cref="AppDomain.UnhandledException"/>). The process
    /// cannot be kept alive; the exception is only logged.
    /// </summary>
    public void OnProcessException(object? exceptionObject, bool isTerminating)
    {
        var message = $"Unhandled exception in the process (terminating={isTerminating}).";
        if (exceptionObject is Exception exception)
        {
            _log.Write(message, exception);
        }
        else
        {
            _log.Write($"{message} Exception object: {exceptionObject ?? "null"}.");
        }
    }
}
