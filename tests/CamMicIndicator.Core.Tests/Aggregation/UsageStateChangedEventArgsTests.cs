using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Tests.Aggregation;

public class UsageStateChangedEventArgsTests
{
    private static readonly DeviceUsage Mic = new(DeviceKind.Microphone, "mic", "Mic", DateTime.UnixEpoch, "Test", 1);
    private static readonly DeviceUsage Cam = new(DeviceKind.Camera, "cam", "Cam", DateTime.UnixEpoch, "Test", 2);

    [Fact]
    public void Given_Values_When_Constructed_Then_ExposesThemUnchanged()
    {
        IReadOnlyList<DeviceUsage> active = [Mic, Cam];
        IReadOnlyList<DeviceUsage> started = [Cam];
        IReadOnlyList<DeviceUsage> stopped = [Mic];

        var args = new UsageStateChangedEventArgs(UsageState.Microphone, UsageState.Camera, active, started, stopped, true);

        Assert.Equal(UsageState.Microphone, args.Previous);
        Assert.Equal(UsageState.Camera, args.Current);
        Assert.Same(active, args.Active);
        Assert.Same(started, args.Started);
        Assert.Same(stopped, args.Stopped);
        Assert.True(args.IsInitial);
    }

    [Fact]
    public void Given_IsInitialFalse_When_Constructed_Then_IsInitialIsFalse()
    {
        var args = new UsageStateChangedEventArgs(UsageState.Idle, UsageState.Idle, [], [], [], false);

        Assert.False(args.IsInitial);
    }

    [Fact]
    public void Given_NullActive_When_Constructed_Then_ThrowsArgumentNullException()
    {
        var error = Assert.Throws<ArgumentNullException>(
            () => new UsageStateChangedEventArgs(UsageState.Idle, UsageState.Idle, null!, [], [], false));

        Assert.Equal("active", error.ParamName);
    }

    [Fact]
    public void Given_NullStarted_When_Constructed_Then_ThrowsArgumentNullException()
    {
        var error = Assert.Throws<ArgumentNullException>(
            () => new UsageStateChangedEventArgs(UsageState.Idle, UsageState.Idle, [], null!, [], false));

        Assert.Equal("started", error.ParamName);
    }

    [Fact]
    public void Given_NullStopped_When_Constructed_Then_ThrowsArgumentNullException()
    {
        var error = Assert.Throws<ArgumentNullException>(
            () => new UsageStateChangedEventArgs(UsageState.Idle, UsageState.Idle, [], [], null!, false));

        Assert.Equal("stopped", error.ParamName);
    }
}
