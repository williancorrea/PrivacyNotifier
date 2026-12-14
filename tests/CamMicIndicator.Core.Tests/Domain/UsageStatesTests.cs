using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Tests.Domain;

public class UsageStatesTests
{
    private static DeviceUsage Usage(DeviceKind kind, string appId = "c:\\app.exe") =>
        new(kind, appId, "App", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), "Test", 1);

    [Fact]
    public void Given_BothFlags_When_ReadBoth_Then_EqualsCameraOrMicrophone()
    {
        Assert.Equal(UsageState.Camera | UsageState.Microphone, UsageState.Both);
        Assert.Equal(0, (int)UsageState.Idle);
    }

    [Theory]
    [InlineData(DeviceKind.Camera, UsageState.Camera)]
    [InlineData(DeviceKind.Microphone, UsageState.Microphone)]
    public void Given_KnownKind_When_ToUsageState_Then_ReturnsMatchingFlag(DeviceKind kind, UsageState expected)
    {
        Assert.Equal(expected, kind.ToUsageState());
    }

    [Fact]
    public void Given_UnknownKind_When_ToUsageState_Then_ThrowsArgumentOutOfRange()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => ((DeviceKind)99).ToUsageState());

        Assert.Equal("kind", exception.ParamName);
    }

    [Fact]
    public void Given_NoUsages_When_FromUsages_Then_ReturnsIdle()
    {
        Assert.Equal(UsageState.Idle, UsageStates.FromUsages([]));
    }

    [Fact]
    public void Given_CameraUsage_When_FromUsages_Then_ReturnsCamera()
    {
        Assert.Equal(UsageState.Camera, UsageStates.FromUsages([Usage(DeviceKind.Camera)]));
    }

    [Fact]
    public void Given_MicrophoneUsage_When_FromUsages_Then_ReturnsMicrophone()
    {
        Assert.Equal(UsageState.Microphone, UsageStates.FromUsages([Usage(DeviceKind.Microphone)]));
    }

    [Fact]
    public void Given_CameraAndMicrophoneUsages_When_FromUsages_Then_ReturnsBoth()
    {
        var state = UsageStates.FromUsages([Usage(DeviceKind.Camera), Usage(DeviceKind.Microphone, "c:\\other.exe")]);

        Assert.Equal(UsageState.Both, state);
    }

    [Fact]
    public void Given_RepeatedKinds_When_FromUsages_Then_ReturnsSingleFlag()
    {
        var state = UsageStates.FromUsages([Usage(DeviceKind.Camera), Usage(DeviceKind.Camera, "c:\\other.exe")]);

        Assert.Equal(UsageState.Camera, state);
    }

    [Fact]
    public void Given_UsageWithUnknownKind_When_FromUsages_Then_Throws()
    {
        var usages = new[] { Usage((DeviceKind)99) };

        Assert.Throws<ArgumentOutOfRangeException>(() => UsageStates.FromUsages(usages));
    }

    [Fact]
    public void Given_NullUsages_When_FromUsages_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => UsageStates.FromUsages(null!));
    }
}
