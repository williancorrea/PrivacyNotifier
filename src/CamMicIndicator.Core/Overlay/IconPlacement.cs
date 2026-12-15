using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.Overlay;

/// <summary>
/// Where the floating icon goes (ATV-13; analysis, sections 5.1 and 5.5). The saved <see cref="IconPosition"/> is the
/// center of the icon in physical pixels, relative to the top left corner of its monitor: the center does not move when
/// the width changes (circle and pill) or when the DPI changes the size, and the icon is then kept inside the work area,
/// so an icon snapped to an edge stays on it. Everything is in physical pixels.
/// </summary>
public static class IconPlacement
{
    /// <summary>Distance, in DIPs, between the default position and the top right corner of the work area.</summary>
    public const double ScreenMarginDips = 16;

    /// <summary>Distance, in DIPs, under which a dropped icon snaps to an edge of the work area.</summary>
    public const double SnapDistanceDips = 16;

    /// <summary>
    /// Rectangle of an icon of <paramref name="size"/>. The saved position is used when its monitor is connected and
    /// the point is still inside it; otherwise (first run, monitor disconnected, smaller resolution) the icon goes to the
    /// default position. Returns <see langword="null"/> when there is no monitor.
    /// </summary>
    public static IconLocation? Locate(IconPosition? saved, IReadOnlyList<MonitorInfo> monitors, PixelSize size)
    {
        ArgumentNullException.ThrowIfNull(monitors);
        if (monitors.Count == 0)
        {
            return null;
        }

        if (saved is not null && FindByName(saved.Monitor, monitors) is { } monitor)
        {
            var center = new PixelPoint(monitor.Bounds.Left + saved.X, monitor.Bounds.Top + saved.Y);
            if (monitor.Bounds.Contains(center))
            {
                return new IconLocation(ClampInto(PixelRect.CenteredOn(center, size), monitor.WorkArea), IsDefault: false);
            }
        }

        return new IconLocation(DefaultRect(monitors, size), IsDefault: true);
    }

    /// <summary>Top right corner of the work area of the primary monitor (or of the first one), with a margin.</summary>
    public static PixelRect DefaultRect(IReadOnlyList<MonitorInfo> monitors, PixelSize size)
    {
        ArgumentNullException.ThrowIfNull(monitors);
        if (monitors.Count == 0)
        {
            throw new ArgumentException("At least one monitor is required.", nameof(monitors));
        }

        var primary = monitors.FirstOrDefault(m => m.IsPrimary) ?? monitors[0];
        var margin = primary.ToPixels(ScreenMarginDips);
        var work = primary.WorkArea;
        var rect = new PixelRect(work.Right - size.Width - margin, work.Top + margin, size.Width, size.Height);
        return ClampInto(rect, work);
    }

    /// <summary>
    /// Position to save when the icon is dropped at <paramref name="dropped"/>: it snaps to the near edges of the work
    /// area of the monitor under its center, is kept inside that work area (never over the taskbar) and its center is
    /// stored relative to the monitor. Returns <see langword="null"/> when there is no monitor.
    /// </summary>
    public static IconPosition? Drop(PixelRect dropped, IReadOnlyList<MonitorInfo> monitors)
    {
        ArgumentNullException.ThrowIfNull(monitors);
        if (monitors.Count == 0)
        {
            return null;
        }

        var monitor = FindMonitor(dropped.Center, monitors);
        var snapped = Snap(dropped, monitor.WorkArea, monitor.ToPixels(SnapDistanceDips));
        var placed = ClampInto(snapped, monitor.WorkArea);
        var center = placed.Center;
        return new IconPosition(monitor.DeviceName, center.X - monitor.Bounds.Left, center.Y - monitor.Bounds.Top);
    }

    /// <summary>Monitor that contains <paramref name="point"/>, or the nearest one when it is between monitors.</summary>
    public static MonitorInfo FindMonitor(PixelPoint point, IReadOnlyList<MonitorInfo> monitors)
    {
        ArgumentNullException.ThrowIfNull(monitors);
        if (monitors.Count == 0)
        {
            throw new ArgumentException("At least one monitor is required.", nameof(monitors));
        }

        return monitors.FirstOrDefault(m => m.Bounds.Contains(point))
            ?? monitors.MinBy(m => m.Bounds.DistanceSquaredTo(point))!;
    }

    /// <summary>Moves each edge of <paramref name="rect"/> that is within <paramref name="distance"/> of the same edge of the area onto it.</summary>
    public static PixelRect Snap(PixelRect rect, PixelRect area, int distance)
    {
        var left = rect.Left;
        if (Math.Abs(rect.Left - area.Left) <= distance)
        {
            left = area.Left;
        }
        else if (Math.Abs(area.Right - rect.Right) <= distance)
        {
            left = area.Right - rect.Width;
        }

        var top = rect.Top;
        if (Math.Abs(rect.Top - area.Top) <= distance)
        {
            top = area.Top;
        }
        else if (Math.Abs(area.Bottom - rect.Bottom) <= distance)
        {
            top = area.Bottom - rect.Height;
        }

        return rect.MoveTo(left, top);
    }

    /// <summary>
    /// Moves <paramref name="rect"/> inside <paramref name="area"/>; a rectangle larger than the area is aligned to its
    /// top left corner.
    /// </summary>
    public static PixelRect ClampInto(PixelRect rect, PixelRect area)
    {
        var left = Math.Max(area.Left, Math.Min(rect.Left, area.Right - rect.Width));
        var top = Math.Max(area.Top, Math.Min(rect.Top, area.Bottom - rect.Height));
        return rect.MoveTo(left, top);
    }

    private static MonitorInfo? FindByName(string? deviceName, IReadOnlyList<MonitorInfo> monitors) =>
        deviceName is null
            ? null
            : monitors.FirstOrDefault(m => string.Equals(m.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));
}

/// <summary>Rectangle chosen for the icon; <see cref="IsDefault"/> is true when the saved position was not used.</summary>
public readonly record struct IconLocation(PixelRect Rect, bool IsDefault);
