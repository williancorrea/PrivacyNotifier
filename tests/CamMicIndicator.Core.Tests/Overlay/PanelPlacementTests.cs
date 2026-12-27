using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class PanelPlacementTests
{
    private static readonly PixelRect WorkArea = new(0, 0, 1000, 800);
    private static readonly PixelSize Panel = new(200, 100);
    private static readonly PixelRect IconAtTop = new(100, 100, 32, 32);
    private static readonly PixelRect PanelBelow = new(100, 140, 200, 100);
    private static readonly PixelRect IconAtBottom = new(100, 700, 32, 32);
    private static readonly PixelRect PanelAbove = new(100, 592, 200, 100);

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

    [Theory]
    [InlineData(116, 116)]
    [InlineData(200, 200)]
    [InlineData(116, 136)]
    public void Given_PanelBelow_When_PointerOnIconPanelOrGap_Then_KeepsOpen(int x, int y)
    {
        Assert.True(PanelPlacement.KeepsOpen(IconAtTop, PanelBelow, new PixelPoint(x, y)));
    }

    [Theory]
    [InlineData(116, 716)]
    [InlineData(200, 640)]
    [InlineData(116, 696)]
    public void Given_PanelAbove_When_PointerOnIconPanelOrGap_Then_KeepsOpen(int x, int y)
    {
        Assert.True(PanelPlacement.KeepsOpen(IconAtBottom, PanelAbove, new PixelPoint(x, y)));
    }

    [Theory]
    [InlineData(100, 132, true)]
    [InlineData(100, 139, true)]
    [InlineData(250, 135, true)]
    [InlineData(299, 135, true)]
    [InlineData(99, 135, false)]
    [InlineData(300, 135, false)]
    public void Given_PanelBelow_When_PointerInGapRow_Then_KeepsOpenOnlyWithinBothWidths(int x, int y, bool expected)
    {
        Assert.Equal(expected, PanelPlacement.KeepsOpen(IconAtTop, PanelBelow, new PixelPoint(x, y)));
    }

    [Theory]
    [InlineData(732, 135, true)]
    [InlineData(931, 135, true)]
    [InlineData(731, 135, false)]
    [InlineData(932, 135, false)]
    public void Given_PanelExtendingLeftOfIcon_When_PointerInGapRow_Then_KeepsOpenOnlyWithinBothWidths(
        int x, int y, bool expected)
    {
        var icon = new PixelRect(900, 100, 32, 32);
        var panel = new PixelRect(732, 140, 200, 100);

        Assert.Equal(expected, PanelPlacement.KeepsOpen(icon, panel, new PixelPoint(x, y)));
    }

    [Theory]
    [InlineData(100, 200, true)]
    [InlineData(99, 200, false)]
    [InlineData(299, 200, true)]
    [InlineData(300, 200, false)]
    [InlineData(200, 239, true)]
    [InlineData(200, 240, false)]
    [InlineData(116, 100, true)]
    [InlineData(116, 99, false)]
    public void Given_PanelBelow_When_PointerAtOuterBoundary_Then_RightAndBottomAreExclusive(int x, int y, bool expected)
    {
        Assert.Equal(expected, PanelPlacement.KeepsOpen(IconAtTop, PanelBelow, new PixelPoint(x, y)));
    }

    [Theory]
    [InlineData(100, 640, true)]
    [InlineData(99, 640, false)]
    [InlineData(299, 640, true)]
    [InlineData(300, 640, false)]
    [InlineData(200, 592, true)]
    [InlineData(200, 591, false)]
    [InlineData(116, 731, true)]
    [InlineData(116, 732, false)]
    public void Given_PanelAbove_When_PointerAtOuterBoundary_Then_RightAndBottomAreExclusive(int x, int y, bool expected)
    {
        Assert.Equal(expected, PanelPlacement.KeepsOpen(IconAtBottom, PanelAbove, new PixelPoint(x, y)));
    }

    [Theory]
    [InlineData(132, 116)]
    [InlineData(200, 131)]
    [InlineData(99, 116)]
    [InlineData(900, 600)]
    [InlineData(-50, -50)]
    public void Given_PanelBelow_When_PointerBesideTheIconOrFarAway_Then_Closes(int x, int y)
    {
        Assert.False(PanelPlacement.KeepsOpen(IconAtTop, PanelBelow, new PixelPoint(x, y)));
    }

    [Theory]
    [InlineData(116, 116, true)]
    [InlineData(250, 90, true)]
    [InlineData(250, 170, true)]
    [InlineData(150, 116, false)]
    [InlineData(150, 90, false)]
    [InlineData(150, 170, false)]
    public void Given_PanelOverlappingIconRows_When_KeepsOpen_Then_ThereIsNoGapStrip(int x, int y, bool expected)
    {
        var panel = new PixelRect(200, 80, 200, 100);

        Assert.Equal(expected, PanelPlacement.KeepsOpen(IconAtTop, panel, new PixelPoint(x, y)));
    }

    [Theory]
    [InlineData(116, 131, true)]
    [InlineData(116, 132, true)]
    [InlineData(250, 132, true)]
    [InlineData(250, 131, false)]
    public void Given_PanelTouchingTheIcon_When_KeepsOpen_Then_OnlyIconAndPanelCount(int x, int y, bool expected)
    {
        var panel = new PixelRect(100, 132, 200, 100);

        Assert.Equal(expected, PanelPlacement.KeepsOpen(IconAtTop, panel, new PixelPoint(x, y)));
    }

    [Theory]
    [InlineData(-1790, 110, true)]
    [InlineData(-1700, 135, true)]
    [InlineData(-1700, 200, true)]
    [InlineData(-1801, 135, false)]
    [InlineData(-1600, 135, false)]
    [InlineData(-1700, 110, false)]
    public void Given_MonitorLeftOfPrimary_When_KeepsOpen_Then_HandlesNegativeCoordinates(int x, int y, bool expected)
    {
        var icon = new PixelRect(-1800, 100, 32, 32);
        var panel = new PixelRect(-1800, 140, 200, 100);

        Assert.Equal(expected, PanelPlacement.KeepsOpen(icon, panel, new PixelPoint(x, y)));
    }

    [Theory]
    [InlineData(100, 100)]
    [InlineData(900, 100)]
    [InlineData(100, 700)]
    [InlineData(900, 700)]
    public void Given_PlacedPanel_When_PointerMovesStraightFromIconToPanel_Then_KeepsOpenAllTheWay(int left, int top)
    {
        var icon = new PixelRect(left, top, 32, 32);
        var panel = PanelPlacement.Place(icon, Panel, WorkArea, 8);
        var from = Math.Min(icon.Center.Y, panel.Center.Y);
        var to = Math.Max(icon.Center.Y, panel.Center.Y);

        Assert.All(
            Enumerable.Range(from, to - from + 1),
            y => Assert.True(PanelPlacement.KeepsOpen(icon, panel, new PixelPoint(icon.Center.X, y))));
    }
}
