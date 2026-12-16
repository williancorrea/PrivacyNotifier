using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Overlay;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class FloatingIconVisibilityTests
{
    [Fact]
    public void Given_IdleState_When_ShouldShow_Then_ReturnsFalse() =>
        Assert.False(FloatingIconVisibility.ShouldShow(UsageState.Idle));

    [Theory]
    [InlineData(UsageState.Camera)]
    [InlineData(UsageState.Microphone)]
    [InlineData(UsageState.Both)]
    public void Given_StateInUse_When_ShouldShow_Then_ReturnsTrue(UsageState state) =>
        Assert.True(FloatingIconVisibility.ShouldShow(state));

    [Fact]
    public void Given_NullSettings_When_ShouldShow_Then_ThrowsArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => FloatingIconVisibility.ShouldShow(UsageState.Both, null!));

    [Theory]
    [InlineData(UsageState.Idle, FloatingIconMode.OnlyWhenActive)]
    [InlineData(UsageState.Idle, FloatingIconMode.Always)]
    [InlineData(UsageState.Camera, FloatingIconMode.OnlyWhenActive)]
    [InlineData(UsageState.Both, FloatingIconMode.Always)]
    public void Given_ShowFloatingIconOff_When_ShouldShow_Then_ReturnsFalse(UsageState state, FloatingIconMode mode)
    {
        var settings = new AppSettings { ShowFloatingIcon = false, FloatingIconMode = mode };

        Assert.False(FloatingIconVisibility.ShouldShow(state, settings));
    }

    [Fact]
    public void Given_OnlyWhenActiveMode_When_Idle_Then_ReturnsFalse()
    {
        var settings = new AppSettings { FloatingIconMode = FloatingIconMode.OnlyWhenActive };

        Assert.False(FloatingIconVisibility.ShouldShow(UsageState.Idle, settings));
    }

    [Fact]
    public void Given_AlwaysMode_When_Idle_Then_ReturnsTrue()
    {
        var settings = new AppSettings { FloatingIconMode = FloatingIconMode.Always };

        Assert.True(FloatingIconVisibility.ShouldShow(UsageState.Idle, settings));
    }

    [Theory]
    [InlineData(UsageState.Camera, FloatingIconMode.OnlyWhenActive)]
    [InlineData(UsageState.Microphone, FloatingIconMode.OnlyWhenActive)]
    [InlineData(UsageState.Both, FloatingIconMode.Always)]
    [InlineData(UsageState.Camera, FloatingIconMode.Always)]
    public void Given_StateInUseAndSettings_When_ShouldShow_Then_ReturnsTrue(UsageState state, FloatingIconMode mode)
    {
        var settings = new AppSettings { FloatingIconMode = mode };

        Assert.True(FloatingIconVisibility.ShouldShow(state, settings));
    }
}
