namespace CamMicIndicator.Core.Detection.Camera;

/// <summary>One process seen by the system on one camera.</summary>
/// <param name="ProcessId">Process that opened the camera.</param>
/// <param name="Streaming">True while the process receives frames; false when it only holds or queries the camera.</param>
public sealed record CameraProcess(int ProcessId, bool Streaming);

/// <summary>What the system reports about one camera.</summary>
/// <param name="DeviceName">Friendly name of the camera, for the debug log.</param>
/// <param name="Processes">Processes the system reports for this camera; empty when none.</param>
public sealed record CameraReport(string DeviceName, IReadOnlyList<CameraProcess> Processes);

/// <summary>
/// Source of camera activity reports: the Media Foundation sensor activity monitor in the app, a fake in the tests.
/// Each callback carries the reports of all the cameras with activity (an empty list when there is none).
/// </summary>
public interface ICameraActivitySource : IDisposable
{
    /// <summary>
    /// Starts watching. <paramref name="onReports"/> is called on a system thread, possibly before this method
    /// returns, and never concurrently. Calling it again while started does nothing.
    /// </summary>
    /// <exception cref="Exception">The monitor could not be created; everything acquired so far is released.</exception>
    void Start(Action<IReadOnlyList<CameraReport>> onReports);

    /// <summary>Stops watching and releases the system resources. Does nothing when not started.</summary>
    void Stop();
}
