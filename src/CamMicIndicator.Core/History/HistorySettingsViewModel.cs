using System.Windows.Input;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CamMicIndicator.Core.History;

/// <summary>
/// The "Histórico" (history) section of the settings window (ATV-31): "Guardar histórico local" (keep a local history),
/// off by default, the retention, "Abrir histórico" (open history) and "Apagar histórico" (delete history). Turning the
/// option off asks whether the existing history is deleted too. The window only binds to it.
/// </summary>
/// <remarks>Not thread-safe: every member must be called on the UI thread.</remarks>
public sealed class HistorySettingsViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsService _settings;
    private readonly IUsageHistoryStore _store;
    private readonly IHistoryDeleteConfirmation _confirmation;
    private readonly IDebugLog _log;
    private readonly RelayCommand _deleteAllCommand;
    private bool _disposed;

    /// <param name="settings">The option and the retention.</param>
    /// <param name="store">Where the history is kept.</param>
    /// <param name="texts">Texts of the retention choices.</param>
    /// <param name="confirmation">Asks before a deletion.</param>
    /// <param name="log">Debug log.</param>
    public HistorySettingsViewModel(
        ISettingsService settings,
        IUsageHistoryStore store,
        IHistoryTexts texts,
        IHistoryDeleteConfirmation confirmation,
        IDebugLog log)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(confirmation);
        ArgumentNullException.ThrowIfNull(log);

        _settings = settings;
        _store = store;
        _confirmation = confirmation;
        _log = log;
        RetentionOptions = HistoryRetention.AllowedDays.Select(d => new HistoryRetentionOption(d, texts.Retention(d))).ToList();
        OpenHistoryCommand = new RelayCommand(() => OpenHistoryRequested?.Invoke(this, EventArgs.Empty));
        _deleteAllCommand = new RelayCommand(DeleteAll, () => _store.HasRecords);
        _settings.SettingsChanged += OnSettingsChanged;
    }

    /// <summary>Raised by <see cref="OpenHistoryCommand"/>: the app opens the history window.</summary>
    public event EventHandler? OpenHistoryRequested;

    /// <summary>"Guardar histórico local" (keep a local history).</summary>
    /// <remarks>Turning it off with a history stored asks whether it is deleted too; the answer "no" keeps it.</remarks>
    public bool IsHistoryEnabled
    {
        get => _settings.Current.HistoryEnabled;
        set
        {
            if (value == _settings.Current.HistoryEnabled)
            {
                return;
            }

            _settings.Update(s => s with { HistoryEnabled = value });
            if (!value && _store.HasRecords && _confirmation.ConfirmDeleteOnDisable())
            {
                var deleted = _store.DeleteAll();
                _log.Write($"History turned off and deleted={deleted}.");
            }
        }
    }

    public IReadOnlyList<HistoryRetentionOption> RetentionOptions { get; }

    public HistoryRetentionOption SelectedRetention
    {
        get => RetentionOptions.FirstOrDefault(o => o.Days == _settings.Current.HistoryRetentionDays)
            ?? RetentionOptions.First(o => o.Days == HistoryRetention.DefaultDays);
        set
        {
            if (value is not null && value.Days != _settings.Current.HistoryRetentionDays)
            {
                _settings.Update(s => s with { HistoryRetentionDays = value.Days });
            }
        }
    }

    /// <summary>"Abrir histórico" (open history): raises <see cref="OpenHistoryRequested"/>.</summary>
    public ICommand OpenHistoryCommand { get; }

    /// <summary>"Apagar histórico" (delete history): asks, then deletes every record. Disabled when nothing is stored.</summary>
    public ICommand DeleteAllCommand => _deleteAllCommand;

    /// <summary>
    /// Reads again whether something is stored. The store changes on other threads too (the recorder), so the window calls
    /// it when it is activated and the app marshals <see cref="IUsageHistoryStore.Changed"/> to it.
    /// </summary>
    public void Refresh() => _deleteAllCommand.NotifyCanExecuteChanged();

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _settings.SettingsChanged -= OnSettingsChanged;
    }

    private void DeleteAll()
    {
        if (!_confirmation.ConfirmDeleteAll())
        {
            return;
        }

        var deleted = _store.DeleteAll();
        _log.Write($"Delete history requested from the settings window; deleted={deleted}.");
        Refresh();
    }

    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e)
    {
        if (e.Previous.HistoryEnabled != e.Current.HistoryEnabled)
        {
            OnPropertyChanged(nameof(IsHistoryEnabled));
        }

        if (e.Previous.HistoryRetentionDays != e.Current.HistoryRetentionDays)
        {
            OnPropertyChanged(nameof(SelectedRetention));
        }
    }
}
