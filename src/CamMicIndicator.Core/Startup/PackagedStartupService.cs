using CamMicIndicator.Core.Diagnostics;

namespace CamMicIndicator.Core.Startup;

/// <summary>
/// Starts the app at logon through the MSIX startup task (ATV-29; analysis, section 8.2.1), behind the same interface as
/// the Run key of the unpackaged app (<see cref="StartupService"/>). A disable made by the user (Task Manager, Settings)
/// or by a policy is never undone: only the user may enable the app again in the startup settings of Windows.
/// </summary>
public sealed class PackagedStartupService : IStartupService
{
    private readonly IStartupTask _task;
    private readonly IDebugLog _log;

    public PackagedStartupService(IStartupTask task, IDebugLog log)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(log);

        _task = task;
        _log = log;
    }

    /// <summary>True when the task was enabled at some point, even if the user or a policy disabled it later.</summary>
    public bool IsRegistered() => _task.GetState() != StartupTaskStatus.Disabled;

    public bool IsDisabledByWindows() => IsDisabledByWindows(_task.GetState());

    public StartupState GetEffectiveState() => ToStartupState(_task.GetState());

    public bool Enable()
    {
        var state = _task.RequestEnable();
        _log.Write($"Startup task enable requested; state is now {state}.");
        return IsEnabled(state);
    }

    public bool Disable()
    {
        if (!_task.Disable())
        {
            return false;
        }

        var state = _task.GetState();
        _log.Write($"Startup task disabled; state is now {state}.");
        return !IsEnabled(state);
    }

    public void Reconcile(bool preferenceEnabled)
    {
        var state = _task.GetState();
        switch (state)
        {
            case StartupTaskStatus.Enabled when !preferenceEnabled:
                _log.Write("Startup preference is off but the startup task is enabled; disabling it.");
                Disable();
                break;
            case StartupTaskStatus.Disabled when preferenceEnabled:
                _log.Write("Startup preference is on and the startup task is disabled; enabling it.");
                Enable();
                break;
            case StartupTaskStatus.DisabledByUser or StartupTaskStatus.DisabledByPolicy when preferenceEnabled:
                _log.Write($"Startup task is {state}; leaving it disabled.");
                break;
            case StartupTaskStatus.EnabledByPolicy when !preferenceEnabled:
                _log.Write("Startup task is enabled by a policy; the app cannot disable it.");
                break;
        }
    }

    /// <summary>The state of the startup task as the states of <see cref="IStartupService"/>.</summary>
    internal static StartupState ToStartupState(StartupTaskStatus state) => state switch
    {
        StartupTaskStatus.Enabled or StartupTaskStatus.EnabledByPolicy => StartupState.Enabled,
        StartupTaskStatus.DisabledByUser or StartupTaskStatus.DisabledByPolicy => StartupState.DisabledByWindows,
        _ => StartupState.Disabled,
    };

    private static bool IsEnabled(StartupTaskStatus state) =>
        state is StartupTaskStatus.Enabled or StartupTaskStatus.EnabledByPolicy;

    private static bool IsDisabledByWindows(StartupTaskStatus state) =>
        state is StartupTaskStatus.DisabledByUser or StartupTaskStatus.DisabledByPolicy;
}
