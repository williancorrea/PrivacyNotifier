using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class PrivacySettingsTests
{
    [Theory]
    [InlineData(UsageState.Camera, PrivacySettings.CameraUri)]
    [InlineData(UsageState.Both, PrivacySettings.CameraUri)]
    [InlineData(UsageState.Microphone, PrivacySettings.MicrophoneUri)]
    public void Given_StateInUse_When_UriFor_Then_ReturnsPageOfDevice(UsageState state, string expected)
    {
        Assert.Equal(expected, PrivacySettings.UriFor(state));
    }

    [Fact]
    public void Given_Idle_When_UriFor_Then_ReturnsNull()
    {
        Assert.Null(PrivacySettings.UriFor(UsageState.Idle));
    }
}
