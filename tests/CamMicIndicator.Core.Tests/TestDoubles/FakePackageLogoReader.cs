using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Package logo reader backed by a dictionary; unknown packages are reported as not found.</summary>
internal sealed class FakePackageLogoReader : IPackageLogoReader
{
    private readonly Lock _sync = new();
    private readonly Dictionary<string, string?> _paths = new(StringComparer.Ordinal);
    private readonly HashSet<string> _throwing = new(StringComparer.Ordinal);
    private readonly List<string> _calls = [];

    public IReadOnlyList<string> Calls
    {
        get
        {
            lock (_sync)
            {
                return [.. _calls];
            }
        }
    }

    public void Set(string packageFamilyName, string? logoPath)
    {
        lock (_sync)
        {
            _paths[packageFamilyName] = logoPath;
        }
    }

    public void SetThrowing(string packageFamilyName)
    {
        lock (_sync)
        {
            _throwing.Add(packageFamilyName);
        }
    }

    public string? GetLogoPath(string packageFamilyName)
    {
        lock (_sync)
        {
            _calls.Add(packageFamilyName);
            if (_throwing.Contains(packageFamilyName))
            {
                throw new InvalidOperationException($"Reading package '{packageFamilyName}' failed.");
            }

            return _paths.GetValueOrDefault(packageFamilyName);
        }
    }
}
