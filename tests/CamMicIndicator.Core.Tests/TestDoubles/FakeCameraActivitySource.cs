using CamMicIndicator.Core.Detection.Camera;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Camera activity source driven by the test: reports are delivered synchronously on the calling thread.</summary>
internal sealed class FakeCameraActivitySource : ICameraActivitySource
{
    private Action<IReadOnlyList<CameraReport>>? _callback;

    public int StartCount { get; private set; }

    public int StopCount { get; private set; }

    public int DisposeCount { get; private set; }

    public Exception? ThrowOnStart { get; set; }

    public Exception? ThrowOnStop { get; set; }

    /// <summary>Reports delivered inside <see cref="Start"/>, before it returns or throws.</summary>
    public IReadOnlyList<CameraReport>? InitialReports { get; set; }

    public void Start(Action<IReadOnlyList<CameraReport>> onReports)
    {
        StartCount++;
        _callback = onReports;
        if (InitialReports is not null)
        {
            onReports(InitialReports);
        }

        if (ThrowOnStart is not null)
        {
            throw ThrowOnStart;
        }
    }

    public void Stop()
    {
        StopCount++;
        if (ThrowOnStop is not null)
        {
            throw ThrowOnStop;
        }
    }

    public void Dispose() => DisposeCount++;

    /// <summary>Delivers a report through the last stored callback, even after <see cref="Stop"/>.</summary>
    public void Report(params CameraReport[] reports) =>
        (_callback ?? throw new InvalidOperationException("The source was never started.")).Invoke(reports);
}
