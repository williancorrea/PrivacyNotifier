using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core;
using CamMicIndicator.Core.History;
using CamMicIndicator.Core.IgnoredApps;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.App;

/// <summary>
/// Settings window (ATV-19): only binds to <see cref="SettingsViewModel"/>, and its "Apps ignorados" (ignored apps) tab
/// to <see cref="IgnoredAppsViewModel"/> (ATV-21), and its "Histórico" (history) tab to <see cref="HistorySettingsViewModel"/>
/// (ATV-31). The app keeps a single instance of it and
/// brings it to the front when it is asked again (tray, floating icon or a second instance of the app).
/// </summary>
/// <remarks>Every member must be called on the UI thread.</remarks>
[ExcludeFromCodeCoverage(Justification = "WPF window; the settings logic is in SettingsViewModel, StartWithWindowsOption, IgnoredAppsViewModel and HistorySettingsViewModel.")]
public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;
    private readonly IgnoredAppsViewModel _ignoredApps;
    private readonly HistorySettingsViewModel _history;

    public SettingsWindow(SettingsViewModel viewModel, IgnoredAppsViewModel ignoredApps, HistorySettingsViewModel history)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(ignoredApps);
        ArgumentNullException.ThrowIfNull(history);

        _viewModel = viewModel;
        _ignoredApps = ignoredApps;
        _history = history;
        InitializeComponent();
        InterfaceCulture.Apply(this);
        Title = string.Format(CultureInfo.CurrentCulture, Strings.SettingsWindowTitle, AppConstants.ProductName);
        ProductNameText.Text = AppConstants.ProductName;
        // The limits come before the DataContext, so the bound value is never cut by the default range of a slider (0 to 10).
        IconSizeSlider.Minimum = AppSettings.MinIconSize;
        IconSizeSlider.Maximum = AppSettings.MaxIconSize;
        IconOpacitySlider.Minimum = AppSettings.MinIconOpacity;
        IconOpacitySlider.Maximum = AppSettings.MaxIconOpacity;
        DataContext = viewModel;
        IgnoredAppsTab.DataContext = ignoredApps;
        HistoryTab.DataContext = history;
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

    // The apps seen in this session and the stored history may have changed while the window was in the background.
    private void OnActivated(object? sender, EventArgs e)
    {
        _viewModel.Refresh();
        _ignoredApps.Refresh();
        _history.Refresh();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnClosed(object? sender, EventArgs e)
    {
        Activated -= OnActivated;
        Closed -= OnClosed;
    }
}
