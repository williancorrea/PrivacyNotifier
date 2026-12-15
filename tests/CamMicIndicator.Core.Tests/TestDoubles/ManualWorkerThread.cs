using CamMicIndicator.Core.Threading;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>
/// Worker that runs <see cref="Invoke"/> inline on the calling thread and keeps posted work until the test calls
/// <see cref="RunPending"/>.
/// </summary>
internal sealed class ManualWorkerThread : IWorkerThread
{
    private readonly Queue<Action> _pending = new();

    public bool IsCurrentThread { get; set; }

    public bool IsDisposed { get; private set; }

    public int DisposeCount { get; private set; }

    public int InvokeCount { get; private set; }

    public int PendingCount => _pending.Count;

    /// <summary>Thrown by every <see cref="Invoke"/> call when set.</summary>
    public Exception? InvokeFailure { get; set; }

    public void Post(Action work)
    {
        if (IsDisposed)
        {
            return;
        }

        _pending.Enqueue(work);
    }

    public void Invoke(Action work)
    {
        InvokeCount++;
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        if (InvokeFailure is not null)
        {
            throw InvokeFailure;
        }

        work();
    }

    public void Dispose()
    {
        DisposeCount++;
        IsDisposed = true;
    }

    /// <summary>Runs the posted work in order, including work posted meanwhile, until none is left.</summary>
    public void RunPending()
    {
        while (_pending.Count > 0)
        {
            _pending.Dequeue().Invoke();
        }
    }
}
