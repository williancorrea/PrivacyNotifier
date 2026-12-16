using CamMicIndicator.Core.Apps;

namespace CamMicIndicator.Core.Tests.Apps;

public sealed class PackageLogoFilesTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "CamMicIndicatorTests-" + Guid.NewGuid().ToString("N"));

    public PackageLogoFilesTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private string Touch(string name)
    {
        var path = Path.Combine(_root, name);
        File.WriteAllBytes(path, [1]);
        return path;
    }

    private string Logo => Path.Combine(_root, "Logo.png");

    [Fact]
    public void Given_NullLogoPath_When_Resolve_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => PackageLogoFiles.Resolve(null!, 32));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Given_BlankLogoPath_When_Resolve_Then_ThrowsArgumentException(string path)
    {
        Assert.Throws<ArgumentException>(() => PackageLogoFiles.Resolve(path, 32));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_NonPositiveSize_When_Resolve_Then_ThrowsArgumentOutOfRangeException(int size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PackageLogoFiles.Resolve(Logo, size));
    }

    [Fact]
    public void Given_ExactFileExists_When_Resolve_Then_ReturnsItEvenWithVariants()
    {
        var exact = Touch("Logo.png");
        Touch("Logo.targetsize-32.png");

        Assert.Equal(exact, PackageLogoFiles.Resolve(Logo, 32));
    }

    [Fact]
    public void Given_MissingFolder_When_Resolve_Then_ReturnsNull()
    {
        var path = Path.Combine(_root, "missing", "Logo.png");

        Assert.Null(PackageLogoFiles.Resolve(path, 32));
    }

    [Fact]
    public void Given_BareFileNameWithoutFolder_When_Resolve_Then_ReturnsNull()
    {
        Assert.Null(PackageLogoFiles.Resolve("cammic-nonexistent-logo.png", 32));
    }

    [Fact]
    public void Given_NoVariants_When_Resolve_Then_ReturnsNull()
    {
        Touch("Other.scale-200.png");

        Assert.Null(PackageLogoFiles.Resolve(Logo, 32));
    }

    [Theory]
    [InlineData(20, "Logo.targetsize-32.png")]
    [InlineData(32, "Logo.targetsize-32.png")]
    [InlineData(16, "Logo.targetsize-16.png")]
    [InlineData(33, "Logo.targetsize-48.png")]
    [InlineData(100, "Logo.targetsize-48.png")]
    public void Given_TargetSizeVariants_When_Resolve_Then_PicksSmallestNotBelowOtherwiseLargest(int size, string expected)
    {
        Touch("Logo.targetsize-16.png");
        Touch("Logo.targetsize-32.png");
        Touch("Logo.targetsize-48.png");

        Assert.Equal(Path.Combine(_root, expected), PackageLogoFiles.Resolve(Logo, size));
    }

    [Fact]
    public void Given_PlatedAndUnplatedAtSameSize_When_Resolve_Then_PrefersUnplated()
    {
        Touch("Logo.targetsize-32.png");
        var unplated = Touch("Logo.targetsize-32_altform-unplated.png");

        Assert.Equal(unplated, PackageLogoFiles.Resolve(Logo, 32));
    }

    [Fact]
    public void Given_TiedTargetSizeVariants_When_Resolve_Then_OrdersByPath()
    {
        var first = Touch("Logo.targetsize-32_a.png");
        Touch("Logo.targetsize-32_b.png");

        Assert.Equal(first, PackageLogoFiles.Resolve(Logo, 32));
    }

    [Fact]
    public void Given_TargetSizeAndScaleVariants_When_Resolve_Then_PrefersTargetSize()
    {
        var sized = Touch("Logo.targetsize-24.png");
        Touch("Logo.scale-400.png");

        Assert.Equal(sized, PackageLogoFiles.Resolve(Logo, 32));
    }

    [Fact]
    public void Given_ScaleVariants_When_Resolve_Then_PicksLargestScale()
    {
        Touch("Logo.scale-100.png");
        var largest = Touch("Logo.scale-400.png");
        Touch("Logo.scale-200.png");

        Assert.Equal(largest, PackageLogoFiles.Resolve(Logo, 32));
    }

    [Fact]
    public void Given_TiedScaleVariants_When_Resolve_Then_OrdersByPath()
    {
        var first = Touch("Logo.scale-200.png");
        Touch("Logo.scale-200_x.png");

        Assert.Equal(first, PackageLogoFiles.Resolve(Logo, 32));
    }

    [Fact]
    public void Given_OnlyContrastVariants_When_Resolve_Then_ReturnsNull()
    {
        Touch("Logo.scale-200_contrast-black.png");
        Touch("Logo.targetsize-32_contrast-white.png");

        Assert.Null(PackageLogoFiles.Resolve(Logo, 32));
    }

    [Fact]
    public void Given_ContrastAndNormalVariants_When_Resolve_Then_IgnoresContrast()
    {
        Touch("Logo.scale-400_contrast-black.png");
        var normal = Touch("Logo.scale-100.png");

        Assert.Equal(normal, PackageLogoFiles.Resolve(Logo, 32));
    }

    [Fact]
    public void Given_LongerExtension_When_Resolve_Then_IgnoresFile()
    {
        Touch("Logo.scale-200.pngx");

        Assert.Null(PackageLogoFiles.Resolve(Logo, 32));
    }

    [Fact]
    public void Given_NothingBetweenStemAndExtension_When_Resolve_Then_IgnoresFile()
    {
        Touch("Logo..png");

        Assert.Null(PackageLogoFiles.Resolve(Logo, 32));
    }

    [Fact]
    public void Given_OtherExtension_When_Resolve_Then_IgnoresFile()
    {
        Touch("Logo.scale-200.jpg");

        Assert.Null(PackageLogoFiles.Resolve(Logo, 32));
    }

    [Theory]
    [InlineData("Logo.scale-abc.png")]
    [InlineData("Logo.scale-0.png")]
    [InlineData("Logo.targetsize-0.png")]
    [InlineData("Logo.targetsize-x.png")]
    [InlineData("Logo.altform-unplated.png")]
    public void Given_QualifiersWithoutValidNumber_When_Resolve_Then_ReturnsNull(string name)
    {
        Touch(name);

        Assert.Null(PackageLogoFiles.Resolve(Logo, 32));
    }

    [Fact]
    public void Given_InvalidTargetSizeButValidScale_When_Resolve_Then_UsesScale()
    {
        var file = Touch("Logo.targetsize-0_scale-100.png");

        Assert.Equal(file, PackageLogoFiles.Resolve(Logo, 32));
    }
}
