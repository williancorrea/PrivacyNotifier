namespace CamMicIndicator.Core.Termination;

/// <summary>What happened to a request to force an app to close (ATV-36).</summary>
public enum TerminateOutcome
{
    /// <summary>The process ended.</summary>
    Terminated,

    /// <summary>Windows accepted the request, but the process had not ended yet when the wait ran out.</summary>
    Requested,

    /// <summary>The process had already ended (or its PID now belongs to another process).</summary>
    NotRunning,

    /// <summary>Windows refused: elevated, protected or another user's process (the app runs without administrator).</summary>
    AccessDenied,

    /// <summary>The app itself refused: the indicator, a critical system process or a process it could not identify.</summary>
    Refused,

    /// <summary>Another Windows error; see <see cref="TerminateResult.Win32Error"/>.</summary>
    Failed,

    /// <summary>The user answered "no" to the confirmation.</summary>
    Cancelled,
}

/// <summary>Result of one process.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Win32Error">The Windows error code of <see cref="TerminateOutcome.Failed"/> and
/// <see cref="TerminateOutcome.AccessDenied"/>; zero otherwise.</param>
public sealed record TerminateResult(TerminateOutcome Outcome, int Win32Error = 0);
