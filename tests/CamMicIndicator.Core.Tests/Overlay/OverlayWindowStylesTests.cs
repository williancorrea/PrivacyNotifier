using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class OverlayWindowStylesTests
{
    private const long Layered = 0x0008_0000;

    [Fact]
    public void Given_Constants_When_Read_Then_MatchWin32Values()
    {
        Assert.Equal(-20, OverlayWindowStyles.ExtendedStyleIndex);
        Assert.Equal(0x8L, OverlayWindowStyles.Topmost);
        Assert.Equal(0x80L, OverlayWindowStyles.ToolWindow);
        Assert.Equal(0x40000L, OverlayWindowStyles.AppWindow);
        Assert.Equal(0x08000000L, OverlayWindowStyles.NoActivate);
        Assert.Equal(0x21, OverlayWindowStyles.MouseActivateMessage);
        Assert.Equal(3, OverlayWindowStyles.MouseActivateNoActivate);
    }

    [Fact]
    public void Given_NoStyles_When_ToOverlay_Then_AddsTopmostToolWindowAndNoActivate()
    {
        var result = OverlayWindowStyles.ToOverlay(0);

        Assert.Equal(
            OverlayWindowStyles.Topmost | OverlayWindowStyles.ToolWindow | OverlayWindowStyles.NoActivate,
            result);
    }

    [Fact]
    public void Given_OtherStyles_When_ToOverlay_Then_KeepsThem()
    {
        var result = OverlayWindowStyles.ToOverlay(Layered);

        Assert.Equal(Layered, result & Layered);
        Assert.Equal(OverlayWindowStyles.NoActivate, result & OverlayWindowStyles.NoActivate);
    }

    [Fact]
    public void Given_AppWindowStyle_When_ToOverlay_Then_RemovesIt()
    {
        var result = OverlayWindowStyles.ToOverlay(OverlayWindowStyles.AppWindow | Layered);

        Assert.Equal(0, result & OverlayWindowStyles.AppWindow);
        Assert.Equal(Layered, result & Layered);
    }

    [Fact]
    public void Given_AlreadyOverlay_When_ToOverlayAgain_Then_ResultIsUnchanged()
    {
        var once = OverlayWindowStyles.ToOverlay(Layered | OverlayWindowStyles.AppWindow);

        Assert.Equal(once, OverlayWindowStyles.ToOverlay(once));
    }
}
