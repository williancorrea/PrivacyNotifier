using System.Globalization;
using CamMicIndicator.Core.History;
using CamMicIndicator.Core.Localization;

namespace CamMicIndicator.Core.Settings;

/// <summary>
/// Brings settings read from the file or changed by the UI back to valid values: sizes and opacity clamped to their
/// ranges, unknown icon mode, history retention and language replaced by the default and the ignore list without empty or repeated apps. Each
/// correction is reported as a line for the debug log.
/// </summary>
internal static class AppSettingsNormalizer
{
    public static AppSettings Normalize(AppSettings settings, ICollection<string> corrections)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(corrections);

        return settings with
        {
            Version = AppSettings.CurrentVersion,
            FloatingIconMode = NormalizeMode(settings.FloatingIconMode, corrections),
            IconSize = NormalizeIconSize(settings.IconSize, corrections),
            IconOpacity = NormalizeOpacity(settings.IconOpacity, corrections),
            Position = NormalizePosition(settings.Position),
            IgnoredApps = NormalizeIgnoredApps(settings.IgnoredApps, corrections),
            HistoryRetentionDays = NormalizeRetention(settings.HistoryRetentionDays, corrections),
            Language = NormalizeLanguage(settings.Language, corrections),
        };
    }

    /// <summary>A language that is not one of the choices (or missing in the file) follows Windows.</summary>
    private static string NormalizeLanguage(string? language, ICollection<string> corrections)
    {
        if (AppLanguages.IsChoice(language))
        {
            return language!;
        }

        corrections.Add(Format($"language '{language}' -> '{AppLanguages.System}'"));
        return AppLanguages.System;
    }

    /// <summary>A retention that is not one of the choices of the window goes back to the default.</summary>
    private static int NormalizeRetention(int days, ICollection<string> corrections)
    {
        if (HistoryRetention.IsAllowed(days))
        {
            return days;
        }

        corrections.Add(Format($"historyRetentionDays {days} -> {HistoryRetention.DefaultDays}"));
        return HistoryRetention.DefaultDays;
    }

    private static FloatingIconMode NormalizeMode(FloatingIconMode mode, ICollection<string> corrections)
    {
        if (Enum.IsDefined(mode))
        {
            return mode;
        }

        var fixedMode = AppSettings.Default.FloatingIconMode;
        corrections.Add(Format($"floatingIconMode {(int)mode} -> {fixedMode}"));
        return fixedMode;
    }

    private static int NormalizeIconSize(int size, ICollection<string> corrections)
    {
        var fixedSize = Math.Clamp(size, AppSettings.MinIconSize, AppSettings.MaxIconSize);
        if (fixedSize != size)
        {
            corrections.Add(Format($"iconSize {size} -> {fixedSize}"));
        }

        return fixedSize;
    }

    private static double NormalizeOpacity(double opacity, ICollection<string> corrections)
    {
        var fixedOpacity = double.IsFinite(opacity)
            ? Math.Clamp(opacity, AppSettings.MinIconOpacity, AppSettings.MaxIconOpacity)
            : AppSettings.DefaultIconOpacity;
        if (!fixedOpacity.Equals(opacity))
        {
            corrections.Add(Format($"iconOpacity {opacity} -> {fixedOpacity}"));
        }

        return fixedOpacity;
    }

    /// <summary>A blank monitor name means an unknown monitor.</summary>
    private static IconPosition? NormalizePosition(IconPosition? position) =>
        position is { Monitor: { } monitor } && string.IsNullOrWhiteSpace(monitor)
            ? position with { Monitor = null }
            : position;

    /// <summary>
    /// Drops missing entries and entries without an app id, trims the ids, removes repeated ids (first one wins, case
    /// ignored) and uses the app id as the name when the name is missing. A missing list becomes empty.
    /// </summary>
    private static IReadOnlyList<IgnoredApp> NormalizeIgnoredApps(
        IReadOnlyList<IgnoredApp>? apps,
        ICollection<string> corrections)
    {
        // The JSON reader does not enforce the nullable annotations: the list, its items and their ids may be null.
        if (apps is null)
        {
            corrections.Add("ignoredApps null -> []");
            return [];
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<IgnoredApp>(apps.Count);
        foreach (var app in apps)
        {
            var appId = app?.AppId?.Trim();
            if (string.IsNullOrEmpty(appId) || !seen.Add(appId))
            {
                corrections.Add(Format($"ignoredApps entry dropped: '{app?.AppId}'"));
                continue;
            }

            var displayName = string.IsNullOrWhiteSpace(app!.DisplayName) ? appId : app.DisplayName;
            result.Add(new IgnoredApp(appId, displayName));
        }

        return result;
    }

    private static string Format(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
