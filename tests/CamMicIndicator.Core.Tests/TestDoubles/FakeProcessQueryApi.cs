using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Windows process API backed by configurable per-PID processes, with counters for the calls it receives.</summary>
internal sealed class FakeProcessQueryApi : IProcessQueryApi
{
    private readonly Dictionary<int, FakeQueriedProcess> _processes = [];
    private readonly Dictionary<int, ProcessOpenFailure> _failures = [];
    private readonly List<FakeQueriedProcess> _opened = [];

    /// <summary>Calls to <see cref="Open"/>.</summary>
    public int OpenCount { get; private set; }

    /// <summary>Handles returned by <see cref="Open"/> and not disposed yet.</summary>
    public int UndisposedCount => _opened.Count(p => !p.IsDisposed);

    /// <summary>Handles returned by <see cref="Open"/>.</summary>
    public int OpenedHandleCount => _opened.Count;

    public int PathReadCount { get; private set; }

    public int PackageReadCount { get; private set; }

    /// <summary>Adds (or replaces) a process that opens normally.</summary>
    public FakeQueriedProcess AddProcess(
        int processId,
        string? imagePath,
        DateTime? startTimeUtc,
        string? packageFamilyName = null)
    {
        var process = new FakeQueriedProcess(this)
        {
            ImagePath = imagePath,
            StartTimeUtc = startTimeUtc,
            PackageFamilyName = packageFamilyName,
        };
        _processes[processId] = process;
        _failures.Remove(processId);
        return process;
    }

    /// <summary>Makes <see cref="Open"/> fail for the PID.</summary>
    public void SetOpenFailure(int processId, ProcessOpenFailure failure)
    {
        _failures[processId] = failure;
        _processes.Remove(processId);
    }

    public IQueriedProcess? Open(int processId, out ProcessOpenFailure failure)
    {
        OpenCount++;
        if (_processes.TryGetValue(processId, out var process))
        {
            // Each call gets its own handle that shares the configuration of the process.
            var handle = new FakeQueriedProcess(this)
            {
                ImagePath = process.ImagePath,
                StartTimeUtc = process.StartTimeUtc,
                PackageFamilyName = process.PackageFamilyName,
                Exited = process.Exited,
            };
            _opened.Add(handle);
            failure = ProcessOpenFailure.None;
            return handle;
        }

        failure = _failures.GetValueOrDefault(processId, ProcessOpenFailure.NotFound);
        return null;
    }

    internal void OnPathRead() => PathReadCount++;

    internal void OnPackageRead() => PackageReadCount++;
}

/// <summary>A fake process handle; its values are copied from the process configured in <see cref="FakeProcessQueryApi"/>.</summary>
internal sealed class FakeQueriedProcess(FakeProcessQueryApi owner) : IQueriedProcess
{
    public string? ImagePath { get; set; }

    public DateTime? StartTimeUtc { get; set; }

    public string? PackageFamilyName { get; set; }

    public bool Exited { get; set; }

    public bool IsDisposed { get; private set; }

    public bool HasExited() => Exited;

    public DateTime? ReadStartTimeUtc() => StartTimeUtc;

    public string? ReadImagePath()
    {
        owner.OnPathRead();
        return ImagePath;
    }

    public string? ReadPackageFamilyName()
    {
        owner.OnPackageRead();
        return PackageFamilyName;
    }

    public void Dispose() => IsDisposed = true;
}
