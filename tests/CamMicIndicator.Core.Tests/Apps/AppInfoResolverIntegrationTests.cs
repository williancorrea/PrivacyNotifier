using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Platform;
using CamMicIndicator.Core.Tests.TestDoubles;
using Windows.Management.Deployment;

namespace CamMicIndicator.Core.Tests.Apps;

/// <summary>
/// Runs the real readers against the apps installed on the machine. Each test ends without asserting when its app is not
/// installed (e.g. on the CI runner). Nothing here opens the camera or the microphone, uses the network or writes anything.
/// </summary>
public class AppInfoResolverIntegrationTests
{
    private const string CameraFamily = "Microsoft.WindowsCamera_8wekyb3d8bbwe";
    private const string TeamsFamily = "MSTeams_8wekyb3d8bbwe";

    private static AppInfoResolver CreateRealResolver() =>
        new(new FileVersionReader(), new PackageInfoReader(), new FakeAppNameTexts(), NullDebugLog.Instance);

    private static bool IsPackageInstalled(string packageFamilyName) =>
        new PackageManager().FindPackagesForUser(string.Empty, packageFamilyName).Any();

    private static void AssertReadableName(string name)
    {
        Assert.False(string.IsNullOrWhiteSpace(name));
        Assert.DoesNotContain('\\', name);
        Assert.DoesNotContain(':', name);
        Assert.False(name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase), name);
    }

    [Theory]
    [Trait("Category", "Integration")]
    [InlineData("C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe", "Google Chrome (aba do navegador)")]
    [InlineData("C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe", "Microsoft Edge (aba do navegador)")]
    [InlineData("C:\\Program Files\\Mozilla Firefox\\firefox.exe", "Firefox (aba do navegador)")]
    [InlineData("C:\\Program Files\\BraveSoftware\\Brave-Browser\\Application\\brave.exe", "Brave Browser (aba do navegador)")]
    public void Given_InstalledBrowser_When_Resolved_Then_ReturnsBrowserNameWithTabText(string path, string expected)
    {
        if (!File.Exists(path))
        {
            // The browser is not installed on this machine (e.g. the CI runner): there is nothing to exercise.
            return;
        }

        var info = CreateRealResolver().Resolve(AppIds.FromExecutablePath(path), null);

        Assert.Equal(expected, info.DisplayName);
        Assert.True(info.IsBrowser);
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void Given_InstalledCameraPackage_When_Resolved_Then_ReturnsLocalizedPackageName()
    {
        if (!IsPackageInstalled(CameraFamily))
        {
            // The Windows Camera app is not installed (e.g. Windows Server on the CI runner): nothing to exercise.
            return;
        }

        var name = new PackageInfoReader().GetDisplayName(CameraFamily);
        // The localized name varies with the Windows language ("Câmera do Windows", "Camera", ...); it must come from the package.
        Assert.False(string.IsNullOrWhiteSpace(name));
        Assert.NotEqual("WindowsCamera", name);
        Assert.DoesNotContain("ms-resource:", name, StringComparison.OrdinalIgnoreCase);

        var appId = AppIds.FromExecutablePath("C:\\Program Files\\WindowsApps\\Microsoft.WindowsCamera\\WindowsCamera.exe");
        var info = CreateRealResolver().Resolve(appId, CameraFamily);

        Assert.Equal(name, info.DisplayName);
        Assert.False(info.IsBrowser);
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void Given_InstalledTeamsPackage_When_Resolved_Then_ReturnsTeamsName()
    {
        if (!IsPackageInstalled(TeamsFamily))
        {
            // Teams is not installed on this machine: there is nothing to exercise.
            return;
        }

        var appId = AppIds.FromExecutablePath("C:\\Program Files\\WindowsApps\\MSTeams\\ms-teams.exe");
        var info = CreateRealResolver().Resolve(appId, TeamsFamily);

        Assert.Equal("Microsoft Teams", info.DisplayName);
        Assert.False(info.IsBrowser);
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void Given_InstalledObs_When_Resolved_Then_ReturnsReadableName()
    {
        AssertReadableNameWhenInstalled("C:\\Program Files\\obs-studio\\bin\\64bit\\obs64.exe");
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void Given_InstalledZoom_When_Resolved_Then_ReturnsReadableName()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        AssertReadableNameWhenInstalled(Path.Combine(appData, "Zoom", "bin", "Zoom.exe"));
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void Given_InstalledDiscord_When_Resolved_Then_ReturnsReadableName()
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Discord");
        if (!Directory.Exists(root))
        {
            // Discord is not installed on this machine: there is nothing to exercise.
            return;
        }

        var newest = Directory.GetDirectories(root, "app-*").Order(StringComparer.OrdinalIgnoreCase).LastOrDefault();
        if (newest is null)
        {
            return;
        }

        AssertReadableNameWhenInstalled(Path.Combine(newest, "Discord.exe"));
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void Given_NonexistentFile_When_FileVersionRead_Then_ReturnsNull()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "missing.exe");

        Assert.Null(new FileVersionReader().Read(path));
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void Given_ExistingExecutable_When_FileVersionRead_Then_ReturnsDetails()
    {
        var path = Environment.ProcessPath;
        if (path is null || !File.Exists(path))
        {
            return;
        }

        Assert.NotNull(new FileVersionReader().Read(path));
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void Given_UnknownPackage_When_DisplayNameRead_Then_ReturnsNull()
    {
        Assert.Null(new PackageInfoReader().GetDisplayName("Contoso.DoesNotExist_0000000000000"));
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void Given_EveryRunningProcess_When_Resolved_Then_NeverThrowsAndNeverReturnsBlankName()
    {
        var inspector = new ProcessInspector();
        var resolver = CreateRealResolver();
        var processIds = new List<int>();
        foreach (var process in System.Diagnostics.Process.GetProcesses())
        {
            using (process)
            {
                processIds.Add(process.Id);
            }
        }

        foreach (var processId in processIds)
        {
            var snapshot = inspector.Inspect(processId);
            if (snapshot.Status == ProcessStatus.NotRunning)
            {
                continue;
            }

            var isProtected = snapshot is not { Status: ProcessStatus.Running, ExecutablePath: { Length: > 0 } };
            var appId = isProtected ? AppIds.ForProtectedProcess(processId) : AppIds.FromExecutablePath(snapshot.ExecutablePath!);

            var info = resolver.Resolve(appId, snapshot.PackageFamilyName);

            Assert.False(string.IsNullOrWhiteSpace(info.DisplayName), appId);
            if (!isProtected)
            {
                Assert.DoesNotContain('\\', info.DisplayName);
            }
        }
    }

    private static void AssertReadableNameWhenInstalled(string path)
    {
        if (!File.Exists(path))
        {
            // The app is not installed on this machine: there is nothing to exercise.
            return;
        }

        var info = CreateRealResolver().Resolve(AppIds.FromExecutablePath(path), null);

        AssertReadableName(info.DisplayName);
    }
}
