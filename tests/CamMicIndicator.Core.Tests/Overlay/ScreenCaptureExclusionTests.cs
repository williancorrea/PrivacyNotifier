using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class ScreenCaptureExclusionTests
{
    [Fact]
    public void Given_Constants_When_Read_Then_MatchWin32Values()
    {
        Assert.Equal(19041, ScreenCaptureExclusion.MinimumBuild);
        Assert.Equal(0u, ScreenCaptureExclusion.NoAffinity);
        Assert.Equal(0x11u, ScreenCaptureExclusion.ExcludeFromCaptureAffinity);
    }

    [Fact]
    public void Given_NullVersion_When_IsSupported_Then_ThrowsArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => ScreenCaptureExclusion.IsSupported(null!));

    [Theory]
    [InlineData("10.0.18362", false)]
    [InlineData("10.0.19040", false)]
    [InlineData("10.0.19041", true)]
    [InlineData("10.0.22631", true)]
    [InlineData("11.0.0", true)]
    [InlineData("6.3.9600", false)]
    public void Given_WindowsVersion_When_IsSupported_Then_ReturnsExpected(string version, bool expected) =>
        Assert.Equal(expected, ScreenCaptureExclusion.IsSupported(new Version(version)));

    [Theory]
    [InlineData(true, true, ScreenCaptureExclusion.ExcludeFromCaptureAffinity)]
    [InlineData(true, false, ScreenCaptureExclusion.NoAffinity)]
    [InlineData(false, true, ScreenCaptureExclusion.NoAffinity)]
    [InlineData(false, false, ScreenCaptureExclusion.NoAffinity)]
    public void Given_OptionAndSupport_When_AffinityFor_Then_ReturnsExpected(bool hide, bool supported, uint expected) =>
        Assert.Equal(expected, ScreenCaptureExclusion.AffinityFor(hide, supported));
}
