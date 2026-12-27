using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core;
using CamMicIndicator.Core.History;

namespace CamMicIndicator.App;

/// <summary>
/// History window (ATV-31): only binds to <see cref="HistoryViewModel"/>. The app keeps a single instance of it and brings
/// it to the front when it is asked again (tray or settings window). It reads the history again when it is activated and
/// whenever the store changes (the recorder writes on the aggregator thread, so the change is marshaled here).
/// </summary>
/// <remarks>Every member must be called on the UI thread.</remarks>
[ExcludeFromCodeCoverage(Justification = "WPF window; the history logic is in HistoryViewModel.")]
public partial class HistoryWindow : Window
{
    private readonly HistoryViewModel _viewModel;
    private readonly IUsageHistoryStore _store;

    public HistoryWindow(HistoryViewModel viewModel, IUsageHistoryStore store)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(store);

        _viewModel = viewModel;
        _store = store;
        InitializeComponent();
        InterfaceCulture.Apply(this);
        Title = string.Format(CultureInfo.CurrentCulture, Strings.HistoryWindowTitle, AppConstants.ProductName);
        DataContext = viewModel;
        Activated += OnActivated;
        Closed += OnClosed;
        _store.Changed += OnStoreChanged;
    }

    /// <summary>Shows the window, restores it when minimized and brings it to the front with the focus.</summary>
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

    private void OnStoreChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(_viewModel.Refresh);

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnClosed(object? sender, EventArgs e)
    {
        Activated -= OnActivated;
        Closed -= OnClosed;
        _store.Changed -= OnStoreChanged;
    }
}
