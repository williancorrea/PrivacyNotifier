using System.Security.AccessControl;
using System.Security.Principal;
using CamMicIndicator.Core.Platform;
using CamMicIndicator.Core.Tests.TestDoubles;
using Microsoft.Win32;

namespace CamMicIndicator.Core.Tests.Platform;

/// <summary>Uses the real registry, only under <c>HKCU\Software\CamMicIndicatorTests\&lt;guid&gt;</c>.</summary>
public sealed class CurrentUserRegistryWriterTests : IDisposable
{
    private const string TestsRoot = @"Software\CamMicIndicatorTests";
    private const RegistryRights DeniedRights = RegistryRights.SetValue | RegistryRights.CreateSubKey | RegistryRights.Delete;

    private readonly string _basePath = $@"{TestsRoot}\{Guid.NewGuid():N}";
    private readonly RecordingDebugLog _log = new();
    private readonly CurrentUserRegistryWriter _writer;
    private string? _deniedPath;

    public CurrentUserRegistryWriterTests()
    {
        Registry.CurrentUser.CreateSubKey(_basePath).Dispose();
        _writer = new CurrentUserRegistryWriter(_log);
    }

    public void Dispose()
    {
        RestoreDeniedKey();
        Registry.CurrentUser.DeleteSubKeyTree(_basePath, throwOnMissingSubKey: false);
        using var root = Registry.CurrentUser.OpenSubKey(TestsRoot);
        if (root is not null && root.SubKeyCount == 0)
        {
            Registry.CurrentUser.DeleteSubKey(TestsRoot, throwOnMissingSubKey: false);
        }
    }

    private string DeniedKeyPath()
    {
        _deniedPath = $@"{_basePath}\denied";
        using var key = Registry.CurrentUser.CreateSubKey(_deniedPath);
        key.SetValue("existing", "value");
        var security = key.GetAccessControl();
        security.AddAccessRule(new RegistryAccessRule(WindowsIdentity.GetCurrent().User!, DeniedRights, AccessControlType.Deny));
        key.SetAccessControl(security);
        return _deniedPath;
    }

    private void RestoreDeniedKey()
    {
        if (_deniedPath is null)
        {
            return;
        }

        using var key = Registry.CurrentUser.OpenSubKey(
            _deniedPath, RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.ChangePermissions | RegistryRights.ReadPermissions);
        if (key is null)
        {
            return;
        }

        var security = key.GetAccessControl();
        security.RemoveAccessRuleAll(new RegistryAccessRule(WindowsIdentity.GetCurrent().User!, DeniedRights, AccessControlType.Deny));
        key.SetAccessControl(security);
    }

    private static object? Read(string path, string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return key?.GetValue(name);
    }

    [Fact]
    public void Given_NullLog_When_Create_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new CurrentUserRegistryWriter(null!));
    }

    [Fact]
    public void Given_NullArguments_When_SetString_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => _writer.SetString(null!, "name", "value"));
        Assert.Throws<ArgumentNullException>(() => _writer.SetString(_basePath, null!, "value"));
        Assert.Throws<ArgumentNullException>(() => _writer.SetString(_basePath, "name", null!));
    }

    [Fact]
    public void Given_NullArguments_When_DeleteValue_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => _writer.DeleteValue(null!, "name"));
        Assert.Throws<ArgumentNullException>(() => _writer.DeleteValue(_basePath, null!));
    }

    [Fact]
    public void Given_MissingKey_When_SetString_Then_CreatesKeyAndWritesRegSz()
    {
        var path = $@"{_basePath}\new\nested";

        var result = _writer.SetString(path, "name", "value");

        Assert.True(result);
        using var key = Registry.CurrentUser.OpenSubKey(path);
        Assert.NotNull(key);
        Assert.Equal(RegistryValueKind.String, key.GetValueKind("name"));
        Assert.Equal("value", key.GetValue("name"));
    }

    [Fact]
    public void Given_ExistingValue_When_SetString_Then_OverwritesIt()
    {
        _writer.SetString(_basePath, "name", "first");

        var result = _writer.SetString(_basePath, "name", "second");

        Assert.True(result);
        Assert.Equal("second", Read(_basePath, "name"));
    }

    [Fact]
    public void Given_ExistingValue_When_DeleteValue_Then_RemovesOnlyThatValue()
    {
        _writer.SetString(_basePath, "name", "value");
        _writer.SetString(_basePath, "other", "keep");

        var result = _writer.DeleteValue(_basePath, "name");

        Assert.True(result);
        Assert.Null(Read(_basePath, "name"));
        Assert.Equal("keep", Read(_basePath, "other"));
    }

    [Fact]
    public void Given_MissingKey_When_DeleteValue_Then_ReturnsTrue()
    {
        Assert.True(_writer.DeleteValue($@"{_basePath}\missing", "name"));
    }

    [Fact]
    public void Given_MissingValue_When_DeleteValue_Then_ReturnsTrue()
    {
        Assert.True(_writer.DeleteValue(_basePath, "missing"));
    }

    [Fact]
    public void Given_KeyWithoutWriteRights_When_SetString_Then_LogsAndReturnsFalse()
    {
        var path = DeniedKeyPath();

        var result = _writer.SetString(path, "name", "value");

        Assert.False(result);
        Assert.Null(Read(path, "name"));
        AssertFailureLogged(path, "write");
    }

    [Fact]
    public void Given_KeyWithoutWriteRights_When_DeleteValue_Then_LogsAndReturnsFalse()
    {
        var path = DeniedKeyPath();

        var result = _writer.DeleteValue(path, "existing");

        Assert.False(result);
        Assert.Equal("value", Read(path, "existing"));
        AssertFailureLogged(path, "delete");
    }

    private void AssertFailureLogged(string path, string operation)
    {
        Assert.Contains(_log.Messages, message => message.Contains(path, StringComparison.Ordinal)
            && message.Contains(operation, StringComparison.Ordinal));
        Assert.Single(_log.Exceptions);
    }
}
