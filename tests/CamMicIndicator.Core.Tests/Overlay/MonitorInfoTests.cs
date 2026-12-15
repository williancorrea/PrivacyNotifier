using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class MonitorInfoTests
{
    private static MonitorInfo Monitor(double scale)
    {
        var area = new PixelRect(0, 0, 1920, 1080);
        return new MonitorInfo(@"\\.\DISPLAY1", area, area, scale, IsPrimary: true);
    }

    [Theory]
    [InlineData(1.0, 16, 16)]
    [InlineData(1.5, 16, 24)]
    [InlineData(1.25, 16, 20)]
    [InlineData(1.25, 2, 3)]
    [InlineData(1.25, -2, -3)]
    [InlineData(2.0, 0, 0)]
    public void Given_DpiScale_When_ToPixels_Then_RoundsMidpointAwayFromZero(double scale, double dips, int expected) =>
        Assert.Equal(expected, Monitor(scale).ToPixels(dips));

    [Fact]
    public void Given_ZeroScale_When_ToPixels_Then_ReturnsZero() =>
        Assert.Equal(0, Monitor(0).ToPixels(16));
}
