using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class PixelGeometryTests
{
    private static readonly PixelRect Rect = new(10, 20, 100, 50);

    [Fact]
    public void Given_Rect_When_ReadEdgesAndSize_Then_ReturnsDerivedValues()
    {
        Assert.Equal(110, Rect.Right);
        Assert.Equal(70, Rect.Bottom);
        Assert.Equal(new PixelSize(100, 50), Rect.Size);
    }

    [Fact]
    public void Given_EvenSizedRect_When_ReadCenter_Then_ReturnsExactMiddle() =>
        Assert.Equal(new PixelPoint(60, 45), Rect.Center);

    [Fact]
    public void Given_OddSizedRect_When_ReadCenter_Then_RoundsTowardTopLeft() =>
        Assert.Equal(new PixelPoint(2, 3), new PixelRect(0, 0, 5, 7).Center);

    [Fact]
    public void Given_NegativeOriginOddRect_When_ReadCenter_Then_RoundsTowardTopLeft() =>
        Assert.Equal(new PixelPoint(-3, -3), new PixelRect(-5, -5, 5, 5).Center);

    [Fact]
    public void Given_Edges_When_FromEdges_Then_ComputesWidthAndHeight() =>
        Assert.Equal(new PixelRect(10, 20, 100, 50), PixelRect.FromEdges(10, 20, 110, 70));

    [Theory]
    [InlineData(48, 48)]
    [InlineData(5, 7)]
    [InlineData(47, 31)]
    public void Given_CenterAndSize_When_CenteredOn_Then_CenterRoundTrips(int width, int height)
    {
        var center = new PixelPoint(100, 100);

        var rect = PixelRect.CenteredOn(center, new PixelSize(width, height));

        Assert.Equal(center, rect.Center);
        Assert.Equal(new PixelSize(width, height), rect.Size);
    }

    [Theory]
    [InlineData(10, 20, true)]
    [InlineData(109, 69, true)]
    [InlineData(9, 20, false)]
    [InlineData(10, 19, false)]
    [InlineData(110, 40, false)]
    [InlineData(50, 70, false)]
    public void Given_Point_When_Contains_Then_LeftTopInclusiveRightBottomExclusive(int x, int y, bool expected) =>
        Assert.Equal(expected, Rect.Contains(new PixelPoint(x, y)));

    [Fact]
    public void Given_Rect_When_MoveTo_Then_KeepsSizeAndChangesOrigin() =>
        Assert.Equal(new PixelRect(-3, 8, 100, 50), Rect.MoveTo(-3, 8));

    [Theory]
    [InlineData(50, 40, 0L)]
    [InlineData(109, 69, 0L)]
    [InlineData(5, 40, 25L)]
    [InlineData(115, 40, 36L)]
    [InlineData(50, 15, 25L)]
    [InlineData(50, 75, 36L)]
    [InlineData(5, 15, 50L)]
    [InlineData(115, 75, 72L)]
    public void Given_Point_When_DistanceSquaredTo_Then_ReturnsSquaredDistanceToRect(int x, int y, long expected) =>
        Assert.Equal(expected, Rect.DistanceSquaredTo(new PixelPoint(x, y)));
}
