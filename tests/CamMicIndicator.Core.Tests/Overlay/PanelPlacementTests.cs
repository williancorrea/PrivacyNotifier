using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class PanelPlacementTests
{
    private static readonly PixelRect WorkArea = new(0, 0, 1000, 800);
    private static readonly PixelSize Panel = new(200, 100);

    [Fact]
    public void Given_NegativeGap_When_Place_Then_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PanelPlacement.Place(new PixelRect(100, 100, 32, 32), Panel, WorkArea, -1));
    }

    [Fact]
    public void Given_RoomBelowAndIconOnLeft_When_Place_Then_OpensBelowAlignedToIconLeft()
    {
        var result = PanelPlacement.Place(new PixelRect(100, 100, 32, 32), Panel, WorkArea, 8);

        Assert.Equal(new PixelRect(100, 140, 200, 100), result);
    }

    [Fact]
    public void Given_NoRoomBelow_When_Place_Then_OpensAboveTheIcon()
    {
        var result = PanelPlacement.Place(new PixelRect(100, 700, 32, 32), Panel, WorkArea, 8);

        Assert.Equal(new PixelRect(100, 592, 200, 100), result);
    }

    [Fact]
    public void Given_PanelEndsExactlyAtWorkAreaBottom_When_Place_Then_StillOpensBelow()
    {
        var result = PanelPlacement.Place(new PixelRect(100, 660, 32, 32), Panel, WorkArea, 8);

        Assert.Equal(700, result.Top);
        Assert.Equal(800, result.Bottom);
    }

    [Fact]
    public void Given_IconOnRightHalf_When_Place_Then_AlignsToIconRight()
    {
        var result = PanelPlacement.Place(new PixelRect(900, 100, 32, 32), Panel, WorkArea, 8);

        Assert.Equal(new PixelRect(732, 140, 200, 100), result);
    }

    [Fact]
    public void Given_IconCenterExactlyAtAreaCenter_When_Place_Then_AlignsToIconLeft()
    {
        var result = PanelPlacement.Place(new PixelRect(484, 100, 32, 32), Panel, WorkArea, 8);

        Assert.Equal(484, result.Left);
    }

    [Fact]
    public void Given_IconPastRightEdge_When_Place_Then_ClampsInsideWorkArea()
    {
        var result = PanelPlacement.Place(new PixelRect(990, 100, 32, 32), Panel, WorkArea, 8);

        Assert.Equal(800, result.Left);
        Assert.Equal(1000, result.Right);
    }

    [Fact]
    public void Given_PanelTallerThanAreaAndIconAtTopLeft_When_Place_Then_ClampsToTopLeft()
    {
        var result = PanelPlacement.Place(new PixelRect(0, 0, 32, 32), new PixelSize(200, 900), WorkArea, 8);

        Assert.Equal(0, result.Left);
        Assert.Equal(0, result.Top);
    }

    [Fact]
    public void Given_WorkAreaWithOffset_When_Place_Then_StaysInsideThatArea()
    {
        var area = new PixelRect(1920, 0, 1920, 1080);

        var result = PanelPlacement.Place(new PixelRect(3800, 100, 32, 32), Panel, area, 8);

        Assert.Equal(new PixelRect(3632, 140, 200, 100), result);
    }

    [Fact]
    public void Given_ZeroGap_When_Place_Then_PanelTouchesTheIcon()
    {
        var result = PanelPlacement.Place(new PixelRect(100, 100, 32, 32), Panel, WorkArea, 0);

        Assert.Equal(132, result.Top);
    }
}
