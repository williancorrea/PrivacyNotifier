using Microsoft.Win32;
using PocDetection.Tests.Support;

namespace PocDetection.Tests;

public sealed class ConsentStoreReaderTests : IDisposable
{
    private const string CameraPackage = "Microsoft.WindowsCamera_8wekyb3d8bbwe";
    private const string ChromePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe";

    private readonly TestRegistry _registry = new();
    private readonly List<string> _warnings = [];

    public void Dispose() => _registry.Dispose();

    private List<UsageEntry> ReadAll() => new ConsentStoreReader(_registry.Location, _warnings.Add).ReadAll();

    [Fact]
    public void Given_NoStore_When_ReadAll_Then_ReturnsNoEntriesAndNoWarnings()
    {
        Assert.Empty(ReadAll());
        Assert.Empty(_warnings);
    }

    [Fact]
    public void Given_PackagedEntry_When_ReadAll_Then_ReturnsItAsPackaged()
    {
        _registry.SetTimes(TestRegistry.PackagedPath("webcam", CameraPackage), start: 100, stop: 0);

        var entry = Assert.Single(ReadAll());

        Assert.Equal(new UsageEntry(DeviceKind.Camera, "HKCU", CameraPackage, IsPackaged: true, 100, 0), entry);
    }

    [Fact]
    public void Given_Win32Entry_When_ReadAll_Then_RestoresTheExecutablePath()
    {
        _registry.SetTimes(TestRegistry.Win32Path("microphone", ChromePath), start: 100, stop: 200);

        var entry = Assert.Single(ReadAll());

        Assert.Equal(new UsageEntry(DeviceKind.Microphone, "HKCU", ChromePath, IsPackaged: false, 100, 200), entry);
    }

    [Fact]
    public void Given_EntriesInBothHivesAndDevices_When_ReadAll_Then_ReturnsAllTaggedWithTheirSource()
    {
        _registry.SetTimes(TestRegistry.PackagedPath("webcam", CameraPackage), 1, 0);
        _registry.SetTimes(TestRegistry.Win32Path("webcam", ChromePath), 2, 0);
        _registry.SetTimes(TestRegistry.Win32Path("microphone", ChromePath), 3, 0, _registry.LocalMachine);

        var entries = ReadAll();

        Assert.Equal(3, entries.Count);
        Assert.Contains(entries, e => e is { Device: DeviceKind.Camera, Hive: "HKCU", IsPackaged: true, StartFileTime: 1 });
        Assert.Contains(entries, e => e is { Device: DeviceKind.Camera, Hive: "HKCU", IsPackaged: false, StartFileTime: 2 });
        Assert.Contains(entries, e => e is { Device: DeviceKind.Microphone, Hive: "HKLM", IsPackaged: false, StartFileTime: 3 });
    }

    [Fact]
    public void Given_NonPackagedKeyWithDifferentCase_When_ReadAll_Then_DoesNotTreatItAsPackage()
    {
        _registry.SetTimes(@"ConsentStore\webcam\nonpackaged\C:#app.exe", 1, 0);

        var entry = Assert.Single(ReadAll());

        Assert.False(entry.IsPackaged);
        Assert.Equal(@"C:\app.exe", entry.AppId);
    }

    [Fact]
    public void Given_AppKeyWithoutTimes_When_ReadAll_Then_ReturnsZeroTimes()
    {
        _registry.CreateKey(TestRegistry.PackagedPath("webcam", CameraPackage));

        var entry = Assert.Single(ReadAll());

        Assert.Equal(0, entry.StartFileTime);
        Assert.Equal(0, entry.StopFileTime);
    }

    [Fact]
    public void Given_TimesStoredAsDword_When_ReadAll_Then_ReadsTheirValue()
    {
        var path = TestRegistry.PackagedPath("webcam", CameraPackage);
        _registry.SetValue(path, TestRegistry.StartValueName, 5, RegistryValueKind.DWord);

        Assert.Equal(5, Assert.Single(ReadAll()).StartFileTime);
    }

    [Fact]
    public void Given_TimesStoredAsText_When_ReadAll_Then_TreatsThemAsNotSet()
    {
        var path = TestRegistry.PackagedPath("webcam", CameraPackage);
        _registry.SetValue(path, TestRegistry.StartValueName, "123", RegistryValueKind.String);

        Assert.Equal(0, Assert.Single(ReadAll()).StartFileTime);
    }

    [Fact]
    public void Given_UnreadableAppKey_When_ReadAll_Then_WarnsAndStillReadsTheOthers()
    {
        _registry.SetTimes(TestRegistry.Win32Path("webcam", ChromePath), 1, 0);
        _registry.DenyRead(TestRegistry.PackagedPath("webcam", CameraPackage));

        var entry = Assert.Single(ReadAll());

        Assert.Equal(ChromePath, entry.AppId);
        var warning = Assert.Single(_warnings);
        Assert.StartsWith("Cannot open ", warning);
        Assert.Contains(CameraPackage, warning);
    }

    [Fact]
    public void Given_UnreadableCapabilityKey_When_ReadAll_Then_WarnsAndReadsTheOtherCapabilities()
    {
        _registry.SetTimes(TestRegistry.Win32Path("microphone", ChromePath), 1, 0);
        _registry.DenyRead(TestRegistry.CapabilityPath("webcam"));

        var entry = Assert.Single(ReadAll());

        Assert.Equal(DeviceKind.Microphone, entry.Device);
        Assert.Contains(_warnings, w => w.Contains("webcam", StringComparison.Ordinal));
    }
}
