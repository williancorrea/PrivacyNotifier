using System.Runtime.CompilerServices;
using System.Windows.Input;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CamMicIndicator.Core.History;

/// <summary>
/// The "Histórico" (history) window (ATV-31): the recorded usages, newest first, filtered by local day, device and app,
/// and "Apagar histórico" (delete history). The window only binds to it.
/// </summary>
/// <remarks>
/// Not thread-safe: every member must be called on the UI thread. The window calls <see cref="Refresh"/> when it is
/// shown and when the store changes. Records older than the retention are hidden even before the recorder removes them.
/// </remarks>
public sealed class HistoryViewModel : ObservableObject, IDisposable
{
    private static readonly StringComparer AppIdComparer = StringComparer.OrdinalIgnoreCase;

    private readonly IUsageHistoryStore _store;
    private readonly ISettingsService _settings;
    private readonly IHistoryTexts _texts;
    private readonly IHistoryDeleteConfirmation _confirmation;
    private readonly TimeProvider _time;
    private readonly IDebugLog _log;
    private readonly RelayCommand _deleteAllCommand;
    private readonly HistoryDayOption _allDays;
    private readonly HistoryAppOption _allApps;
    private List<LocalRecord> _records = [];
    private IReadOnlyList<HistoryDayOption> _days = [];
    private IReadOnlyList<HistoryAppOption> _apps = [];
    private IReadOnlyList<HistoryRow> _rows = [];
    private HistoryDayOption _selectedDay;
    private HistoryDeviceOption _selectedDevice;
    private HistoryAppOption _selectedApp;
    private bool _disposed;

