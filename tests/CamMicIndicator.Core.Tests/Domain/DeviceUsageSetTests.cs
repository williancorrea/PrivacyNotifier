using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Tests.Domain;

public class DeviceUsageSetTests
{
    private static readonly DateTime Since = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static DeviceUsage Usage(
        DeviceKind kind = DeviceKind.Camera,
        string appId = "c:\\a.exe",
        int? processId = 1,
        string source = "MediaFoundation",
        string displayName = "A",
        DateTime? since = null) =>
        new(kind, appId, displayName, since ?? Since, source, processId);

    [Fact]
    public void Given_TwoEmptyLists_When_AreEquivalent_Then_ReturnsTrue()
    {
        Assert.True(DeviceUsageSet.AreEquivalent([], []));
    }

    [Fact]
    public void Given_EmptyAndNonEmpty_When_AreEquivalent_Then_ReturnsFalse()
    {
        Assert.False(DeviceUsageSet.AreEquivalent([], [Usage()]));
        Assert.False(DeviceUsageSet.AreEquivalent([Usage()], []));
    }

    [Fact]
    public void Given_SameUsagesInDifferentOrder_When_AreEquivalent_Then_ReturnsTrue()
    {
        var a = Usage(appId: "c:\\a.exe");
        var b = Usage(DeviceKind.Microphone, "c:\\b.exe", 2, "WASAPI");

        Assert.True(DeviceUsageSet.AreEquivalent([a, b], [b, a]));
    }

    [Fact]
    public void Given_DuplicatesInOneList_When_AreEquivalent_Then_DuplicatesAreIgnored()
    {
        var a = Usage();

        Assert.True(DeviceUsageSet.AreEquivalent([a, a, a], [a]));
        Assert.True(DeviceUsageSet.AreEquivalent([a], [a, a]));
    }

    [Fact]
    public void Given_DifferentDisplayNameAndSince_When_AreEquivalent_Then_ReturnsTrue()
    {
        var first = Usage(displayName: "Old", since: Since);
        var second = Usage(displayName: "New", since: Since.AddHours(1));

        Assert.True(DeviceUsageSet.AreEquivalent([first], [second]));
    }

    [Fact]
    public void Given_DifferentKind_When_AreEquivalent_Then_ReturnsFalse()
    {
        Assert.False(DeviceUsageSet.AreEquivalent([Usage(DeviceKind.Camera)], [Usage(DeviceKind.Microphone)]));
    }

    [Fact]
    public void Given_DifferentAppId_When_AreEquivalent_Then_ReturnsFalse()
    {
        Assert.False(DeviceUsageSet.AreEquivalent([Usage(appId: "c:\\a.exe")], [Usage(appId: "c:\\b.exe")]));
    }

    [Fact]
    public void Given_DifferentProcessId_When_AreEquivalent_Then_ReturnsFalse()
    {
        Assert.False(DeviceUsageSet.AreEquivalent([Usage(processId: 1)], [Usage(processId: 2)]));
        Assert.False(DeviceUsageSet.AreEquivalent([Usage(processId: 1)], [Usage(processId: null)]));
    }

    [Fact]
    public void Given_DifferentSource_When_AreEquivalent_Then_ReturnsFalse()
    {
        Assert.False(DeviceUsageSet.AreEquivalent([Usage(source: "WASAPI")], [Usage(source: "MediaFoundation")]));
    }

    [Fact]
    public void Given_ListsWithDifferentCounts_When_AreEquivalent_Then_ReturnsFalse()
    {
        var a = Usage(appId: "c:\\a.exe");
        var b = Usage(appId: "c:\\b.exe");

        Assert.False(DeviceUsageSet.AreEquivalent([a], [a, b]));
    }

    [Fact]
    public void Given_NullFirst_When_AreEquivalent_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => DeviceUsageSet.AreEquivalent(null!, []));
    }

    [Fact]
    public void Given_NullSecond_When_AreEquivalent_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => DeviceUsageSet.AreEquivalent([], null!));
    }

    [Fact]
    public void Given_UsagesDifferingOnlyInPackageFamilyName_When_AreEquivalent_Then_ReturnsTrue()
    {
        var plain = Usage();
        var packaged = plain with { PackageFamilyName = "Vendor.App_8wekyb3d8bbwe" };

        Assert.True(DeviceUsageSet.AreEquivalent([plain], [packaged]));
    }
}
