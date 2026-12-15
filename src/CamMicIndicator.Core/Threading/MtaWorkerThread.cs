using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using CamMicIndicator.Core.Diagnostics;

namespace CamMicIndicator.Core.Threading;

/// <summary>
/// Dedicated background thread in the multithreaded apartment (MTA). COM objects that must be created and released on
/// an MTA thread (e.g. WASAPI session notifications) live on it, away from the UI thread.
/// </summary>
/// <remarks>
/// <see cref="Dispose"/> lets the queued work run, then waits for the thread to end (unless called from the thread
/// itself, which cannot wait for itself).
/// </remarks>
public sealed class MtaWorkerThread : IWorkerThread
{
    private readonly object _gate = new();
    private readonly Queue<Action> _queue = new();
    private readonly Thread _thread;
    private readonly IDebugLog _log;
    private bool _completed;

    public MtaWorkerThread(string name, IDebugLog log)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _thread = new Thread(Run) { Name = name, IsBackground = true };
        _thread.SetApartmentState(ApartmentState.MTA);
        _thread.Start();
    }

    public bool IsCurrentThread => Thread.CurrentThread == _thread;

    public void Post(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);
        TryEnqueue(work);
    }

    public void Invoke(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);
        if (IsCurrentThread)
        {
            work();
            return;
        }

        using var done = new ManualResetEventSlim();
        ExceptionDispatchInfo? failure = null;
        var queued = TryEnqueue(() =>
        {
            try
            {
                work();
            }
            catch (Exception ex)
            {
                // Rethrown on the caller's thread with the original stack trace.
                failure = ExceptionDispatchInfo.Capture(ex);
            }
            finally
            {
                done.Set();
            }
        });

        ObjectDisposedException.ThrowIf(!queued, this);
        done.Wait();
        failure?.Throw();
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_completed)
            {
                return;
            }

            _completed = true;
            Monitor.PulseAll(_gate);
        }

        if (!IsCurrentThread)
        {
            _thread.Join();
        }
    }

    private bool TryEnqueue(Action work)
    {
        lock (_gate)
        {
            if (_completed)
            {
                return false;
            }

            _queue.Enqueue(work);
            Monitor.Pulse(_gate);
            return true;
        }
    }

    private bool TryDequeue([NotNullWhen(true)] out Action? work)
    {
        lock (_gate)
        {
            while (_queue.Count == 0)
            {
                if (_completed)
                {
                    work = null;
                    return false;
                }

                Monitor.Wait(_gate);
            }

            work = _queue.Dequeue();
            return true;
        }
    }

    private void Run()
    {
        while (TryDequeue(out var work))
        {
            try
            {
                work();
            }
            catch (Exception ex)
            {
                _log.Write($"Unhandled exception on the worker thread '{_thread.Name}'; the thread keeps running.", ex);
            }
        }
    }
}
