using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CamMicIndicator.App.Interop;
using CamMicIndicator.Core;
using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Detection.Camera;
using CamMicIndicator.Core.Detection.Microphone;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.History;
using CamMicIndicator.Core.IgnoredApps;
using CamMicIndicator.Core.Localization;
using CamMicIndicator.Core.Notifications;
using CamMicIndicator.Core.Overlay;
using CamMicIndicator.Core.Platform;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Startup;
using CamMicIndicator.Core.Termination;
using CamMicIndicator.Core.Tray;

namespace CamMicIndicator.App;

/// <summary>
/// Entry point: single instance, arguments, debug log, camera and microphone detection, the floating icon, the tray,
/// the toasts, the settings window, the ignore list and the optional local history.
/// </summary>
/// <remarks>
/// Startup order (analysis, section 7.4; ATV-18): single instance → settings → startup reconcile → providers →
/// aggregator → UI (floating icon, tray, toasts) → first read. The first read comes last, so its transition finds
/// every listener already in place.
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "WPF application shell; the startup logic lives in Core (AppArguments, SingleInstanceGuard).")]
public partial class App : Application
{
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(2);

    private IDebugLog _log = NullDebugLog.Instance;
    private UnhandledExceptionPolicy? _exceptionPolicy;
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
    private SettingsWindow? _settingsWindow;
    private AppInfoResolver? _appInfo;
    private AppIconResolver<BitmapSource>? _appIcons;
    private ToastIconFiles? _toastIcons;
    private IgnoredAppsEditor? _ignoredAppsEditor;
    private AppTerminator? _appTerminator;
    private JsonLinesUsageHistoryStore? _historyStore;
    private UsageHistoryRecorder? _historyRecorder;
    private HistoryWindow? _historyWindow;

    // Apps seen using a device in this session, offered by the ignore list of the settings window (ATV-21); memory only.
    private readonly SessionApps _sessionApps = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var arguments = AppArguments.Parse(e.Args);
        _log = arguments.IsDebugLogEnabled ? new FileDebugLog(AppConstants.DebugLogPath) : NullDebugLog.Instance;
        var isAutostart = arguments.IsAutostart || IsStartupTaskActivation();
        _log.Write($"{AppConstants.ProductName} starting (pid {Environment.ProcessId}, packaged={PackagedApp.IsPackaged}, autostart={isAutostart}).");
        if (arguments.UnknownArguments.Count > 0)
        {
            _log.Write($"Ignored unknown arguments: {string.Join(' ', arguments.UnknownArguments)}");
        }

        RegisterExceptionHandlers();

        _guard = SingleInstanceGuard.CreateDefault(_log);
        if (!_guard.TryAcquire())
        {
            ExitAsSecondInstance(isAutostart);
            return;
        }

        _guard.CommandReceived += OnInstanceCommand;
        _log.Write("Running as the first instance.");
        RegisterRestartAfterUpdate();
        LoadSettings();
        ApplyLanguage();
        ReconcileStartup();
        CreateHistory();
        CreateDetection();
        _ignoredAppsEditor = new IgnoredAppsEditor(_settings!, new IgnoreAppConfirmation(), _log);
        _indicator.ExitRequested += OnExitRequested;
        _indicator.SettingsRequested += OnSettingsRequested;
        _indicator.IgnoreAppRequested += OnIgnoreAppRequested;
        _indicator.TerminateAppRequested += OnTerminateAppRequested;
        _floatingIcon = new FloatingIndicatorWindow(
            _indicator,
            _settings!,
            _appIcons!,
            _log,
            TimeProvider.System,
            IsCaptureExclusionSupported());
        CreateTray();
        // After the floating icon and the tray exist, so the "always visible" mode shows the gray icon at once (ATV-20).
        ApplySettings(_settings!.Current);
        _settings.SettingsChanged += OnSettingsChanged;
        CreateNotifications(isAutostart);
        // First read: publishes the usages already in progress (analysis, section 7.4, step 2).
        _aggregator!.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // The aggregator stops the providers; then they release their system resources.
        if (_aggregator is not null)
        {
            _aggregator.StateChanged -= OnUsageStateChanged;
            _aggregator.Dispose();
        }

