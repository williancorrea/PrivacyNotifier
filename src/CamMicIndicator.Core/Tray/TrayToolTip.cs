using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Tray;

/// <summary>
/// Builds the tray tooltip (ATV-15): one line per device in use (camera first) with the app names, or the "nothing in use"
/// text, plus a line while the notifications are paused.
/// </summary>
public static class TrayToolTip
{
    /// <summary>
    /// Longest tooltip the shell keeps: <c>NOTIFYICONDATA.szTip</c> has 128 characters, the last one is the terminator.
    /// </summary>
    public const int MaxLength = 127;

    private const string AppSeparator = ", ";
    private const string Ellipsis = "…";

    /// <summary>
    /// The tooltip for the active usages. Each app appears once per device, in the order of <paramref name="active"/>
    /// (oldest first); two apps with the same name are shown once. Cut to <see cref="MaxLength"/> with an ellipsis.
    /// </summary>
    public static string Build(IReadOnlyList<DeviceUsage> active, bool isPaused, ITrayTexts texts)
    {
        ArgumentNullException.ThrowIfNull(active);
        ArgumentNullException.ThrowIfNull(texts);

        var lines = new List<string>(3);
        var camera = JoinApps(active, DeviceKind.Camera);
        var microphone = JoinApps(active, DeviceKind.Microphone);
        if (camera is not null)
        {
            lines.Add(texts.Camera(camera));
        }

        if (microphone is not null)
        {
            lines.Add(texts.Microphone(microphone));
        }

        if (lines.Count == 0)
        {
            lines.Add(texts.Idle);
        }

        if (isPaused)
        {
            lines.Add(texts.Paused);
        }

        return Truncate(string.Join('\n', lines));
    }

    private static string? JoinApps(IReadOnlyList<DeviceUsage> active, DeviceKind kind)
    {
        var names = active
            .Where(u => u.Kind == kind)
            .Select(u => u.DisplayName)
            .Distinct(StringComparer.CurrentCulture)
            .ToList();
        return names.Count == 0 ? null : string.Join(AppSeparator, names);
    }

    private static string Truncate(string text)
    {
        if (text.Length <= MaxLength)
        {
            return text;
        }

        var length = MaxLength - Ellipsis.Length;
        // Never splits a surrogate pair (e.g. an emoji in an app name).
        if (char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }

        return string.Concat(text.AsSpan(0, length), Ellipsis);
    }
}
