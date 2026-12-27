using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Settings;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CamMicIndicator.Core.Overlay;

/// <summary>
/// What the floating icon shows (ATV-12; analysis, section 5.4): the device symbols, the app counter, the pause mark and
/// when to pulse. Also the summary text, the app panel and the menu actions (ATV-14; analysis, section 5.5). The window only
/// binds to it, so the rules stay testable without WPF. The preferences of the icon (ATV-20: shown or not, mode, size,
/// opacity, click-through, hidden from captures and continuous pulse) come from <see cref="ApplySettings"/>.
/// </summary>
/// <remarks>
/// Not thread-safe: every member must be called on the UI thread, because the bindings read the properties there. The
/// aggregator raises its events on a background thread, so the caller marshals them before <see cref="Apply"/>.
/// </remarks>
public sealed class IndicatorViewModel : ObservableObject
{
    private readonly IIndicatorTexts _texts;
    private readonly TimeProvider _time;
    private UsageState _state;
    private IReadOnlyList<DeviceUsage> _activeApps = [];
    private IReadOnlyList<DeviceAppGroup> _groups = [];
    private string _toolTipText = string.Empty;
    private int _appCount;
    private bool _isPaused;
    private bool _isHiddenUntilNextUse;
    private bool _isVisible;
    private bool _isPanelOpen;
    private AppSettings _settings = AppSettings.Default;
    private bool _isPulsingContinuously;

    /// <param name="texts">Texts of the tooltip and the panel (Strings.resx in the App).</param>
    /// <param name="time">Its <see cref="TimeProvider.LocalTimeZone"/> turns the start times into local time.</param>
    public IndicatorViewModel(IIndicatorTexts texts, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(time);

        _texts = texts;
        _time = time;
        HideUntilNextUseCommand = new RelayCommand(HideUntilNextUse);
        ExitCommand = new RelayCommand(() => ExitRequested?.Invoke(this, EventArgs.Empty));
        SettingsCommand = new RelayCommand(() => SettingsRequested?.Invoke(this, EventArgs.Empty));
        IgnoreAppCommand = new RelayCommand<DeviceAppEntry>(RequestIgnoreApp, entry => entry?.CanIgnore == true);
        TerminateAppCommand = new RelayCommand<DeviceAppEntry>(RequestTerminateApp, entry => entry?.CanTerminate == true);
    }

    /// <summary>
    /// Raised by <see cref="Apply"/> after the properties changed, when a usage started and the icon is shown: the
    /// window plays the short pulse (it skips it when the Windows animations are off). Not raised while
    /// <see cref="IsPulsingContinuously"/>: the icon is already pulsing.
    /// </summary>
    public event EventHandler? PulseRequested;

    /// <summary>Raised by <see cref="ExitCommand"/> ("Sair" (Exit) in the menu of the icon): the app shuts down.</summary>
    public event EventHandler? ExitRequested;

    /// <summary>
    /// Raised by <see cref="SettingsCommand"/> ("Configurações" (Settings) in the menu of the icon): the settings window
    /// opens (ATV-19).
    /// </summary>
    public event EventHandler? SettingsRequested;

    /// <summary>
    /// Raised by <see cref="IgnoreAppCommand"/> ("Não notificar para este app" (do not notify for this app) in the panel;
    /// ATV-21): the app goes into the ignore list.
    /// </summary>
    public event EventHandler<IgnoreAppRequestedEventArgs>? IgnoreAppRequested;

    /// <summary>
    /// Raised by <see cref="TerminateAppCommand"/> ("Forçar encerramento..." (force close) in the panel; ATV-36): the app
    /// asks for a confirmation and tries to end the processes of the app.
    /// </summary>
    public event EventHandler<TerminateAppRequestedEventArgs>? TerminateAppRequested;

    /// <summary>Devices in use; <see cref="UsageState.Idle"/> hides the icon (<see cref="FloatingIconVisibility"/>).</summary>
    public UsageState State
    {
        get => _state;
        private set
        {
            if (SetProperty(ref _state, value))
            {
                OnPropertyChanged(nameof(ShowsCamera));
                OnPropertyChanged(nameof(ShowsMicrophone));
                OnPropertyChanged(nameof(IsIdle));
                OnPropertyChanged(nameof(PrivacySettingsUri));
            }
        }
    }

