using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.History;

/// <summary>
/// Writes the optional local history (ATV-31): while <see cref="AppSettings.HistoryEnabled"/> is on, each usage that ends
/// becomes one <see cref="UsageRecord"/>; with it off, nothing is written. The usages still going on when the app closes
/// are written with the closing time as their end. The retention removes old records at startup, when the option is
/// turned on, when the retention changes and at most once an hour while usages end; a history kept after the option was
/// turned off still loses its old records at startup, so it never stays forever.
/// </summary>
/// <remarks>
/// <para>
/// Thread-safe: <see cref="OnStateChanged"/> runs on the aggregator thread, the settings change on the UI thread.
/// </para>
/// <para>
/// The end of a usage is the time of the transition, about a second after the app really released the device (the stop
/// delay of the aggregator). Ignored apps (ATV-21) are recorded too: the ignore list only silences the toasts.
/// </para>
/// </remarks>
public sealed class UsageHistoryRecorder : IDisposable
{
    /// <summary>Least time between two retention passes triggered by ended usages.</summary>
    public static readonly TimeSpan RetentionInterval = TimeSpan.FromHours(1);

    private readonly ISettingsService _settings;
    private readonly IUsageHistoryStore _store;
    private readonly IDebugLog _log;
    private readonly TimeProvider _time;
    private readonly Lock _sync = new();
    private IReadOnlyList<DeviceUsage> _active = [];
    private DateTimeOffset _lastRetention;
    private bool _disposed;

    /// <param name="settings">The option and the retention.</param>
    /// <param name="store">Where the records go.</param>
    /// <param name="log">Debug log.</param>
    /// <param name="time">Clock of the start and end times.</param>
    public UsageHistoryRecorder(ISettingsService settings, IUsageHistoryStore store, IDebugLog log, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(time);

        _settings = settings;
        _store = store;
        _log = log;
        _time = time;
        _settings.SettingsChanged += OnSettingsChanged;
        if (_store.HasRecords)
        {
            ApplyRetention(_settings.Current);
        }
    }

    /// <summary>Takes a transition of the aggregator: records the usages that ended.</summary>
    public void OnStateChanged(UsageStateChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);

        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _active = change.Active;
            var settings = _settings.Current;
            if (!settings.HistoryEnabled || change.Stopped.Count == 0)
            {
                return;
            }

            var endUtc = _time.GetUtcNow().UtcDateTime;
            _store.Append(change.Stopped.Select(u => ToRecord(u, endUtc)).ToList());
            if (_time.GetUtcNow() - _lastRetention >= RetentionInterval)
            {
                ApplyRetention(settings);
            }
        }
    }

    /// <summary>Records the usages still going on (the app is closing) and stops following the settings.</summary>
    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _settings.SettingsChanged -= OnSettingsChanged;
            if (_settings.Current.HistoryEnabled && _active.Count > 0)
            {
                var endUtc = _time.GetUtcNow().UtcDateTime;
                _store.Append(_active.Select(u => ToRecord(u, endUtc)).ToList());
                _log.Write($"History: {_active.Count} usage(s) in progress recorded on exit.");
            }

            _active = [];
        }
    }

    private static UsageRecord ToRecord(DeviceUsage usage, DateTime endUtc) =>
        new(usage.Kind, usage.AppId, usage.DisplayName, usage.SinceUtc, endUtc);

    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e)
    {
        var enabledChanged = e.Previous.HistoryEnabled != e.Current.HistoryEnabled;
        if (enabledChanged)
        {
            _log.Write($"History enabled={e.Current.HistoryEnabled}.");
        }

        var turnedOn = enabledChanged && e.Current.HistoryEnabled;
        var retentionChanged = e.Previous.HistoryRetentionDays != e.Current.HistoryRetentionDays;
        if (turnedOn || retentionChanged)
        {
            lock (_sync)
            {
                if (!_disposed)
                {
                    ApplyRetention(e.Current);
                }
            }
        }
    }

    private void ApplyRetention(AppSettings settings)
    {
        var now = _time.GetUtcNow();
        _lastRetention = now;
        _store.RemoveEndedBefore(HistoryRetention.CutoffUtc(now.UtcDateTime, settings.HistoryRetentionDays));
    }
}
