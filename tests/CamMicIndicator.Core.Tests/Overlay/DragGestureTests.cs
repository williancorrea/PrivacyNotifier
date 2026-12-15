using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class DragGestureTests
{
    private static readonly PixelRect Window = new(100, 100, 40, 40);

    private static DragGesture PressedGesture(int threshold = 4)
    {
        var gesture = new DragGesture(threshold);
        gesture.Press(new PixelPoint(110, 120), Window);
        return gesture;
    }

    [Fact]
    public void Given_NegativeThreshold_When_Construct_Then_ThrowsArgumentOutOfRange() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new DragGesture(-1));

    [Fact]
    public void Given_ZeroThreshold_When_Construct_Then_IsAllowed()
    {
        var gesture = new DragGesture(0);

        Assert.False(gesture.IsPressed);
    }

    [Fact]
    public void Given_NewGesture_When_ReadState_Then_NotPressedNorDragging()
    {
        var gesture = new DragGesture(4);

        Assert.False(gesture.IsPressed);
        Assert.False(gesture.IsDragging);
    }

    [Fact]
    public void Given_NotPressed_When_Move_Then_ReturnsFalse()
    {
        var gesture = new DragGesture(4);

        Assert.False(gesture.Move(new PixelPoint(500, 500)));
        Assert.False(gesture.IsDragging);
    }

    [Fact]
    public void Given_Pressed_When_Press_Then_IsPressedAndNotDragging()
    {
        var gesture = PressedGesture();

        Assert.True(gesture.IsPressed);
        Assert.False(gesture.IsDragging);
    }

    [Theory]
    [InlineData(110, 120)]
    [InlineData(114, 120)]
    [InlineData(106, 120)]
    [InlineData(110, 124)]
    [InlineData(110, 116)]
    public void Given_MoveWithinThreshold_When_Move_Then_StaysClick(int x, int y)
    {
        var gesture = PressedGesture();

        Assert.False(gesture.Move(new PixelPoint(x, y)));
        Assert.False(gesture.IsDragging);
    }

    [Theory]
    [InlineData(115, 120)]
    [InlineData(105, 120)]
    [InlineData(110, 125)]
    [InlineData(110, 115)]
    public void Given_MoveBeyondThreshold_When_Move_Then_BecomesDrag(int x, int y)
    {
        var gesture = PressedGesture();

        Assert.True(gesture.Move(new PixelPoint(x, y)));
        Assert.True(gesture.IsDragging);
    }

    [Fact]
    public void Given_Dragging_When_CursorReturnsToStart_Then_StaysDragging()
    {
        var gesture = PressedGesture();
        gesture.Move(new PixelPoint(200, 200));

        Assert.True(gesture.Move(new PixelPoint(110, 120)));
        Assert.True(gesture.IsDragging);
    }

    [Fact]
    public void Given_ZeroThreshold_When_MoveOnePixel_Then_BecomesDrag()
    {
        var gesture = new DragGesture(0);
        gesture.Press(new PixelPoint(110, 120), Window);

        Assert.False(gesture.Move(new PixelPoint(110, 120)));
        Assert.True(gesture.Move(new PixelPoint(111, 120)));
    }

    [Fact]
    public void Given_NotPressed_When_Release_Then_ReturnsNone() =>
        Assert.Equal(DragGestureResult.None, new DragGesture(4).Release());

    [Fact]
    public void Given_PressWithoutMove_When_Release_Then_ReturnsClickAndResets()
    {
        var gesture = PressedGesture();

        Assert.Equal(DragGestureResult.Click, gesture.Release());
        Assert.False(gesture.IsPressed);
        Assert.False(gesture.IsDragging);
    }

    [Fact]
    public void Given_Drag_When_Release_Then_ReturnsDragAndResets()
    {
        var gesture = PressedGesture();
        gesture.Move(new PixelPoint(300, 300));

        Assert.Equal(DragGestureResult.Drag, gesture.Release());
        Assert.False(gesture.IsPressed);
        Assert.False(gesture.IsDragging);
    }

    [Fact]
    public void Given_Released_When_ReleaseAgain_Then_ReturnsNone()
    {
        var gesture = PressedGesture();
        gesture.Release();

        Assert.Equal(DragGestureResult.None, gesture.Release());
    }

    [Fact]
    public void Given_Released_When_Move_Then_ReturnsFalse()
    {
        var gesture = PressedGesture();
        gesture.Move(new PixelPoint(300, 300));
        gesture.Release();

        Assert.False(gesture.Move(new PixelPoint(400, 400)));
    }

    [Fact]
    public void Given_PreviousDrag_When_PressAgain_Then_ResetsIsDragging()
    {
        var gesture = PressedGesture();
        gesture.Move(new PixelPoint(300, 300));

        gesture.Press(new PixelPoint(110, 120), Window);

        Assert.True(gesture.IsPressed);
        Assert.False(gesture.IsDragging);
        Assert.Equal(DragGestureResult.Click, gesture.Release());
    }

    [Fact]
    public void Given_GrabAtQuarterWidth_When_SizeGrows_Then_KeepsGrabFraction()
    {
        var gesture = PressedGesture();

        var topLeft = gesture.TopLeftFor(new PixelPoint(200, 200), new PixelSize(60, 60));

        Assert.Equal(new PixelPoint(185, 170), topLeft);
    }

    [Fact]
    public void Given_FractionalOffset_When_TopLeftFor_Then_RoundsAwayFromZero()
    {
        var gesture = PressedGesture();

        var topLeft = gesture.TopLeftFor(new PixelPoint(200, 200), new PixelSize(50, 50));

        Assert.Equal(new PixelPoint(187, 175), topLeft);
    }

    [Fact]
    public void Given_ZeroSizeWindow_When_TopLeftFor_Then_ReturnsCursor()
    {
        var gesture = new DragGesture(4);
        gesture.Press(new PixelPoint(110, 120), new PixelRect(100, 100, 0, 0));

        Assert.Equal(new PixelPoint(200, 300), gesture.TopLeftFor(new PixelPoint(200, 300), new PixelSize(48, 48)));
    }

    [Fact]
    public void Given_ZeroHeightWindow_When_TopLeftFor_Then_OnlyHorizontalGrabApplies()
    {
        var gesture = new DragGesture(4);
        gesture.Press(new PixelPoint(110, 120), new PixelRect(100, 100, 40, 0));

        Assert.Equal(new PixelPoint(188, 300), gesture.TopLeftFor(new PixelPoint(200, 300), new PixelSize(48, 48)));
    }

    [Fact]
    public void Given_ZeroWidthWindow_When_TopLeftFor_Then_OnlyVerticalGrabApplies()
    {
        var gesture = new DragGesture(4);
        gesture.Press(new PixelPoint(110, 120), new PixelRect(100, 100, 0, 40));

        Assert.Equal(new PixelPoint(200, 276), gesture.TopLeftFor(new PixelPoint(200, 300), new PixelSize(48, 48)));
    }
}
