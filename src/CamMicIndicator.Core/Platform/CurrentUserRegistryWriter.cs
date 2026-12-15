using System.Security;
using CamMicIndicator.Core.Diagnostics;
using Microsoft.Win32;

namespace CamMicIndicator.Core.Platform;

/// <summary><see cref="IRegistryWriter"/> over the real <c>HKEY_CURRENT_USER</c>; it has no way to reach HKLM.</summary>
public sealed class CurrentUserRegistryWriter(IDebugLog log) : IRegistryWriter
{
    private readonly IDebugLog _log = log ?? throw new ArgumentNullException(nameof(log));

    public bool SetString(string keyPath, string valueName, string value)
    {
        ArgumentNullException.ThrowIfNull(keyPath);
        ArgumentNullException.ThrowIfNull(valueName);
        ArgumentNullException.ThrowIfNull(value);

        return Write(keyPath, valueName, "write", () =>
        {
            using var key = Registry.CurrentUser.CreateSubKey(keyPath, writable: true);
            key.SetValue(valueName, value, RegistryValueKind.String);
        });
    }

    public bool DeleteValue(string keyPath, string valueName)
    {
        ArgumentNullException.ThrowIfNull(keyPath);
        ArgumentNullException.ThrowIfNull(valueName);

        return Write(keyPath, valueName, "delete", () =>
        {
            using var key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true);
            key?.DeleteValue(valueName, throwOnMissingValue: false);
        });
    }

    private bool Write(string keyPath, string valueName, string operation, Action write)
    {
        try
        {
            write();
            return true;
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            _log.Write($"Registry {operation} failed for 'HKCU\\{keyPath}\\{valueName}'.", ex);
            return false;
        }
    }
}
