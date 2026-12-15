using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Tests.Aggregation;

public class NoUsageFilterTests
{
    [Theory]
    [InlineData(DeviceKind.Camera)]
    [InlineData(DeviceKind.Microphone)]
    public void Given_AnyUsage_When_IsIgnored_Then_ReturnsFalse(DeviceKind kind)
    {
        var usage = new DeviceUsage(kind, "c:\\apps\\app.exe", "App", DateTime.UnixEpoch, "Test", 1);

        Assert.False(NoUsageFilter.Instance.IsIgnored(usage));
    }

    [Fact]
    public void Given_Instance_When_ReadTwice_Then_ReturnsTheSameObject()
    {
        Assert.Same(NoUsageFilter.Instance, NoUsageFilter.Instance);
    }
}
