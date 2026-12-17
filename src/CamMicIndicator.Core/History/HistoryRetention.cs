namespace CamMicIndicator.Core.History;

/// <summary>How long the local history keeps a usage (ATV-31): 7, 30 or 90 days, 30 by default.</summary>
public static class HistoryRetention
{
    public const int DefaultDays = 30;

    /// <summary>The choices of the settings window, shortest first.</summary>
    public static IReadOnlyList<int> AllowedDays { get; } = [7, 30, 90];

    public static bool IsAllowed(int days) => AllowedDays.Contains(days);

    /// <summary>Oldest end time still kept: a usage that ended before it is removed.</summary>
    public static DateTime CutoffUtc(DateTime nowUtc, int days) => nowUtc - TimeSpan.FromDays(days);
}
