using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Interop;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Media.MediaFoundation;

namespace CamMicIndicator.Core.Detection.Camera;

/// <summary>
/// Camera activity from the Media Foundation sensor activity monitor (<c>IMFSensorActivityMonitor</c>, Windows 10
/// 1703+). It only receives the reports that Windows already keeps: it never opens a camera nor creates a media source.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin COM wrapper over Media Foundation; the logic lives in CameraSensorProvider.")]
public sealed class MediaFoundationCameraSource : ICameraActivitySource
{
    private readonly IDebugLog _log;
    private IDisposable? _runtime;
    private IMFSensorActivityMonitor? _monitor;

    public MediaFoundationCameraSource(IDebugLog log)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
    }

    public void Start(Action<IReadOnlyList<CameraReport>> onReports)
    {
        ArgumentNullException.ThrowIfNull(onReports);
        if (_monitor is not null)
        {
            return;
        }

        var runtime = MediaFoundationRuntime.Acquire();
        IMFSensorActivityMonitor? monitor = null;
        try
        {
            PInvoke.MFCreateSensorActivityMonitor(new ReportCallback(onReports, _log), out monitor).ThrowOnFailure();
            monitor.Start();
        }
        catch
        {
            if (monitor is not null)
            {
                Marshal.ReleaseComObject(monitor);
            }

            runtime.Dispose();
            throw;
        }

        _runtime = runtime;
        _monitor = monitor;
    }

    public void Stop()
    {
        var monitor = _monitor;
        if (monitor is null)
        {
            return;
        }

        _monitor = null;
        try
        {
            // Stops the monitor before MFShutdown (the runtime lease is released last).
            monitor.Stop();
        }
        finally
        {
            Marshal.ReleaseComObject(monitor);
            _runtime?.Dispose();
            _runtime = null;
        }
    }

    public void Dispose() => Stop();

    /// <summary>Receives the reports on a Media Foundation thread and converts them to plain records.</summary>
    [ComVisible(true)]
    private sealed class ReportCallback(Action<IReadOnlyList<CameraReport>> onReports, IDebugLog log)
        : IMFSensorActivitiesReportCallback
    {
        private const int MaxNameLength = 512;

        void IMFSensorActivitiesReportCallback.OnActivitiesReport(IMFSensorActivitiesReport sensorActivitiesReport)
        {
            // Never let an exception go back into native code.
            try
            {
                onReports(ReadReports(sensorActivitiesReport));
            }
            catch (Exception ex)
            {
                log.Write("Failed to read a camera activity report.", ex);
            }
            finally
            {
                Marshal.ReleaseComObject(sensorActivitiesReport);
            }
        }

        private List<CameraReport> ReadReports(IMFSensorActivitiesReport report)
        {
            report.GetCount(out var deviceCount);
            var reports = new List<CameraReport>((int)deviceCount);
            for (uint i = 0; i < deviceCount; i++)
            {
                report.GetActivityReport(i, out var activity);
                try
                {
                    reports.Add(ReadDevice(activity));
                }
                finally
                {
                    Marshal.ReleaseComObject(activity);
                }
            }

            return reports;
        }

        private CameraReport ReadDevice(IMFSensorActivityReport activity)
        {
            var deviceName = FriendlyName(activity);
            activity.GetProcessCount(out var processCount);
            var processes = new List<CameraProcess>((int)processCount);
            for (uint j = 0; j < processCount; j++)
            {
                // A process that cannot be read is skipped; the others are still reported.
                try
                {
                    processes.Add(ReadProcess(activity, j));
                }
                catch (Exception ex) when (ex is COMException or InvalidCastException)
                {
                    log.Write(
                        string.Create(CultureInfo.InvariantCulture, $"Failed to read process #{j} of camera '{deviceName}'; skipped."),
                        ex);
                }
            }

            return new CameraReport(deviceName, processes);
        }

        private static unsafe CameraProcess ReadProcess(IMFSensorActivityReport activity, uint index)
        {
            activity.GetProcessActivity(index, out var process);
            try
            {
                process.GetProcessId(out var processId);
                BOOL streaming;
                process.GetStreamingState(&streaming);
                return new CameraProcess((int)processId, streaming);
            }
            finally
            {
                Marshal.ReleaseComObject(process);
            }
        }

        private static unsafe string FriendlyName(IMFSensorActivityReport activity)
        {
            try
            {
                var buffer = stackalloc char[MaxNameLength];
                activity.GetFriendlyName(new PWSTR(buffer), MaxNameLength, out var written);
                var name = new string(buffer, 0, (int)Math.Min(written, MaxNameLength)).TrimEnd('\0');
                return name.Length == 0 ? "(unnamed camera)" : name;
            }
            catch (COMException)
            {
                return "(unknown camera)";
            }
        }
    }
}
