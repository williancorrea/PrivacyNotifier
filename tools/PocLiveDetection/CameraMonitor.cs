using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Media.MediaFoundation;

namespace PocLiveDetection;

/// <summary>
/// One process entry of a Media Foundation sensor activity report, kept raw for the PoC log.
/// </summary>
internal sealed record CameraProcessReport(
    string DeviceName,
    uint ProcessId,
    string ProcessPath,
    bool Streaming,
    MFSensorDeviceMode Mode,
    DateTime? ReportUtc);

/// <summary>
/// Receives camera activity reports from IMFSensorActivityMonitor. It never opens the camera.
/// Reports arrive on a Media Foundation worker thread.
/// </summary>
[ComVisible(true)]
internal sealed class CameraMonitor : IMFSensorActivitiesReportCallback, IDisposable
{
    private const int MaxNameLength = 512;

    private readonly Lock _sync = new();
    private IMFSensorActivityMonitor? _monitor;
    private List<CameraProcessReport> _lastReport = [];
    private int _reportCount;
    private Exception? _lastError;

    /// <summary>Set every time a report arrives.</summary>
    public AutoResetEvent ReportReceived { get; } = new(initialState: false);

    public void Start()
    {
        PInvoke.MFCreateSensorActivityMonitor(this, out var monitor).ThrowOnFailure();
        _monitor = monitor;
        _monitor.Start();
    }

    /// <summary>The latest report, its sequence number and the error of the latest failed report, if any.</summary>
    public (List<CameraProcessReport> Processes, int ReportNumber, Exception? Error) Snapshot()
    {
        lock (_sync)
        {
            return (_lastReport, _reportCount, _lastError);
        }
    }

    public List<LiveUsage> ReadActive() =>
        [.. Snapshot().Processes
            .Where(p => p.Streaming)
            .Select(p => new LiveUsage(LiveDevice.Camera, p.DeviceName, p.ProcessId, p.ProcessPath))];

    public void Dispose()
    {
        if (_monitor is not null)
        {
            _monitor.Stop();
            Marshal.ReleaseComObject(_monitor);
            _monitor = null;
        }

        ReportReceived.Dispose();
    }

    void IMFSensorActivitiesReportCallback.OnActivitiesReport(IMFSensorActivitiesReport sensorActivitiesReport)
    {
        // Never let an exception cross back into native code.
        try
        {
            var processes = ReadReport(sensorActivitiesReport);
            lock (_sync)
            {
                _lastReport = processes;
                _reportCount++;
                _lastError = null;
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException)
        {
            lock (_sync)
            {
                _reportCount++;
                _lastError = ex;
            }
        }

        ReportReceived.Set();
    }

    private static List<CameraProcessReport> ReadReport(IMFSensorActivitiesReport report)
    {
        var processes = new List<CameraProcessReport>();
        report.GetCount(out var deviceCount);
        for (uint i = 0; i < deviceCount; i++)
        {
            report.GetActivityReport(i, out var activity);
            var deviceName = FriendlyName(activity);
            activity.GetProcessCount(out var processCount);
            for (uint j = 0; j < processCount; j++)
            {
                activity.GetProcessActivity(j, out var process);
                processes.Add(ReadProcess(process, deviceName));
            }
        }

        return processes;
    }

    private static unsafe CameraProcessReport ReadProcess(IMFSensorProcessActivity process, string deviceName)
    {
        process.GetProcessId(out var processId);

        BOOL streaming;
        process.GetStreamingState(&streaming);

        MFSensorDeviceMode mode;
        process.GetStreamingMode(&mode);

        FILETIME reportTime;
        process.GetReportTime(&reportTime);
        var fileTime = ((long)(uint)reportTime.dwHighDateTime << 32) | (uint)reportTime.dwLowDateTime;
        DateTime? reportUtc = fileTime > 0 ? DateTime.FromFileTimeUtc(fileTime) : null;

        return new CameraProcessReport(deviceName, processId, ProcessNames.Resolve(processId), streaming, mode, reportUtc);
    }

    private static unsafe string FriendlyName(IMFSensorActivityReport activity)
    {
        var buffer = stackalloc char[MaxNameLength];
        activity.GetFriendlyName(new PWSTR(buffer), MaxNameLength, out var written);
        var name = new string(buffer, 0, (int)Math.Min(written, MaxNameLength)).TrimEnd('\0');
        return name.Length == 0 ? "(unnamed camera)" : name;
    }
}
