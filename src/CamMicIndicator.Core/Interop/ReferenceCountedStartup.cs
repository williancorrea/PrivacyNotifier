namespace CamMicIndicator.Core.Interop;

/// <summary>
/// Runs a global startup once for the first user and the matching shutdown when the last user leaves (e.g.
/// <c>MFStartup</c>/<c>MFShutdown</c>), so several components can share the same native runtime.
/// </summary>
public sealed class ReferenceCountedStartup
{
    private readonly Lock _sync = new();
    private readonly Action _startup;
    private readonly Action _shutdown;
    private int _count;

    public ReferenceCountedStartup(Action startup, Action shutdown)
    {
        _startup = startup ?? throw new ArgumentNullException(nameof(startup));
        _shutdown = shutdown ?? throw new ArgumentNullException(nameof(shutdown));
    }

    /// <summary>Number of active leases.</summary>
    public int Count
    {
        get
        {
            lock (_sync)
            {
                return _count;
            }
        }
    }

    /// <summary>
    /// Takes a lease; the first one runs the startup. Dispose the lease to release it (disposing twice does nothing).
    /// </summary>
    /// <exception cref="Exception">Whatever the startup throws; no lease is taken in that case.</exception>
    public IDisposable Acquire()
    {
        lock (_sync)
        {
            if (_count == 0)
            {
                _startup();
            }

            _count++;
        }

        return new Lease(this);
    }

    private void Release()
    {
        lock (_sync)
        {
            _count--;
            if (_count == 0)
            {
                _shutdown();
            }
        }
    }

    private sealed class Lease(ReferenceCountedStartup owner) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                owner.Release();
            }
        }
    }
}
