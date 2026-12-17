using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.History;

namespace CamMicIndicator.App;

/// <summary><see cref="IHistoryTexts"/> from the UI texts of <c>Strings.resx</c> (RNF09).</summary>
[ExcludeFromCodeCoverage(Justification = "Only formats the Strings.resx texts; the history logic is in HistoryViewModel.")]
internal sealed class HistoryTexts : IHistoryTexts
{
    public string AllDays => Strings.HistoryAllDays;

    public string Today => Strings.HistoryToday;

    public string AllDevices => Strings.HistoryAllDevices;

    public string AllApps => Strings.HistoryAllApps;

    public string Device(DeviceKind kind) =>
        kind == DeviceKind.Camera ? Strings.IndicatorCamera : Strings.IndicatorMicrophone;

    public string Day(DateOnly day) =>
        string.Format(CultureInfo.CurrentCulture, Strings.HistoryDayValue, day.ToDateTime(TimeOnly.MinValue));

    public string DateTime(DateTime local) =>
        string.Format(CultureInfo.CurrentCulture, Strings.HistoryDateTimeValue, local);

    public string Time(DateTime local) =>
        string.Format(CultureInfo.CurrentCulture, Strings.HistoryTimeValue, local);

    public string Duration(TimeSpan duration)
    {
        if (duration < TimeSpan.FromMinutes(1))
        {
            return Strings.HistoryDurationLessThanMinute;
        }

        return duration < TimeSpan.FromHours(1)
            ? string.Format(CultureInfo.CurrentCulture, Strings.HistoryDurationMinutes, (int)duration.TotalMinutes)
            : string.Format(CultureInfo.CurrentCulture, Strings.HistoryDurationHours, (int)duration.TotalHours, duration.Minutes);
    }

    public string Retention(int days) =>
        string.Format(CultureInfo.CurrentCulture, Strings.SettingsHistoryRetentionValue, days);
}
