using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using CamMicIndicator.Core;
using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Detection.Camera;
using CamMicIndicator.Core.Detection.Microphone;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Notifications;
using CamMicIndicator.Core.Overlay;
using CamMicIndicator.Core.Platform;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Startup;
using CamMicIndicator.Core.Tray;

namespace CamMicIndicator.App;

/// <summary>
/// Entry point: single instance, arguments, debug log, camera and microphone detection, the floating icon, the tray and
/// the toasts.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "WPF application shell; the startup logic lives in Core (AppArguments, SingleInstanceGuard).")]
public partial class App : Application
{
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(2);

    private IDebugLog _log = NullDebugLog.Instance;
    private SingleInstanceGuard? _guard;
    private CameraSensorProvider? _camera;
    private AudioSessionProvider? _microphone;
    private UsageStateAggregator? _aggregator;
    private SettingsService? _settings;
    private readonly IndicatorViewModel _indicator = new(new IndicatorTexts(), TimeProvider.System);
    private FloatingIndicatorWindow? _floatingIcon;
    private TrayIconViewModel? _trayViewModel;
    private TrayIconHost? _tray;
    private StartWithWindowsOption? _startWithWindows;
    private NotificationService? _notifications;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var arguments = AppArguments.Parse(e.Args);
        _log = arguments.IsDebugLogEnabled ? new FileDebugLog(AppConstants.DebugLogPath) : NullDebugLog.Instance;
        _log.Write($"{AppConstants.ProductName} starting (pid {Environment.ProcessId}, autostart={arguments.IsAutostart}).");
        if (arguments.UnknownArguments.Count > 0)
        {
            _log.Write($"Ignored unknown arguments: {string.Join(' ', arguments.UnknownArguments)}");
        }

        _guard = SingleInstanceGuard.CreateDefault(_log);
        if (!_guard.TryAcquire())
        {
            ExitAsSecondInstance(arguments.IsAutostart);
            return;
        }

        _guard.CommandReceived += OnInstanceCommand;
        _log.Write("Running as the first instance.");
        LoadSettings();
        ReconcileStartup();
        _indicator.ExitRequested += OnExitRequested;
        _floatingIcon = new FloatingIndicatorWindow(_indicator, _settings!, _log, TimeProvider.System);
        CreateTray();
        CreateNotifications(arguments.IsAutostart);
        StartDetection();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // The aggregator stops the providers; then they release their system resources.
        if (_aggregator is not null)
        {
            _aggregator.StateChanged -= OnUsageStateChanged;
            _aggregator.Dispose();
        }

        _indicator.ExitRequested -= OnExitRequested;
        if (_trayViewModel is not null)
        {
            _trayViewModel.ExitRequested -= OnExitRequested;
            _trayViewModel.PropertyChanged -= OnTrayPropertyChanged;
        }

        if (_startWithWindows is not null)
        {
            _startWithWindows.OpenWindowsStartupSettingsRequested -= OnOpenWindowsStartupSettingsRequested;
        }

