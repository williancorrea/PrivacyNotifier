using System.Security;
using Microsoft.Win32;

namespace PocDetection;

/// <summary>
/// Read-only parser of the CapabilityAccessManager consent store (analysis, section 4.3).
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
                entries.AddRange(ReadApps(root, capability).Select(app =>
                    new UsageEntry(device, hiveName, app.AppId, app.IsPackaged, app.Start, app.Stop)));
            }
        }

        return entries;
    }

    /// <summary>
    /// Lists every capability key of the store (not only the monitored ones), with its entry count and latest use.
    /// </summary>
    public List<CapabilitySummary> ListCapabilities()
    {
        var summaries = new List<CapabilitySummary>();
        foreach (var (hiveName, root) in location.Hives)
        {
            using var store = TryOpen(root, location.StorePath);
            if (store is null)
            {
                continue;
            }

            foreach (var capability in TryGetSubKeyNames(store).Order(StringComparer.OrdinalIgnoreCase))
            {
                var apps = ReadApps(root, capability);
                summaries.Add(new CapabilitySummary(
                    hiveName,
                    capability,
                    apps.Count,
                    apps.Count(app => app.Start > 0 && app.Stop == 0),
                    apps.Select(app => app.Start).DefaultIfEmpty().Max()));
            }
        }

        return summaries;
    }

    private List<(string AppId, bool IsPackaged, long Start, long Stop)> ReadApps(RegistryKey root, string capability)
    {
        var apps = new List<(string AppId, bool IsPackaged, long Start, long Stop)>();
        using var store = TryOpen(root, location.CapabilityPath(capability));
        if (store is null)
        {
            return apps;
        }

        // Packaged (Store/MSIX) apps: one subkey per package family name.
        foreach (var name in TryGetSubKeyNames(store))
        {
            if (!name.Equals(NonPackagedKeyName, StringComparison.OrdinalIgnoreCase))
            {
                AddApp(apps, store, name, isPackaged: true);
            }
        }

        // Win32 apps: subkey name is the executable path with '\' replaced by '#'.
        using var nonPackaged = TryOpen(store, NonPackagedKeyName);
        if (nonPackaged is null)
        {
            return apps;
        }

        foreach (var name in TryGetSubKeyNames(nonPackaged))
        {
            AddApp(apps, nonPackaged, name, isPackaged: false);
        }

        return apps;
    }

    private void AddApp(
        List<(string AppId, bool IsPackaged, long Start, long Stop)> apps,
        RegistryKey parent,
        string subKeyName,
        bool isPackaged)
    {
        using var key = TryOpen(parent, subKeyName);
        if (key is null)
        {
            return;
        }

        var appId = isPackaged ? subKeyName : subKeyName.Replace('#', '\\');
        apps.Add((appId, isPackaged, ReadFileTime(key, StartValueName), ReadFileTime(key, StopValueName)));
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
