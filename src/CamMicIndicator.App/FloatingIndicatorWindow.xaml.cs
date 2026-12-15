using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using CamMicIndicator.App.Interop;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Overlay;
using CamMicIndicator.Core.Threading;

namespace CamMicIndicator.App;

/// <summary>
/// Overlay window of the floating icon (ATV-11; analysis, sections 5.1 to 5.4). It never takes the focus: the extended
/// styles are applied before the first show and clicks answer <c>WM_MOUSEACTIVATE</c> with <c>MA_NOACTIVATE</c>.
/// While visible, the topmost position is refreshed every 5 s, because another topmost window can cover it. The look
/// follows the <see cref="IndicatorViewModel"/> (ATV-12), and the window shows or hides itself with its state.
/// </summary>
/// <remarks>Every member must be called on the UI thread.</remarks>
[ExcludeFromCodeCoverage(Justification = "WPF window and Win32 messages; the rules are in IndicatorViewModel, OverlayWindowStyles, FloatingIconVisibility and RecurringAction.")]
public partial class FloatingIndicatorWindow : Window
{
    private static readonly TimeSpan TopmostRefreshInterval = TimeSpan.FromSeconds(5);

    // Provisional distance from the top right corner of the work area, until the saved position (ATV-13).
    private const double ScreenMargin = 16;

    private readonly IDebugLog _log;
    private readonly IndicatorViewModel _viewModel;
    private readonly RecurringAction _topmostRefresh;
    private readonly Storyboard _pulse;
    private nint _handle;
    private bool _isClosed;

    public FloatingIndicatorWindow(IndicatorViewModel viewModel, IDebugLog log, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(time);

        _log = log;
        _viewModel = viewModel;
        InitializeComponent();
        Title = Strings.FloatingIconTitle;
        DataContext = viewModel;
        _pulse = (Storyboard)FindResource("PulseStoryboard");
        _topmostRefresh = new RecurringAction(
            () => Dispatcher.BeginInvoke(RefreshTopmost),
            TopmostRefreshInterval,
            time,
            log);

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.PulseRequested += OnPulseRequested;
        SourceInitialized += OnSourceInitialized;
        SizeChanged += OnSizeChanged;
        Closed += OnClosed;
        PlaceAtDefaultPosition();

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

        Show();
        RefreshTopmost();
        _topmostRefresh.Start();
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
        Hide();
        _log.Write("Floating icon hidden.");
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(IndicatorViewModel.IsVisible))
        {
            return;
        }

        if (_viewModel.IsVisible)
        {
            ShowPassive();
        }
        else
        {
            HidePassive();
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

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _handle = new WindowInteropHelper(this).Handle;
        if (!Win32Interop.TryApplyOverlayStyles(_handle, out var error))
        {
            _log.Write($"Could not apply the overlay styles to the floating icon (Win32 error {error}).");
        }

        HwndSource.FromHwnd(_handle)?.AddHook(WndProc);
    }

    private static nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg != OverlayWindowStyles.MouseActivateMessage)
        {
            return 0;
        }

        // The click still reaches the window (ATV-14), but the window under the focus keeps it.
        handled = true;
        return OverlayWindowStyles.MouseActivateNoActivate;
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

    // The width changes between the circle and the pill: keeps the right edge in place.
    private void OnSizeChanged(object? sender, SizeChangedEventArgs e) => PlaceAtDefaultPosition();

    private void PlaceAtDefaultPosition()
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - ActualWidth - ScreenMargin;
        Top = workArea.Top + ScreenMargin;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _isClosed = true;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel.PulseRequested -= OnPulseRequested;
        _pulse.Stop(this);
        _topmostRefresh.Dispose();
    }
}
