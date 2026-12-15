namespace CamMicIndicator.Core.Threading;

/// <summary>
/// A thread that runs work items one at a time, in the order they were queued (e.g. the MTA thread that owns the
/// WASAPI objects of the microphone provider).
/// </summary>
public interface IWorkerThread : IDisposable
{
    /// <summary>True when called from the worker thread itself.</summary>
    bool IsCurrentThread { get; }

    /// <summary>
    /// Queues <paramref name="work"/> and returns at once. Ignored after <see cref="IDisposable.Dispose"/>. An exception
    /// thrown by the work is logged and does not stop the thread.
    /// </summary>
    void Post(Action work);

    /// <summary>
    /// Runs <paramref name="work"/> on the worker thread and waits for it; runs it inline when called from the worker
    /// thread. The exception thrown by the work is rethrown to the caller.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The worker was disposed.</exception>
    void Invoke(Action work);
}
