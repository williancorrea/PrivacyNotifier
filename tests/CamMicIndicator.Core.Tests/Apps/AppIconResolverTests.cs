using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Apps;

public sealed class AppIconResolverTests : IDisposable
{
    private const string ExePath = "c:\\apps\\teams.exe";
    private const string Family = "Contoso.Teams_abc123";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "CamMicIndicatorTests-" + Guid.NewGuid().ToString("N"));
    private readonly FakeAppIconLoader _loader = new();
    private readonly FakePackageLogoReader _packages = new();
    private readonly RecordingDebugLog _log = new();

    public AppIconResolverTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private AppIconResolver<TestImage> Create() => new(_loader, _packages, _log);

    private string LogoSetup(string? variantName = "Logo.scale-200.png")
    {
        if (variantName is not null)
        {
            File.WriteAllBytes(Path.Combine(_root, variantName), [1]);
        }

        var logo = Path.Combine(_root, "Logo.png");
        _packages.Set(Family, logo);
        return Path.Combine(_root, variantName ?? "Logo.png");
    }

    [Fact]
    public void Given_NullLoader_When_Constructing_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AppIconResolver<TestImage>(null!, _packages, _log));
    }

    [Fact]
    public void Given_NullPackages_When_Constructing_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AppIconResolver<TestImage>(_loader, null!, _log));
    }

    [Fact]
    public void Given_NullLog_When_Constructing_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AppIconResolver<TestImage>(_loader, _packages, null!));
    }

    [Fact]
    public async Task Given_NullAppId_When_GetIcon_Then_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => Create().GetIconAsync(null!, null, 32));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Given_BlankAppId_When_GetIcon_Then_ThrowsArgumentException(string appId)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Create().GetIconAsync(appId, null, 32));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Given_NonPositiveSize_When_GetIcon_Then_ThrowsArgumentOutOfRangeException(int size)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Create().GetIconAsync(ExePath, null, size));
    }

    [Fact]
    public async Task Given_ProtectedProcessId_When_GetIcon_Then_ReturnsNullWithoutLoading()
    {
        var icon = await Create().GetIconAsync(AppIds.ForProtectedProcess(4), Family, 32);

        Assert.Null(icon);
        Assert.Empty(_loader.ExecutableCalls);
        Assert.Empty(_loader.ImageCalls);
        Assert.Empty(_packages.Calls);
    }

    [Fact]
    public async Task Given_NoPackage_When_GetIcon_Then_LoadsExecutableIconOnly()
    {
        var icon = await Create().GetIconAsync(ExePath, null, 32);

        Assert.Equal(new TestImage(ExePath, 32), icon);
        Assert.Empty(_packages.Calls);
        Assert.Empty(_loader.ImageCalls);
        Assert.Contains(_log.Messages, m => m.Contains("loaded (32 px)", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Given_NoPackageAndNoExecutableIcon_When_GetIcon_Then_ReturnsNullAndLogsNotFound()
    {
        _loader.SetReturnsNull(ExePath);

        var icon = await Create().GetIconAsync(ExePath, null, 32);

        Assert.Null(icon);
        Assert.Contains(_log.Messages, m => m.Contains("not found", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Given_ExecutableLoaderThrows_When_GetIcon_Then_LogsAndReturnsNull()
    {
        _loader.SetThrowing(ExePath);

        var icon = await Create().GetIconAsync(ExePath, null, 32);

        Assert.Null(icon);
        Assert.Contains(_log.Messages, m => m.Contains("Failed to load the icon of", StringComparison.Ordinal));
        Assert.Single(_log.Exceptions);
    }

    [Fact]
    public async Task Given_PackageWithLogoFile_When_GetIcon_Then_UsesLogoImage()
    {
        var variant = LogoSetup();

        var icon = await Create().GetIconAsync(ExePath, Family, 32);

        Assert.Equal(new TestImage(variant, 32), icon);
        Assert.Empty(_loader.ExecutableCalls);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Given_BlankLogoPath_When_GetIcon_Then_FallsBackToExecutableIcon(string? logoPath)
    {
        _packages.Set(Family, logoPath);

        var icon = await Create().GetIconAsync(ExePath, Family, 32);

        Assert.Equal(new TestImage(ExePath, 32), icon);
        Assert.Empty(_loader.ImageCalls);
    }

    [Fact]
    public async Task Given_NoLogoFileFound_When_GetIcon_Then_FallsBackToExecutableIcon()
    {
        LogoSetup(variantName: null);

        var icon = await Create().GetIconAsync(ExePath, Family, 32);

        Assert.Equal(new TestImage(ExePath, 32), icon);
        Assert.Empty(_loader.ImageCalls);
    }

    [Fact]
    public async Task Given_LogoImageCannotBeDecoded_When_GetIcon_Then_FallsBackToExecutableIcon()
    {
        var variant = LogoSetup();
        _loader.SetReturnsNull(variant);

        var icon = await Create().GetIconAsync(ExePath, Family, 32);

        Assert.Equal(new TestImage(ExePath, 32), icon);
        Assert.Single(_loader.ImageCalls);
    }

    [Fact]
    public async Task Given_LogoReaderThrows_When_GetIcon_Then_LogsAndFallsBackToExecutableIcon()
    {
        _packages.SetThrowing(Family);

        var icon = await Create().GetIconAsync(ExePath, Family, 32);

        Assert.Equal(new TestImage(ExePath, 32), icon);
        Assert.Contains(_log.Messages, m => m.Contains("Failed to load the logo of package", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Given_ImageLoaderThrows_When_GetIcon_Then_LogsAndFallsBackToExecutableIcon()
    {
        var variant = LogoSetup();
        _loader.SetThrowing(variant);

        var icon = await Create().GetIconAsync(ExePath, Family, 32);

        Assert.Equal(new TestImage(ExePath, 32), icon);
        Assert.Contains(_log.Messages, m => m.Contains("Failed to load the logo of package", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Given_LogoAndExecutableBothFail_When_GetIcon_Then_ReturnsNullAndNeverFaults()
    {
        var variant = LogoSetup();
        _loader.SetThrowing(variant);
        _loader.SetThrowing(ExePath);

        var icon = await Create().GetIconAsync(ExePath, Family, 32);

        Assert.Null(icon);
        Assert.Equal(2, _log.Exceptions.Count);
    }

    [Fact]
    public async Task Given_SameKey_When_GetIconTwice_Then_LoadsOnce()
    {
        var resolver = Create();

        var first = await resolver.GetIconAsync(ExePath, null, 32);
        var second = await resolver.GetIconAsync(ExePath, null, 32);

        Assert.Same(first, second);
        Assert.Single(_loader.ExecutableCalls);
    }

    [Fact]
    public async Task Given_ConcurrentCallsForSameKey_When_GetIcon_Then_LoadsOnce()
    {
        var resolver = Create();

        var tasks = Enumerable.Range(0, 32)
            .Select(_ => Task.Run(() => resolver.GetIconAsync(ExePath, null, 32)))
            .ToArray();
        var icons = await Task.WhenAll(tasks);

        Assert.All(icons, icon => Assert.Same(icons[0], icon));
        Assert.Single(_loader.ExecutableCalls);
    }

    [Fact]
    public async Task Given_DifferentSize_When_GetIcon_Then_LoadsAgain()
    {
        var resolver = Create();

        var small = await resolver.GetIconAsync(ExePath, null, 16);
        var large = await resolver.GetIconAsync(ExePath, null, 48);

        Assert.Equal(16, small!.SizePx);
        Assert.Equal(48, large!.SizePx);
        Assert.Equal(2, _loader.ExecutableCalls.Count);
    }

    [Fact]
    public async Task Given_DifferentPackageFamily_When_GetIcon_Then_LoadsAgain()
    {
        var resolver = Create();

        await resolver.GetIconAsync(ExePath, null, 32);
        await resolver.GetIconAsync(ExePath, "Other.Family_xyz", 32);

        Assert.Equal(2, _loader.ExecutableCalls.Count);
    }
}
