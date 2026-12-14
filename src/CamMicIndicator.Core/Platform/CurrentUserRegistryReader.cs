using System.Security;
using CamMicIndicator.Core.Diagnostics;
using Microsoft.Win32;

namespace CamMicIndicator.Core.Platform;

/// <summary><see cref="IRegistryReader"/> over the real <c>HKEY_CURRENT_USER</c>; never opens a key for writing.</summary>
public sealed class CurrentUserRegistryReader(IDebugLog log) : IRegistryReader
{
    private readonly IDebugLog _log = log ?? throw new ArgumentNullException(nameof(log));

    public bool KeyExists(string keyPath) => Read(keyPath, key => key is not null, false);

    public IReadOnlyList<string> GetSubKeyNames(string keyPath) =>
        Read<IReadOnlyList<string>>(keyPath, key => key?.GetSubKeyNames() ?? [], []);

    public object? GetValue(string keyPath, string valueName)
    {
        ArgumentNullException.ThrowIfNull(valueName);

        return Read(keyPath, key => key?.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames), null);
    }

    private T Read<T>(string keyPath, Func<RegistryKey?, T> read, T fallback)
    {
        ArgumentNullException.ThrowIfNull(keyPath);

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(keyPath, writable: false);
            return read(key);
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            _log.Write($"Registry read failed for 'HKCU\\{keyPath}'.", ex);
            return fallback;
        }
    }
}
