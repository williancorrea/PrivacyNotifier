using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Package info reader backed by a dictionary; unknown packages are reported as not found.</summary>
internal sealed class FakePackageInfoReader : IPackageInfoReader
{
    private readonly Dictionary<string, string?> _names = new(StringComparer.Ordinal);
    private readonly HashSet<string> _throwing = new(StringComparer.Ordinal);
    private readonly List<string> _calls = [];

    public IReadOnlyList<string> Calls
    {
        get
        {
            lock (_calls)
            {
                return [.. _calls];
            }
        }
    }

    public void Set(string packageFamilyName, string? displayName) => _names[packageFamilyName] = displayName;

    public void SetThrowing(string packageFamilyName) => _throwing.Add(packageFamilyName);

    public string? GetDisplayName(string packageFamilyName)
    {
        lock (_calls)
        {
            _calls.Add(packageFamilyName);
        }

        if (_throwing.Contains(packageFamilyName))
        {
            throw new InvalidOperationException($"Reading package '{packageFamilyName}' failed.");
        }

        return _names.GetValueOrDefault(packageFamilyName);
    }
}
