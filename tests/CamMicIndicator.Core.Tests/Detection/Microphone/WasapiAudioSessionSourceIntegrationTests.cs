using System.Diagnostics;
using CamMicIndicator.Core.Detection.Microphone;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Platform;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Detection.Microphone;

public class WasapiAudioSessionSourceIntegrationTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public void Given_RealSource_When_StartedAndStopped100Times_Then_DoesNotThrowAndEndsEmpty()
    {
        using var source = new WasapiAudioSessionSource(NullDebugLog.Instance);
        using var provider = new AudioSessionProvider(
            source,
            new ProcessInspector(),
            new FakeAppInfoResolver(),
            NullDebugLog.Instance,
            TimeProvider.System,
            Environment.ProcessId,
            AudioSessionProvider.DefaultSafetyInterval);

        provider.Start();
        if (!provider.IsAvailable)
        {
            // The audio service can be missing (e.g. Windows Server on the CI runner): there is nothing to exercise.
            return;
        }

        provider.Stop();
        using var process = Process.GetCurrentProcess();
        CollectGarbage();
        process.Refresh();
        var handlesBefore = process.HandleCount;
        for (var i = 0; i < 100; i++)
        {
            provider.Start();
            Assert.True(provider.IsAvailable, "The provider became unavailable during the cycles.");
            provider.Stop();
            Assert.Empty(provider.GetActive());
        }

        // The monitor only enumerates sessions and never opens a capture stream; the tolerance absorbs the handles
        // that the runtime and COM keep for their own caches.
        CollectGarbage();
        process.Refresh();
        var handlesAfter = process.HandleCount;
        Assert.True(handlesAfter - handlesBefore < 200, $"Handle count grew from {handlesBefore} to {handlesAfter}.");
    }

    // Releases the handles of COM wrappers and threads that only the finalizers close.
    private static void CollectGarbage()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