    /// <summary>Active usages, one per app and device, oldest first (as the aggregator gives them).</summary>
    public IReadOnlyList<DeviceUsage> ActiveApps
    {
        get => _activeApps;
        private set
        {
            if (SetProperty(ref _activeApps, value))
            {
                Groups = DeviceAppGroups.Build(value, _time.LocalTimeZone, _texts);
                ToolTipText = DeviceAppGroups.BuildToolTip(_groups, _texts);
            }
        }
    }

    /// <summary>The apps of the panel, grouped by device (camera first), with their start time.</summary>
    public IReadOnlyList<DeviceAppGroup> Groups
    {
        get => _groups;
        private set => SetProperty(ref _groups, value);
    }

    /// <summary>
    /// The apps in use as text, one line per device with their start time, read by screen readers (ATV-30); it follows every
    /// change.
    /// </summary>
    public string ToolTipText
    {
        get => _toolTipText;
        private set => SetProperty(ref _toolTipText, value);
    }

    /// <summary>Distinct apps in use: an app using the camera and the microphone counts once.</summary>
    public int AppCount
    {
        get => _appCount;
        private set
        {
            if (SetProperty(ref _appCount, value))
            {
                OnPropertyChanged(nameof(ShowsAppCount));
            }
        }
    }

    /// <summary>
    /// Notifications paused (set by the tray, ATV-15): the icon keeps showing the usages, with a small pause mark.
    /// </summary>
    public bool IsPaused
    {
        get => _isPaused;
        set => SetProperty(ref _isPaused, value);
    }

    /// <summary>The camera symbol is drawn (alone, red circle; with the microphone, red pill).</summary>
    public bool ShowsCamera => _state.HasFlag(UsageState.Camera);

    /// <summary>The microphone symbol is drawn (alone, orange circle; with the camera, red pill).</summary>
    public bool ShowsMicrophone => _state.HasFlag(UsageState.Microphone);

    /// <summary>
    /// Nothing is in use: the icon is visible only in the "always visible" mode, as a translucent gray circle with both
    /// symbols (RF11; analysis, section 5.4).
    /// </summary>
    public bool IsIdle => _state == UsageState.Idle;

    /// <summary>The counter is drawn only when more than one app is in use.</summary>
    public bool ShowsAppCount => _appCount > 1;

    /// <summary>
    /// The icon is shown: the state and the settings ask for it (<see cref="FloatingIconVisibility"/>) and the user did not
    /// hide it until the next use.
    /// </summary>
    public bool IsVisible
    {
        get => _isVisible;
        private set
        {
            if (SetProperty(ref _isVisible, value) && !value)
            {
                IsPanelOpen = false;
            }
        }
    }

    /// <summary>
    /// "Ocultar até o próximo uso" (hide until the next use) is in effect: the icon stays hidden until the state goes
    /// back to <see cref="UsageState.Idle"/> and a usage starts again, so it is never hidden for good.
    /// </summary>
    public bool IsHiddenUntilNextUse
    {
        get => _isHiddenUntilNextUse;
        private set
        {
            if (SetProperty(ref _isHiddenUntilNextUse, value))
            {
                UpdateVisibility();
            }
        }
    }

    /// <summary>
    /// The icon pulses without stopping (<see cref="AppSettings.PulseContinuously"/>): the option is on, something is in
    /// use and the icon is shown. The window still skips the pulse when the Windows animations are off.
    /// </summary>
    public bool IsPulsingContinuously
    {
        get => _isPulsingContinuously;
        private set => SetProperty(ref _isPulsingContinuously, value);
    }

    /// <summary>RF14: scale of the icon, drawn at <see cref="AppSettings.DefaultIconSize"/> DIPs high.</summary>
    public double IconScale => (double)_settings.IconSize / AppSettings.DefaultIconSize;

    /// <summary>RF14: opacity of the whole icon.</summary>
    public double IconOpacity => _settings.IconOpacity;

    /// <summary>Clicks go through the icon to the window under it; the tray offers a way to turn it off.</summary>
    public bool IsClickThrough => _settings.ClickThrough;

    /// <summary>RF13: the icon asks to be left out of screen recordings and screen sharing (when Windows supports it).</summary>
    public bool HidesFromScreenCapture => _settings.HideFromScreenCapture;

    /// <summary>The app panel is open. Closed by itself when the icon hides.</summary>
    public bool IsPanelOpen
    {
        get => _isPanelOpen;
        set => SetProperty(ref _isPanelOpen, value && _isVisible && !_settings.ClickThrough);
    }