        // Drops the toasts still waiting and removes the toasts of the app from the notification center.
        _notifications?.Dispose();
        // Removes the tray icon, so no ghost icon stays in the notification area.
        _tray?.Dispose();
        _floatingIcon?.Close();
        _microphone?.Dispose();
        _camera?.Dispose();
        // Writes the changes still waiting for the delayed save.
        _settings?.Dispose();
        _guard?.Dispose();
        _log.Write($"{AppConstants.ProductName} exiting (code {e.ApplicationExitCode}).");
        base.OnExit(e);
    }

    /// <summary>
    /// Started by Windows at logon: leave silently. Opened by the user: ask the running instance to show its
    /// settings, so the user sees that the app is already running (analysis, section 8.2.3).
    /// </summary>
    private void ExitAsSecondInstance(bool isAutostart)
    {
        if (isAutostart)
        {
            _log.Write("Another instance is running; autostart instance exiting silently.");
        }
        else
        {
            var sent = _guard!.TrySend(InstanceCommand.ShowSettings, SendTimeout);
            _log.Write($"Another instance is running; ShowSettings sent={sent}. Exiting.");
        }

        Shutdown();
    }

    /// <summary>
    /// Reads %APPDATA%\CamMicIndicator\settings.json. The icon (ATV-11 to ATV-14), the tray (ATV-15), the startup
    /// (ATV-16) and the notifications (ATV-17) read <see cref="SettingsService.Current"/> and its changes.
    /// </summary>
    private void LoadSettings()
    {
        _settings = new SettingsService(
            AppConstants.SettingsFilePath,
            _log,
            TimeProvider.System,
            SettingsService.DefaultSaveDelay);
        _settings.Load();
    }

    /// <summary>
    /// Keeps the Run value in step with the saved preference (on by default, so the first run registers the app) and with
    /// the current path of the executable (analysis, section 8.2.5). A disable made in Windows is left as it is.
    /// </summary>
    /// <remarks>
    /// Started with <c>--autostart</c>, the app shows no window and no "started" toast: only the tray icon, plus the floating
    /// icon when the first read of the aggregator already finds a use (analysis, section 8.2.3).
    /// </remarks>
    private void ReconcileStartup()
    {
        var startup = new StartupService(
            new CurrentUserRegistryReader(_log),
            new CurrentUserRegistryWriter(_log),
            _log,
            AppConstants.RunValueName,
            Environment.ProcessPath);
        startup.Reconcile(_settings!.Current.StartWithWindows);
        _startWithWindows = new StartWithWindowsOption(startup, _settings, _log);
        _startWithWindows.OpenWindowsStartupSettingsRequested += OnOpenWindowsStartupSettingsRequested;
        _log.Write($"Startup state: {_startWithWindows.State}.");
    }

    private void OnOpenWindowsStartupSettingsRequested(object? sender, EventArgs e)
    {
        try
        {
            using var settings = Process.Start(new ProcessStartInfo(StartupService.WindowsStartupSettingsUri) { UseShellExecute = true });
        }
        catch (Win32Exception exception)
        {
            _log.Write($"Could not open {StartupService.WindowsStartupSettingsUri}.", exception);
        }
    }

    /// <summary>
    /// Starts the camera and microphone detection through the aggregator. The floating icon, the tray and the toasts follow
    /// its transitions.
    /// </summary>
    private void StartDetection()
    {
        var processes = new ProcessInspector();
        var appInfo = new AppInfoResolver(new FileVersionReader(), new PackageInfoReader(), new AppNameTexts(), _log);
        _camera = new CameraSensorProvider(
            new MediaFoundationCameraSource(_log),
            processes,
            appInfo,
            _log,
            TimeProvider.System,
            Environment.ProcessId,
            CameraSensorProvider.DefaultLivenessInterval);

        // The safety and liveness intervals stay constants: they are not part of the settings file (analysis, 8.1).
        _microphone = new AudioSessionProvider(
            new WasapiAudioSessionSource(_log),
            processes,
            appInfo,
            _log,
            TimeProvider.System,
            Environment.ProcessId,
            AudioSessionProvider.DefaultSafetyInterval);

        // The ignore list (ATV-21) replaces NoUsageFilter.
        _aggregator = new UsageStateAggregator(
            [_camera, _microphone],
            NoUsageFilter.Instance,
            _log,
            TimeProvider.System,
            UsageStateAggregator.DefaultStartDelay,
            UsageStateAggregator.DefaultStopDelay);
        _aggregator.StateChanged += OnUsageStateChanged;
        _aggregator.Start();
    }

    /// <summary>
    /// The tray icon and its menu (ATV-15). "Pausar notificações" (pause notifications) stays only in memory and also
    /// draws the pause mark on the floating icon and stops the toasts (ATV-17). "Iniciar com o
    /// Windows" (start with Windows) uses the StartupService (ATV-16).
    /// </summary>
    private void CreateTray()
    {
        _trayViewModel = new TrayIconViewModel(new TrayTexts());
        _trayViewModel.ExitRequested += OnExitRequested;
        _trayViewModel.PropertyChanged += OnTrayPropertyChanged;
        _tray = new TrayIconHost(_trayViewModel, _startWithWindows!, _log);
    }

    /// <summary>
    /// The toasts (ATV-17). Started with <c>--autostart</c>, the usages of the first read began with the logon and raise no
    /// toast; opened by the user, the usages already in progress are announced.
    /// </summary>
    private void CreateNotifications(bool isAutostart)
    {
        _notifications = new NotificationService(
            _settings!,
            new ToastPresenter(_log),
            new NotificationTexts(),
            _log,
            TimeProvider.System,
            notifyInitialUsages: !isAutostart,
            NotificationService.DefaultGroupWindow,
            NotificationService.DefaultQuietPeriod);
    }

    private void OnTrayPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TrayIconViewModel.IsPaused))
        {
            _indicator.IsPaused = _trayViewModel!.IsPaused;
            _notifications!.IsPaused = _trayViewModel.IsPaused;
            _log.Write($"Notifications paused={_indicator.IsPaused}.");
        }
    }

    // "Sair" (Exit) in the tray or in the menu of the floating icon: OnExit stops the detection, writes the pending
    // settings and removes the tray icon.
    private void OnExitRequested(object? sender, EventArgs e)
    {
        _log.Write(sender == _indicator ? "Exit requested from the floating icon." : "Exit requested from the tray.");
        Shutdown();
    }

    // Raised on a background thread (IUsageStateAggregator); the view models are bound on the UI thread. The toasts do not
    // need the UI thread.
    private void OnUsageStateChanged(object? sender, UsageStateChangedEventArgs e)
    {
        _notifications?.OnStateChanged(e);
        Dispatcher.BeginInvoke(() =>
        {
            _indicator.Apply(e);
            _trayViewModel?.Apply(e);
        });
    }

    private void OnInstanceCommand(InstanceCommand command) =>
        Dispatcher.BeginInvoke(() => HandleInstanceCommand(command));

    private void HandleInstanceCommand(InstanceCommand command)
    {
        // The settings window arrives with ATV-19; until then the request is only logged.
        _log.Write($"Instance command '{command}' received; settings window not available yet.");
    }
}
