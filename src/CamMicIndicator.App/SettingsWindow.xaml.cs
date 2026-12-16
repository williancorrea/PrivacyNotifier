using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.App;

/// <summary>
/// Settings window (ATV-19): only binds to <see cref="SettingsViewModel"/>. The app keeps a single instance of it and
/// brings it to the front when it is asked again (tray, floating icon or a second instance of the app).
/// </summary>
/// <remarks>Every member must be called on the UI thread.</remarks>
[ExcludeFromCodeCoverage(Justification = "WPF window; the settings logic is in SettingsViewModel and StartWithWindowsOption.")]
public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;

    public SettingsWindow(SettingsViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        InitializeComponent();
        Title = string.Format(CultureInfo.CurrentCulture, Strings.SettingsWindowTitle, AppConstants.ProductName);
        ProductNameText.Text = AppConstants.ProductName;
        // The limits come before the DataContext, so the bound value is never cut by the default range of a slider (0 to 10).
        IconSizeSlider.Minimum = AppSettings.MinIconSize;
        IconSizeSlider.Maximum = AppSettings.MaxIconSize;
        IconOpacitySlider.Minimum = AppSettings.MinIconOpacity;
        IconOpacitySlider.Maximum = AppSettings.MaxIconOpacity;
        DataContext = viewModel;
        // The user may change the startup in Task Manager while the window is open: it reads the registry again on return.
        Activated += OnActivated;
        Closed += OnClosed;
    }

    /// <summary>Shows the window, restores it when minimized and brings it to the front with the focus.</summary>
    /// <remarks>
    /// Windows only lets the foreground process give the focus away: a second instance calls
    /// <c>AllowSetForegroundWindow</c> before asking for this window. The topmost flip brings the window above the others
    /// even when Windows refuses the focus (the taskbar button then flashes).
    /// </remarks>
    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Show();
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    private void OnActivated(object? sender, EventArgs e) => _viewModel.Refresh();

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnClosed(object? sender, EventArgs e)
    {
        Activated -= OnActivated;
        Closed -= OnClosed;
    }
}
