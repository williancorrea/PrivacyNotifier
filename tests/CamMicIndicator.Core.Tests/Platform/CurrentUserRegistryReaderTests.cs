using System.Security.AccessControl;
using System.Security.Principal;
using CamMicIndicator.Core.Platform;
using CamMicIndicator.Core.Tests.TestDoubles;
using Microsoft.Win32;

namespace CamMicIndicator.Core.Tests.Platform;

/// <summary>Uses the real registry, only under <c>HKCU\Software\CamMicIndicatorTests\&lt;guid&gt;</c>.</summary>
public sealed class CurrentUserRegistryReaderTests : IDisposable
{
    private const string TestsRoot = @"Software\CamMicIndicatorTests";

    private readonly string _basePath = $@"{TestsRoot}\{Guid.NewGuid():N}";
    private readonly RegistryKey _baseKey;
    private readonly RecordingDebugLog _log = new();
    private readonly CurrentUserRegistryReader _reader;
    private string? _deniedPath;

    public CurrentUserRegistryReaderTests()
    {
        _baseKey = Registry.CurrentUser.CreateSubKey(_basePath);
        _reader = new CurrentUserRegistryReader(_log);
    }

    public void Dispose()
    {
        RestoreDeniedKey();
        _baseKey.Dispose();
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
        var security = key.GetAccessControl();
        security.AddAccessRule(new RegistryAccessRule(
            WindowsIdentity.GetCurrent().User!,
            RegistryRights.QueryValues | RegistryRights.EnumerateSubKeys,
            AccessControlType.Deny));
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
        security.RemoveAccessRuleAll(new RegistryAccessRule(
            WindowsIdentity.GetCurrent().User!,
            RegistryRights.QueryValues | RegistryRights.EnumerateSubKeys,
            AccessControlType.Deny));
        key.SetAccessControl(security);
    }

    [Fact]
    public void Given_ExistingKey_When_KeyExists_Then_ReturnsTrue()
    {
        Assert.True(_reader.KeyExists(_basePath));
    }

    [Fact]
    public void Given_MissingKey_When_KeyExists_Then_ReturnsFalse()
    {
        Assert.False(_reader.KeyExists($@"{_basePath}\missing"));
    }

    [Fact]
    public void Given_NullPath_When_KeyExists_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => _reader.KeyExists(null!));
    }

    [Fact]
    public void Given_KeyWithSubKeys_When_GetSubKeyNames_Then_ReturnsDirectChildren()
    {
        _baseKey.CreateSubKey("one").Dispose();
        _baseKey.CreateSubKey(@"two\nested").Dispose();

        var names = _reader.GetSubKeyNames(_basePath);

        Assert.Equal(["one", "two"], names.Order(StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void Given_KeyWithoutSubKeys_When_GetSubKeyNames_Then_ReturnsEmpty()
    {
        Assert.Empty(_reader.GetSubKeyNames(_basePath));
    }

    [Fact]
    public void Given_MissingKey_When_GetSubKeyNames_Then_ReturnsEmpty()
    {
        Assert.Empty(_reader.GetSubKeyNames($@"{_basePath}\missing"));
    }

    [Fact]
    public void Given_NullPath_When_GetSubKeyNames_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => _reader.GetSubKeyNames(null!));
    }

    [Fact]
    public void Given_StringValue_When_GetValue_Then_ReturnsString()
    {
        _baseKey.SetValue("text", "hello", RegistryValueKind.String);

        Assert.Equal("hello", _reader.GetValue(_basePath, "text"));
    }

    [Fact]
    public void Given_DwordValue_When_GetValue_Then_ReturnsInt()
    {
        _baseKey.SetValue("number", 42, RegistryValueKind.DWord);

        Assert.Equal(42, _reader.GetValue(_basePath, "number"));
    }

    [Fact]
    public void Given_QwordValue_When_GetValue_Then_ReturnsLong()
    {
        _baseKey.SetValue("big", 5_000_000_000L, RegistryValueKind.QWord);

        Assert.Equal(5_000_000_000L, _reader.GetValue(_basePath, "big"));
    }

    [Fact]
    public void Given_BinaryValue_When_GetValue_Then_ReturnsBytes()
    {
        byte[] data = [1, 2, 3, 255];
        _baseKey.SetValue("bin", data, RegistryValueKind.Binary);

        Assert.Equal(data, Assert.IsType<byte[]>(_reader.GetValue(_basePath, "bin")));
    }

    [Fact]
    public void Given_MultiStringValue_When_GetValue_Then_ReturnsStringArray()
    {
        string[] data = ["a", "b"];
        _baseKey.SetValue("multi", data, RegistryValueKind.MultiString);

        Assert.Equal(data, Assert.IsType<string[]>(_reader.GetValue(_basePath, "multi")));
    }

    [Fact]
    public void Given_ExpandStringValue_When_GetValue_Then_DoesNotExpandVariables()
    {
        _baseKey.SetValue("expand", "%TEMP%\\file.exe", RegistryValueKind.ExpandString);

        Assert.Equal("%TEMP%\\file.exe", _reader.GetValue(_basePath, "expand"));
    }

    [Fact]
    public void Given_MissingValue_When_GetValue_Then_ReturnsNull()
    {
        Assert.Null(_reader.GetValue(_basePath, "missing"));
    }

    [Fact]
    public void Given_MissingKey_When_GetValue_Then_ReturnsNull()
    {
        Assert.Null(_reader.GetValue($@"{_basePath}\missing", "text"));
    }

    [Fact]
    public void Given_NullPath_When_GetValue_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => _reader.GetValue(null!, "text"));
    }

    [Fact]
    public void Given_NullValueName_When_GetValue_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => _reader.GetValue(_basePath, null!));
    }

    [Fact]
    public void Given_NullLog_When_Create_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new CurrentUserRegistryReader(null!));
    }

    [Fact]
    public void Given_UnreadableKey_When_KeyExists_Then_LogsAndReturnsFalse()
    {
        var path = DeniedKeyPath();

        Assert.False(_reader.KeyExists(path));
        AssertFailureLogged(path);
    }

    [Fact]
    public void Given_UnreadableKey_When_GetSubKeyNames_Then_LogsAndReturnsEmpty()
    {
        var path = DeniedKeyPath();

        Assert.Empty(_reader.GetSubKeyNames(path));
        AssertFailureLogged(path);
    }

    [Fact]
    public void Given_UnreadableKey_When_GetValue_Then_LogsAndReturnsNull()
    {
        var path = DeniedKeyPath();

        Assert.Null(_reader.GetValue(path, "text"));
        AssertFailureLogged(path);
    }

    private void AssertFailureLogged(string path)
    {
        Assert.Contains(_log.Messages, message => message.Contains(path, StringComparison.Ordinal));
        Assert.Single(_log.Exceptions);
    }
}
