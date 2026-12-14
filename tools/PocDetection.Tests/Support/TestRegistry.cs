using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;

namespace PocDetection.Tests.Support;

/// <summary>
/// Scratch consent store under HKCU\Software\CamMicIndicatorTests, removed on dispose.
/// Two subkeys stand in for the HKCU and HKLM hives.
/// </summary>
internal sealed class TestRegistry : IDisposable
{
    public const string StorePath = "ConsentStore";
    public const string StartValueName = "LastUsedTimeStart";
    public const string StopValueName = "LastUsedTimeStop";

    private const string BasePath = @"Software\CamMicIndicatorTests\PocDetection";

    private readonly string _rootPath = $@"{BasePath}\{Guid.NewGuid():N}";
    private readonly List<(RegistryKey Root, string Path, RegistryAccessRule Rule)> _denied = [];

    public TestRegistry()
    {
        CurrentUser = Registry.CurrentUser.CreateSubKey($@"{_rootPath}\HKCU");
        LocalMachine = Registry.CurrentUser.CreateSubKey($@"{_rootPath}\HKLM");
        Location = new ConsentStoreLocation([("HKCU", CurrentUser), ("HKLM", LocalMachine)], StorePath);
    }

    public RegistryKey CurrentUser { get; }

    public RegistryKey LocalMachine { get; }

    public ConsentStoreLocation Location { get; }

    public static string CapabilityPath(string capability) => $@"{StorePath}\{capability}";

    public static string PackagedPath(string capability, string packageFamilyName) =>
        $@"{StorePath}\{capability}\{packageFamilyName}";

    public static string Win32Path(string capability, string executablePath) =>
        $@"{StorePath}\{capability}\NonPackaged\{executablePath.Replace('\\', '#')}";

    public static long FileTimeAgo(TimeSpan age) => DateTime.UtcNow.Subtract(age).ToFileTimeUtc();

    public void CreateKey(string path, RegistryKey? root = null) =>
        (root ?? CurrentUser).CreateSubKey(path).Dispose();

    public void SetTimes(string path, long start, long stop, RegistryKey? root = null)
    {
        using var key = (root ?? CurrentUser).CreateSubKey(path);
        key.SetValue(StartValueName, start, RegistryValueKind.QWord);
        key.SetValue(StopValueName, stop, RegistryValueKind.QWord);
    }

    public void SetValue(string path, string name, object value, RegistryValueKind kind, RegistryKey? root = null)
    {
        using var key = (root ?? CurrentUser).CreateSubKey(path);
        key.SetValue(name, value, kind);
    }

    public void DeleteKey(string path, RegistryKey? root = null) =>
        (root ?? CurrentUser).DeleteSubKeyTree(path, throwOnMissingSubKey: false);

    /// <summary>
    /// Denies reading the key to the current user, so opening it raises an access error.
    /// </summary>
    public void DenyRead(string path, RegistryKey? root = null)
    {
        var parent = root ?? CurrentUser;
        using var key = parent.CreateSubKey(path);
        var rule = new RegistryAccessRule(
            WindowsIdentity.GetCurrent().User!,
            RegistryRights.QueryValues | RegistryRights.EnumerateSubKeys | RegistryRights.Notify,
            AccessControlType.Deny);
        var security = key.GetAccessControl();
        security.AddAccessRule(rule);
        key.SetAccessControl(security);
        _denied.Add((parent, path, rule));
    }

    public void Dispose()
    {
        foreach (var (root, path, rule) in _denied)
        {
            using var key = root.OpenSubKey(
                path,
                RegistryKeyPermissionCheck.ReadWriteSubTree,
                RegistryRights.ReadPermissions | RegistryRights.ChangePermissions);
            if (key is null)
            {
                continue;
            }

            var security = key.GetAccessControl();
            security.RemoveAccessRule(rule);
            key.SetAccessControl(security);
        }

        CurrentUser.Dispose();
        LocalMachine.Dispose();
        Registry.CurrentUser.DeleteSubKeyTree(_rootPath, throwOnMissingSubKey: false);
    }
}
