using System.ComponentModel;
using System.Windows.Input;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Localization;
using CamMicIndicator.Core.Startup;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CamMicIndicator.Core.Settings;

/// <summary>
/// The settings window (ATV-19; analysis, sections 8.1 and 8.2.6): every preference of <see cref="AppSettings"/>, applied
/// at once through <see cref="ISettingsService.Update"/> (no "Salvar" (save) button), the real startup state of
/// <see cref="StartWithWindowsOption"/> and "Restaurar padrões" (restore defaults). The window only binds to it.
/// </summary>
/// <remarks>
/// <para>
/// Not thread-safe: every member must be called on the UI thread, where the settings are changed and the bindings read
/// the properties. A change made elsewhere (the tray, the drag of the icon) raises <see cref="ISettingsService.SettingsChanged"/>
/// and the window follows it.
/// </para>
/// <para>
/// The startup option is the same instance the tray uses, so both always show the same state. A disable made in Windows
/// is never reverted: the window shows a warning and a button that opens the Windows startup settings.
/// </para>
/// </remarks>
public sealed class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsService _settings;
    private readonly StartWithWindowsOption _startWithWindows;
    private readonly ISettingsTexts _texts;
    private readonly IDebugLog _log;
    private bool _disposed;

    /// <param name="settings">The settings of the app; every change goes through it.</param>
    /// <param name="startWithWindows">The "Iniciar com o Windows" (start with Windows) option shared with the tray.</param>
    /// <param name="texts">Texts with values (Strings.resx in the App).</param>
    /// <param name="version">Version of the app, shown in the "Sobre" (About) section.</param>
    /// <param name="log">Debug log.</param>
    public SettingsViewModel(
        ISettingsService settings,
        StartWithWindowsOption startWithWindows,
        ISettingsTexts texts,
        string version,
        IDebugLog log)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(startWithWindows);
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(log);

        _settings = settings;
        _startWithWindows = startWithWindows;
        _texts = texts;
        _log = log;
        VersionText = texts.Version(version);
        LanguageOptions = AppLanguages.Choices.Select(l => new LanguageOption(l, texts.Language(l))).ToList();
        RestoreDefaultsCommand = new RelayCommand(RestoreDefaults);
        _settings.SettingsChanged += OnSettingsChanged;
        _startWithWindows.PropertyChanged += OnStartWithWindowsPropertyChanged;
    }

    /// <summary>Checked only when the app will really start at logon (the real state of the registry).</summary>
    /// <remarks>
    /// Setting it turns the option on or off; when Windows disabled the app, it asks to open the Windows startup settings
    /// instead and the check goes back to the real state.
    /// </remarks>
    public bool StartWithWindows
    {
        get => _startWithWindows.IsChecked;
        set
        {
            if (value != _startWithWindows.IsChecked)
            {
                _startWithWindows.ToggleCommand.Execute(null);
            }

            // The check box changed itself on the click: it must show the real state again, whatever it is now.
            OnPropertyChanged();
        }
    }

    /// <summary>Shows the warning "Desativado nas configurações de inicialização do Windows" (disabled in the Windows startup settings).</summary>
    public bool IsStartupDisabledByWindows => _startWithWindows.IsDisabledByWindows;

    /// <summary>"Abrir configurações" (open settings) of the warning: opens the startup settings of Windows.</summary>
    public ICommand OpenWindowsStartupSettingsCommand => _startWithWindows.OpenWindowsStartupSettingsCommand;

    /// <summary>RF08: toast when an app starts using a device.</summary>
    public bool NotifyOnStart
    {
        get => _settings.Current.NotifyOnStart;
        set => Change(value != _settings.Current.NotifyOnStart, s => s with { NotifyOnStart = value });
    }

    /// <summary>RF08: toast when an app stops using a device.</summary>
    public bool NotifyOnStop
    {
        get => _settings.Current.NotifyOnStop;
        set => Change(value != _settings.Current.NotifyOnStop, s => s with { NotifyOnStop = value });
    }

    public bool ShowFloatingIcon
    {
        get => _settings.Current.ShowFloatingIcon;
        set => Change(value != _settings.Current.ShowFloatingIcon, s => s with { ShowFloatingIcon = value });
    }

    /// <summary>RF11: the icon shows only while in use (one of the two radio buttons of the mode).</summary>
    public bool IsShownOnlyWhenActive
    {
        get => _settings.Current.FloatingIconMode == FloatingIconMode.OnlyWhenActive;
        set => SetMode(value, FloatingIconMode.OnlyWhenActive);
    }

    /// <summary>RF11: the icon is always visible (the other radio button of the mode).</summary>
    public bool IsAlwaysShown
    {
        get => _settings.Current.FloatingIconMode == FloatingIconMode.Always;
        set => SetMode(value, FloatingIconMode.Always);
    }

    /// <summary>RF14: size in DIPs, kept from <see cref="AppSettings.MinIconSize"/> to <see cref="AppSettings.MaxIconSize"/>.</summary>
    public int IconSize
    {
        get => _settings.Current.IconSize;
        set
        {
            var size = Math.Clamp(value, AppSettings.MinIconSize, AppSettings.MaxIconSize);
            Change(size != _settings.Current.IconSize, s => s with { IconSize = size });
        }
    }

    public string IconSizeText => _texts.IconSize(_settings.Current.IconSize);

    /// <summary>RF14: opacity, kept from <see cref="AppSettings.MinIconOpacity"/> to <see cref="AppSettings.MaxIconOpacity"/>.</summary>
    public double IconOpacity
    {
        get => _settings.Current.IconOpacity;
        set
        {
            var opacity = double.IsNaN(value)
                ? _settings.Current.IconOpacity
                : Math.Clamp(Math.Round(value, 2), AppSettings.MinIconOpacity, AppSettings.MaxIconOpacity);
            Change(opacity != _settings.Current.IconOpacity, s => s with { IconOpacity = opacity });
        }
    }

    public string IconOpacityText => _texts.IconOpacity(_settings.Current.IconOpacity);

    public bool ClickThrough
    {
        get => _settings.Current.ClickThrough;
        set => Change(value != _settings.Current.ClickThrough, s => s with { ClickThrough = value });
    }

    /// <summary>
    /// Keeps the floating icon pulsing while something is in use, instead of the short pulse of ~3 s (ATV-20).
    /// </summary>
    public bool PulseContinuously
    {
        get => _settings.Current.PulseContinuously;
        set => Change(value != _settings.Current.PulseContinuously, s => s with { PulseContinuously = value });
    }

    /// <summary>
    /// RF13: Windows can hide a window from captures (Windows 10 2004 or later, <see cref="Overlay.ScreenCaptureExclusion"/>).
    /// When false the option is disabled, with an explanation. True by default.
    /// </summary>
    public bool IsHideFromScreenCaptureSupported { get; init; } = true;

    /// <summary>RF13: hide the icon from screen recordings and screen sharing.</summary>
    public bool HideFromScreenCapture
    {
        get => _settings.Current.HideFromScreenCapture;
        set => Change(value != _settings.Current.HideFromScreenCapture, s => s with { HideFromScreenCapture = value });
    }

    /// <summary>The languages of the interface (ATV-35), "same as Windows" first.</summary>
    public IReadOnlyList<LanguageOption> LanguageOptions { get; }

    /// <summary>The chosen language; it applies the next time the app starts (the window says so).</summary>
    public LanguageOption SelectedLanguage
    {
        get => LanguageOptions.FirstOrDefault(o => o.Language == _settings.Current.Language) ?? LanguageOptions[0];
        set
        {
            if (value is not null)
            {
                Change(value.Language != _settings.Current.Language, s => s with { Language = value.Language });
            }
        }
    }

    /// <summary>Version line of the "Sobre" (About) section.</summary>
    public string VersionText { get; }

    /// <summary>
    /// "Restaurar padrões" (restore defaults): the preferences go back to the values of section 8.1. The position of the
    /// icon and the ignore list stay (user's choice, 15/12/2026), and a disable made in Windows is left as it is. The local
    /// history and its retention stay too (ATV-31): turning it off would ask about deleting it.
    /// </summary>
    public ICommand RestoreDefaultsCommand { get; }

    /// <summary>Reads the real startup state again, e.g. when the window is shown (it may have changed outside the app).</summary>
    public void Refresh() => _startWithWindows.Refresh();

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _settings.SettingsChanged -= OnSettingsChanged;
        _startWithWindows.PropertyChanged -= OnStartWithWindowsPropertyChanged;
    }

    private void SetMode(bool selected, FloatingIconMode mode)
    {
        // A radio button only sets the mode when it is checked; the other one is unchecked by the change itself.
        if (selected)
        {
            Change(_settings.Current.FloatingIconMode != mode, s => s with { FloatingIconMode = mode });
        }
    }

    // SettingsChanged raises the property changes of every preference (OnSettingsChanged).
    private void Change(bool isDifferent, Func<AppSettings, AppSettings> change)
    {
        if (isDifferent)
        {
            _settings.Update(change);
        }
    }

    private void RestoreDefaults()
    {
        _settings.Update(s => AppSettings.Default with
        {
            Position = s.Position,
            IgnoredApps = s.IgnoredApps,
            HistoryEnabled = s.HistoryEnabled,
            HistoryRetentionDays = s.HistoryRetentionDays,
        });

        // The Run value follows the default preference (on); only the user may enable it again in Windows.
        _startWithWindows.Refresh();
        if (_startWithWindows.State == StartupState.Disabled)
        {
            _startWithWindows.ToggleCommand.Execute(null);
        }

        _log.Write($"Settings restored to the defaults; startup state is {_startWithWindows.State}.");
    }

    // An empty name tells the bindings that every property may have changed.
    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e) => OnPropertyChanged(string.Empty);

    private void OnStartWithWindowsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StartWithWindowsOption.State))
        {
            OnPropertyChanged(nameof(StartWithWindows));
            OnPropertyChanged(nameof(IsStartupDisabledByWindows));
        }
    }
}
