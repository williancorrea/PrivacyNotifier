namespace PocDetection.Tests;

public class SnapshotDiffTests
{
    private static UsageEntry Entry(long start, long stop, string appId = "app") =>
        new(DeviceKind.Camera, "HKCU", appId, IsPackaged: true, start, stop);

    [Fact]
    public void Given_InactiveEntryBecomesActive_When_Compare_Then_ReportsStarted()
    {
        var changes = SnapshotDiff.Compare([Entry(10, 20)], [Entry(30, 0)]);

        var change = Assert.Single(changes);
        Assert.Equal(ChangeKind.Started, change.Kind);
        Assert.Equal(30, change.Entry.StartFileTime);
    }

    [Fact]
    public void Given_NewActiveEntry_When_Compare_Then_ReportsStarted()
    {
        var changes = SnapshotDiff.Compare([], [Entry(30, 0)]);

        Assert.Equal(ChangeKind.Started, Assert.Single(changes).Kind);
    }

    [Fact]
    public void Given_ActiveEntryGetsStopTime_When_Compare_Then_ReportsStopped()
    {
        var changes = SnapshotDiff.Compare([Entry(30, 0)], [Entry(30, 40)]);

        Assert.Equal(ChangeKind.Stopped, Assert.Single(changes).Kind);
    }

    [Fact]
    public void Given_ActiveEntryWithNewStartTime_When_Compare_Then_ReportsRestarted()
    {
        var changes = SnapshotDiff.Compare([Entry(30, 0)], [Entry(50, 0)]);

        Assert.Equal(ChangeKind.Restarted, Assert.Single(changes).Kind);
    }

    [Fact]
    public void Given_InactiveEntryWithNewStartAndStop_When_Compare_Then_ReportsBriefUse()
    {
        var changes = SnapshotDiff.Compare([Entry(10, 20)], [Entry(30, 40)]);

        Assert.Equal(ChangeKind.BriefUse, Assert.Single(changes).Kind);
    }

    [Fact]
    public void Given_NewInactiveEntryWithStartTime_When_Compare_Then_ReportsBriefUse()
    {
        var changes = SnapshotDiff.Compare([], [Entry(30, 40)]);

        Assert.Equal(ChangeKind.BriefUse, Assert.Single(changes).Kind);
    }

    [Fact]
    public void Given_EntryMissingFromCurrentRead_When_Compare_Then_ReportsRemoved()
    {
        var changes = SnapshotDiff.Compare([Entry(30, 0)], []);

        var change = Assert.Single(changes);
        Assert.Equal(ChangeKind.Removed, change.Kind);
        Assert.Equal("app", change.Entry.AppId);
    }

    [Theory]
    [InlineData(30L, 0L, 30L, 0L)]
    [InlineData(10L, 20L, 10L, 20L)]
    [InlineData(10L, 20L, 0L, 20L)]
    [InlineData(10L, 20L, 10L, 25L)]
    public void Given_NoMeaningfulChange_When_Compare_Then_ReportsNothing(
        long previousStart, long previousStop, long currentStart, long currentStop)
    {
        var changes = SnapshotDiff.Compare([Entry(previousStart, previousStop)], [Entry(currentStart, currentStop)]);

        Assert.Empty(changes);
    }

    [Fact]
    public void Given_NewEntryNeverUsed_When_Compare_Then_ReportsNothing()
    {
        Assert.Empty(SnapshotDiff.Compare([], [Entry(0, 0)]));
    }

    [Fact]
    public void Given_SameAppIdWithDifferentCase_When_Compare_Then_TreatsAsSameEntry()
    {
        var changes = SnapshotDiff.Compare([Entry(30, 0, "APP.EXE")], [Entry(30, 0, "app.exe")]);

        Assert.Empty(changes);
    }
}
