using CamMicIndicator.Core.Diagnostics;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Debug log that records every message and lets a test await a message without polling.</summary>
internal sealed class RecordingDebugLog : IDebugLog
{
    private readonly Lock _sync = new();
    private readonly List<string> _messages = [];
    private readonly List<Exception> _exceptions = [];
    private readonly List<(Func<string, bool> Predicate, TaskCompletionSource Source)> _waiters = [];

    public bool IsEnabled => true;

    public IReadOnlyList<string> Messages
    {
        get
        {
            lock (_sync)
            {
                return [.. _messages];
            }
        }
    }

    public IReadOnlyList<Exception> Exceptions
    {
        get
        {
            lock (_sync)
            {
                return [.. _exceptions];
            }
        }
    }

    public void Write(string message) => Record(message, null);

    public void Write(string message, Exception exception) => Record(message, exception);

    /// <summary>Completes when a message matching the predicate has been (or already was) written.</summary>
    public Task WaitForAsync(Func<string, bool> predicate)
    {
        lock (_sync)
        {
            if (_messages.Any(predicate))
            {
                return Task.CompletedTask;
            }

            var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiters.Add((predicate, source));
            return source.Task;
        }
    }

    private void Record(string message, Exception? exception)
    {
        lock (_sync)
        {
            _messages.Add(message);
            if (exception is not null)
            {
                _exceptions.Add(exception);
            }

            foreach (var waiter in _waiters.Where(w => w.Predicate(message)).ToList())
            {
                waiter.Source.TrySetResult();
                _waiters.Remove(waiter);
            }
        }
    }
}
