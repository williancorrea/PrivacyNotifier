using System.Globalization;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Detection;

/// <summary>Turns an inspected process into a <see cref="DeviceUsage"/>; shared by the camera and microphone providers.</summary>
public static class ProcessUsages
{
    /// <summary>
    /// The usage of the inspected process, or null when it is no longer running.
    /// A process that is running but cannot be inspected keeps its usage, with <see cref="AppIds.ForProtectedProcess"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="DeviceUsage.DisplayName"/> is provisional (executable file name, or the PID): the
    /// <see cref="ProcessUsageBuilder"/> replaces it with the name given by the AppInfoResolver (ATV-08).
    /// </remarks>
    public static DeviceUsage? FromSnapshot(DeviceKind kind, ProcessSnapshot snapshot, string source, DateTime sinceUtc)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var processId = snapshot.ProcessId;
        return snapshot switch
        {
            { Status: ProcessStatus.Running, ExecutablePath: { Length: > 0 } path } => new DeviceUsage(
                kind,
                AppIds.FromExecutablePath(path),
                Path.GetFileName(path),
                sinceUtc,
                source,
                processId,
                snapshot.PackageFamilyName),
            { Status: ProcessStatus.NotRunning } => null,
            _ => new DeviceUsage(
                kind,
                AppIds.ForProtectedProcess(processId),
                string.Create(CultureInfo.InvariantCulture, $"PID {processId}"),
                sinceUtc,
                source,
                processId),
        };
    }
}
