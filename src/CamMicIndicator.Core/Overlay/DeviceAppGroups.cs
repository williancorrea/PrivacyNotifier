using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Overlay;

/// <summary>An app using a device, as the panel shows it: its name and since when (local time).</summary>
/// <param name="DisplayName">Friendly name of the app (ATV-08).</param>
/// <param name="LocalSince">When the usage started, in the local time zone.</param>
/// <param name="SinceText">The start time for the panel, e.g. <c>"desde 14:32"</c> (since).</param>
public sealed record DeviceAppEntry(string DisplayName, DateTime LocalSince, string SinceText);

/// <summary>The apps using one device, oldest first.</summary>
/// <param name="Kind">The device.</param>
/// <param name="Title">Header of the group, e.g. <c>"Câmera"</c> (camera).</param>
/// <param name="Apps">At least one app.</param>
public sealed record DeviceAppGroup(DeviceKind Kind, string Title, IReadOnlyList<DeviceAppEntry> Apps);

/// <summary>
/// Groups the active usages by device for the tooltip and the panel of the floating icon (ATV-14; analysis, section 5.4).
/// </summary>
public static class DeviceAppGroups
{
    private const string AppSeparator = ", ";

    /// <summary>
    /// One group per device in use, the camera first. Within a group the apps keep the order of
    /// <paramref name="active"/> (oldest first); two usages with the same name are shown once, with the oldest time.
    /// </summary>
    public static IReadOnlyList<DeviceAppGroup> Build(
        IReadOnlyList<DeviceUsage> active,
        TimeZoneInfo timeZone,
        IIndicatorTexts texts)
    {
        ArgumentNullException.ThrowIfNull(active);
        ArgumentNullException.ThrowIfNull(timeZone);
        ArgumentNullException.ThrowIfNull(texts);

        var groups = new List<DeviceAppGroup>(2);
        AddGroup(groups, active, DeviceKind.Camera, texts.Camera, timeZone, texts);
        AddGroup(groups, active, DeviceKind.Microphone, texts.Microphone, timeZone, texts);
        return groups;
    }

    /// <summary>
    /// The tooltip: one line per group, e.g. <c>"Câmera: Teams (desde 14:32)"</c>; empty when nothing is in use (the
    /// icon is hidden then).
    /// </summary>
    public static string BuildToolTip(IReadOnlyList<DeviceAppGroup> groups, IIndicatorTexts texts)
    {
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(texts);

        var lines = groups.Select(g => texts.ToolTipLine(
            g.Title,
            string.Join(AppSeparator, g.Apps.Select(a => texts.AppSince(a.DisplayName, a.LocalSince)))));
        return string.Join('\n', lines);
    }

    private static void AddGroup(
        List<DeviceAppGroup> groups,
        IReadOnlyList<DeviceUsage> active,
        DeviceKind kind,
        string title,
        TimeZoneInfo timeZone,
        IIndicatorTexts texts)
    {
        var apps = active
            .Where(u => u.Kind == kind)
            .DistinctBy(u => u.DisplayName, StringComparer.CurrentCulture)
            .Select(u =>
            {
                var local = ToLocal(u.SinceUtc, timeZone);
                return new DeviceAppEntry(u.DisplayName, local, texts.Since(local));
            })
            .ToList();
        if (apps.Count > 0)
        {
            groups.Add(new DeviceAppGroup(kind, title, apps));
        }
    }

    // SinceUtc is always UTC (DeviceUsage), even when its Kind was lost on the way.
    private static DateTime ToLocal(DateTime sinceUtc, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(sinceUtc, DateTimeKind.Utc), timeZone);
}
