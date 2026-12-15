using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>File version reader backed by a dictionary; unknown paths are reported as missing files.</summary>
internal sealed class FakeFileVersionReader : IFileVersionReader
{
    private readonly Dictionary<string, FileVersionDetails> _details = new(StringComparer.Ordinal);
    private readonly HashSet<string> _throwing = new(StringComparer.Ordinal);
    private int _readCount;

    public int ReadCount => Volatile.Read(ref _readCount);

    public void Set(string path, string? fileDescription, string? productName) =>
        _details[path] = new FileVersionDetails(fileDescription, productName);

    public void SetThrowing(string path) => _throwing.Add(path);

    public FileVersionDetails? Read(string path)
    {
        Interlocked.Increment(ref _readCount);
        if (_throwing.Contains(path))
        {
            throw new IOException($"Reading '{path}' failed.");
        }

        return _details.TryGetValue(path, out var details) ? details : null;
    }
}
