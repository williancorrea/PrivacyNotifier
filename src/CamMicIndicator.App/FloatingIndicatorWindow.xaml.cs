using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using CamMicIndicator.App.Interop;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Overlay;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Threading;

namespace CamMicIndicator.App;

/// <summary>
/// Overlay window of the floating icon (ATV-11; analysis, sections 5.1 to 5.4). It never takes the focus: the extended
/// styles are applied before the first show and clicks answer <c>WM_MOUSEACTIVATE</c> with <c>MA_NOACTIVATE</c>.
/// While visible, the topmost position is refreshed every 5 s, because another topmost window can cover it. The look
/// follows the <see cref="IndicatorViewModel"/> (ATV-12), and the window shows or hides itself with its state.
/// The icon is dragged with the left button without being activated, snaps to the edges of the work area and its
/// position is saved on drop (ATV-13); <see cref="IconPlacement"/> chooses the place again when the size, the DPI, the
/// resolution, the monitors or the work area change.
/// Resting the pointer on the icon opens the app panel (<see cref="UsagePanelWindow"/>) without taking the focus and
/// moving it away closes it at once (<see cref="PanelPlacement.KeepsOpen"/>); a click pins the open panel, or closes a
/// pinned one. A double click opens the privacy page of Windows and the right button opens the menu (ATV-14);
/// <see cref="ClickSequencer"/> tells the click from the double click, so the first click of a double click does not open the panel.
/// The preferences of the icon (ATV-20) arrive through the view model: size and opacity by binding; click-through and
/// the capture exclusion change the window in place; the continuous pulse plays while
/// <see cref="IndicatorViewModel.IsPulsingContinuously"/> is true and the Windows animations are on.
/// </summary>
/// <remarks>Every member must be called on the UI thread.</remarks>
[ExcludeFromCodeCoverage(Justification = "WPF window and Win32 messages; the rules are in IndicatorViewModel, OverlayWindowStyles, ScreenCaptureExclusion, FloatingIconVisibility, RecurringAction, IconPlacement, DragGesture, ClickSequencer, PanelPlacement and PrivacySettings.")]
public partial class FloatingIndicatorWindow : Window
{
    private static readonly TimeSpan TopmostRefreshInterval = TimeSpan.FromSeconds(5);

    // How long the pointer rests on the icon before the panel opens: passing over the icon does not open it.
    private static readonly TimeSpan HoverOpenDelay = TimeSpan.FromMilliseconds(300);

    // How often the pointer is checked, only while the panel is open.
    private static readonly TimeSpan PointerCheckInterval = TimeSpan.FromMilliseconds(50);

    private readonly IDebugLog _log;
    private readonly IndicatorViewModel _viewModel;
    private readonly ISettingsService _settings;
    private readonly RecurringAction _topmostRefresh;
    private readonly Storyboard _pulse;
    private readonly Storyboard _continuousPulse;
    private readonly bool _isCaptureExclusionSupported;
    private readonly ClickSequencer _clicks;
    private readonly RecurringAction _hoverOpen;
    private readonly RecurringAction _pointerCheck;
    private readonly UsagePanelWindow _panel;
    private DragGesture? _drag;
    private nint _handle;
    private bool _isClosed;
    private bool _isPlacementQueued;
    private bool? _lastPlacementWasDefault;
    private bool _isContinuousPulsePlaying;

    /// <param name="viewModel">What the icon shows and its preferences.</param>
    /// <param name="settings">Settings of the app; the position is saved on drop.</param>
    /// <param name="icons">Loads the app icons of the panel (ATV-23).</param>
    /// <param name="log">Debug log.</param>
    /// <param name="time">Clock of the topmost refresh and of the click sequencer, and timers of the pointer.</param>
    /// <param name="isCaptureExclusionSupported">
    /// Windows can leave the window out of captures (<see cref="ScreenCaptureExclusion.IsSupported"/>).
    /// </param>
    public FloatingIndicatorWindow(
        IndicatorViewModel viewModel,
        ISettingsService settings,
        IAppIconResolver<BitmapSource> icons,
        IDebugLog log,
        TimeProvider time,
        bool isCaptureExclusionSupported)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(time);

