using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Overlay;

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
}
