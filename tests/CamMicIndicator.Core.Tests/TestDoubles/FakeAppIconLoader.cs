using CamMicIndicator.Core.Apps;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>
/// Icon loader that records its calls. By default it returns an image whose source is the path; a path can be
/// configured to return null or to throw.
/// </summary>
internal sealed class FakeAppIconLoader : IAppIconLoader<TestImage>
{
    private readonly Lock _sync = new();
    private readonly List<(string Path, int SizePx)> _executableCalls = [];
    private readonly List<(string Path, int SizePx)> _imageCalls = [];
    private readonly HashSet<string> _nullPaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _throwingPaths = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<(string Path, int SizePx)> ExecutableCalls
    {
        get
        {
            lock (_sync)
            {
                return [.. _executableCalls];
            }
        }
    }

    public IReadOnlyList<(string Path, int SizePx)> ImageCalls
    {
        get
        {
            lock (_sync)
            {
                return [.. _imageCalls];
            }
        }
    }

    public void SetReturnsNull(string path)
    {
        lock (_sync)
        {
            _nullPaths.Add(path);
        }
    }

    public void SetThrowing(string path)
    {
        lock (_sync)
        {
            _throwingPaths.Add(path);
        }
    }

    public TestImage? LoadExecutableIcon(string executablePath, int sizePx)
    {
        lock (_sync)
        {
            _executableCalls.Add((executablePath, sizePx));
            return Load(executablePath, sizePx);
        }
    }

    public TestImage? LoadImageFile(string imagePath, int sizePx)
    {
        lock (_sync)
        {
            _imageCalls.Add((imagePath, sizePx));
            return Load(imagePath, sizePx);
        }
    }

    private TestImage? Load(string path, int sizePx)
    {
        if (_throwingPaths.Contains(path))
        {
            throw new InvalidOperationException($"Loading '{path}' failed.");
        }

        return _nullPaths.Contains(path) ? null : new TestImage(path, sizePx);
    }
}
