using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.History;

namespace CamMicIndicator.Core.Tests.History;

public sealed class HistoryRowTests
{
    private static HistoryRow Row() => new(DeviceKind.Camera, "Camera", "App", "app.exe", "start", "end", "1 min");

    [Fact]
    public void Given_EqualRows_When_Compared_Then_UseValueEquality()
    {
        var row = Row();
        var same = Row();

        Assert.Equal(row, same);
        Assert.True(row == same);
        Assert.Equal(row.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(row, row with { Duration = "2 min" });
        Assert.True(row != row with { AppId = "other" });
        Assert.False(row.Equals(null));
    }

    [Fact]
    public void Given_Row_When_Formatted_Then_ToStringListsTheMembers()
    {
        var text = Row().ToString();

        Assert.Contains("AppName = App", text, StringComparison.Ordinal);
        Assert.Contains("Duration = 1 min", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Given_Row_When_Deconstructed_Then_ReturnsTheMembers()
    {
        var (kind, device, appName, appId, start, end, duration) = Row();

        Assert.Equal(DeviceKind.Camera, kind);
        Assert.Equal("Camera", device);
        Assert.Equal("App", appName);
        Assert.Equal("app.exe", appId);
        Assert.Equal("start", start);
        Assert.Equal("end", end);
        Assert.Equal("1 min", duration);
    }

    [Fact]
    public void Given_OptionRecords_When_Created_Then_ExposeTheirValues()
    {
        Assert.Equal(new HistoryDayOption(new DateOnly(2026, 12, 1), "d"), new HistoryDayOption(new DateOnly(2026, 12, 1), "d"));
        Assert.Equal(DeviceKind.Camera, new HistoryDeviceOption(DeviceKind.Camera, "c").Kind);
        Assert.Equal("a", new HistoryAppOption("a", "A").AppId);
        Assert.Equal(7, new HistoryRetentionOption(7, "7").Days);
    }
}
