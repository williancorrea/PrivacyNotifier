namespace CamMicIndicator.Core.Platform;

/// <summary>
/// Thin access to the Windows process API used by <see cref="ProcessInspector"/>; the logic stays in the inspector,
/// so it can be tested with a fake.
/// </summary>
internal interface IProcessQueryApi
{
    /// <summary>
    /// Opens the process only with <c>PROCESS_QUERY_LIMITED_INFORMATION</c>. Returns null, with the reason in
    /// <paramref name="failure"/>, when it cannot be opened. Never throws.
    /// </summary>
    IQueriedProcess? Open(int processId, out ProcessOpenFailure failure);
}

/// <summary>Why <see cref="IProcessQueryApi.Open"/> returned null.</summary>
internal enum ProcessOpenFailure
{
    /// <summary>The process was opened.</summary>
    None,

    /// <summary>No process with this PID (or any error other than access denied).</summary>
    NotFound,

    /// <summary>The process exists but cannot be opened (protected process or another session).</summary>
    AccessDenied,
}

/// <summary>An open process handle. Disposing it closes the handle. No member throws.</summary>
internal interface IQueriedProcess : IDisposable
{
    /// <summary>True when the process has an exit code; false while it runs or when the exit code cannot be read.</summary>
    bool HasExited();

    /// <summary>Process creation time in UTC, or null when it cannot be read.</summary>
    DateTime? ReadStartTimeUtc();

    /// <summary>Full Win32 path of the executable, or null when it cannot be read.</summary>
    string? ReadImagePath();

    /// <summary>Package family name of a packaged app; null for other processes or when it cannot be read.</summary>
    string? ReadPackageFamilyName();
}
