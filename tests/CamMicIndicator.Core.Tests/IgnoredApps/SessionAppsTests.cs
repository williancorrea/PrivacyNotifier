using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.IgnoredApps;

namespace CamMicIndicator.Core.Tests.IgnoredApps;

public sealed class SessionAppsTests
{
    private static DeviceUsage Usage(string appId, string name, DeviceKind kind = DeviceKind.Camera) =>
        new(kind, appId, name, new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc), "Test", 1);

    [Fact]
    public void Given_NullUsages_When_Record_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SessionApps().Record(null!));
    }

    [Fact]
    public void Given_NothingRecorded_When_GetApps_Then_ReturnsEmpty()
    {
        Assert.Empty(new SessionApps().GetApps());
    }

    [Fact]
    public void Given_UsagesOfSameApp_When_Record_Then_KeepsOneEntryWithTheLastName()
    {
        var apps = new SessionApps();

        apps.Record([Usage("c:\\a.exe", "Old"), Usage("C:\\A.EXE", "New", DeviceKind.Microphone)]);

        var app = Assert.Single(apps.GetApps());
        Assert.Equal("New", app.DisplayName);
    }

    [Fact]
    public void Given_SeveralApps_When_GetApps_Then_SortedByNameIgnoringCaseThenById()
    {
        var apps = new SessionApps();
        apps.Record([Usage("c:\\z.exe", "zoom"), Usage("c:\\b2.exe", "Beta"), Usage("c:\\b1.exe", "beta"), Usage("c:\\a.exe", "Alpha")]);

        var ids = apps.GetApps().Select(a => a.AppId).ToArray();

        Assert.Equal(["c:\\a.exe", "c:\\b1.exe", "c:\\b2.exe", "c:\\z.exe"], ids);
    }

    [Fact]
    public void Given_RecordedApps_When_RecordCalledAgain_Then_Accumulates()
    {
        var apps = new SessionApps();
        apps.Record([Usage("c:\\a.exe", "A")]);

        apps.Record([Usage("c:\\b.exe", "B")]);

        Assert.Equal(2, apps.GetApps().Count);
    }
}
