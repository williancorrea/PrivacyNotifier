namespace CamMicIndicator.Core.Startup;

/// <summary>Whether the app starts at logon, as Windows will actually do it (analysis, section 8.2).</summary>
public enum StartupState
{
    /// <summary>The Run value exists and Windows has not disabled it: the app starts at logon.</summary>
    Enabled,

    /// <summary>No Run value: the app does not start at logon.</summary>
    Disabled,

    /// <summary>
    /// The Run value exists, but the user disabled the app in Task Manager or in Settings → Apps → Startup. Only the
    /// user can enable it again there (<see cref="StartupService.WindowsStartupSettingsUri"/>).
    /// </summary>
    DisabledByWindows,
}

/// <summary>
/// Starts the app with Windows (RF10). The MSIX package uses its startup task (<see cref="PackagedStartupService"/>,
/// ATV-29); the unpackaged app, e.g. run from <c>bin/</c>, uses the Run key of HKCU (<see cref="StartupService"/>). The
/// member docs speak of the Run value; in the package, read "the startup task" (analysis, section 8.2.1).
/// </summary>
public interface IStartupService
{
    /// <summary>True when the Run value exists (whatever the path in it).</summary>
    bool IsRegistered();

    /// <summary>True when the user disabled the app in the startup settings of Windows. Only read, never written.</summary>
    bool IsDisabledByWindows();

    /// <summary>The real state, read from the registry every time (the user can change it outside the app).</summary>
    StartupState GetEffectiveState();

    /// <summary>Writes the Run value with the current executable. False when it could not be written.</summary>
    bool Enable();

    /// <summary>Deletes the Run value. False when it could not be deleted.</summary>
    bool Disable();

    /// <summary>
    /// Called at every start with the saved preference: writes the Run value again when the executable moved, or deletes
    /// it when the preference is off. A disable made in Windows stays: the startup settings of Windows are never touched.
    /// </summary>
    void Reconcile(bool preferenceEnabled);
}
