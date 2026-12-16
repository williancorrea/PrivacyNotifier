using System.Windows.Input;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CamMicIndicator.Core.Startup;

/// <summary>
/// The "Iniciar com o Windows" (start with Windows) option of the tray (ATV-15/16) and of the settings window (ATV-19),
/// one instance shared by both, so they always show the same state. It always shows the real state of the registry and
/// keeps the preference of the settings file in step.
/// </summary>
/// <remarks>
/// Not thread-safe: call it on the UI thread. When Windows disabled the app (Task Manager), the option shows unchecked and
/// <see cref="ToggleCommand"/> asks to open the startup settings of Windows instead, because only the user may enable it
/// again there; the preference does not change.
/// </remarks>
public sealed class StartWithWindowsOption : ObservableObject
{
    private readonly IStartupService _startup;
    private readonly ISettingsService _settings;
    private readonly IDebugLog _log;
    private StartupState _state;

    public StartWithWindowsOption(IStartupService startup, ISettingsService settings, IDebugLog log)
    {
        ArgumentNullException.ThrowIfNull(startup);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(log);

        _startup = startup;
        _settings = settings;
        _log = log;
        _state = startup.GetEffectiveState();
        ToggleCommand = new RelayCommand(Toggle);
        OpenWindowsStartupSettingsCommand = new RelayCommand(RequestWindowsStartupSettings);
    }

    /// <summary>Asks to open <see cref="StartupService.WindowsStartupSettingsUri"/> (the app has no way to do it itself).</summary>
    public event EventHandler? OpenWindowsStartupSettingsRequested;

    /// <summary>The real state, as last read by <see cref="Refresh"/>.</summary>
    public StartupState State
    {
        get => _state;
        private set
        {
            if (SetProperty(ref _state, value))
            {
                OnPropertyChanged(nameof(IsChecked));
                OnPropertyChanged(nameof(IsDisabledByWindows));
            }
        }
    }

    /// <summary>Checked only when the app will really start at logon.</summary>
    public bool IsChecked => _state == StartupState.Enabled;

    /// <summary>True when the user disabled the app in the startup settings of Windows.</summary>
    public bool IsDisabledByWindows => _state == StartupState.DisabledByWindows;

    /// <summary>Turns the option on or off, or asks to open the Windows startup settings (see the remarks).</summary>
    public ICommand ToggleCommand { get; }

    /// <summary>
    /// "Abrir configurações" (open settings) of the settings window warning (ATV-19): asks to open the Windows startup
    /// settings, where only the user may enable the app again.
    /// </summary>
    public ICommand OpenWindowsStartupSettingsCommand { get; }

    /// <summary>Reads the registry again, e.g. when the menu opens (the user may have changed it outside the app).</summary>
    public void Refresh() => State = _startup.GetEffectiveState();

    private void RequestWindowsStartupSettings()
    {
        _log.Write("Opening the Windows startup settings.");
        OpenWindowsStartupSettingsRequested?.Invoke(this, EventArgs.Empty);
    }

    private void Toggle()
    {
        Refresh();
        switch (_state)
        {
            case StartupState.DisabledByWindows:
                _log.Write("Start with Windows is disabled by Windows.");
                RequestWindowsStartupSettings();
                return;
            case StartupState.Enabled:
                _startup.Disable();
                _settings.Update(s => s with { StartWithWindows = false });
                break;
            default:
                _startup.Enable();
                _settings.Update(s => s with { StartWithWindows = true });
                break;
        }

        Refresh();
        _log.Write($"Start with Windows toggled; state is now {_state}.");
    }
}
