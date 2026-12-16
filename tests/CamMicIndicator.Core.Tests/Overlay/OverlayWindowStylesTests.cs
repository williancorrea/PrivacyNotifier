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

    [Fact]
    public void Given_Constants_When_ReadClickThroughStyles_Then_MatchWin32Values()
    {
        Assert.Equal(0x20L, OverlayWindowStyles.Transparent);
        Assert.Equal(0x80000L, OverlayWindowStyles.Layered);
    }

    [Fact]
    public void Given_NoStyles_When_WithClickThroughOn_Then_AddsTransparentAndLayered()
    {
        var result = OverlayWindowStyles.WithClickThrough(0, true);

        Assert.Equal(OverlayWindowStyles.Transparent | OverlayWindowStyles.Layered, result);
    }

    [Fact]
    public void Given_OtherStyles_When_WithClickThroughOn_Then_KeepsThem()
    {
        var result = OverlayWindowStyles.WithClickThrough(OverlayWindowStyles.ToolWindow, true);

        Assert.Equal(OverlayWindowStyles.ToolWindow, result & OverlayWindowStyles.ToolWindow);
        Assert.Equal(OverlayWindowStyles.Transparent, result & OverlayWindowStyles.Transparent);
    }

    [Fact]
    public void Given_ClickThroughOn_When_WithClickThroughOff_Then_RemovesOnlyTransparent()
    {
        var style = OverlayWindowStyles.Transparent | OverlayWindowStyles.Layered | OverlayWindowStyles.NoActivate;

        var result = OverlayWindowStyles.WithClickThrough(style, false);

        Assert.Equal(0, result & OverlayWindowStyles.Transparent);
        Assert.Equal(OverlayWindowStyles.Layered | OverlayWindowStyles.NoActivate, result);
    }

    [Fact]
    public void Given_ClickThroughAlreadyOff_When_WithClickThroughOff_Then_ResultIsUnchanged()
    {
        Assert.Equal(Layered, OverlayWindowStyles.WithClickThrough(Layered, false));
    }

    [Fact]
    public void Given_ClickThroughAlreadyOn_When_WithClickThroughOnAgain_Then_ResultIsUnchanged()
    {
        var once = OverlayWindowStyles.WithClickThrough(0, true);

        Assert.Equal(once, OverlayWindowStyles.WithClickThrough(once, true));
    }
}
