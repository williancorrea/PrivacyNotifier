namespace CamMicIndicator.Core.Platform;

/// <summary>
/// Read-only access to <c>HKEY_CURRENT_USER</c>, so the services that read the registry (StartupService, ATV-16) can be
/// tested without the real registry. Paths are relative to HKCU, e.g. <c>Software\Microsoft\Windows\CurrentVersion\Run</c>.
/// </summary>
/// <remarks>A key or value that is missing or cannot be read is reported as missing; nothing is thrown.</remarks>
public interface IRegistryReader
{
    bool KeyExists(string keyPath);

    /// <summary>Names of the direct subkeys; empty when the key is missing.</summary>
    IReadOnlyList<string> GetSubKeyNames(string keyPath);

    /// <summary>
    /// The value as stored (<see cref="string"/>, <see cref="int"/>, <see cref="long"/>, <see cref="byte"/>[] or
    /// <see cref="string"/>[]), or null when the key or the value is missing. Environment variables are not expanded.
    /// </summary>
    object? GetValue(string keyPath, string valueName);
}
