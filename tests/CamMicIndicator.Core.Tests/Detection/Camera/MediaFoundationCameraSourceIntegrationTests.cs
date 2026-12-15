using CamMicIndicator.Core.Detection.Camera;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Detection.Camera;

public class MediaFoundationCameraSourceIntegrationTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public void Given_RealSource_When_StartedAndStopped100Times_Then_DoesNotThrowAndEndsEmpty()
    {
        using var source = new MediaFoundationCameraSource(NullDebugLog.Instance);
        using var provider = new CameraSensorProvider(
            source,
            new FakeProcessInspector(),
            new FakeAppInfoResolver(),
            NullDebugLog.Instance,
            TimeProvider.System,
            Environment.ProcessId,
            CameraSensorProvider.DefaultLivenessInterval);

        provider.Start();
        if (!provider.IsAvailable)
        {
            // Media Foundation can be missing (e.g. Windows Server on the CI runner): there is nothing to exercise.
            return;
        }

        provider.Stop();
        for (var i = 0; i < 100; i++)
        {
            provider.Start();
            provider.Stop();
        }

        // The monitor only listens and no camera is opened; the reports are not asserted because a real camera
        // may be in use on the machine running the test.
        Assert.Empty(provider.GetActive());
    }
}