        _log = log;
        _viewModel = viewModel;
        _settings = settings;
        _isCaptureExclusionSupported = isCaptureExclusionSupported;
        InitializeComponent();
        Title = Strings.FloatingIconTitle;
        DataContext = viewModel;
        _pulse = (Storyboard)FindResource("PulseStoryboard");
        _continuousPulse = (Storyboard)FindResource("ContinuousPulseStoryboard");
        _topmostRefresh = new RecurringAction(
            () => Dispatcher.BeginInvoke(RefreshTopmost),
            TopmostRefreshInterval,
            time,
            log);

        _clicks = new ClickSequencer(Win32Interop.GetDoubleClickTime(), Win32Interop.GetDoubleClickArea(), time, log);
        _clicks.Clicked += OnClicked;
        _clicks.DoubleClicked += OnDoubleClicked;
        _hoverOpen = new RecurringAction(() => Dispatcher.BeginInvoke(OpenPanelOnHover), HoverOpenDelay, time, log);
        _pointerCheck = new RecurringAction(
            () => Dispatcher.BeginInvoke(ClosePanelWhenPointerLeft),
            PointerCheckInterval,
            time,
            log);
        _panel = new UsagePanelWindow(viewModel, icons, log);
        ContextMenu = BuildMenu(viewModel);
        ContextMenu.Opened += OnContextMenuOpened;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.PulseRequested += OnPulseRequested;
        // "Animation effects" of Windows can be turned off while the icon pulses without stopping.
        SystemParameters.StaticPropertyChanged += OnSystemParameterChanged;
        SourceInitialized += OnSourceInitialized;
        SizeChanged += OnSizeChanged;
        DpiChanged += OnDpiChanged;
        MouseLeftButtonDown += OnMouseLeftButtonDown;
        MouseMove += OnMouseMove;
        MouseEnter += OnMouseEnter;
        MouseLeave += OnMouseLeave;
        ContextMenuOpening += OnContextMenuOpening;
        MouseLeftButtonUp += OnMouseLeftButtonUp;
        LostMouseCapture += OnLostMouseCapture;
        Closed += OnClosed;

