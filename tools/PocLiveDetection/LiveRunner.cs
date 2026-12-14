using System.Runtime.InteropServices;
using PocDetection;
using Windows.Win32;

namespace PocLiveDetection;

/// <summary>
/// Watches the microphone (WASAPI, polled) and the camera (Media Foundation reports) and prints every change.
/// </summary>
internal static class LiveRunner
{
    public const int ExitOk = 0;
    public const int ExitInvalidArguments = 2;

    private const uint MfVersion = 0x00020070; // MF_SDK_VERSION << 16 | MF_API_VERSION
    private const uint MfStartupFull = 0;

    public const string Usage = """
        Usage: PocLiveDetection [--poll <milliseconds>] [--log <file>]

          --poll <ms>   Microphone polling interval (default: 250).
          --log <file>  Also append every line to <file>.

        Press Ctrl+C to exit.
        """;

    public static int Run(string[] args, WaitHandle cancel, TextWriter stdout, TextWriter stderr, bool useColors)
    {
        if (!TryParse(args, out var pollInterval, out var logPath, out var error))
        {
            stderr.WriteLine(error);
            stderr.WriteLine(Usage);
            return ExitInvalidArguments;
        }

        using var output = new Output(stdout, useColors, logPath);
        output.Info($"PocLiveDetection started (Windows {Environment.OSVersion.Version}, pid {Environment.ProcessId}, microphone poll {pollInterval.TotalMilliseconds:0} ms).");

        PInvoke.MFStartup(MfVersion, MfStartupFull).ThrowOnFailure();
        try
        {
            using var microphone = new MicrophoneMonitor();
            using var camera = new CameraMonitor();
            camera.Start();
            output.Info("Camera sensor activity monitor started.");
            Watch(output, microphone, camera, pollInterval, cancel);
        }
        finally
        {
            PInvoke.MFShutdown();
        }

        output.Info("PocLiveDetection stopped.");
        return ExitOk;
    }

    private static void Watch(
        Output output,
        MicrophoneMonitor microphone,
        CameraMonitor camera,
        TimeSpan pollInterval,
        WaitHandle cancel)
    {
        List<LiveUsage> snapshot = [];
        var lastReportNumber = 0;
        WaitHandle[] handles = [cancel, camera.ReportReceived];
        var first = true;

        while (first || WaitHandle.WaitAny(handles, pollInterval) != 0)
        {
            first = false;
            lastReportNumber = PrintNewCameraReport(output, camera, lastReportNumber);

            var current = camera.ReadActive();
            current.AddRange(ReadMicrophone(output, microphone));

            var (started, stopped) = LiveDiff.Compare(snapshot, current);
            foreach (var usage in started)
            {
                output.Line($"  + {usage.Device,-10} {usage.DisplayName} (pid {usage.ProcessId}) on '{usage.DeviceName}' [{usage.ProcessPath}]", ConsoleColor.Green);
            }

            foreach (var usage in stopped)
            {
                output.Line($"  - {usage.Device,-10} {usage.DisplayName} (pid {usage.ProcessId}) on '{usage.DeviceName}'", ConsoleColor.Yellow);
            }

            if (started.Count > 0 || stopped.Count > 0)
            {
                PrintSummary(output, current);
            }

            snapshot = current;
        }
    }

    private static List<LiveUsage> ReadMicrophone(Output output, MicrophoneMonitor microphone)
    {
        try
        {
            return microphone.ReadActive();
        }
        catch (COMException ex)
        {
            output.Warn($"Cannot read audio sessions: 0x{ex.HResult:X8} {ex.Message}");
            return [];
        }
    }

    private static int PrintNewCameraReport(Output output, CameraMonitor camera, int lastReportNumber)
    {
        var (processes, reportNumber, error) = camera.Snapshot();
        if (reportNumber == lastReportNumber)
        {
            return lastReportNumber;
        }

        if (error is not null)
        {
            output.Line($"Camera report #{reportNumber} failed: 0x{error.HResult:X8} {error.Message}", ConsoleColor.Red);
            return reportNumber;
        }

        output.Line($"Camera report #{reportNumber}: {processes.Count} process entr{(processes.Count == 1 ? "y" : "ies")}", ConsoleColor.Cyan);
        var now = DateTime.UtcNow;
        foreach (var process in processes)
        {
            var latency = process.ReportUtc is { } reportUtc ? $"{(now - reportUtc).TotalMilliseconds:0} ms" : "n/a";
            output.Info($"    '{process.DeviceName}' pid {process.ProcessId} {Path.GetFileName(process.ProcessPath)} streaming={process.Streaming} mode={process.Mode} report-latency={latency}");
        }

        return reportNumber;
    }

    private static void PrintSummary(Output output, List<LiveUsage> current)
    {
        foreach (var device in Enum.GetValues<LiveDevice>())
        {
            var apps = current
                .Where(u => u.Device == device)
                .Select(u => u.DisplayName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            output.Info($"  Active {device}: {(apps.Count == 0 ? "none" : string.Join(", ", apps))}");
        }
    }

    private static bool TryParse(string[] args, out TimeSpan pollInterval, out string? logPath, out string? error)
    {
        pollInterval = TimeSpan.FromMilliseconds(250);
        logPath = null;
        error = null;

        for (var i = 0; i < args.Length; i++)
        {
            var hasValue = i + 1 < args.Length;
            switch (args[i])
            {
                case "--poll" when hasValue && int.TryParse(args[i + 1], out var ms) && ms is >= 50 and <= 5000:
                    pollInterval = TimeSpan.FromMilliseconds(ms);
                    i++;
                    break;
                case "--log" when hasValue:
                    logPath = args[++i];
                    break;
                default:
                    error = $"Invalid argument '{args[i]}'.";
                    return false;
            }
        }

        return true;
    }
}
