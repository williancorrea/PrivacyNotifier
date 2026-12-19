using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Overlay;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class DeviceAppGroupsTests
{
    private static readonly FakeIndicatorTexts Texts = new();

    private static DeviceUsage Usage(DeviceKind kind, string name, int hour = 12, DateTimeKind dateKind = DateTimeKind.Utc) =>
        new(kind, name.ToLowerInvariant(), name, new DateTime(2026, 1, 1, hour, 0, 0, dateKind), "Test", 1);

    [Fact]
    public void Given_NullActive_When_Build_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => DeviceAppGroups.Build(null!, TimeZoneInfo.Utc, Texts));
    }

    [Fact]
    public void Given_NullTimeZone_When_Build_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => DeviceAppGroups.Build([], null!, Texts));
    }

    [Fact]
    public void Given_NullTexts_When_Build_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => DeviceAppGroups.Build([], TimeZoneInfo.Utc, null!));
    }

    [Fact]
    public void Given_NullGroups_When_BuildToolTip_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => DeviceAppGroups.BuildToolTip(null!, Texts));
    }

    [Fact]
    public void Given_NullTexts_When_BuildToolTip_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => DeviceAppGroups.BuildToolTip([], null!));
    }

    [Fact]
    public void Given_NoUsages_When_Build_Then_NoGroupsAndEmptyToolTip()
    {
        var groups = DeviceAppGroups.Build([], TimeZoneInfo.Utc, Texts);

        Assert.Empty(groups);
        Assert.Equal(string.Empty, DeviceAppGroups.BuildToolTip(groups, Texts));
    }

    [Fact]
    public void Given_MicrophoneBeforeCamera_When_Build_Then_CameraGroupIsFirst()
    {
        var groups = DeviceAppGroups.Build(
            [Usage(DeviceKind.Microphone, "Mic"), Usage(DeviceKind.Camera, "Cam")],
            TimeZoneInfo.Utc,
            Texts);

        Assert.Equal([DeviceKind.Camera, DeviceKind.Microphone], groups.Select(g => g.Kind));
        Assert.Equal(["Camera", "Microphone"], groups.Select(g => g.Title));
    }

    [Fact]
    public void Given_OnlyMicrophone_When_Build_Then_SingleMicrophoneGroup()
    {
        var groups = DeviceAppGroups.Build([Usage(DeviceKind.Microphone, "Mic")], TimeZoneInfo.Utc, Texts);

        var group = Assert.Single(groups);
        Assert.Equal(DeviceKind.Microphone, group.Kind);
    }

    [Fact]
    public void Given_SeveralApps_When_Build_Then_AppsKeepInputOrder()
    {
        var groups = DeviceAppGroups.Build(
            [Usage(DeviceKind.Camera, "Zoom", 10), Usage(DeviceKind.Camera, "Teams", 11)],
            TimeZoneInfo.Utc,
            Texts);

        var group = Assert.Single(groups);
        Assert.Equal(["Zoom", "Teams"], group.Apps.Select(a => a.DisplayName));
        Assert.Equal(["since 10:00", "since 11:00"], group.Apps.Select(a => a.SinceText));
    }

    [Fact]
    public void Given_DuplicateDisplayNameInSameDevice_When_Build_Then_ShownOnceWithOldest()
    {
        var groups = DeviceAppGroups.Build(
            [Usage(DeviceKind.Camera, "Chrome", 9), Usage(DeviceKind.Camera, "Chrome", 11)],
            TimeZoneInfo.Utc,
            Texts);

        var entry = Assert.Single(Assert.Single(groups).Apps);
        Assert.Equal(new DateTime(2026, 1, 1, 9, 0, 0), entry.LocalSince);
    }

    [Fact]
    public void Given_SameAppOnBothDevices_When_Build_Then_AppearsInBothGroups()
    {
        var groups = DeviceAppGroups.Build(
            [Usage(DeviceKind.Camera, "Teams"), Usage(DeviceKind.Microphone, "Teams")],
            TimeZoneInfo.Utc,
            Texts);

        Assert.Equal(2, groups.Count);
        Assert.All(groups, g => Assert.Equal("Teams", Assert.Single(g.Apps).DisplayName));
    }

    [Fact]
    public void Given_NonUtcTimeZone_When_Build_Then_ConvertsToLocalTime()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(-3), "Test", "Test");

        var groups = DeviceAppGroups.Build([Usage(DeviceKind.Camera, "Teams", 12)], zone, Texts);

        var entry = Assert.Single(Assert.Single(groups).Apps);
        Assert.Equal(new DateTime(2026, 1, 1, 9, 0, 0), entry.LocalSince);
        Assert.Equal("since 09:00", entry.SinceText);
    }

    [Fact]
    public void Given_UnspecifiedKind_When_Build_Then_TreatedAsUtc()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(-3), "Test", "Test");

        var groups = DeviceAppGroups.Build(
            [Usage(DeviceKind.Camera, "Teams", 12, DateTimeKind.Unspecified)],
            zone,
            Texts);

        Assert.Equal(new DateTime(2026, 1, 1, 9, 0, 0), Assert.Single(Assert.Single(groups).Apps).LocalSince);
    }

    [Fact]
    public void Given_AppsOnBothDevices_When_BuildToolTip_Then_JoinsAppsWithCommaAndLinesWithNewline()
    {
        var groups = DeviceAppGroups.Build(
            [
                Usage(DeviceKind.Camera, "Zoom", 10),
                Usage(DeviceKind.Camera, "Teams", 11),
                Usage(DeviceKind.Microphone, "Teams", 11),
            ],
            TimeZoneInfo.Utc,
            Texts);

        var text = DeviceAppGroups.BuildToolTip(groups, Texts);

        Assert.Equal(
            "Camera: Zoom (since 10:00), Teams (since 11:00)\nMicrophone: Teams (since 11:00)",
            text);
    }

    [Fact]
    public void Given_NormalAndIgnoredApps_When_Build_Then_EntriesCarryIdLabelAndIgnoredFlag()
    {
        var normal = Usage(DeviceKind.Camera, "Teams");
        var ignored = Usage(DeviceKind.Camera, "Zoom") with { IsIgnored = true };

        var apps = Assert.Single(DeviceAppGroups.Build([normal, ignored], TimeZoneInfo.Utc, Texts)).Apps;

        var normalEntry = Assert.Single(apps, a => a.AppId == "teams");
        Assert.Equal("Teams", normalEntry.DisplayName);
        Assert.Equal("Teams", normalEntry.Label);
        Assert.False(normalEntry.IsIgnored);
        var ignoredEntry = Assert.Single(apps, a => a.AppId == "zoom");
        Assert.Equal("Zoom", ignoredEntry.DisplayName);
        Assert.Equal("Zoom (ignored)", ignoredEntry.Label);
        Assert.True(ignoredEntry.IsIgnored);
    }

    [Theory]
    [InlineData("c:\\apps\\teams.exe", false, true)]
    [InlineData("c:\\apps\\teams.exe", true, false)]
    [InlineData("pid:1234", false, false)]
    [InlineData("  ", false, false)]
    public void Given_Entry_When_ReadCanIgnore_Then_RequiresAllowedAndNotIgnoredApp(string appId, bool isIgnored, bool expected)
    {
        var entry = new DeviceAppEntry(appId, "Name", "Name", DateTime.MinValue, "since", isIgnored);

        Assert.Equal(expected, entry.CanIgnore);
    }

    [Theory]
    [InlineData("c:\\apps\\teams.exe", true)]
    [InlineData("pid:1234", false)]
    public void Given_Entry_When_ReadCanTerminate_Then_ExcludesProcessesThatCouldNotBeInspected(string appId, bool expected)
    {
        var entry = new DeviceAppEntry(appId, "Name", "Name", DateTime.MinValue, "since", false);

        Assert.Equal(expected, entry.CanTerminate);
    }

    [Fact]
    public void Given_UsageWithPackageFamilyName_When_Build_Then_EntryCarriesIt()
    {
        var usage = Usage(DeviceKind.Camera, "Cam") with { PackageFamilyName = "Contoso.Cam_abc123" };

        var entry = Assert.Single(Assert.Single(DeviceAppGroups.Build([usage], TimeZoneInfo.Utc, Texts)).Apps);

        Assert.Equal("Contoso.Cam_abc123", entry.PackageFamilyName);
    }

    [Fact]
    public void Given_UsageWithoutPackageFamilyName_When_Build_Then_EntryHasNone()
    {
        var entry = Assert.Single(Assert.Single(DeviceAppGroups.Build([Usage(DeviceKind.Camera, "Cam")], TimeZoneInfo.Utc, Texts)).Apps);

        Assert.Null(entry.PackageFamilyName);
        Assert.Null(new DeviceAppEntry("id", "Name", "Name", DateTime.MinValue, "since", false).PackageFamilyName);
    }
}
