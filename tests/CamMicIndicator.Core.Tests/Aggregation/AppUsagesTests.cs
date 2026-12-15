using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Tests.Aggregation;

public class AppUsagesTests
{
    private static readonly DateTime Epoch = new(2026, 3, 4, 10, 0, 0, DateTimeKind.Utc);

    private static DeviceUsage Usage(
        DeviceKind kind = DeviceKind.Microphone,
        string appId = "app",
        string name = "App",
        int sinceSeconds = 0,
        string source = "Source",
        int? pid = 10) =>
        new(kind, appId, name, Epoch.AddSeconds(sinceSeconds), source, pid);

    [Fact]
    public void Given_NullUsages_When_Merge_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => AppUsages.Merge(null!));
    }

    [Fact]
    public void Given_NoUsages_When_Merge_Then_ReturnsEmpty()
    {
        Assert.Empty(AppUsages.Merge([]));
    }

    [Fact]
    public void Given_DifferentKindsOrApps_When_Merge_Then_KeepsOneItemEach()
    {
        var merged = AppUsages.Merge(
        [
            Usage(DeviceKind.Microphone, "a"),
            Usage(DeviceKind.Camera, "a"),
            Usage(DeviceKind.Microphone, "b"),
        ]);

        Assert.Equal(3, merged.Count);
    }

    [Fact]
    public void Given_OlderUsageAfterNewer_When_Merge_Then_OlderWins()
    {
        var older = Usage(name: "older", sinceSeconds: 0, pid: 99);
        var newer = Usage(name: "newer", sinceSeconds: 5, pid: 1);

        var merged = AppUsages.Merge([newer, older]);

        Assert.Same(older, Assert.Single(merged).Value);
    }

    [Fact]
    public void Given_OlderUsageBeforeNewer_When_Merge_Then_OlderIsKept()
    {
        var older = Usage(name: "older", sinceSeconds: 0, pid: 99);
        var newer = Usage(name: "newer", sinceSeconds: 5, pid: 1);

        var merged = AppUsages.Merge([older, newer]);

        Assert.Same(older, Assert.Single(merged).Value);
    }

    [Fact]
    public void Given_SameSinceAndLowerPidAfter_When_Merge_Then_LowerPidWins()
    {
        var high = Usage(name: "high", pid: 20);
        var low = Usage(name: "low", pid: 10);

        var merged = AppUsages.Merge([high, low]);

        Assert.Same(low, Assert.Single(merged).Value);
    }

    [Fact]
    public void Given_SameSinceAndLowerPidBefore_When_Merge_Then_LowerPidIsKept()
    {
        var high = Usage(name: "high", pid: 20);
        var low = Usage(name: "low", pid: 10);

        var merged = AppUsages.Merge([low, high]);

        Assert.Same(low, Assert.Single(merged).Value);
    }

    [Fact]
    public void Given_NullPidAfterPid_When_Merge_Then_PidIsKept()
    {
        var withPid = Usage(name: "pid", pid: 500);
        var withoutPid = Usage(name: "none", pid: null);

        var merged = AppUsages.Merge([withPid, withoutPid]);

        Assert.Same(withPid, Assert.Single(merged).Value);
    }

    [Fact]
    public void Given_PidAfterNullPid_When_Merge_Then_PidWins()
    {
        var withPid = Usage(name: "pid", pid: 500);
        var withoutPid = Usage(name: "none", pid: null);

        var merged = AppUsages.Merge([withoutPid, withPid]);

        Assert.Same(withPid, Assert.Single(merged).Value);
    }

    [Fact]
    public void Given_SameSinceAndPidAndLowerSourceAfter_When_Merge_Then_LowerSourceWins()
    {
        var wasapi = Usage(name: "wasapi", source: "Alpha");
        var mediaFoundation = Usage(name: "mf", source: "Beta");

        var merged = AppUsages.Merge([mediaFoundation, wasapi]);

        Assert.Same(wasapi, Assert.Single(merged).Value);
    }

    [Fact]
    public void Given_SameSinceAndPidAndLowerSourceBefore_When_Merge_Then_LowerSourceIsKept()
    {
        var wasapi = Usage(name: "wasapi", source: "Alpha");
        var mediaFoundation = Usage(name: "mf", source: "Beta");

        var merged = AppUsages.Merge([wasapi, mediaFoundation]);

        Assert.Same(wasapi, Assert.Single(merged).Value);
    }

    [Fact]
    public void Given_SourcesDifferOnlyByCase_When_Merge_Then_OrdinalOrderDecides()
    {
        var upper = Usage(name: "upper", source: "B");
        var lower = Usage(name: "lower", source: "a");

        var merged = AppUsages.Merge([lower, upper]);

        Assert.Same(upper, Assert.Single(merged).Value);
    }

    [Fact]
    public void Given_FullyEqualIdentity_When_Merge_Then_FirstIsKept()
    {
        var first = Usage(name: "first");
        var second = Usage(name: "second");

        var merged = AppUsages.Merge([first, second]);

        Assert.Same(first, Assert.Single(merged).Value);
    }

    [Fact]
    public void Given_Usage_When_KeyOf_Then_UsesKindAndAppId()
    {
        var key = AppUsageKey.Of(Usage(DeviceKind.Camera, "cam-app"));

        Assert.Equal(new AppUsageKey(DeviceKind.Camera, "cam-app"), key);
    }

    [Fact]
    public void Given_AppUsageKeys_When_ComparedAndFormatted_Then_BehaveAsValueObjects()
    {
        var key = new AppUsageKey(DeviceKind.Camera, "app");
        var same = new AppUsageKey(DeviceKind.Camera, "app");
        var other = new AppUsageKey(DeviceKind.Microphone, "app");

        Assert.True(key == same);
        Assert.True(key != other);
        Assert.True(key.Equals((object)same));
        Assert.False(key.Equals((object?)null));
        Assert.Equal(key.GetHashCode(), same.GetHashCode());
        Assert.Contains("app", key.ToString(), StringComparison.Ordinal);
        var (kind, appId) = key;
        Assert.Equal(DeviceKind.Camera, kind);
        Assert.Equal("app", appId);
        Assert.Equal(other, key with { Kind = DeviceKind.Microphone });
    }

    [Fact]
    public void Given_Empty_When_Sort_Then_ReturnsEmpty()
    {
        Assert.Empty(AppUsages.Sort([]));
    }

    [Fact]
    public void Given_DifferentSince_When_Sort_Then_OldestFirst()
    {
        var newest = Usage(appId: "a", sinceSeconds: 9);
        var oldest = Usage(appId: "z", sinceSeconds: 1);

        var sorted = AppUsages.Sort([newest, oldest]);

        Assert.Equal<IEnumerable<DeviceUsage>>([oldest, newest], sorted);
    }

    [Fact]
    public void Given_SameSinceAndDifferentKinds_When_Sort_Then_CameraBeforeMicrophone()
    {
        var mic = Usage(DeviceKind.Microphone, "a");
        var cam = Usage(DeviceKind.Camera, "z");

        var sorted = AppUsages.Sort([mic, cam]);

        Assert.Equal<IEnumerable<DeviceUsage>>([cam, mic], sorted);
    }

    [Fact]
    public void Given_SameSinceAndKind_When_Sort_Then_AppIdInOrdinalOrder()
    {
        var upper = Usage(appId: "B");
        var lower = Usage(appId: "a");
        var other = Usage(appId: "c");

        var sorted = AppUsages.Sort([other, lower, upper]);

        Assert.Equal<IEnumerable<DeviceUsage>>([upper, lower, other], sorted);
    }
}
