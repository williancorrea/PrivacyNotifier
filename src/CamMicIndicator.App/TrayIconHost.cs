using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using CamMicIndicator.App.Interop;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Startup;
using CamMicIndicator.Core.Tray;
using H.NotifyIcon;
using H.NotifyIcon.Core;
using DrawingIcon = System.Drawing.Icon;

namespace CamMicIndicator.App;

/// <summary>
/// The tray icon and its menu (ATV-15; RF09), with H.NotifyIcon.Wpf, bound to <see cref="TrayIconViewModel"/>. H.NotifyIcon
/// adds the icon again when the taskbar is recreated (<c>TaskbarCreated</c>, e.g. Explorer restarted); <see cref="Dispose"/>
/// removes it, so no ghost icon stays after the app exits.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "WPF and shell glue around H.NotifyIcon; the tray rules are in TrayIconViewModel and TrayToolTip.")]
internal sealed class TrayIconHost : IDisposable
{
    private const string IdleIconUri = "pack://application:,,,/Assets/tray-idle.ico";
    private const string ActiveIconUri = "pack://application:,,,/Assets/tray-active.ico";

    private readonly TrayIconViewModel _viewModel;
    private readonly StartWithWindowsOption _startWithWindows;
    private readonly IDebugLog _log;
    private readonly TaskbarIcon _taskbarIcon;
    // Templates: H.NotifyIcon disposes the previous Icon whenever the property changes, so it always gets a copy.
    private readonly DrawingIcon _idleIcon;
    private readonly DrawingIcon _activeIcon;
    private DrawingIcon _shownIcon;
    private bool _disposed;

    public TrayIconHost(TrayIconViewModel viewModel, StartWithWindowsOption startWithWindows, IDebugLog log)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(startWithWindows);
        ArgumentNullException.ThrowIfNull(log);

        _viewModel = viewModel;
        _startWithWindows = startWithWindows;
        _log = log;

        // The shell draws the tray icons at the small icon size of the system DPI (16 px at 100%, 24 px at 150%...).
        var size = Win32Interop.GetSmallIconSize();
        _idleIcon = LoadIcon(IdleIconUri, size);
        _activeIcon = LoadIcon(ActiveIconUri, size);

        _shownIcon = CopyIconFor(viewModel.IconKind);
        _taskbarIcon = new TaskbarIcon
        {
            Icon = _shownIcon,
            MenuActivation = PopupActivationMode.RightClick,
            ContextMenu = BuildMenu(viewModel, startWithWindows),
        };
        // The user may change the startup in Task Manager while the app runs: the menu reads the registry when it opens.
        _taskbarIcon.ContextMenu.Opened += OnMenuOpened;
        _taskbarIcon.SetBinding(
            TaskbarIcon.ToolTipTextProperty,
            new Binding(nameof(TrayIconViewModel.ToolTipText)) { Source = viewModel, Mode = BindingMode.OneWay });
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        // The icon is not part of a window, so it is created here. Efficiency mode stays off: it would lower the priority
        // of the whole process, detection included.
        _taskbarIcon.ForceCreate(enablesEfficiencyMode: false);
        _log.Write($"Tray icon created (icon size {size} px).");
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _taskbarIcon.ContextMenu.Opened -= OnMenuOpened;
        // Removes the icon from the notification area (NIM_DELETE) before the icons are released.
        _taskbarIcon.Dispose();
        // Icon.Dispose can be called more than once, so it does not matter whether H.NotifyIcon already released it.
        _shownIcon.Dispose();
        _idleIcon.Dispose();
        _activeIcon.Dispose();
        _log.Write("Tray icon removed.");
    }

    private static DrawingIcon LoadIcon(string uri, int size)
    {
        var resource = Application.GetResourceStream(new Uri(uri, UriKind.Absolute))
            ?? throw new InvalidOperationException($"Tray icon resource '{uri}' not found.");
        using var stream = resource.Stream;
        // Picks the frame of the .ico closest to the requested size (16, 20, 24 or 32 px).
        return new DrawingIcon(stream, size, size);
    }

    private static ContextMenu BuildMenu(TrayIconViewModel viewModel, StartWithWindowsOption startWithWindows)
    {
        var pause = new MenuItem { Header = Strings.TrayMenuPauseNotifications, IsCheckable = true };
        pause.SetBinding(
            MenuItem.IsCheckedProperty,
            new Binding(nameof(TrayIconViewModel.IsPaused)) { Source = viewModel, Mode = BindingMode.TwoWay });

        // Not IsCheckable: the check always comes from the registry (StartWithWindowsOption), never from the click itself,
        // because a click on an app disabled by Windows opens the Windows startup settings and changes nothing.
        var startWithWindowsItem = new MenuItem { Header = Strings.TrayMenuStartWithWindows, Command = startWithWindows.ToggleCommand };
        startWithWindowsItem.SetBinding(
            MenuItem.IsCheckedProperty,
            new Binding(nameof(StartWithWindowsOption.IsChecked)) { Source = startWithWindows, Mode = BindingMode.OneWay });

        var settings = new MenuItem { Header = Strings.TrayMenuSettings, Command = viewModel.SettingsCommand };

        // Shown only while the local history is on (ATV-31).
        var history = new MenuItem { Header = Strings.TrayMenuHistory, Command = viewModel.HistoryCommand };
        history.SetBinding(
            UIElement.VisibilityProperty,
            new Binding(nameof(TrayIconViewModel.IsHistoryEnabled))
            {
                Source = viewModel,
                Mode = BindingMode.OneWay,
                Converter = new BooleanToVisibilityConverter(),
            });

        // Shown only while click-through is on: the floating icon no longer gets clicks, so the way back is here (ATV-20).
        var disableClickThrough = new MenuItem
        {
            Header = Strings.TrayMenuDisableClickThrough,
            Command = viewModel.DisableClickThroughCommand,
        };
        disableClickThrough.SetBinding(
            UIElement.VisibilityProperty,
            new Binding(nameof(TrayIconViewModel.IsClickThrough))
            {
                Source = viewModel,
                Mode = BindingMode.OneWay,
                Converter = new BooleanToVisibilityConverter(),
            });

        var exit = new MenuItem { Header = Strings.TrayMenuExit, Command = viewModel.ExitCommand };

        var menu = new ContextMenu();
        InterfaceCulture.Apply(menu);
        menu.Items.Add(pause);
        menu.Items.Add(startWithWindowsItem);
        menu.Items.Add(settings);
        menu.Items.Add(history);
        menu.Items.Add(disableClickThrough);
        menu.Items.Add(new Separator());
        menu.Items.Add(exit);
        return menu;
    }

    private void OnMenuOpened(object sender, RoutedEventArgs e) => _startWithWindows.Refresh();

    private DrawingIcon CopyIconFor(TrayIconKind kind) =>
        (DrawingIcon)(kind == TrayIconKind.Active ? _activeIcon : _idleIcon).Clone();

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TrayIconViewModel.IconKind))
        {
            // H.NotifyIcon disposes the icon it showed until now.
            _shownIcon = CopyIconFor(_viewModel.IconKind);
            _taskbarIcon.Icon = _shownIcon;
            _log.Write($"Tray icon changed to {_viewModel.IconKind}.");
        }
    }
}
