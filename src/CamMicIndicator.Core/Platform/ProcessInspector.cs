namespace CamMicIndicator.Core.Platform;

/// <summary>
/// Real <see cref="IProcessInspector"/> (ATV-07): PID → executable path, package family name and whether the process
/// is still running. Processes are opened only with <c>PROCESS_QUERY_LIMITED_INFORMATION</c>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>A process is identified by its PID and its start time, so a reused PID is never taken for the old process.</item>
/// <item>The executable path and the package family name are cached by (PID, start time): every call still opens the
/// process to confirm that it is running, but the path and the package are read only once per process.</item>
/// <item>Policy for processes that exist but cannot be inspected (access denied, protected process, another session):
/// they are reported as <see cref="ProcessStatus.AccessDenied"/> and count as running, so the providers keep their
/// usage with a generic name. In a privacy indicator, hiding a usage is worse than showing a generic name.</item>
/// <item>Thread-safe; never throws for a specific process.</item>
/// </list>
/// </remarks>
public sealed class ProcessInspector : IProcessInspector
{
    /// <summary>Most processes kept in the cache; when full, the cache starts over.</summary>
    internal const int DefaultCacheCapacity = 256;

    private readonly IProcessQueryApi _api;
    private readonly int _cacheCapacity;
    private readonly Lock _cacheLock = new();

    // By PID; an entry with another start time belongs to an older process that had the same PID.
    private readonly Dictionary<int, CacheEntry> _cache = [];

    public ProcessInspector()
        : this(new Win32ProcessQueryApi(), DefaultCacheCapacity)
    {
    }

    /// <summary>Lets the tests replace the Windows API.</summary>
    internal ProcessInspector(IProcessQueryApi api, int cacheCapacity)
    {
        _api = api ?? throw new ArgumentNullException(nameof(api));
        ArgumentOutOfRangeException.ThrowIfLessThan(cacheCapacity, 1);
        _cacheCapacity = cacheCapacity;
    }

    /// <summary>Number of processes in the cache.</summary>
    internal int CachedCount
    {
        get
        {
            lock (_cacheLock)
            {
                return _cache.Count;
            }
        }
    }

    public ProcessSnapshot Inspect(int processId)
    {
        if (processId <= 0)
        {
            return new ProcessSnapshot(processId, ProcessStatus.NotRunning, null, null, null);
        }

        using var process = _api.Open(processId, out var failure);
        if (process is null)
        {
            return new ProcessSnapshot(processId, ToStatus(failure), null, null, null);
        }

        if (process.HasExited())
        {
            return new ProcessSnapshot(processId, ProcessStatus.NotRunning, null, null, null);
        }

        var startTimeUtc = process.ReadStartTimeUtc();
        var identity = GetIdentity(processId, startTimeUtc, process);
        return identity is null
            ? new ProcessSnapshot(processId, ProcessStatus.AccessDenied, startTimeUtc, null, null)
            : new ProcessSnapshot(processId, ProcessStatus.Running, startTimeUtc, identity.ExecutablePath, identity.PackageFamilyName);
    }

    public bool IsRunning(int processId, DateTime? startTimeUtc)
    {
        if (processId <= 0)
        {
            return false;
        }

        using var process = _api.Open(processId, out var failure);
        if (process is null)
        {
            // A process that exists but cannot be opened is still running (see the access-denied policy).
            return failure == ProcessOpenFailure.AccessDenied;
        }

        if (process.HasExited())
        {
            return false;
        }

        if (startTimeUtc is not { } expected)
        {
            return true;
        }

        // A start time that cannot be read does not prove that the PID was reused, so the usage is kept.
        return process.ReadStartTimeUtc() is not { } actual || actual == expected;
    }

    private static ProcessStatus ToStatus(ProcessOpenFailure failure) =>
        failure == ProcessOpenFailure.AccessDenied ? ProcessStatus.AccessDenied : ProcessStatus.NotRunning;

    /// <summary>The path and package of the process, from the cache when it is the same process; null when unreadable.</summary>
    private ProcessIdentity? GetIdentity(int processId, DateTime? startTimeUtc, IQueriedProcess process)
    {
        if (startTimeUtc is { } cachedStart)
        {
            lock (_cacheLock)
            {
                if (_cache.TryGetValue(processId, out var cached) && cached.StartTimeUtc == cachedStart)
                {
                    return cached.Identity;
                }
            }
        }

        var path = process.ReadImagePath();
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        var identity = new ProcessIdentity(path, process.ReadPackageFamilyName());

        // Without a start time the process cannot be told apart from a later one with the same PID: not cached.
        if (startTimeUtc is { } start)
        {
            Store(processId, new CacheEntry(start, identity));
        }

        return identity;
    }

    private void Store(int processId, CacheEntry entry)
    {
        lock (_cacheLock)
        {
            if (_cache.Count >= _cacheCapacity && !_cache.ContainsKey(processId))
            {
                _cache.Clear();
            }

            // Replaces the entry of an older process with the same PID.
            _cache[processId] = entry;
        }
    }

    private sealed record ProcessIdentity(string ExecutablePath, string? PackageFamilyName);

    private readonly record struct CacheEntry(DateTime StartTimeUtc, ProcessIdentity Identity);
}
