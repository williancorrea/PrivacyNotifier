using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.History;

/// <summary>One line of the history window (ATV-31), with the texts already formatted in local time.</summary>
/// <param name="Kind">Device that was used.</param>
/// <param name="Device">Name of the device.</param>
/// <param name="AppName">Name of the app.</param>
/// <param name="AppId">Identity of the app, shown as its tooltip.</param>
/// <param name="Start">Local date and time of the start.</param>
/// <param name="End">Local time of the end (with the date when it is another day).</param>
/// <param name="Duration">Length of the usage.</param>
public sealed record HistoryRow(
    DeviceKind Kind,
    string Device,
    string AppName,
    string AppId,
    string Start,
    string End,
    string Duration);

/// <summary>A choice of the day filter; <see cref="Day"/> is null for "every day".</summary>
public sealed record HistoryDayOption(DateOnly? Day, string Text);

/// <summary>A choice of the device filter; <see cref="Kind"/> is null for "both devices".</summary>
public sealed record HistoryDeviceOption(DeviceKind? Kind, string Text);

/// <summary>A choice of the app filter; <see cref="AppId"/> is null for "every app".</summary>
public sealed record HistoryAppOption(string? AppId, string Text);

/// <summary>A choice of the retention of the settings window.</summary>
public sealed record HistoryRetentionOption(int Days, string Text);
