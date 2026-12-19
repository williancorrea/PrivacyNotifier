namespace CamMicIndicator.Core.Settings;

/// <summary>
/// User preferences stored in <c>%APPDATA%\CamMicIndicator\settings.json</c> (analysis, section 8.1). Immutable: a change
/// is a copy made with <c>with</c> and passed to <see cref="ISettingsService.Update"/>. The defaults are the values of
/// section 8.1. Only preferences and the ignore list live here, never the usage history (its own file, ATV-31) or app data.
/// </summary>
public sealed record AppSettings
{
    /// <summary>Format version of the file, for future migrations.</summary>
    public const int CurrentVersion = 1;

    public const int MinIconSize = 24;
    public const int MaxIconSize = 64;
    public const int DefaultIconSize = 40;

    public const double MinIconOpacity = 0.4;
    public const double MaxIconOpacity = 1.0;
    public const double DefaultIconOpacity = 0.9;

    /// <summary>The defaults of section 8.1.</summary>
    public static AppSettings Default { get; } = new();

    public int Version { get; init; } = CurrentVersion;

    public bool ShowFloatingIcon { get; init; } = true;

    /// <summary>RF11: shown only while in use (default) or always.</summary>
    public FloatingIconMode FloatingIconMode { get; init; } = FloatingIconMode.OnlyWhenActive;

    /// <summary>RF14: size in DIPs, from <see cref="MinIconSize"/> to <see cref="MaxIconSize"/>.</summary>
    public int IconSize { get; init; } = DefaultIconSize;

    /// <summary>RF14: opacity from <see cref="MinIconOpacity"/> to <see cref="MaxIconOpacity"/>.</summary>
    public double IconOpacity { get; init; } = DefaultIconOpacity;

    /// <summary>RF06: last position of the icon; <see langword="null"/> until it is dragged (default position).</summary>
    public IconPosition? Position { get; init; }

    /// <summary>
    /// RF14: clicks go through the icon to the window under it (<c>WS_EX_TRANSPARENT</c>); the tray then offers a way to
    /// turn it off (ATV-20).
    /// </summary>
    public bool ClickThrough { get; init; }

    /// <summary>
    /// Keeps the floating icon pulsing while something is in use, instead of the short pulse of ~3 s (ATV-20; user's
    /// request, 15/12/2026). Off by default; the tray icon never animates.
    /// </summary>
    public bool PulseContinuously { get; init; }

    /// <summary>RF13: hide the icon from screen recordings and screen sharing.</summary>
    public bool HideFromScreenCapture { get; init; }

    /// <summary>
    /// RF08: toast when an app starts using a device (ATV-17). On by default again since the ignore list exists
    /// (user's choice, 16/12/2026, ATV-21): the apps the user trusts are silenced there instead.
    /// </summary>
    public bool NotifyOnStart { get; init; } = true;

    public bool NotifyOnStop { get; init; }

    /// <summary>
    /// RF10: the user's preference only. The real state always comes from the registry, through the StartupService
    /// (ATV-16), because the user can change it outside the app (analysis, section 8.2).
    /// </summary>
    public bool StartWithWindows { get; init; } = true;

    /// <summary>
    /// "Guardar histórico local" (keep a local history; ATV-31): off by default, so the app keeps nothing unless the user
    /// turns it on (analysis, section 9).
    /// </summary>
    public bool HistoryEnabled { get; init; }

    /// <summary>Days the history keeps a usage: one of <see cref="History.HistoryRetention.AllowedDays"/> (ATV-31).</summary>
    public int HistoryRetentionDays { get; init; } = History.HistoryRetention.DefaultDays;

    /// <summary>
    /// Language of the interface (ATV-35): one of <see cref="Localization.AppLanguages.Choices"/>; empty (the default)
    /// follows Windows. Applied when the app starts.
    /// </summary>
    public string Language { get; init; } = Localization.AppLanguages.System;

    /// <summary>RF12: apps that do not raise notifications (ATV-21).</summary>
    public IReadOnlyList<IgnoredApp> IgnoredApps { get; init; } = [];
}
