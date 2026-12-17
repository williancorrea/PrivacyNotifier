using System.Globalization;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.History;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Deterministic history texts that show which formatter produced each value.</summary>
internal sealed class FakeHistoryTexts : IHistoryTexts
{
    public string AllDays => "All days";

    public string Today => "Today";

    public string AllDevices => "All devices";

    public string AllApps => "All apps";

    public string Device(DeviceKind kind) => kind.ToString();

    public string Day(DateOnly day) => "day " + day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public string DateTime(System.DateTime local) => "dt " + local.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public string Time(System.DateTime local) => "t " + local.ToString("HH:mm", CultureInfo.InvariantCulture);

    public string Duration(TimeSpan duration) => "dur " + ((int)duration.TotalSeconds).ToString(CultureInfo.InvariantCulture) + "s";

    public string Retention(int days) => days.ToString(CultureInfo.InvariantCulture) + " days";
}
