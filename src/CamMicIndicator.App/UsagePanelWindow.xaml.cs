using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using CamMicIndicator.App.Interop;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.App;

/// <summary>
/// App panel of the floating icon (ATV-14). It opens next to the icon (<see cref="PanelPlacement"/>), follows the list of
/// the <see cref="IndicatorViewModel"/> while open. It opens without the focus; once activated (<see cref="Pin"/> or a
/// click on it), it asks the view model to close it on <c>Esc</c> or when it loses the activation (a click elsewhere). It is placed again when its size changes, e.g. a new app or another DPI.
/// Each app shows its icon (<see cref="AppIconImage"/>, ATV-23), loaded by the resolver given to the constructor.
/// </summary>
/// <remarks>Every member must be called on the UI thread.</remarks>
[ExcludeFromCodeCoverage(Justification = "WPF window; the placement rule is in PanelPlacement and the open state in IndicatorViewModel.")]
public partial class UsagePanelWindow : Window
{
    private readonly IndicatorViewModel _viewModel;
    private readonly IDebugLog _log;
    private nint _handle;
    private nint _iconHandle;
    private bool _isClosed;

    /// <param name="viewModel">The apps in use and the open state of the panel.</param>
    /// <param name="icons">Loads the app icons; inherited by every <see cref="AppIconImage"/> of the panel.</param>
    /// <param name="log">Debug log.</param>
    public UsagePanelWindow(IndicatorViewModel viewModel, IAppIconResolver<BitmapSource> icons, IDebugLog log)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(log);

        _viewModel = viewModel;
        _log = log;
        InitializeComponent();
        InterfaceCulture.Apply(this);
        Title = Strings.IndicatorPanelTitle;
        PanelTitle.Text = Strings.IndicatorPanelTitle;
        DataContext = viewModel;
        AppIconImage.SetResolver(this, icons);

        Deactivated += OnDeactivated;
        KeyDown += OnKeyDown;
        SizeChanged += OnSizeChanged;
        Closed += OnClosed;
        _handle = new WindowInteropHelper(this).EnsureHandle();
    }

    /// <summary>Shows the panel next to the icon window without activating it: the pointer alone never takes the focus (RNF04).</summary>
    public void ShowNextTo(nint iconHandle)
    {
        if (_isClosed)
        {
            return;
        }

        _iconHandle = iconHandle;
        if (!IsVisible)
        {
            Show();
            UpdateLayout();
        }

        Place();
        _log.Write("App panel opened.");
    }

    /// <summary>
    /// Activates the open panel, so it stays when the pointer leaves, gets <c>Esc</c> and knows when the user clicks
    /// elsewhere. The user clicked the icon, so taking the focus is expected (RNF04).
    /// </summary>
    public void Pin()
    {
        if (_isClosed || !IsVisible)
        {
            return;
        }

        if (!Activate())
        {
            _log.Write("Could not activate the app panel; it closes when the pointer leaves it.");
        }
    }

    /// <summary>Where the panel is on the screen; false when it cannot be read.</summary>
    public bool TryGetRect(out PixelRect rect) => Win32Interop.TryGetWindowRect(_handle, out rect, out _);

    /// <summary>Hides the panel.</summary>
    public void HidePanel()
    {
        if (_isClosed || !IsVisible)
        {
            return;
        }

        Hide();
        _log.Write("App panel closed.");
    }

    private void Place()
    {
        if (_isClosed)
        {
            return;
        }

        if (!Win32Interop.TryGetWindowRect(_iconHandle, out var icon, out var error)
            || !Win32Interop.TryGetWindowRect(_handle, out var panel, out error))
        {
            _log.Write($"Could not read where to place the app panel (Win32 error {error}).");
            return;
        }

        var monitors = Win32Interop.GetMonitors();
        if (monitors.Count == 0)
        {
            _log.Write("No monitor found to place the app panel.");
            return;
        }

        var monitor = IconPlacement.FindMonitor(icon.Center, monitors);
        var placed = PanelPlacement.Place(icon, panel.Size, monitor.WorkArea, monitor.ToPixels(PanelPlacement.GapDips));
        if (placed != panel
            && !Win32Interop.TryMoveWindow(_handle, new(placed.Left, placed.Top), out error))
        {
            _log.Write($"Could not place the app panel (Win32 error {error}).");
        }
    }

    // A click outside the panel (on another window or the desktop) takes the activation away.
    private void OnDeactivated(object? sender, EventArgs e) => _viewModel.IsPanelOpen = false;

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _viewModel.IsPanelOpen = false;
        }
    }

    // The list grew or shrank, or the panel moved to a monitor with another DPI: it stays whole inside the work area.
    private void OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (IsVisible)
        {
            Dispatcher.BeginInvoke(Place);
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _isClosed = true;
        _handle = 0;
    }
}
