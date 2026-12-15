namespace CamMicIndicator.Core.Platform;

/// <summary>
/// Write access to <c>HKEY_CURRENT_USER</c> (RNF02: never HKLM), so the StartupService (ATV-16) can be tested without the
/// real registry. Paths are relative to HKCU, like in <see cref="IRegistryReader"/>.
/// </summary>
/// <remarks>Failures are logged and reported by the return value; nothing is thrown.</remarks>
public interface IRegistryWriter
{
    /// <summary>Writes a <c>REG_SZ</c> value, creating the key when it is missing. False when the write failed.</summary>
    bool SetString(string keyPath, string valueName, string value);

    /// <summary>Deletes a value. A missing key or value counts as deleted. False when the delete failed.</summary>
    bool DeleteValue(string keyPath, string valueName);
}
