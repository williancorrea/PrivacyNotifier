using CamMicIndicator.Core.Diagnostics;

namespace CamMicIndicator.Core.Tests.Diagnostics;

public class NullDebugLogTests
{
    [Fact]
    public void Given_NullLog_When_ReadIsEnabled_Then_IsFalse()
    {
        Assert.False(NullDebugLog.Instance.IsEnabled);
    }

    [Fact]
    public void Given_NullLog_When_Write_Then_DoesNotThrow()
    {
        var exception = Record.Exception(() =>
        {
            NullDebugLog.Instance.Write("message");
            NullDebugLog.Instance.Write("message", new InvalidOperationException("boom"));
        });

        Assert.Null(exception);
    }

    [Fact]
    public void Given_NullLog_When_ReadInstanceTwice_Then_ReturnsSameObject()
    {
        Assert.Same(NullDebugLog.Instance, NullDebugLog.Instance);
    }
}
