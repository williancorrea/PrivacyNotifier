using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Registry kept in memory; key paths are case-insensitive, as in the real registry.</summary>
internal sealed class InMemoryRegistryReader : IRegistryReader
{
    private readonly Dictionary<string, Dictionary<string, object>> _keys = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates the key and its parents.</summary>
    public InMemoryRegistryReader AddKey(string keyPath)
    {
        var path = Normalize(keyPath);
        while (path.Length > 0)
        {
            _keys.TryAdd(path, new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase));
            var separator = path.LastIndexOf('\\');
            path = separator < 0 ? string.Empty : path[..separator];
        }

        return this;
    }

    /// <summary>Creates the key if needed and sets the value.</summary>
    public InMemoryRegistryReader SetValue(string keyPath, string valueName, object value)
    {
        AddKey(keyPath);
        _keys[Normalize(keyPath)][valueName] = value;
        return this;
    }

    /// <summary>Removes the value; a missing key or value is ignored.</summary>
    public InMemoryRegistryReader RemoveValue(string keyPath, string valueName)
    {
        if (_keys.TryGetValue(Normalize(keyPath), out var values))
        {
            values.Remove(valueName);
        }

        return this;
    }

    public bool KeyExists(string keyPath) => _keys.ContainsKey(Normalize(keyPath));

    public IReadOnlyList<string> GetSubKeyNames(string keyPath)
    {
        var prefix = Normalize(keyPath) + '\\';
        return _keys.Keys
            .Where(path => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && path.IndexOf('\\', prefix.Length) < 0)
            .Select(path => path[prefix.Length..])
            .ToList();
    }

    public object? GetValue(string keyPath, string valueName) =>
        _keys.TryGetValue(Normalize(keyPath), out var values) && values.TryGetValue(valueName, out var value) ? value : null;

    private static string Normalize(string keyPath) => keyPath.Trim('\\');
}