    /// <summary>Privacy page of Windows for a double click (<see cref="PrivacySettings"/>); null when nothing is in use.</summary>
    public string? PrivacySettingsUri => PrivacySettings.UriFor(_state);

    /// <summary>"Ocultar até o próximo uso" (hide until the next use): runs <see cref="HideUntilNextUse"/>.</summary>
    public ICommand HideUntilNextUseCommand { get; }

    /// <summary>"Sair" (Exit): raises <see cref="ExitRequested"/>.</summary>
    public ICommand ExitCommand { get; }

    /// <summary>"Configurações" (Settings): raises <see cref="SettingsRequested"/>.</summary>
    public ICommand SettingsCommand { get; }

    /// <summary>
    /// "Não notificar para este app" (do not notify for this app): raises <see cref="IgnoreAppRequested"/> for the
    /// <see cref="DeviceAppEntry"/> given as the parameter; disabled when it cannot be ignored or already is.
    /// </summary>
    public ICommand IgnoreAppCommand { get; }

    /// <summary>
    /// "Forçar encerramento..." (force close): raises <see cref="TerminateAppRequested"/> for the
    /// <see cref="DeviceAppEntry"/> given as the parameter; disabled for a process that could not be inspected.
    /// </summary>
    public ICommand TerminateAppCommand { get; }

    /// <summary>
    /// Takes a transition of the aggregator. A pulse is requested whenever a usage started and the icon stays visible,
    /// including the initial event with usages already in progress, so a new app is noticed even if the icon was shown.
    /// </summary>
    public void Apply(UsageStateChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);

        ActiveApps = change.Active;
        AppCount = CountApps(change.Active);
        State = change.Current;
        if (change.Current == UsageState.Idle)
        {
            // The usage that was hidden ended: the next one shows the icon again.
            IsHiddenUntilNextUse = false;
        }

        UpdateVisibility();

        if (change.Started.Count > 0 && IsVisible && !IsPulsingContinuously)
        {
            PulseRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Takes the preferences of the icon (at startup and on every change of the settings; ATV-20). Every change applies at
    /// once. Turning click-through on closes the panel, since the icon no longer gets clicks.
    /// </summary>
    public void ApplySettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var previous = _settings;
        _settings = settings;
        if (previous.IconSize != settings.IconSize)
        {
            OnPropertyChanged(nameof(IconScale));
        }

        if (!previous.IconOpacity.Equals(settings.IconOpacity))
        {
            OnPropertyChanged(nameof(IconOpacity));
        }

        if (previous.ClickThrough != settings.ClickThrough)
        {
            OnPropertyChanged(nameof(IsClickThrough));
            if (settings.ClickThrough)
            {
                IsPanelOpen = false;
            }
        }

        if (previous.HideFromScreenCapture != settings.HideFromScreenCapture)
        {
            OnPropertyChanged(nameof(HidesFromScreenCapture));
        }

        UpdateVisibility();
    }

    /// <summary>Opens the panel when it is closed and closes it when it is open (a click on the icon).</summary>
    public void TogglePanel() => IsPanelOpen = !_isPanelOpen;

    /// <summary>
    /// Hides the icon (and the panel) until the state goes back to <see cref="UsageState.Idle"/> and a usage starts
    /// again. Does nothing when nothing is in use.
    /// </summary>
    public void HideUntilNextUse()
    {
        if (_state != UsageState.Idle)
        {
            IsHiddenUntilNextUse = true;
        }
    }

    private void RequestIgnoreApp(DeviceAppEntry? entry)
    {
        // CanExecute leaves out null, ignored and protected apps.
        IgnoreAppRequested?.Invoke(this, new IgnoreAppRequestedEventArgs(entry!.AppId, entry.DisplayName));
    }

    private void RequestTerminateApp(DeviceAppEntry? entry)
    {
        // CanExecute leaves out null and protected processes.
        TerminateAppRequested?.Invoke(this, new TerminateAppRequestedEventArgs(entry!.AppId, entry.DisplayName));
    }

    private void UpdateVisibility()
    {
        IsVisible = FloatingIconVisibility.ShouldShow(_state, _settings) && !_isHiddenUntilNextUse;
        IsPulsingContinuously = _settings.PulseContinuously && _state != UsageState.Idle && _isVisible;
    }

    private static int CountApps(IReadOnlyList<DeviceUsage> usages) =>
        usages.Select(u => u.AppId).Distinct(StringComparer.Ordinal).Count();
}
