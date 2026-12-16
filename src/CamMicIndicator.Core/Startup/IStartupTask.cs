namespace CamMicIndicator.Core.Startup;

/// <summary>
/// State of the MSIX startup task, with the same values as <c>Windows.ApplicationModel.StartupTaskState</c>, so Core
/// stays testable without WinRT.
/// </summary>
public enum StartupTaskStatus
{
    /// <summary>Not enabled by the app.</summary>
    Disabled,

    /// <summary>Disabled by the user in Task Manager or in Settings → Apps → Startup; only the user can enable it again.</summary>
    DisabledByUser,

    /// <summary>Enabled: the app starts at logon.</summary>
    Enabled,

    /// <summary>Disabled by a group policy.</summary>
    DisabledByPolicy,

    /// <summary>Enabled by a group policy; the app cannot disable it.</summary>
    EnabledByPolicy,
}

/// <summary>
/// The startup task declared in the package manifest (<c>windows.startupTask</c>; analysis, section 8.2.1). Calls are
/// synchronous and never throw: a failure is logged and reported as <see cref="StartupTaskStatus.Disabled"/>.
/// </summary>
public interface IStartupTask
{
    /// <summary>The current state, read from Windows every time.</summary>
    StartupTaskStatus GetState();

    /// <summary>Asks Windows to enable the task and returns the resulting state.</summary>
    StartupTaskStatus RequestEnable();

    /// <summary>Disables the task. False when the call failed.</summary>
    bool Disable();
}
