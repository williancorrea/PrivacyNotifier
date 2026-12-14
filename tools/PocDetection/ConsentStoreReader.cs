using System.Security;
using Microsoft.Win32;

namespace PocDetection;

/// <summary>
/// Read-only parser of the CapabilityAccessManager consent store (analysis, sections 4.1 and 4.6).
/// </summary>
internal sealed class ConsentStoreReader(ConsentStoreLocation location, Action<string> warn)
{
    private const string NonPackagedKeyName = "NonPackaged";
    private const string StartValueName = "LastUsedTimeStart";
    private const string StopValueName = "LastUsedTimeStop";

    public List<UsageEntry> ReadAll()
    {
        var entries = new List<UsageEntry>();
        foreach (var (hiveName, root) in location.Hives)
        {
            foreach (var (device, capability) in ConsentStoreLocation.Capabilities)
            {
                ReadCapability(entries, root, hiveName, device, capability);
            }
        }

        return entries;
    }

    private void ReadCapability(
        List<UsageEntry> entries,
        RegistryKey root,
        string hiveName,
        DeviceKind device,
        string capability)
    {
        using var store = TryOpen(root, location.CapabilityPath(capability));
        if (store is null)
        {
            return;
        }

        // Packaged (Store/MSIX) apps: one subkey per package family name.
        foreach (var name in TryGetSubKeyNames(store))
        {
            if (!name.Equals(NonPackagedKeyName, StringComparison.OrdinalIgnoreCase))
            {
                AddEntry(entries, store, name, device, hiveName, isPackaged: true);
            }
        }

        // Win32 apps: subkey name is the executable path with '\' replaced by '#'.
        using var nonPackaged = TryOpen(store, NonPackagedKeyName);
        if (nonPackaged is null)
        {
            return;
        }

        foreach (var name in TryGetSubKeyNames(nonPackaged))
        {
            AddEntry(entries, nonPackaged, name, device, hiveName, isPackaged: false);
        }
    }

    private void AddEntry(
        List<UsageEntry> entries,
        RegistryKey parent,
        string subKeyName,
        DeviceKind device,
        string hiveName,
        bool isPackaged)
    {
        using var key = TryOpen(parent, subKeyName);
        if (key is null)
        {
            return;
        }

        var appId = isPackaged ? subKeyName : subKeyName.Replace('#', '\\');
        entries.Add(new UsageEntry(
            device,
            hiveName,
            appId,
            isPackaged,
            ReadFileTime(key, StartValueName),
            ReadFileTime(key, StopValueName)));
    }

    /// <summary>
    /// Values are REG_QWORD FILETIMEs; anything else is treated as "not set".
    /// </summary>
    private static long ReadFileTime(RegistryKey key, string valueName) =>
        key.GetValue(valueName) switch
        {
            long value => value,
            int value => value,
            _ => 0,
        };

    private RegistryKey? TryOpen(RegistryKey parent, string name) =>
        Guard(() => parent.OpenSubKey(name, writable: false), null, $@"open '{parent.Name}\{name}'");

    private string[] TryGetSubKeyNames(RegistryKey key) =>
        Guard(key.GetSubKeyNames, [], $"list the subkeys of '{key.Name}'");

    /// <summary>
    /// One unreadable or vanished key must not abort the whole read: warn and go on with the others.
    /// </summary>
    private T Guard<T>(Func<T> action, T fallback, string description)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            warn($"Cannot {description}: {ex.Message}");
            return fallback;
        }
    }
}
