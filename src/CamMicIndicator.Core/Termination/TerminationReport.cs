namespace CamMicIndicator.Core.Termination;

/// <summary>What happened when the user forced an app to close (ATV-36).</summary>
/// <param name="DisplayName">Name of the app.</param>
/// <param name="Outcome">The outcome shown to the user (see <see cref="AppTerminator"/> for how it is chosen).</param>
/// <param name="Processes">The result of each process, by PID; empty when nothing was tried.</param>
public sealed record TerminationReport(
    string DisplayName,
    TerminateOutcome Outcome,
    IReadOnlyDictionary<int, TerminateResult> Processes);
