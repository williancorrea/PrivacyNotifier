using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Tests.TestDoubles;
using CamMicIndicator.Core.Tray;

namespace CamMicIndicator.Core.Tests.Tray;

public sealed class TrayToolTipTests
{
    private static readonly DateTime Since = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly FakeTrayTexts Texts = new();

    private static DeviceUsage Usage(DeviceKind kind, string name) =>
        new(kind, name, name, Since, "Test", 1);

    [Fact]
    public void Given_NullActive_When_Build_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => TrayToolTip.Build(null!, false, Texts));
    }

    [Fact]
    public void Given_NullTexts_When_Build_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => TrayToolTip.Build([], false, null!));
    }

    [Fact]
    public void Given_NothingActive_When_Build_Then_ReturnsIdleText()
    {
        Assert.Equal("Idle", TrayToolTip.Build([], false, Texts));
    }

    [Fact]
    public void Given_NothingActiveAndPaused_When_Build_Then_ReturnsIdleAndPausedLines()
    {
        Assert.Equal("Idle\nPaused", TrayToolTip.Build([], true, Texts));
    }

    [Fact]
    public void Given_OnlyCamera_When_Build_Then_ReturnsCameraLine()
    {
        var result = TrayToolTip.Build([Usage(DeviceKind.Camera, "Teams")], false, Texts);

        Assert.Equal("Camera: Teams", result);
    }

    [Fact]
    public void Given_OnlyMicrophone_When_Build_Then_ReturnsMicrophoneLine()
    {
        var result = TrayToolTip.Build([Usage(DeviceKind.Microphone, "Discord")], false, Texts);

        Assert.Equal("Microphone: Discord", result);
    }

    [Fact]
    public void Given_MicrophoneListedBeforeCamera_When_Build_Then_CameraLineComesFirst()
    {
        DeviceUsage[] active =
        [
            Usage(DeviceKind.Microphone, "Discord"),
            Usage(DeviceKind.Camera, "Teams"),
        ];

        var result = TrayToolTip.Build(active, false, Texts);

        Assert.Equal("Camera: Teams\nMicrophone: Discord", result);
    }

    [Fact]
    public void Given_RepeatedAppNamesInOneDevice_When_Build_Then_ListsEachNameOnceInOrder()
    {
        DeviceUsage[] active =
        [
            Usage(DeviceKind.Microphone, "Zoom"),
            Usage(DeviceKind.Microphone, "Alpha"),
            Usage(DeviceKind.Microphone, "Zoom"),
        ];

        var result = TrayToolTip.Build(active, false, Texts);

        Assert.Equal("Microphone: Zoom, Alpha", result);
    }

    [Fact]
    public void Given_SameAppInCameraAndMicrophone_When_Build_Then_NameAppearsInBothLines()
    {
        DeviceUsage[] active =
        [
            Usage(DeviceKind.Camera, "Teams"),
            Usage(DeviceKind.Microphone, "Teams"),
        ];

        var result = TrayToolTip.Build(active, false, Texts);

        Assert.Equal("Camera: Teams\nMicrophone: Teams", result);
    }

    [Fact]
    public void Given_ActiveAndPaused_When_Build_Then_PausedLineIsLast()
    {
        DeviceUsage[] active =
        [
            Usage(DeviceKind.Camera, "Teams"),
            Usage(DeviceKind.Microphone, "Discord"),
        ];

        var result = TrayToolTip.Build(active, true, Texts);

        Assert.Equal("Camera: Teams\nMicrophone: Discord\nPaused", result);
    }

    [Fact]
    public void Given_TextExactlyAtMaxLength_When_Build_Then_IsNotTruncated()
    {
        var name = new string('a', TrayToolTip.MaxLength - "Camera: ".Length);

        var result = TrayToolTip.Build([Usage(DeviceKind.Camera, name)], false, Texts);

        Assert.Equal(TrayToolTip.MaxLength, result.Length);
        Assert.Equal($"Camera: {name}", result);
    }

    [Fact]
    public void Given_TextLongerThanMaxLength_When_Build_Then_TruncatesWithEllipsis()
    {
        var name = new string('a', 300);

        var result = TrayToolTip.Build([Usage(DeviceKind.Camera, name)], false, Texts);

        Assert.Equal(TrayToolTip.MaxLength, result.Length);
        Assert.EndsWith("…", result, StringComparison.Ordinal);
        Assert.StartsWith("Camera: aaa", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Given_SurrogatePairAtCutPoint_When_Build_Then_DoesNotSplitThePair()
    {
        // "Camera: " has 8 characters; the emoji high surrogate lands exactly on the last kept index (125).
        var name = new string('a', 117) + "\U0001F600" + new string('b', 50);

        var result = TrayToolTip.Build([Usage(DeviceKind.Camera, name)], false, Texts);

        Assert.Equal("Camera: " + new string('a', 117) + "…", result);
        Assert.DoesNotContain(result, char.IsSurrogate);
    }
}