    /// <param name="store">Where the history is kept.</param>
    /// <param name="settings">The option (shown as a note when off) and the retention.</param>
    /// <param name="texts">Texts of the window.</param>
    /// <param name="confirmation">Asks before "Apagar histórico" (delete history).</param>
    /// <param name="time">Clock and local time zone of the days.</param>
    /// <param name="log">Debug log.</param>
    public HistoryViewModel(
        IUsageHistoryStore store,
        ISettingsService settings,
        IHistoryTexts texts,
        IHistoryDeleteConfirmation confirmation,
        TimeProvider time,
        IDebugLog log)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(confirmation);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);

        _store = store;
        _settings = settings;
        _texts = texts;
        _confirmation = confirmation;
        _time = time;
        _log = log;
        Devices =
        [
            new HistoryDeviceOption(null, texts.AllDevices),
            new HistoryDeviceOption(DeviceKind.Camera, texts.Device(DeviceKind.Camera)),
            new HistoryDeviceOption(DeviceKind.Microphone, texts.Device(DeviceKind.Microphone)),
        ];
        _allDays = new HistoryDayOption(null, texts.AllDays);
        _allApps = new HistoryAppOption(null, texts.AllApps);
        _selectedDay = _allDays;
        _selectedDevice = Devices[0];
        _selectedApp = _allApps;
        _deleteAllCommand = new RelayCommand(DeleteAll, () => _records.Count > 0);
        _settings.SettingsChanged += OnSettingsChanged;
        Refresh();
    }

    /// <summary>The option is on; when off, the window says that nothing new is recorded.</summary>
    public bool IsHistoryEnabled => _settings.Current.HistoryEnabled;

    /// <summary>"Every day", then each local day with a usage, newest first.</summary>
    public IReadOnlyList<HistoryDayOption> Days
    {
        get => _days;
        private set => SetProperty(ref _days, value);
    }

    public IReadOnlyList<HistoryDeviceOption> Devices { get; }

    /// <summary>"Every app", then each recorded app by name.</summary>
    public IReadOnlyList<HistoryAppOption> Apps
    {
        get => _apps;
        private set => SetProperty(ref _apps, value);
    }

    public HistoryDayOption SelectedDay
    {
        get => _selectedDay;
        set => SetFilter(ref _selectedDay, value);
    }

    public HistoryDeviceOption SelectedDevice
    {
        get => _selectedDevice;
        set => SetFilter(ref _selectedDevice, value);
    }

    public HistoryAppOption SelectedApp
    {
        get => _selectedApp;
        set => SetFilter(ref _selectedApp, value);
    }

    /// <summary>The usages that pass the filters, newest first.</summary>
    public IReadOnlyList<HistoryRow> Rows
    {
        get => _rows;
        private set
        {
            if (SetProperty(ref _rows, value))
            {
                OnPropertyChanged(nameof(HasRows));
            }
        }
    }

    public bool HasRows => _rows.Count > 0;

    /// <summary>"Apagar histórico" (delete history): asks, then deletes every record.</summary>
    public ICommand DeleteAllCommand => _deleteAllCommand;

    /// <summary>Reads the store again, keeping the chosen filters when they still exist.</summary>
    public void Refresh()
    {
        var zone = _time.LocalTimeZone;
        var cutoff = HistoryRetention.CutoffUtc(_time.GetUtcNow().UtcDateTime, _settings.Current.HistoryRetentionDays);
        _records = _store.ReadAll()
            .Where(r => r.EndUtc >= cutoff)
            .Select(r => new LocalRecord(r, ToLocal(r.StartUtc, zone), ToLocal(r.EndUtc, zone)))
            .OrderByDescending(r => r.Record.StartUtc)
            .ToList();
        var today = DateOnly.FromDateTime(ToLocal(_time.GetUtcNow().UtcDateTime, zone));

        Days = [_allDays, .. _records
            .Select(r => r.Day)
            .Distinct()
            .Select(d => new HistoryDayOption(d, d == today ? _texts.Today : _texts.Day(d)))];
        // The records are newest first, so the name of each app is its latest one.
        Apps = [_allApps, .. _records
            .GroupBy(r => r.Record.AppId, AppIdComparer)
            .Select(g => new HistoryAppOption(g.Key, g.First().Record.DisplayName))
            .OrderBy(a => a.Text, StringComparer.CurrentCultureIgnoreCase)];

        // A choice that no longer exists (e.g. after a deletion) goes back to "every day" or "every app".
        _selectedDay = Days.FirstOrDefault(d => d.Day == _selectedDay.Day) ?? _allDays;
        _selectedApp = Apps.FirstOrDefault(a => AppIdComparer.Equals(a.AppId, _selectedApp.AppId)) ?? _allApps;
        OnPropertyChanged(nameof(SelectedDay));
        OnPropertyChanged(nameof(SelectedApp));
        ApplyFilters();
        _deleteAllCommand.NotifyCanExecuteChanged();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _settings.SettingsChanged -= OnSettingsChanged;
    }

    private static DateTime ToLocal(DateTime utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);

    // The name comes from the property setter: SetProperty would otherwise announce "SetFilter".
    private void SetFilter<T>(ref T field, T? value, [CallerMemberName] string? propertyName = null)
        where T : class
    {
        if (value is not null && SetProperty(ref field, value, propertyName))
        {
            ApplyFilters();
        }
    }

    private void ApplyFilters()
    {
        Rows = _records
            .Where(r => _selectedDay.Day is not { } day || r.Day == day)
            .Where(r => _selectedDevice.Kind is not { } kind || r.Record.Kind == kind)
            .Where(r => _selectedApp.AppId is not { } appId || AppIdComparer.Equals(r.Record.AppId, appId))
            .Select(ToRow)
            .ToList();
    }

    private HistoryRow ToRow(LocalRecord local)
    {
        var record = local.Record;
        var end = DateOnly.FromDateTime(local.End) == local.Day ? _texts.Time(local.End) : _texts.DateTime(local.End);
        var duration = record.EndUtc > record.StartUtc ? record.EndUtc - record.StartUtc : TimeSpan.Zero;
        return new HistoryRow(
            record.Kind,
            _texts.Device(record.Kind),
            record.DisplayName,
            record.AppId,
            _texts.DateTime(local.Start),
            end,
            _texts.Duration(duration));
    }

    private void DeleteAll()
    {
        if (!_confirmation.ConfirmDeleteAll())
        {
            return;
        }

        var deleted = _store.DeleteAll();
        _log.Write($"Delete history requested from the history window; deleted={deleted}.");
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
            Refresh();
        }
    }

    private sealed record LocalRecord(UsageRecord Record, DateTime Start, DateTime End)
    {
        public DateOnly Day { get; } = DateOnly.FromDateTime(Start);
    }
}
