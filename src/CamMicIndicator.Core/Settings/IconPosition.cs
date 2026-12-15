namespace CamMicIndicator.Core.Settings;

/// <summary>
/// Saved position of the floating icon (RF06): the monitor device name (e.g. "\\.\DISPLAY1") and the coordinates
/// relative to it. The icon window (ATV-13) defines the unit and validates the position against the current monitors.
/// </summary>
/// <param name="Monitor">Device name of the monitor; <see langword="null"/> when unknown.</param>
/// <param name="X">Horizontal coordinate.</param>
/// <param name="Y">Vertical coordinate.</param>
public sealed record IconPosition(string? Monitor, int X, int Y);
