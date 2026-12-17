using System.Windows.Input;
using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CamMicIndicator.Core.Tray;

/// <summary>Which tray icon is shown.</summary>
public enum TrayIconKind
{
    /// <summary>Nothing in use.</summary>
    Idle,

    /// <summary>Camera, microphone or both in use.</summary>
    Active,
}

/// <summary>
/// What the tray shows (ATV-15; RF09): the icon of the state, the tooltip with the apps in use, the "pause notifications"
/// check and the exit request. The tray host only binds to it, so the rules stay testable without WPF.
/// </summary>
/// <remarks>
/// <para>
/// Not thread-safe: every member must be called on the UI thread, because the bindings read the properties there. The
/// aggregator raises its events on a background thread, so the caller marshals them before <see cref="Apply"/>.
/// </para>
/// <para>
/// The pause lives only in memory: every start of the app (including the logon) begins with the notifications on, so the
/// user cannot forget them paused for good. It affects only the toasts (ATV-17), never the floating icon.
/// </para>
/// </remarks>
public sealed class TrayIconViewModel : ObservableObject
{
    private readonly ITrayTexts _texts;
    private IReadOnlyList<DeviceUsage> _active = [];
    private UsageState _state;
    private bool _isPaused;
    private string _toolTipText;
    private bool _isClickThrough;
    private bool _isHistoryEnabled;

    public TrayIconViewModel(ITrayTexts texts)
    {
        ArgumentNullException.ThrowIfNull(texts);

        _texts = texts;
        _toolTipText = BuildToolTip();
        ExitCommand = new RelayCommand(() => ExitRequested?.Invoke(this, EventArgs.Empty));
        SettingsCommand = new RelayCommand(() => SettingsRequested?.Invoke(this, EventArgs.Empty));
        HistoryCommand = new RelayCommand(() => HistoryRequested?.Invoke(this, EventArgs.Empty));
        DisableClickThroughCommand = new RelayCommand(
            () => DisableClickThroughRequested?.Invoke(this, EventArgs.Empty),
            () => _isClickThrough);
    }

    /// <summary>Raised by <see cref="ExitCommand"/> ("Sair" (Exit) in the menu): the app shuts down.</summary>
    public event EventHandler? ExitRequested;

    /// <summary>Raised by <see cref="SettingsCommand"/> ("Configurações" (Settings) in the menu): the settings window opens.</summary>
    public event EventHandler? SettingsRequested;

    /// <summary>Raised by <see cref="HistoryCommand"/> ("Histórico" (history) in the menu): the history window opens (ATV-31).</summary>
    public event EventHandler? HistoryRequested;

    /// <summary>
    /// Raised by <see cref="DisableClickThroughCommand"/> ("Desligar click-through" (turn click-through off) in the menu):
    /// the app turns <see cref="AppSettings.ClickThrough"/> off, so the floating icon gets clicks again (ATV-20).
    /// </summary>
    public event EventHandler? DisableClickThroughRequested;

    /// <summary>Devices in use, as the last transition of the aggregator gave them.</summary>
    public UsageState State
    {
        get => _state;
        private set
        {
            if (SetProperty(ref _state, value))
            {
                OnPropertyChanged(nameof(IconKind));
            }
        }
    }

    /// <summary>The icon for <see cref="State"/>.</summary>
    public TrayIconKind IconKind => _state == UsageState.Idle ? TrayIconKind.Idle : TrayIconKind.Active;

    /// <summary>Tooltip of the tray icon (<see cref="TrayToolTip"/>).</summary>
    public string ToolTipText
    {
        get => _toolTipText;
        private set => SetProperty(ref _toolTipText, value);
    }

    /// <summary>"Pausar notificações" (pause notifications), checked in the menu. Only in memory (see the remarks).</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (SetProperty(ref _isPaused, value))
            {
                ToolTipText = BuildToolTip();
            }
        }
    }

    /// <summary>
    /// Click-through of the floating icon is on: the menu shows "Desligar click-through" (turn click-through off), so the
    /// user always has a way back to an icon that gets clicks (ATV-20).
    /// </summary>
    public bool IsClickThrough
    {
        get => _isClickThrough;
        private set
        {
            if (SetProperty(ref _isClickThrough, value))
            {
                DisableClickThroughCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>The local history is on: the menu shows "Histórico" (history; ATV-31).</summary>
    public bool IsHistoryEnabled
    {
        get => _isHistoryEnabled;
        private set => SetProperty(ref _isHistoryEnabled, value);
    }

    /// <summary>"Histórico" (history): raises <see cref="HistoryRequested"/>.</summary>
    public ICommand HistoryCommand { get; }

    /// <summary>"Desligar click-through" (turn click-through off): raises <see cref="DisableClickThroughRequested"/>.</summary>
    public IRelayCommand DisableClickThroughCommand { get; }

    /// <summary>"Sair" (Exit): raises <see cref="ExitRequested"/>.</summary>
    public ICommand ExitCommand { get; }

    /// <summary>"Configurações" (Settings): raises <see cref="SettingsRequested"/> (ATV-19).</summary>
    public ICommand SettingsCommand { get; }

    /// <summary>Takes a transition of the aggregator: updates the icon and the tooltip.</summary>
    public void Apply(UsageStateChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);

        _active = change.Active;
        State = change.Current;
        ToolTipText = BuildToolTip();
    }

    /// <summary>Takes the settings the tray depends on (at startup and on every change of the settings).</summary>
    public void ApplySettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        IsClickThrough = settings.ClickThrough;
        IsHistoryEnabled = settings.HistoryEnabled;
    }

    private string BuildToolTip() => TrayToolTip.Build(_active, _isPaused, _texts);
}
