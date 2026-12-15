namespace CamMicIndicator.Core.Overlay;

/// <summary>What a press of the left button turned out to be.</summary>
public enum DragGestureResult
{
    /// <summary>The button was not pressed on the icon (or the gesture was already finished).</summary>
    None,

    /// <summary>Released without moving past the threshold: a click (ATV-14).</summary>
    Click,

    /// <summary>Moved past the threshold: the icon was dragged.</summary>
    Drag,
}

/// <summary>
/// Tells a click from a drag of the floating icon (ATV-13) and keeps the icon under the cursor while it is dragged. The
/// grab point is kept as a fraction of the icon size, so the icon follows the cursor without jumping when a monitor
/// with another DPI changes its size. All points are in physical screen pixels.
/// </summary>
public sealed class DragGesture
{
    private readonly int _threshold;
    private PixelPoint _pressedAt;
    private double _grabX;
    private double _grabY;

    /// <param name="threshold">How far, in pixels on either axis, the cursor must move before a press becomes a drag.</param>
    public DragGesture(int threshold)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(threshold);
        _threshold = threshold;
    }

    public bool IsPressed { get; private set; }

    public bool IsDragging { get; private set; }

    /// <summary>Starts a gesture: the left button went down at <paramref name="cursor"/> on the icon at <paramref name="window"/>.</summary>
    public void Press(PixelPoint cursor, PixelRect window)
    {
        IsPressed = true;
        IsDragging = false;
        _pressedAt = cursor;
        _grabX = window.Width > 0 ? (double)(cursor.X - window.Left) / window.Width : 0;
        _grabY = window.Height > 0 ? (double)(cursor.Y - window.Top) / window.Height : 0;
    }

    /// <summary>
    /// The cursor moved to <paramref name="cursor"/>. Returns true while the gesture is a drag (from the move that
    /// passes the threshold on).
    /// </summary>
    public bool Move(PixelPoint cursor)
    {
        if (!IsPressed)
        {
            return false;
        }

        if (!IsDragging
            && (Math.Abs(cursor.X - _pressedAt.X) > _threshold || Math.Abs(cursor.Y - _pressedAt.Y) > _threshold))
        {
            IsDragging = true;
        }

        return IsDragging;
    }

    /// <summary>Top left corner that keeps the grab point of an icon of <paramref name="size"/> under <paramref name="cursor"/>.</summary>
    public PixelPoint TopLeftFor(PixelPoint cursor, PixelSize size) =>
        new(
            cursor.X - (int)Math.Round(_grabX * size.Width, MidpointRounding.AwayFromZero),
            cursor.Y - (int)Math.Round(_grabY * size.Height, MidpointRounding.AwayFromZero));

    /// <summary>Ends the gesture (button released or mouse capture lost) and says what it was.</summary>
    public DragGestureResult Release()
    {
        if (!IsPressed)
        {
            return DragGestureResult.None;
        }

        var result = IsDragging ? DragGestureResult.Drag : DragGestureResult.Click;
        IsPressed = false;
        IsDragging = false;
        return result;
    }
}
