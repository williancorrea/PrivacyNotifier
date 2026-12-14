using System.Diagnostics.CodeAnalysis;
using System.Windows;
using CamMicIndicator.Core;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Startup;

namespace CamMicIndicator.App;

/// <summary>
/// Entry point: single instance, arguments and debug log. Detection, icon and tray come in the next activities.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "WPF application shell; the startup logic lives in Core (AppArguments, SingleInstanceGuard).")]
public partial class App : Application
{
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(2);

    private IDebugLog _log = NullDebugLog.Instance;
    private SingleInstanceGuard? _guard;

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
    }

    protected override void OnExit(ExitEventArgs e)
    {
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

    private void OnInstanceCommand(InstanceCommand command) =>
        Dispatcher.BeginInvoke(() => HandleInstanceCommand(command));

    private void HandleInstanceCommand(InstanceCommand command)
    {
        // The settings window arrives with ATV-19; until then the request is only logged.
        _log.Write($"Instance command '{command}' received; settings window not available yet.");
    }
}