        // Creates the window handle now, so the overlay styles are in place before the first show.
        _ = new WindowInteropHelper(this).EnsureHandle();
    }

    /// <summary>
    /// Shows the icon without activating it and starts the topmost refresh. WPF shows a window with
    /// <c>ShowActivated=False</c> through <c>ShowWindow(SW_SHOWNA)</c>; with <c>WS_EX_NOACTIVATE</c> it is never
    /// activated either way.
    /// </summary>
    public void ShowPassive()
    {
        if (_isClosed || IsVisible)
        {
            return;
        }

        // Places the hidden window first, so it does not show up at the old place and then move.
        UpdateLayout();
        ApplyPlacement();
        Show();
        RefreshTopmost();
        _topmostRefresh.Start();
        UpdateContinuousPulse();
        _log.Write("Floating icon shown.");
    }

    /// <summary>Hides the icon and stops the topmost refresh and the pulse, so nothing runs while it is hidden.</summary>
    public void HidePassive()
    {
        _topmostRefresh.Stop();
        if (_isClosed || !IsVisible)
        {
            return;
        }

        _pulse.Stop(this);
        _continuousPulse.Stop(this);
        _isContinuousPulsePlaying = false;
        _clicks.Cancel();
        _hoverOpen.Stop();
        CancelDrag();
        Hide();
        _log.Write("Floating icon hidden.");
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IndicatorViewModel.IsPanelOpen))
        {
            if (_viewModel.IsPanelOpen)
            {
                _panel.ShowNextTo(_handle);
                _pointerCheck.Start();
            }
            else
            {
                _pointerCheck.Stop();
                _panel.HidePanel();
            }

            return;
        }

        switch (e.PropertyName)
        {
            case nameof(IndicatorViewModel.IsVisible) when _viewModel.IsVisible:
                ShowPassive();
                break;

            case nameof(IndicatorViewModel.IsVisible):
                HidePassive();
                break;

            case nameof(IndicatorViewModel.IsPulsingContinuously):
                UpdateContinuousPulse();
                break;

            case nameof(IndicatorViewModel.IsClickThrough):
                ApplyClickThrough();
                break;

            case nameof(IndicatorViewModel.HidesFromScreenCapture):
                ApplyCaptureExclusion();
                break;
        }
    }

    // Respects "Animation effects" of Windows (SystemParameters.ClientAreaAnimation): no pulse when it is off.
    private void OnPulseRequested(object? sender, EventArgs e)
    {
        if (_isClosed || !IsVisible)
        {
            return;
        }

        if (!SystemParameters.ClientAreaAnimation)
        {
            _log.Write("Floating icon pulse skipped: Windows animations are off.");
            return;
        }

        // Restarts the pulse when it is already playing; it stops by itself after ~3 s.
        _pulse.Begin(this, isControllable: true);
    }

    /// <summary>
    /// Plays the continuous pulse while the view model asks for it and the Windows animations are on; otherwise stops it,
    /// so it never runs with nothing in use, with the option off or with the icon hidden (ATV-20).
    /// </summary>
    private void UpdateContinuousPulse()
    {
        if (_isClosed)
        {
            return;
        }

        var shouldPulse = _viewModel.IsPulsingContinuously && IsVisible && SystemParameters.ClientAreaAnimation;
        if (shouldPulse == _isContinuousPulsePlaying)
        {
            return;
        }

        _isContinuousPulsePlaying = shouldPulse;
        if (shouldPulse)
        {
            // The short pulse would fight the continuous one over the same properties.
            _pulse.Stop(this);
            _continuousPulse.Begin(this, isControllable: true);
            _log.Write("Floating icon continuous pulse started.");
        }
        else
        {
            _continuousPulse.Stop(this);
            _log.Write("Floating icon continuous pulse stopped.");
        }
    }

    // Raised on the UI thread after WPF read the changed system setting again.
    private void OnSystemParameterChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SystemParameters.ClientAreaAnimation))
        {
            return;
        }

        if (!SystemParameters.ClientAreaAnimation)
        {
            _pulse.Stop(this);
        }

        UpdateContinuousPulse();
    }

    /// <summary>
    /// Click-through on: clicks reach the window under the icon, so the panel closes and a pending click or drag is
    /// dropped. The tray offers the way back (ATV-20).
    /// </summary>
    private void ApplyClickThrough()
    {
        if (_isClosed || _handle == 0)
        {
            return;
        }

        var enabled = _viewModel.IsClickThrough;
        if (enabled)
        {
            _clicks.Cancel();
            _hoverOpen.Stop();
            CancelDrag();
        }

        if (Win32Interop.TrySetClickThrough(_handle, enabled, out var error))
        {
            _log.Write($"Floating icon click-through={enabled}.");
        }
        else
        {
            _log.Write($"Could not set click-through={enabled} on the floating icon (Win32 error {error}).");
        }
    }

    /// <summary>
    /// RF13: leaves the icon out of screen captures with <c>WDA_EXCLUDEFROMCAPTURE</c>, only when Windows supports it.
    /// <c>WDA_MONITOR</c> is never used (it shows a black box in the capture).
    /// </summary>
    private void ApplyCaptureExclusion()
    {
        if (_isClosed || _handle == 0)
        {
            return;
        }

        var wanted = _viewModel.HidesFromScreenCapture;
        if (wanted && !_isCaptureExclusionSupported)
        {
            _log.Write("Hiding the floating icon from captures needs Windows 10 2004 or later; option ignored.");
        }

        var affinity = ScreenCaptureExclusion.AffinityFor(wanted, _isCaptureExclusionSupported);
        if (Win32Interop.TrySetDisplayAffinity(_handle, affinity, out var error))
        {
            _log.Write($"Floating icon display affinity set to 0x{affinity:X}.");
        }
        else
        {
            _log.Write($"Could not set the display affinity 0x{affinity:X} of the floating icon (Win32 error {error}).");
        }
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _handle = new WindowInteropHelper(this).Handle;
        if (!Win32Interop.TryApplyOverlayStyles(_handle, out var error))
        {
            _log.Write($"Could not apply the overlay styles to the floating icon (Win32 error {error}).");
        }

        HwndSource.FromHwnd(_handle)?.AddHook(WndProc);

        // Windows gives every window a minimum track size (136x39 px at 100%) and WPF applies it even to SizeToContent,
        // which made the window wider than the icon and pushed the badges away from the circle.
        if (!Win32Interop.TryRemoveMinimumTrackSize(_handle, out error))
        {
            _log.Write($"Could not remove the minimum size of the floating icon window (Win32 error {error}).");
        }

        // A resize that WPF did not start can turn SizeToContent off; the icon always fits its content.
        SizeToContent = SizeToContent.WidthAndHeight;

        // Preferences of ATV-20 that need the window handle; their later changes arrive through the view model.
        if (_viewModel.IsClickThrough)
        {
            ApplyClickThrough();
        }

        if (_viewModel.HidesFromScreenCapture)
        {
            ApplyCaptureExclusion();
        }
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        switch (msg)
        {
            case OverlayWindowStyles.MouseActivateMessage:
                // The click still reaches the window (ATV-14), but the window under the focus keeps it.
                handled = true;
                return OverlayWindowStyles.MouseActivateNoActivate;

            case Win32Interop.DisplayChangeMessage:
                _log.Write("Display configuration changed; placing the floating icon again.");
                QueuePlacement();
                break;

            case Win32Interop.SettingChangeMessage when wParam == Win32Interop.WorkAreaChangedSetting:
                QueuePlacement();
                break;
        }

        // WM_DPICHANGED is left to WPF, which applies the rectangle suggested by Windows; DpiChanged places it again.
        return 0;
    }

    // Left button down: a click (ATV-14) or the start of a drag, told apart by DragGesture. The window is moved by
    // hand (SetWindowPos with SWP_NOACTIVATE), because DragMove would activate it.
    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (!Win32Interop.TryGetCursorPosition(out var cursor, out var error)
            || !Win32Interop.TryGetWindowRect(_handle, out var window, out error))
        {
            _log.Write($"Could not start dragging the floating icon (Win32 error {error}).");
            return;
        }

        _drag ??= new DragGesture(DragThreshold());
        _drag.Press(cursor, window);
        CaptureMouse();
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_drag is not { IsPressed: true }
            || !Win32Interop.TryGetCursorPosition(out var cursor, out _)
            || !_drag.Move(cursor))
        {
            return;
        }

        // A drag is never a click: the click waiting for a double click is dropped and the panel closes.
        _clicks.Cancel();
        _hoverOpen.Stop();
        _viewModel.IsPanelOpen = false;
        if (!Win32Interop.TryGetWindowRect(_handle, out var window, out _))
        {
            return;
        }

        // The size of the window may have changed with the DPI of the monitor under it: the grab point follows it.
        if (!Win32Interop.TryMoveWindow(_handle, _drag.TopLeftFor(cursor, window.Size), out var error))
        {
            _log.Write($"Could not move the floating icon (Win32 error {error}).");
        }
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_drag is not { IsPressed: true })
        {
            return;
        }

        e.Handled = true;
        // Release before giving the capture back: LostMouseCapture then finds the gesture already finished.
        var result = _drag.Release();
        ReleaseMouseCapture();
        FinishGesture(result);
    }

    // The capture can be taken away (e.g. another window captures the mouse): a drag ends where the icon is.
    private void OnLostMouseCapture(object sender, MouseEventArgs e)
    {
        if (_drag is { IsPressed: true })
        {
            FinishGesture(_drag.Release());
        }
    }

    private void CancelDrag()
    {
        if (_drag is { IsPressed: true })
        {
            _ = _drag.Release();
            ReleaseMouseCapture();
        }
    }

    private void FinishGesture(DragGestureResult result)
    {
        if (result == DragGestureResult.Click)
        {
            if (Win32Interop.TryGetCursorPosition(out var cursor, out var error))
            {
                _clicks.Register(cursor);
            }
            else
            {
                _log.Write($"Could not read where the floating icon was clicked (Win32 error {error}).");
            }

            return;
        }

        if (result == DragGestureResult.Drag)
        {
            SaveDroppedPosition();
        }
    }

    // Raised on a timer thread when the double-click time passed without a second click.
    private void OnClicked(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() =>
        {
            if (_isClosed || !IsVisible)
            {
                return;
            }

            _log.Write("Floating icon clicked.");
            // The panel opened by the pointer is not active: the click pins it instead of closing it.
            if (!_viewModel.IsPanelOpen || _panel.IsActive)
            {
                _viewModel.TogglePanel();
            }

            if (_viewModel.IsPanelOpen)
            {
                _panel.Pin();
            }
        });

    private void OnMouseEnter(object sender, MouseEventArgs e)
    {
        if (!_isClosed)
        {
            _hoverOpen.Start();
        }
    }

    private void OnMouseLeave(object sender, MouseEventArgs e) => _hoverOpen.Stop();

    // The menu opens where the panel is.
    private void OnContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        _hoverOpen.Stop();
        _viewModel.IsPanelOpen = false;
    }

    // The icon is never activated, so Windows would not tell the menu about a click on another app and it would stay open.
    // In the foreground, the menu closes on a click elsewhere and gets Esc. The user clicked the icon (RNF04).
    private void OnContextMenuOpened(object sender, RoutedEventArgs e)
    {
        if (PresentationSource.FromVisual(ContextMenu) is not HwndSource source || !Win32Interop.TrySetForeground(source.Handle))
        {
            _log.Write("Could not bring the menu of the floating icon to the foreground; a click elsewhere may not close it.");
        }
    }

    // Runs once per entry of the pointer. With nothing in use ("always visible" mode) the panel would be empty.
    private void OpenPanelOnHover()
    {
        _hoverOpen.Stop();
        if (!_isClosed && IsMouseOver && !_viewModel.IsIdle && !ContextMenu.IsOpen && _drag is not { IsPressed: true })
        {
            _viewModel.IsPanelOpen = true;
        }
    }

    // Checks the pointer itself instead of waiting for MouseLeave, so the panel closes as soon as the pointer is out of
    // the icon, the panel and the gap between them. An active panel is pinned: it closes on a click elsewhere or Esc.
    private void ClosePanelWhenPointerLeft()
    {
        if (_isClosed || !_viewModel.IsPanelOpen || _panel.IsActive
            || !Win32Interop.TryGetCursorPosition(out var cursor, out _)
            || !Win32Interop.TryGetWindowRect(_handle, out var icon, out _)
            || !_panel.TryGetRect(out var panel)
            || PanelPlacement.KeepsOpen(icon, panel, cursor))
        {
            return;
        }

        _viewModel.IsPanelOpen = false;
    }

    // Raised on the UI thread by the second click: opens Settings → Privacy → Camera (or Microphone).
    private void OnDoubleClicked(object? sender, EventArgs e)
    {
        _hoverOpen.Stop();
        _viewModel.IsPanelOpen = false;
        if (_viewModel.PrivacySettingsUri is not { } uri)
        {
            return;
        }

        _log.Write($"Floating icon double-clicked; opening {uri}.");
        try
        {
            using var settings = Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
        }
        catch (Win32Exception exception)
        {
            _log.Write($"Could not open {uri}.", exception);
        }
    }

    // Right button: "Ocultar até o próximo uso" (hide until the next use), "Configurações" (settings) and "Sair" (exit).
    private static ContextMenu BuildMenu(IndicatorViewModel viewModel)
    {
        var hide = new MenuItem
        {
            Header = Strings.IndicatorMenuHideUntilNextUse,
            Command = viewModel.HideUntilNextUseCommand,
        };

        var settings = new MenuItem { Header = Strings.IndicatorMenuSettings, Command = viewModel.SettingsCommand };

        var exit = new MenuItem { Header = Strings.IndicatorMenuExit, Command = viewModel.ExitCommand };

        var menu = new ContextMenu();
        InterfaceCulture.Apply(menu);
        menu.Items.Add(hide);
        menu.Items.Add(settings);
        menu.Items.Add(new Separator());
        menu.Items.Add(exit);
        return menu;
    }

    // The settings file is written only here, on drop, never while dragging (SettingsService saves it a moment later).
    private void SaveDroppedPosition()
    {
        if (!Win32Interop.TryGetWindowRect(_handle, out var window, out var error))
        {
            _log.Write($"Could not read where the floating icon was dropped (Win32 error {error}).");
            return;
        }

        var position = IconPlacement.Drop(window, Win32Interop.GetMonitors());
        if (position is null)
        {
            _log.Write("Floating icon dropped with no monitor found; position not saved.");
            return;
        }

        if (position != _settings.Current.Position)
        {
            _settings.Update(s => s with { Position = position });
            _log.Write($"Floating icon dropped on {position.Monitor} at ({position.X}, {position.Y}).");
        }

        ApplyPlacement();
    }

    // Threshold of Windows (SystemParameters.MinimumHorizontalDragDistance, in DIPs) in pixels of the current monitor.
    private int DragThreshold()
    {
        var dips = Math.Max(SystemParameters.MinimumHorizontalDragDistance, SystemParameters.MinimumVerticalDragDistance);
        return (int)Math.Ceiling(dips * VisualTreeHelper.GetDpi(this).DpiScaleX);
    }

    private void RefreshTopmost()
    {
        if (_isClosed || !IsVisible)
        {
            return;
        }

        if (!Win32Interop.TryBringToTopmost(_handle, out var error))
        {
            _log.Write($"Could not bring the floating icon back on top (Win32 error {error}).");
        }
    }

    // The width changes between the circle and the pill, and the size changes with the DPI: the center stays.
    private void OnSizeChanged(object? sender, SizeChangedEventArgs e) => QueuePlacement();

    // WPF has already applied the rectangle suggested by Windows; the saved center is applied again.
    private void OnDpiChanged(object? sender, DpiChangedEventArgs e) => QueuePlacement();

    // Several changes in a row (size, DPI, display) are placed once, after WPF finishes its own work on the window.
    private void QueuePlacement()
    {
        if (_isPlacementQueued || _isClosed)
        {
            return;
        }

        _isPlacementQueued = true;
        Dispatcher.BeginInvoke(() =>
        {
            _isPlacementQueued = false;
            ApplyPlacement();
        });
    }

    /// <summary>
    /// Moves the window to the saved position (or to the default one) with its current size. Nothing moves while the
    /// icon is dragged: the cursor leads it until the drop.
    /// </summary>
    private void ApplyPlacement()
    {
        if (_isClosed || _drag is { IsPressed: true })
        {
            return;
        }

        if (!Win32Interop.TryGetWindowRect(_handle, out var window, out var error))
        {
            _log.Write($"Could not read the floating icon size (Win32 error {error}).");
            return;
        }

        var saved = _settings.Current.Position;
        if (IconPlacement.Locate(saved, Win32Interop.GetMonitors(), window.Size) is not { } location)
        {
            _log.Write("No monitor found to place the floating icon.");
            return;
        }

        LogPlacementKind(saved, location.IsDefault);
        if (location.Rect == window)
        {
            return;
        }

        var topLeft = new PixelPoint(location.Rect.Left, location.Rect.Top);
        if (!Win32Interop.TryMoveWindow(_handle, topLeft, out error))
        {
            _log.Write($"Could not place the floating icon (Win32 error {error}).");
        }
    }

    // Logs only when the choice between the saved and the default position changes, not on every placement.
    private void LogPlacementKind(IconPosition? saved, bool isDefault)
    {
        if (_lastPlacementWasDefault == isDefault)
        {
            return;
        }

        _lastPlacementWasDefault = isDefault;
        if (!isDefault)
        {
            _log.Write($"Floating icon placed at the saved position ({saved!.Monitor}, {saved.X}, {saved.Y}).");
        }
        else if (saved is null)
        {
            _log.Write("Floating icon placed at the default position.");
        }
        else
        {
            _log.Write($"Saved floating icon position ({saved.Monitor}, {saved.X}, {saved.Y}) is off screen; using the default position.");
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _isClosed = true;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel.PulseRequested -= OnPulseRequested;
        SystemParameters.StaticPropertyChanged -= OnSystemParameterChanged;
        _clicks.Clicked -= OnClicked;
        _clicks.DoubleClicked -= OnDoubleClicked;
        _clicks.Dispose();
        ContextMenu.Opened -= OnContextMenuOpened;
        _hoverOpen.Dispose();
        _pointerCheck.Dispose();
        _panel.Close();
        CancelDrag();
        _pulse.Stop(this);
        _continuousPulse.Stop(this);
        _topmostRefresh.Dispose();
    }
}