        // After the aggregator: the usages still in progress get the closing time as their end (ATV-31).
        _historyRecorder?.Dispose();

        if (_settings is not null)
        {
            _settings.SettingsChanged -= OnSettingsChanged;
        }

        _settingsWindow?.Close();
        _historyWindow?.Close();
        _indicator.ExitRequested -= OnExitRequested;
        _indicator.SettingsRequested -= OnSettingsRequested;
        _indicator.IgnoreAppRequested -= OnIgnoreAppRequested;
        _indicator.TerminateAppRequested -= OnTerminateAppRequested;
        if (_trayViewModel is not null)
        {
            _trayViewModel.ExitRequested -= OnExitRequested;
            _trayViewModel.SettingsRequested -= OnSettingsRequested;
            _trayViewModel.HistoryRequested -= OnHistoryRequested;
            _trayViewModel.DisableClickThroughRequested -= OnDisableClickThroughRequested;
            _trayViewModel.PropertyChanged -= OnTrayPropertyChanged;
        }

        if (_startWithWindows is not null)
        {
            _startWithWindows.OpenWindowsStartupSettingsRequested -= OnOpenWindowsStartupSettingsRequested;
        }

        // Drops the toasts still waiting and removes the toasts of the app from the notification center.
        _notifications?.Dispose();
        // The toasts are gone, so their icon files can go too (ATV-23).
        _toastIcons?.DeleteAll();
        // Removes the tray icon, so no ghost icon stays in the notification area.
        _tray?.Dispose();
        _floatingIcon?.Close();
        _microphone?.Dispose();
        _camera?.Dispose();
        // Writes the changes still waiting for the delayed save.
        _settings?.Dispose();
        _guard?.Dispose();
        UnregisterExceptionHandlers();
        _log.Write($"{AppConstants.ProductName} exiting (code {e.ApplicationExitCode}).");
        base.OnExit(e);
    }

    /// <summary>
    /// Logs every exception nobody caught and keeps the app alive when possible (ATV-18): the indicator must not close by
    /// itself and leave the user without warning.
    /// </summary>
    private void RegisterExceptionHandlers()
    {
        _exceptionPolicy = new UnhandledExceptionPolicy(
            _log,
            TimeProvider.System,
            UnhandledExceptionPolicy.DefaultMaxFailures,
            UnhandledExceptionPolicy.DefaultWindow);
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnProcessUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    private void UnregisterExceptionHandlers()
    {
        DispatcherUnhandledException -= OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException -= OnProcessUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e) =>
        e.Handled = _exceptionPolicy!.OnUiThreadException(e.Exception);

    private void OnProcessUnhandledException(object sender, UnhandledExceptionEventArgs e) =>
        _exceptionPolicy!.OnProcessException(e.ExceptionObject, e.IsTerminating);

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _exceptionPolicy!.OnUnobservedTaskException(e.Exception);
        e.SetObserved();
    }

    /// <summary>
    /// The MSIX startup task passes no arguments (ATV-29): a logon start is told by the activation kind instead of
    /// <c>--autostart</c>.
    /// </summary>
    private bool IsStartupTaskActivation()
    {
        try
        {
            return PackagedApp.IsStartupTaskActivation();
        }
        catch (Exception exception)
        {
            // Without the activation kind the app opens as if started by the user: it announces the usages in progress.
            _log.Write("Could not read the activation kind of the package.", exception);
            return false;
        }
    }

    /// <summary>
    /// When the MSIX package is updated while the app runs, Windows closes it through the Restart Manager; registered for
    /// restart, it is opened again after the update, silently (<c>--autostart</c>). Crashes, hangs and reboots never restart
    /// it (ATV-29, Q4).
    /// </summary>
    private void RegisterRestartAfterUpdate()
    {
        if (!PackagedApp.IsPackaged)
        {
            return;
        }

        var result = Win32Interop.RegisterRestartAfterUpdate(AppArguments.AutostartSwitch);
        _log.Write($"Restart after update registered (HRESULT 0x{result:X8}).");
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
            // This process is in the foreground (the user opened it): it lets the running instance take the foreground.
            if (!Win32Interop.TryAllowAnyProcessToSetForeground(out var error))
            {
                _log.Write($"Could not allow the running instance to take the foreground (Win32 error {error}).");
            }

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
    /// The language of the interface (ATV-35), before any window, tray menu or toast reads a text: the chosen one, or the
    /// display language of Windows (English when the app does not have it). Only the UI culture changes: dates, times and
    /// numbers keep the regional format of Windows. The default thread culture also reaches the timer threads of the toasts.
    /// </summary>
    private void ApplyLanguage()
    {
        var windowsLanguage = CultureInfo.CurrentUICulture.Name;
        var language = AppLanguages.Resolve(_settings!.Current.Language, windowsLanguage);
        var culture = CultureInfo.GetCultureInfo(language);
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
        _log.Write($"UI language: {language} (setting '{_settings.Current.Language}', Windows '{windowsLanguage}').");
    }

    /// <summary>
    /// Keeps the start with Windows in step with the saved preference (on by default, so the first run registers the app):
    /// the startup task in the MSIX package (ATV-29), or the Run value with the current path of the executable when the app
    /// runs unpackaged, e.g. from <c>bin/</c> (analysis, section 8.2.5). A disable made in Windows is left as it is.
    /// </summary>
    /// <remarks>
    /// Started with <c>--autostart</c>, the app shows no window and no "started" toast: only the tray icon, plus the floating
    /// icon when the first read of the aggregator already finds a use (analysis, section 8.2.3).
    /// </remarks>
    private void ReconcileStartup()
    {
        IStartupService startup = PackagedApp.IsPackaged
            ? new PackagedStartupService(new WindowsStartupTask(AppConstants.StartupTaskId, _log), _log)
            : new StartupService(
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
    /// The optional local history (ATV-31): off by default, it writes nothing until the user turns it on. The recorder
    /// applies the retention at once, so records older than the chosen period are removed at every start.
    /// </summary>
    private void CreateHistory()
    {
        _historyStore = new JsonLinesUsageHistoryStore(AppConstants.HistoryFilePath, _log);
        _historyRecorder = new UsageHistoryRecorder(_settings!, _historyStore, _log, TimeProvider.System);
    }

    /// <summary>
    /// Creates the camera and microphone providers and the aggregator, without starting them: the floating icon, the tray
    /// and the toasts follow its transitions, and <c>Start</c> runs only after they exist.
    /// </summary>
    private void CreateDetection()
    {
        var processes = new ProcessInspector();
        _appTerminator = new AppTerminator(
            processes,
            new Win32ProcessTerminator(),
            new AppTerminationGuard(Environment.ProcessId, Environment.SystemDirectory),
            new AppTerminationDialogs(),
            _log,
            AppTerminator.DefaultWait);
        var packages = new PackageInfoReader();
        var appInfo = new AppInfoResolver(new FileVersionReader(), packages, new AppNameTexts(), _log);
        _appInfo = appInfo;
        // Icons of the panel and of the toasts (ATV-23), loaded on demand outside the UI thread.
        _appIcons = new AppIconResolver<BitmapSource>(new ShellAppIconLoader(), packages, _log);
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

        // The ignore list (ATV-21) only marks the usages: they are still shown, but raise no toast.
        _aggregator = new UsageStateAggregator(
            [_camera, _microphone],
            new IgnoredAppsFilter(_settings!),
            _log,
            TimeProvider.System,
            UsageStateAggregator.DefaultStartDelay,
            UsageStateAggregator.DefaultStopDelay);
        _aggregator.StateChanged += OnUsageStateChanged;
    }

    /// <summary>
    /// The tray icon and its menu (ATV-15). "Pausar notificações" (pause notifications) stays only in memory and also
    /// draws the pause mark on the floating icon and stops the toasts (ATV-17). "Iniciar com o
    /// Windows" (start with Windows) uses the StartupService (ATV-16) and "Configurações" (settings) opens the settings
    /// window (ATV-19).
    /// </summary>
    private void CreateTray()
    {
        _trayViewModel = new TrayIconViewModel(new TrayTexts());
        _trayViewModel.ExitRequested += OnExitRequested;
        _trayViewModel.SettingsRequested += OnSettingsRequested;
        _trayViewModel.HistoryRequested += OnHistoryRequested;
        _trayViewModel.DisableClickThroughRequested += OnDisableClickThroughRequested;
        _trayViewModel.PropertyChanged += OnTrayPropertyChanged;
        _tray = new TrayIconHost(_trayViewModel, _startWithWindows!, _log);
    }

    /// <summary>
    /// The toasts (ATV-17), with the icon of each app (ATV-23). Started with <c>--autostart</c>, the usages of the first
    /// read (and of the settle time after it) began with the logon and raise no toast; opened by the user, the usages
    /// already in progress are announced.
    /// </summary>
    private void CreateNotifications(bool isAutostart)
    {
        var location = PackagedApp.IsPackaged
            ? ToastIconLocation.ForPackaged(PackagedApp.LocalFolderPath)
            : ToastIconLocation.ForUnpackaged(AppConstants.ToastIconsFolder);
        // Icons left behind by a run that did not exit normally.
        _toastIcons = new ToastIconFiles(location.Folder, _log);
        _toastIcons.DeleteAll();
        _notifications = new NotificationService(
            _settings!,
            new ToastPresenter(_log, _appIcons!, _toastIcons, location),
            new NotificationTexts(),
            _log,
            TimeProvider.System,
            notifyInitialUsages: !isAutostart,
            NotificationService.DefaultGroupWindow,
            NotificationService.DefaultQuietPeriod,
            NotificationService.DefaultLogonSettleTime);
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

    // "Desligar click-through" (turn click-through off) in the tray: the floating icon gets clicks again (ATV-20).
    private void OnDisableClickThroughRequested(object? sender, EventArgs e)
    {
        _log.Write("Click-through turned off from the tray.");
        _settings!.Update(s => s with { ClickThrough = false });
    }

    /// <summary>
    /// The settings window, the tray and the drag of the icon change the settings on the UI thread; a change from another
    /// thread is marshaled there, where the view models are bound.
    /// </summary>
    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e)
    {
        if (!e.Previous.IgnoredApps.SequenceEqual(e.Current.IgnoredApps))
        {
            // The usages in progress get the new mark at once (the aggregator is thread-safe).
            _log.Write($"Ignore list changed ({e.Current.IgnoredApps.Count} app(s)); usages marked again.");
            _aggregator?.Refresh();
        }

        if (Dispatcher.CheckAccess())
        {
            ApplySettings(e.Current);
        }
        else
        {
            Dispatcher.BeginInvoke(() => ApplySettings(_settings!.Current));
        }
    }

    // The preferences of the floating icon (ATV-20) and the click-through item of the tray apply at once.
    private void ApplySettings(AppSettings settings)
    {
        _indicator.ApplySettings(settings);
        _trayViewModel?.ApplySettings(settings);
    }

    // RF13: WDA_EXCLUDEFROMCAPTURE exists since Windows 10 2004; .NET reads the real version with RtlGetVersion.
    private static bool IsCaptureExclusionSupported() =>
        ScreenCaptureExclusion.IsSupported(Environment.OSVersion.Version);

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
        _historyRecorder?.OnStateChanged(e);
        _sessionApps.Record(e.Started);
        Dispatcher.BeginInvoke(() =>
        {
            _indicator.Apply(e);
            _trayViewModel?.Apply(e);
        });
    }

    private void OnInstanceCommand(InstanceCommand command) =>
        Dispatcher.BeginInvoke(() => HandleInstanceCommand(command));

    // A second instance opened by the user brings the settings window to the front (analysis, section 8.2.3).
    private void HandleInstanceCommand(InstanceCommand command)
    {
        _log.Write($"Instance command '{command}' received.");
        if (command == InstanceCommand.ShowSettings)
        {
            ShowSettings();
        }
    }

    // "Não notificar para este app" (do not notify for this app) in the panel of the floating icon (ATV-21).
    private void OnIgnoreAppRequested(object? sender, IgnoreAppRequestedEventArgs e)
    {
        var result = _ignoredAppsEditor!.Add(e.AppId, e.DisplayName);
        _log.Write($"Ignore requested from the panel: {result}.");
    }

    // "Forçar encerramento..." (force close) in the panel of the floating icon (ATV-36). The question runs on the UI
    // thread; the wait for the processes does not block it.
    private async void OnTerminateAppRequested(object? sender, TerminateAppRequestedEventArgs e)
    {
        try
        {
            var report = await _appTerminator!.TerminateAsync(e.AppId, e.DisplayName, _aggregator!.GetActive());
            if (report.Outcome == TerminateOutcome.Cancelled)
            {
                return;
            }

            // Applies the latest reports of the providers at once. The usage itself ends when a provider sees the process end
            // (audio session or camera event, otherwise its safety read): it is never hidden before.
            _aggregator.Refresh();
            AppTerminationDialogs.ShowResult(report);
        }
        catch (Exception exception)
        {
            _log.Write($"Force close of '{e.AppId}' failed.", exception);
        }
    }

    private void OnSettingsRequested(object? sender, EventArgs e)
    {
        _log.Write(sender == _indicator ? "Settings requested from the floating icon." : "Settings requested from the tray.");
        ShowSettings();
    }

    /// <summary>
    /// Opens the settings window (ATV-19), or brings the open one to the front: there is never more than one. Its view
    /// model shares the settings and the startup option with the tray, so both always show the same values.
    /// </summary>
    private void ShowSettings()
    {
        if (_settingsWindow is null)
        {
            var viewModel = new SettingsViewModel(_settings!, _startWithWindows!, new SettingsTexts(), AppVersion(), _log)
            {
                IsHideFromScreenCaptureSupported = IsCaptureExclusionSupported(),
            };
            var ignoredApps = new IgnoredAppsViewModel(
                _settings!,
                _ignoredAppsEditor!,
                _sessionApps,
                new ExecutablePicker(),
                _appInfo!,
                _log);
            var history = new HistorySettingsViewModel(
                _settings!,
                _historyStore!,
                new HistoryTexts(),
                new HistoryDeleteConfirmation(),
                _log);
            history.OpenHistoryRequested += OnOpenHistoryRequested;
            var window = new SettingsWindow(viewModel, ignoredApps, history);
            window.Closed += (_, _) =>
            {
                viewModel.Dispose();
                ignoredApps.Dispose();
                history.OpenHistoryRequested -= OnOpenHistoryRequested;
                history.Dispose();
                _settingsWindow = null;
                _log.Write("Settings window closed.");
            };
            _settingsWindow = window;
            _log.Write("Settings window opened.");
        }

        _settingsWindow.BringToFront();
    }

    private void OnHistoryRequested(object? sender, EventArgs e)
    {
        _log.Write("History requested from the tray.");
        ShowHistory();
    }

    private void OnOpenHistoryRequested(object? sender, EventArgs e)
    {
        _log.Write("History requested from the settings window.");
        ShowHistory();
    }

    /// <summary>Opens the history window (ATV-31), or brings the open one to the front: there is never more than one.</summary>
    private void ShowHistory()
    {
        if (_historyWindow is null)
        {
            var viewModel = new HistoryViewModel(
                _historyStore!,
                _settings!,
                new HistoryTexts(),
                new HistoryDeleteConfirmation(),
                TimeProvider.System,
                _log);
            var window = new HistoryWindow(viewModel, _historyStore!);
            window.Closed += (_, _) =>
            {
                viewModel.Dispose();
                _historyWindow = null;
                _log.Write("History window closed.");
            };
            _historyWindow = window;
            _log.Write("History window opened.");
        }

        _historyWindow.BringToFront();
    }

    // The informational version without the commit hash that the SDK appends after '+'.
    private static string AppVersion()
    {
        var assembly = typeof(App).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? string.Empty;
        var metadata = version.IndexOf('+', StringComparison.Ordinal);
        return metadata < 0 ? version : version[..metadata];
    }
}
