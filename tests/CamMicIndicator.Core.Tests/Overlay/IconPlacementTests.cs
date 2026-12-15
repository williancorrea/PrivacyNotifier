using CamMicIndicator.Core.Overlay;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class IconPlacementTests
{
    private const string Display1 = @"\\.\DISPLAY1";
    private const string Display2 = @"\\.\DISPLAY2";
    private static readonly PixelSize IconSize = new(48, 48);

    private static MonitorInfo Primary(double scale = 1.0) =>
        new(Display1, new PixelRect(0, 0, 1920, 1080), new PixelRect(0, 0, 1920, 1040), scale, IsPrimary: true);

    private static MonitorInfo LeftSecondary() =>
        new(Display2, new PixelRect(-1920, 0, 1920, 1080), new PixelRect(-1920, 0, 1920, 1080), 1.0, IsPrimary: false);

    private static MonitorInfo Square(string name, int left) =>
        new(name, new PixelRect(left, 0, 1000, 1000), new PixelRect(left, 0, 1000, 1000), 1.0, IsPrimary: false);

    // ---- Locate ----

    [Fact]
    public void Given_NullMonitors_When_Locate_Then_ThrowsArgumentNull() =>
        Assert.Throws<ArgumentNullException>(() => IconPlacement.Locate(null, null!, IconSize));

    [Fact]
    public void Given_NoMonitors_When_Locate_Then_ReturnsNull() =>
        Assert.Null(IconPlacement.Locate(new IconPosition(Display1, 10, 10), [], IconSize));

    [Fact]
    public void Given_NullSaved_When_Locate_Then_ReturnsDefault()
    {
        var result = IconPlacement.Locate(null, [Primary()], IconSize);

        Assert.NotNull(result);
        Assert.True(result.Value.IsDefault);
        Assert.Equal(new PixelRect(1856, 16, 48, 48), result.Value.Rect);
    }

    [Fact]
    public void Given_SavedWithNullMonitor_When_Locate_Then_ReturnsDefault()
    {
        var result = IconPlacement.Locate(new IconPosition(null, 500, 400), [Primary()], IconSize);

        Assert.NotNull(result);
        Assert.True(result.Value.IsDefault);
    }

    [Fact]
    public void Given_UnknownMonitor_When_Locate_Then_ReturnsDefault()
    {
        var result = IconPlacement.Locate(new IconPosition(@"\\.\DISPLAY9", 500, 400), [Primary()], IconSize);

        Assert.NotNull(result);
        Assert.True(result.Value.IsDefault);
    }

    [Fact]
    public void Given_ValidSaved_When_Locate_Then_RectCenteredOnPoint()
    {
        var result = IconPlacement.Locate(new IconPosition(Display1, 500, 400), [Primary()], IconSize);

        Assert.NotNull(result);
        Assert.False(result.Value.IsDefault);
        Assert.Equal(new PixelRect(476, 376, 48, 48), result.Value.Rect);
    }

    [Fact]
    public void Given_MonitorNameWithOtherCase_When_Locate_Then_MatchesCaseInsensitively()
    {
        var result = IconPlacement.Locate(new IconPosition(@"\\.\display1", 500, 400), [Primary()], IconSize);

        Assert.NotNull(result);
        Assert.False(result.Value.IsDefault);
    }

    [Theory]
    [InlineData(2000, 400)]
    [InlineData(500, 1080)]
    [InlineData(-1, 400)]
    [InlineData(500, -1)]
    public void Given_CenterOutsideBounds_When_Locate_Then_ReturnsDefault(int x, int y)
    {
        var result = IconPlacement.Locate(new IconPosition(Display1, x, y), [Primary()], IconSize);

        Assert.NotNull(result);
        Assert.True(result.Value.IsDefault);
    }

    [Fact]
    public void Given_CenterNearTaskbar_When_Locate_Then_ClampedIntoWorkArea()
    {
        var result = IconPlacement.Locate(new IconPosition(Display1, 500, 1070), [Primary()], IconSize);

        Assert.NotNull(result);
        Assert.False(result.Value.IsDefault);
        Assert.Equal(new PixelRect(476, 992, 48, 48), result.Value.Rect);
    }

    [Fact]
    public void Given_SecondMonitorWithNegativeOrigin_When_Locate_Then_UsesItsOffset()
    {
        var result = IconPlacement.Locate(new IconPosition(Display2, 100, 200), [Primary(), LeftSecondary()], IconSize);

        Assert.NotNull(result);
        Assert.False(result.Value.IsDefault);
        Assert.Equal(new PixelRect(-1844, 176, 48, 48), result.Value.Rect);
    }

    // ---- DefaultRect ----

    [Fact]
    public void Given_NullMonitors_When_DefaultRect_Then_ThrowsArgumentNull() =>
        Assert.Throws<ArgumentNullException>(() => IconPlacement.DefaultRect(null!, IconSize));

    [Fact]
    public void Given_NoMonitors_When_DefaultRect_Then_ThrowsArgument() =>
        Assert.Throws<ArgumentException>(() => IconPlacement.DefaultRect([], IconSize));

    [Fact]
    public void Given_PrimaryNotFirst_When_DefaultRect_Then_UsesPrimary() =>
        Assert.Equal(new PixelRect(1856, 16, 48, 48), IconPlacement.DefaultRect([LeftSecondary(), Primary()], IconSize));

    [Fact]
    public void Given_NoPrimary_When_DefaultRect_Then_UsesFirstMonitor()
    {
        var rect = IconPlacement.DefaultRect([Square("A", 0), Square("B", 1100)], IconSize);

        Assert.Equal(new PixelRect(936, 16, 48, 48), rect);
    }

    [Fact]
    public void Given_PrimaryScaled_When_DefaultRect_Then_MarginScalesWithDpi() =>
        Assert.Equal(new PixelRect(1848, 24, 48, 48), IconPlacement.DefaultRect([Primary(1.5)], IconSize));

    [Fact]
    public void Given_RectLargerThanWorkArea_When_DefaultRect_Then_AlignedToWorkTopLeft()
    {
        var work = new PixelRect(10, 20, 40, 40);
        var monitor = new MonitorInfo(Display1, work, work, 1.0, IsPrimary: true);

        Assert.Equal(new PixelRect(10, 20, 100, 100), IconPlacement.DefaultRect([monitor], new PixelSize(100, 100)));
    }

    // ---- Drop ----

    [Fact]
    public void Given_NullMonitors_When_Drop_Then_ThrowsArgumentNull() =>
        Assert.Throws<ArgumentNullException>(() => IconPlacement.Drop(new PixelRect(0, 0, 48, 48), null!));

    [Fact]
    public void Given_NoMonitors_When_Drop_Then_ReturnsNull() =>
        Assert.Null(IconPlacement.Drop(new PixelRect(0, 0, 48, 48), []));

    [Theory]
    [InlineData(1860, 500, 1896, 524)]
    [InlineData(1856, 500, 1896, 524)]
    [InlineData(1855, 500, 1879, 524)]
    [InlineData(10, 500, 24, 524)]
    [InlineData(16, 500, 24, 524)]
    [InlineData(17, 500, 41, 524)]
    [InlineData(500, 10, 524, 24)]
    [InlineData(500, 16, 524, 24)]
    [InlineData(500, 17, 524, 41)]
    [InlineData(500, 980, 524, 1016)]
    [InlineData(500, 975, 524, 999)]
    public void Given_DropNearEdges_When_Drop_Then_SnapsOnlyWithinDistance(int left, int top, int expectedX, int expectedY)
    {
        var position = IconPlacement.Drop(new PixelRect(left, top, 48, 48), [Primary()]);

        Assert.Equal(new IconPosition(Display1, expectedX, expectedY), position);
    }

    [Theory]
    [InlineData(24, 24)]
    [InlineData(25, 49)]
    public void Given_ScaledMonitor_When_Drop_Then_SnapDistanceScalesWithDpi(int left, int expectedX)
    {
        var position = IconPlacement.Drop(new PixelRect(left, 500, 48, 48), [Primary(1.5)]);

        Assert.NotNull(position);
        Assert.Equal(expectedX, position.X);
    }

    [Fact]
    public void Given_DropPartlyOffScreen_When_Drop_Then_ClampedIntoWorkArea()
    {
        var position = IconPlacement.Drop(new PixelRect(-30, 500, 48, 48), [Primary()]);

        Assert.Equal(new IconPosition(Display1, 24, 524), position);
    }

    [Fact]
    public void Given_CenterBetweenMonitors_When_Drop_Then_UsesNearestMonitor()
    {
        var position = IconPlacement.Drop(new PixelRect(1056, 500, 48, 48), [Square("A", 0), Square("B", 1100)]);

        Assert.Equal(new IconPosition("B", 24, 524), position);
    }

    [Fact]
    public void Given_DropOnNegativeOriginMonitor_When_Drop_Then_CenterIsRelativeToMonitor()
    {
        var position = IconPlacement.Drop(new PixelRect(-1000, 500, 48, 48), [Primary(), LeftSecondary()]);

        Assert.Equal(new IconPosition(Display2, 944, 524), position);
    }

    [Theory]
    [InlineData(1860, 500)]
    [InlineData(700, 300)]
    [InlineData(5, 1030)]
    public void Given_DroppedRect_When_DropThenLocate_Then_ReturnsSnappedRect(int left, int top)
    {
        var monitors = new[] { Primary() };
        var position = IconPlacement.Drop(new PixelRect(left, top, 48, 48), monitors);

        var located = IconPlacement.Locate(position, monitors, IconSize);

        Assert.NotNull(located);
        Assert.False(located.Value.IsDefault);
        Assert.Equal(IconPlacement.ClampInto(IconPlacement.Snap(new PixelRect(left, top, 48, 48), monitors[0].WorkArea, 16), monitors[0].WorkArea), located.Value.Rect);
    }

    // ---- FindMonitor ----

    [Fact]
    public void Given_NullMonitors_When_FindMonitor_Then_ThrowsArgumentNull() =>
        Assert.Throws<ArgumentNullException>(() => IconPlacement.FindMonitor(new PixelPoint(0, 0), null!));

    [Fact]
    public void Given_NoMonitors_When_FindMonitor_Then_ThrowsArgument() =>
        Assert.Throws<ArgumentException>(() => IconPlacement.FindMonitor(new PixelPoint(0, 0), []));

    [Fact]
    public void Given_PointInsideMonitor_When_FindMonitor_Then_ReturnsContainingMonitor()
    {
        var monitor = IconPlacement.FindMonitor(new PixelPoint(1500, 500), [Square("A", 0), Square("B", 1100)]);

        Assert.Equal("B", monitor.DeviceName);
    }

    [Theory]
    [InlineData(1030, "A")]
    [InlineData(1060, "B")]
    public void Given_PointInGap_When_FindMonitor_Then_ReturnsNearestMonitor(int x, string expected)
    {
        var monitor = IconPlacement.FindMonitor(new PixelPoint(x, 500), [Square("A", 0), Square("B", 1100)]);

        Assert.Equal(expected, monitor.DeviceName);
    }

    // ---- Snap ----

    [Fact]
    public void Given_NarrowArea_When_Snap_Then_LeftAndTopPreferredOverRightAndBottom()
    {
        var snapped = IconPlacement.Snap(new PixelRect(5, 5, 20, 20), new PixelRect(0, 0, 30, 30), 16);

        Assert.Equal(new PixelRect(0, 0, 20, 20), snapped);
    }

    [Fact]
    public void Given_FarFromEdges_When_Snap_Then_RectUnchanged()
    {
        var rect = new PixelRect(500, 500, 20, 20);

        Assert.Equal(rect, IconPlacement.Snap(rect, new PixelRect(0, 0, 1000, 1000), 16));
    }

    [Fact]
    public void Given_NearRightAndBottom_When_Snap_Then_AlignsToThoseEdges()
    {
        var snapped = IconPlacement.Snap(new PixelRect(970, 970, 20, 20), new PixelRect(0, 0, 1000, 1000), 16);

        Assert.Equal(new PixelRect(980, 980, 20, 20), snapped);
    }

    // ---- ClampInto ----

    private static readonly PixelRect Area = new(0, 0, 1000, 1000);

    [Fact]
    public void Given_RectInside_When_ClampInto_Then_Unchanged()
    {
        var rect = new PixelRect(100, 100, 20, 20);

        Assert.Equal(rect, IconPlacement.ClampInto(rect, Area));
    }

    [Theory]
    [InlineData(-5, 50, 0, 50)]
    [InlineData(990, 50, 980, 50)]
    [InlineData(50, -5, 50, 0)]
    [InlineData(50, 990, 50, 980)]
    public void Given_RectOutsideASide_When_ClampInto_Then_MovedInside(int left, int top, int expectedLeft, int expectedTop) =>
        Assert.Equal(new PixelRect(expectedLeft, expectedTop, 20, 20), IconPlacement.ClampInto(new PixelRect(left, top, 20, 20), Area));

    [Fact]
    public void Given_RectLargerThanArea_When_ClampInto_Then_AlignedToAreaTopLeft() =>
        Assert.Equal(new PixelRect(10, 20, 2000, 2000), IconPlacement.ClampInto(new PixelRect(500, 500, 2000, 2000), new PixelRect(10, 20, 100, 100)));
}
