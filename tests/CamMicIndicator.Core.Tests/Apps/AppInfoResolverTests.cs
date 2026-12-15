using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Apps;

public class AppInfoResolverTests
{
    private const string ChromePath = "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe";
    private const string AppPath = "C:\\Apps\\Recorder\\Rec.exe";
    private const string CameraFamily = "Microsoft.WindowsCamera_8wekyb3d8bbwe";

    private readonly FakeFileVersionReader _files = new();
    private readonly FakePackageInfoReader _packages = new();
    private readonly FakeAppNameTexts _texts = new();
    private readonly RecordingDebugLog _log = new();

    private static string IdOf(string path) => AppIds.FromExecutablePath(path);

    private AppInfoResolver Create() => new(_files, _packages, _texts, _log);

    [Fact]
    public void Given_NullFiles_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AppInfoResolver(null!, _packages, _texts, _log));
    }

    [Fact]
    public void Given_NullPackages_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AppInfoResolver(_files, null!, _texts, _log));
    }

    [Fact]
    public void Given_NullTexts_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AppInfoResolver(_files, _packages, null!, _log));
    }

    [Fact]
    public void Given_NullLog_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AppInfoResolver(_files, _packages, _texts, null!));
    }

    [Fact]
    public void Given_NullAppId_When_Resolved_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Create().Resolve(null!, null));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_EmptyOrWhitespaceAppId_When_Resolved_Then_ThrowsArgumentException(string appId)
    {
        Assert.Throws<ArgumentException>(() => Create().Resolve(appId, null));
    }

    [Fact]
    public void Given_ChromeWithDescription_When_Resolved_Then_ReturnsBrowserTabNameAndIsBrowser()
    {
        var appId = IdOf(ChromePath);
        _files.Set(appId, "Google Chrome", "Chromium");

        var info = Create().Resolve(appId, null);

        Assert.Equal("Google Chrome (aba do navegador)", info.DisplayName);
        Assert.True(info.IsBrowser);
    }

    [Fact]
    public void Given_NonBrowser_When_Resolved_Then_IsNotBrowser()
    {
        var appId = IdOf(AppPath);
        _files.Set(appId, "Recorder", null);

        var info = Create().Resolve(appId, null);

        Assert.Equal("Recorder", info.DisplayName);
        Assert.False(info.IsBrowser);
    }

    [Fact]
    public void Given_FileWithDescriptionAndProduct_When_Resolved_Then_ReturnsDescription()
    {
        var appId = IdOf(AppPath);
        _files.Set(appId, "  Voice Recorder  ", "Product");

        Assert.Equal("Voice Recorder", Create().Resolve(appId, null).DisplayName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_FileWithoutDescription_When_Resolved_Then_ReturnsProductName(string? description)
    {
        var appId = IdOf(AppPath);
        _files.Set(appId, description, "  My Product ");

        Assert.Equal("My Product", Create().Resolve(appId, null).DisplayName);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", " ")]
    [InlineData("  ", "")]
    public void Given_FileWithBlankFields_When_Resolved_Then_ReturnsFileNameWithoutExtension(string? description, string? product)
    {
        var appId = IdOf(AppPath);
        _files.Set(appId, description, product);

        Assert.Equal("rec", Create().Resolve(appId, null).DisplayName);
    }

    [Fact]
    public void Given_MissingFile_When_Resolved_Then_ReturnsFileNameAndDoesNotThrow()
    {
        var info = Create().Resolve(IdOf(AppPath), null);

        Assert.Equal("rec", info.DisplayName);
        Assert.Empty(_log.Exceptions);
    }

    [Fact]
    public void Given_FileReaderThrows_When_Resolved_Then_LogsAndReturnsFileName()
    {
        var appId = IdOf(AppPath);
        _files.SetThrowing(appId);

        var info = Create().Resolve(appId, null);

        Assert.Equal("rec", info.DisplayName);
        Assert.IsType<IOException>(Assert.Single(_log.Exceptions));
        Assert.Contains(_log.Messages, m => m.Contains("Failed to read the version resource", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_AppIdWithoutFileName_When_Resolved_Then_ReturnsTheAppId()
    {
        var info = Create().Resolve("c:\\apps\\", null);

        Assert.Equal("c:\\apps\\", info.DisplayName);
        Assert.False(info.IsBrowser);
    }

    [Fact]
    public void Given_PackageWithDisplayName_When_Resolved_Then_PackageNameWinsOverFileInfo()
    {
        var appId = IdOf(AppPath);
        _files.Set(appId, "File Description", "Product");
        _packages.Set(CameraFamily, "  Câmera ");

        var info = Create().Resolve(appId, CameraFamily);

        Assert.Equal("Câmera", info.DisplayName);
        Assert.False(info.IsBrowser);
        Assert.Equal(0, _files.ReadCount);
        Assert.Equal([CameraFamily], _packages.Calls);
    }

    [Theory]
    [InlineData("Microsoft.WindowsCamera_8wekyb3d8bbwe", "WindowsCamera")]
    [InlineData("Foo_x", "Foo")]
    [InlineData("Plain", "Plain")]
    [InlineData("A.B.C_x_y", "C")]
    public void Given_PackageNameNotFound_When_Resolved_Then_ReturnsReadableFamilyNameWithoutReadingFile(string family, string expected)
    {
        var info = Create().Resolve(IdOf(AppPath), family);

        Assert.Equal(expected, info.DisplayName);
        Assert.Equal(0, _files.ReadCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ms-resource:AppName")]
    [InlineData("MS-RESOURCE:AppName")]
    public void Given_UnusablePackageName_When_Resolved_Then_FallsBackToReadableFamilyName(string packageName)
    {
        _packages.Set(CameraFamily, packageName);

        var info = Create().Resolve(IdOf(AppPath), CameraFamily);

        Assert.Equal("WindowsCamera", info.DisplayName);
    }

    [Theory]
    [InlineData("Foo._x")]
    [InlineData("_x")]
    public void Given_FamilyNameWithoutReadablePart_When_Resolved_Then_FallsBackToFileInfo(string family)
    {
        var appId = IdOf(AppPath);
        _files.Set(appId, "From File", null);

        var info = Create().Resolve(appId, family);

        Assert.Equal("From File", info.DisplayName);
    }

    [Fact]
    public void Given_FamilyNameWithoutReadablePartAndNoFile_When_Resolved_Then_ReturnsFileName()
    {
        Assert.Equal("rec", Create().Resolve(IdOf(AppPath), "_x").DisplayName);
    }

    [Fact]
    public void Given_PackageReaderThrows_When_Resolved_Then_LogsAndFallsBackToFamilyName()
    {
        _packages.SetThrowing(CameraFamily);

        var info = Create().Resolve(IdOf(AppPath), CameraFamily);

        Assert.Equal("WindowsCamera", info.DisplayName);
        Assert.IsType<InvalidOperationException>(Assert.Single(_log.Exceptions));
        Assert.Contains(_log.Messages, m => m.Contains("Failed to read the display name of package", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_PackagedBrowser_When_Resolved_Then_AddsBrowserTabText()
    {
        _packages.Set("Fancy.Browser_abc", "Fancy");

        var info = Create().Resolve(IdOf(ChromePath), "Fancy.Browser_abc");

        Assert.Equal("Fancy (aba do navegador)", info.DisplayName);
        Assert.True(info.IsBrowser);
    }

    [Fact]
    public void Given_ProtectedProcessAppId_When_Resolved_Then_ReturnsProtectedTextWithoutReading()
    {
        var info = Create().Resolve(AppIds.ForProtectedProcess(1234), CameraFamily);

        Assert.Equal("Processo protegido (PID 1234)", info.DisplayName);
        Assert.False(info.IsBrowser);
        Assert.Equal(0, _files.ReadCount);
        Assert.Empty(_packages.Calls);
    }

    [Fact]
    public void Given_SameAppResolved1000Times_When_Resolved_Then_ReadsFileOnce()
    {
        var appId = IdOf(AppPath);
        _files.Set(appId, "Recorder", null);
        var resolver = Create();

        for (var i = 0; i < 1000; i++)
        {
            Assert.Equal("Recorder", resolver.Resolve(appId, null).DisplayName);
        }

        Assert.Equal(1, _files.ReadCount);
    }

    [Fact]
    public void Given_SameAppResolvedConcurrently_When_Resolved_Then_ReadsFileOnce()
    {
        var appId = IdOf(AppPath);
        _files.Set(appId, "Recorder", null);
        var resolver = Create();

        Parallel.For(0, 1000, _ => Assert.Equal("Recorder", resolver.Resolve(appId, null).DisplayName));

        Assert.Equal(1, _files.ReadCount);
    }

    [Fact]
    public void Given_SameAppWithDifferentFamilyNames_When_Resolved_Then_UsesSeparateCacheEntries()
    {
        var appId = IdOf(AppPath);
        _files.Set(appId, "From File", null);
        _packages.Set("First_x", "First");
        _packages.Set("Second_x", "Second");
        var resolver = Create();

        Assert.Equal("From File", resolver.Resolve(appId, null).DisplayName);
        Assert.Equal("First", resolver.Resolve(appId, "First_x").DisplayName);
        Assert.Equal("Second", resolver.Resolve(appId, "Second_x").DisplayName);
        Assert.Equal("First", resolver.Resolve(appId, "First_x").DisplayName);
        Assert.Equal(["First_x", "Second_x"], _packages.Calls);
    }

    [Fact]
    public void Given_AppResolvedTwice_When_Resolved_Then_LogsNameOnce()
    {
        var appId = IdOf(ChromePath);
        _files.Set(appId, "Google Chrome", null);
        var resolver = Create();

        resolver.Resolve(appId, null);
        resolver.Resolve(appId, null);

        var line = Assert.Single(_log.Messages, m => m.StartsWith("App name resolved", StringComparison.Ordinal));
        Assert.Equal($"App name resolved: 'Google Chrome (aba do navegador)' (browser=True) [{appId}].", line);
    }

    [Theory]
    [InlineData("Microsoft.WindowsCamera_8wekyb3d8bbwe", "WindowsCamera")]
    [InlineData("Foo_x", "Foo")]
    [InlineData("Foo", "Foo")]
    [InlineData("A.B_x", "B")]
    [InlineData(" Spaced . Name _x", "Name")]
    [InlineData("Foo._x", null)]
    [InlineData("_x", null)]
    [InlineData("", null)]
    [InlineData("  _x", null)]
    public void Given_FamilyName_When_ReadableFamilyName_Then_ReturnsPartAfterLastDot(string family, string? expected)
    {
        Assert.Equal(expected, AppInfoResolver.ReadableFamilyName(family));
    }
}
