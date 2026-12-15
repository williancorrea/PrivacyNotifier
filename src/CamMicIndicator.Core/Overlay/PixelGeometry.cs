namespace CamMicIndicator.Core.Overlay;

/// <summary>Point in physical screen pixels (virtual screen coordinates of a Per-Monitor V2 process).</summary>
public readonly record struct PixelPoint(int X, int Y);

/// <summary>Size in physical pixels.</summary>
public readonly record struct PixelSize(int Width, int Height);

/// <summary>Rectangle in physical screen pixels; <see cref="Right"/> and <see cref="Bottom"/> are exclusive.</summary>
public readonly record struct PixelRect(int Left, int Top, int Width, int Height)
{
    public int Right => Left + Width;

    public int Bottom => Top + Height;

    public PixelSize Size => new(Width, Height);

    /// <summary>Center of the rectangle, rounded towards the top left corner.</summary>
    public PixelPoint Center => new(Left + (Width / 2), Top + (Height / 2));

    /// <summary>Builds the rectangle from its edges (<c>RECT</c> of Win32).</summary>
    public static PixelRect FromEdges(int left, int top, int right, int bottom) => new(left, top, right - left, bottom - top);

    /// <summary>Rectangle of <paramref name="size"/> whose <see cref="Center"/> is <paramref name="center"/>.</summary>
    public static PixelRect CenteredOn(PixelPoint center, PixelSize size) =>
        new(center.X - (size.Width / 2), center.Y - (size.Height / 2), size.Width, size.Height);

    public bool Contains(PixelPoint point) =>
        point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;

    public PixelRect MoveTo(int left, int top) => this with { Left = left, Top = top };

    /// <summary>Squared distance from <paramref name="point"/> to the rectangle; zero when it is inside.</summary>
    public long DistanceSquaredTo(PixelPoint point)
    {
        long dx = Math.Max(Math.Max(Left - point.X, point.X - (Right - 1)), 0);
        long dy = Math.Max(Math.Max(Top - point.Y, point.Y - (Bottom - 1)), 0);
        return (dx * dx) + (dy * dy);
    }
}

/// <summary>
/// A display monitor: its device name (e.g. "\\.\DISPLAY1"), its bounds, its work area (without the taskbar and the
/// docked toolbars), its DPI scale (1.0 = 96 DPI) and whether it is the primary monitor.
/// </summary>
public sealed record MonitorInfo(string DeviceName, PixelRect Bounds, PixelRect WorkArea, double DpiScale, bool IsPrimary)
{
    /// <summary>Converts a length in DIPs (1/96 inch) into physical pixels of this monitor.</summary>
    public int ToPixels(double dips) => (int)Math.Round(dips * DpiScale, MidpointRounding.AwayFromZero);
}
