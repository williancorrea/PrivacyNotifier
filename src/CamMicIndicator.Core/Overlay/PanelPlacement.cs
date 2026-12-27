namespace CamMicIndicator.Core.Overlay;

/// <summary>
/// Where the app panel of the floating icon opens and when the pointer keeps it open (ATV-14). It opens next to the icon,
/// towards the inside of the screen and always whole inside the work area. All values are in physical pixels.
/// </summary>
public static class PanelPlacement
{
    /// <summary>Space between the icon and the panel, in DIPs.</summary>
    public const double GapDips = 8;

    /// <summary>
    /// Below the icon when it fits, else above it. Aligned with the left edge of the icon when the icon is on the left
    /// half of the area, else with its right edge. Then moved inside <paramref name="workArea"/>.
    /// </summary>
    public static PixelRect Place(PixelRect icon, PixelSize panel, PixelRect workArea, int gap)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(gap);

        var below = icon.Bottom + gap;
        var top = below + panel.Height <= workArea.Bottom ? below : icon.Top - gap - panel.Height;
        var left = icon.Center.X <= workArea.Center.X ? icon.Left : icon.Right - panel.Width;
        return IconPlacement.ClampInto(new PixelRect(left, top, panel.Width, panel.Height), workArea);
    }

    /// <summary>
    /// True while the pointer keeps the panel open: on the icon, on the panel or in the gap between them, so it can cross
    /// from one to the other. Anywhere else the panel closes at once.
    /// </summary>
    public static bool KeepsOpen(PixelRect icon, PixelRect panel, PixelPoint pointer)
    {
        var gap = PixelRect.FromEdges(
            Math.Min(icon.Left, panel.Left),
            Math.Min(icon.Bottom, panel.Bottom),
            Math.Max(icon.Right, panel.Right),
            Math.Max(icon.Top, panel.Top));
        return icon.Contains(pointer) || panel.Contains(pointer) || gap.Contains(pointer);
    }
}
