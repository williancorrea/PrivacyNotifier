using System.Xml.Linq;

namespace CamMicIndicator.Core.Tests;

public class AppConstantsTests
{
    [Fact]
    public void Given_Constants_When_Read_Then_ExposeExpectedValues()
    {
        Assert.Equal("CamMic Indicator", AppConstants.ProductName);
        Assert.Equal("CamMicIndicator", AppConstants.AppId);
        Assert.Equal(AppConstants.AppId, AppConstants.RunValueName);
        Assert.Equal("debug.log", AppConstants.DebugLogFileName);
    }

    [Fact]
    public void Given_MutexName_When_Read_Then_UsesLocalNamespace()
    {
        Assert.Equal(@"Local\CamMicIndicator.SingleInstance", AppConstants.SingleInstanceMutexName);
    }

    [Fact]
    public void Given_PipePrefix_When_Read_Then_MatchesAppId()
    {
        Assert.Equal("CamMicIndicator.SingleInstance", AppConstants.SingleInstancePipePrefix);
    }

    [Fact]
    public void Given_RoamingDataFolder_When_Read_Then_IsUnderApplicationData()
    {
        var expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CamMicIndicator");

        Assert.Equal(expected, AppConstants.RoamingDataFolder);
    }

    [Fact]
    public void Given_LocalDataFolder_When_Read_Then_IsUnderLocalApplicationData()
    {
        var expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CamMicIndicator");

        Assert.Equal(expected, AppConstants.LocalDataFolder);
    }

    [Fact]
    public void Given_DebugLogPath_When_Read_Then_IsLogsFolderInsideLocalData()
    {
        var expected = Path.Combine(AppConstants.LocalDataFolder, "logs", "debug.log");

        Assert.Equal(expected, AppConstants.DebugLogPath);
    }

    [Fact]
    public void Given_SettingsFilePath_When_Read_Then_IsSettingsJsonInsideRoamingData()
    {
        var expected = Path.Combine(AppConstants.RoamingDataFolder, "settings.json");

        Assert.Equal("settings.json", AppConstants.SettingsFileName);
        Assert.Equal(expected, AppConstants.SettingsFilePath);
    }

    [Fact]
    public void Given_HistoryFilePath_When_Read_Then_IsHistoryJsonlInsideRoamingData()
    {
        var expected = Path.Combine(AppConstants.RoamingDataFolder, "history.jsonl");

        Assert.Equal("history.jsonl", AppConstants.HistoryFileName);
        Assert.Equal(expected, AppConstants.HistoryFilePath);
    }

    [Fact]
    public void Given_ToastIconsFolder_When_Read_Then_IsInsideLocalData()
    {
        var expected = Path.Combine(AppConstants.LocalDataFolder, "toast-icons");

        Assert.Equal(expected, AppConstants.ToastIconsFolder);
    }

    [Fact]
    public void Given_StartupTaskId_When_Read_Then_IsExpectedValue()
    {
        Assert.Equal("CamMicIndicatorStartup", AppConstants.StartupTaskId);
    }

    [Fact]
    public void Given_ToastIconsFolderName_When_Read_Then_IsSuffixOfToastIconsFolder()
    {
        Assert.Equal("toast-icons", AppConstants.ToastIconsFolderName);
        Assert.EndsWith(AppConstants.ToastIconsFolderName, AppConstants.ToastIconsFolder, StringComparison.Ordinal);
    }

    [Fact]
    public void Given_PackageManifest_When_ReadStartupTask_Then_TaskIdMatchesConstant()
    {
        var manifest = LoadManifest();

        var taskIds = manifest.Descendants().Where(e => e.Name.LocalName == "StartupTask")
            .Select(e => (string?)e.Attribute("TaskId")).ToList();

        Assert.Equal([AppConstants.StartupTaskId], taskIds);
    }

    [Fact]
    public void Given_PackageManifest_When_ReadApplication_Then_ExecutableIsTheApp()
    {
        var manifest = LoadManifest();

        var application = Assert.Single(manifest.Descendants(), e => e.Name.LocalName == "Application");

        Assert.Equal("CamMicIndicator.exe", (string?)application.Attribute("Executable"));
    }

    [Fact]
    public void Given_PackageManifest_When_ReadCapabilities_Then_NoDeviceOrNetworkAccessAndOnlyRunFullTrust()
    {
        var manifest = LoadManifest();
        var forbidden = new[] { "webcam", "microphone", "internetClient", "internetClientServer", "privateNetworkClientServer" };

        var capabilities = manifest.Descendants()
            .Where(e => e.Name.LocalName is "Capability" or "DeviceCapability")
            .ToList();

        Assert.DoesNotContain(capabilities, e => forbidden.Contains((string?)e.Attribute("Name")));
        var restricted = capabilities
            .Where(e => e.Name.NamespaceName.EndsWith("restrictedcapabilities", StringComparison.Ordinal))
            .Select(e => (string?)e.Attribute("Name")).ToList();
        Assert.Equal(["runFullTrust"], restricted);
    }

    private static XDocument LoadManifest()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CamMicIndicator.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return XDocument.Load(Path.Combine(directory.FullName, "installer", "msix", "AppxManifest.xml"));
    }
}
