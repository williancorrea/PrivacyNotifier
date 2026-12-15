namespace CamMicIndicator.Core.Settings;

/// <summary>
/// Saved position of the floating icon (RF06): the monitor device name (e.g. "\\.\DISPLAY1") and the center of the icon
/// in physical pixels, relative to the top left corner of that monitor. <see cref="Overlay.IconPlacement"/> validates
/// it against the current monitors (ATV-13).
/// </summary>
/// <param name="Monitor">Device name of the monitor; <see langword="null"/> when unknown.</param>
/// <param name="X">Horizontal coordinate of the center, in physical pixels from the left edge of the monitor.</param>
/// <param name="Y">Vertical coordinate of the center, in physical pixels from the top edge of the monitor.</param>
public sealed record IconPosition(string? Monitor, int X, int Y);
