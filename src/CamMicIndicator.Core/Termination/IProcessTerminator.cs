namespace CamMicIndicator.Core.Termination;

/// <summary>Forces one process to close (implemented over the Windows API by <see cref="Platform.Win32ProcessTerminator"/>).</summary>
public interface IProcessTerminator
{
    /// <summary>
    /// Ends the process <paramref name="processId"/> only if it is still the process started at
    /// <paramref name="startTimeUtc"/> (checked on the same handle that ends it), then waits up to <paramref name="wait"/>
    /// for it to end. Never throws for a missing, protected or elevated process.
    /// </summary>
    TerminateResult Terminate(int processId, DateTime startTimeUtc, TimeSpan wait);
}
