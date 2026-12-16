using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.IgnoredApps;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.IgnoredApps;

public sealed class IgnoredAppsFilterTests
{
    private static DeviceUsage Usage(string appId) =>
        new(DeviceKind.Camera, appId, "Name", new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc), "Test", 1);

    private static FakeSettingsService Settings(params IgnoredApp[] apps) =>
        new(new AppSettings { IgnoredApps = apps });

    [Fact]
    public void Given_NullSettings_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new IgnoredAppsFilter(null!));
    }

    [Fact]
    public void Given_NullUsage_When_IsIgnored_Then_ThrowsArgumentNullException()
    {
        var filter = new IgnoredAppsFilter(Settings());

        Assert.Throws<ArgumentNullException>(() => filter.IsIgnored(null!));
    }

    [Fact]
    public void Given_EmptyList_When_IsIgnored_Then_ReturnsFalse()
    {
        var filter = new IgnoredAppsFilter(Settings());

        Assert.False(filter.IsIgnored(Usage("c:\\apps\\teams.exe")));
    }

    [Theory]
    [InlineData("c:\\apps\\teams.exe", true)]
    [InlineData("C:\\Apps\\TEAMS.exe", true)]
    [InlineData("c:\\apps\\zoom.exe", false)]
    public void Given_List_When_IsIgnored_Then_MatchesTheAppIdIgnoringCase(string appId, bool expected)
    {
        var filter = new IgnoredAppsFilter(Settings(new IgnoredApp("c:\\apps\\teams.exe", "Teams")));

        Assert.Equal(expected, filter.IsIgnored(Usage(appId)));
    }

    [Fact]
    public void Given_ListChanges_When_IsIgnored_Then_RebuildsTheLookup()
    {
        var settings = Settings();
        var filter = new IgnoredAppsFilter(settings);
        Assert.False(filter.IsIgnored(Usage("c:\\apps\\teams.exe")));

        settings.Update(s => s with { IgnoredApps = [new IgnoredApp("c:\\apps\\teams.exe", "Teams")] });

        Assert.True(filter.IsIgnored(Usage("c:\\apps\\teams.exe")));
        settings.Update(s => s with { IgnoredApps = [] });
        Assert.False(filter.IsIgnored(Usage("c:\\apps\\teams.exe")));
    }

    [Fact]
    public void Given_SameListReference_When_IsIgnoredRepeatedly_Then_KeepsAnswering()
    {
        var filter = new IgnoredAppsFilter(Settings(new IgnoredApp("c:\\apps\\teams.exe", "Teams")));

        Assert.True(filter.IsIgnored(Usage("c:\\apps\\teams.exe")));
        Assert.True(filter.IsIgnored(Usage("c:\\apps\\teams.exe")));
        Assert.False(filter.IsIgnored(Usage("c:\\apps\\zoom.exe")));
    }
}
