using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.IgnoredApps;
using CamMicIndicator.Core.Termination;

namespace CamMicIndicator.Core.Overlay;

/// <summary>
/// An app using a device, as the panel shows it: its icon (ATV-23, loaded by the window from <see cref="AppId"/> and
/// <see cref="PackageFamilyName"/>), its name and since when (local time).
/// </summary>
/// <param name="AppId">Normalized app id (see <see cref="AppIds"/>), for the ignore list (ATV-21).</param>
/// <param name="DisplayName">Friendly name of the app (ATV-08).</param>
/// <param name="Label">
/// Text of the panel: the name, or <c>"Teams (ignorado)"</c> (ignored) when the app is in the ignore list.
/// </param>
/// <param name="LocalSince">When the usage started, in the local time zone.</param>
/// <param name="SinceText">The start time for the panel, e.g. <c>"desde 14:32"</c> (since).</param>
/// <param name="IsIgnored">The app is in the ignore list: it raises no toast but is still shown.</param>
/// <param name="PackageFamilyName">
/// Package family name when the app is packaged, so the panel shows the logo of the package (ATV-23); null otherwise.
/// </param>
public sealed record DeviceAppEntry(
    string AppId,
    string DisplayName,
    string Label,
    DateTime LocalSince,
    string SinceText,
    bool IsIgnored,
    string? PackageFamilyName = null)
{
    /// <summary>"Não notificar para este app" (do not notify for this app) is offered: not ignored yet and allowed.</summary>
    public bool CanIgnore => !IsIgnored && IgnoredAppList.CanIgnore(AppId);

    /// <summary>"Forçar encerramento..." (force close; ATV-36) is offered: the process could be inspected.</summary>
    public bool CanTerminate => AppTerminator.CanTerminate(AppId);
}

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
                var label = u.IsIgnored ? texts.IgnoredApp(u.DisplayName) : u.DisplayName;
                return new DeviceAppEntry(
                    u.AppId,
                    u.DisplayName,
                    label,
                    local,
                    texts.Since(local),
                    u.IsIgnored,
                    u.PackageFamilyName);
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
