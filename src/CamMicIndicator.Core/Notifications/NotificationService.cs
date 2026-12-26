using System.Security.Cryptography;
using System.Text;
using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Overlay;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.Notifications;

/// <summary>
/// Turns the transitions of the aggregator into toasts (ATV-17; RF08): "Câmera em uso: Teams" (camera in use) when an
/// app starts using a device and, with <see cref="AppSettings.NotifyOnStop"/>, "Câmera liberada: Teams" (camera
/// released) when it stops.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Only transitions of the aggregator raise toasts, never raw provider events (analysis, section 7.2).</item>
/// <item>Ignored apps (<see cref="DeviceUsage.IsIgnored"/>, RF12, ATV-21) raise no toast, neither "in use" nor
/// "released"; a toast still waiting for an app that has just been ignored is dropped. The floating icon keeps showing
/// them.</item>
/// <item>Grouping: the devices an app starts (or stops) within the group window (~500 ms) share one toast, e.g.
/// "Câmera e microfone em uso: Teams" (camera and microphone in use).</item>
/// <item>No spam: a device that the same app released less than the quiet period ago starts again without a toast,
/// and a "released" toast of the same app and device is not repeated within that period. An app that opens and closes
/// the microphone over and over gets one toast.</item>
/// <item>Logon: with <c>--autostart</c> the usages found by the first read began with the logon, so they raise no toast
/// (the floating icon shows them); opened by the user, the app announces the usages already in progress, because they
/// started after the logon. The first camera report can come right after the first read (Media Foundation answers with an
/// empty report before the real one), so the usages published within the settle time (~2 s) count as found by it. Only
/// later starts raise toasts.</item>
/// <item>"Pausar notificações" (pause notifications), <see cref="AppSettings.NotifyOnStart"/> and
/// <see cref="AppSettings.NotifyOnStop"/> are read when a toast is due; a toast not shown is dropped, never queued.</item>
/// <item>When an app stops using every device, its toast leaves the notification center (a "released" toast replaces
/// it); on <see cref="Dispose"/> every toast of the app leaves it.</item>
/// <item>"Não perturbe" (do not disturb) and the focus modes are left to Windows: the toasts are ordinary ones.</item>
/// </list>
/// <para>Thread-safe: <see cref="OnStateChanged"/> runs on the aggregator's thread and the group timer on a timer thread.</para>
/// </remarks>
public sealed class NotificationService : IDisposable
{
    /// <summary>How long the devices of one app are gathered into one toast.</summary>
    public static readonly TimeSpan DefaultGroupWindow = TimeSpan.FromMilliseconds(500);

    /// <summary>How long a device released by an app starts again without a new toast.</summary>
    public static readonly TimeSpan DefaultQuietPeriod = TimeSpan.FromSeconds(15);

    /// <summary>
    /// How long after the first read, with <c>--autostart</c>, a usage still counts as in progress at logon. Includes the
    /// start delay of the aggregator (~300 ms) and leaves room for a slow logon.
    /// </summary>
    public static readonly TimeSpan DefaultLogonSettleTime = TimeSpan.FromSeconds(2);

    private readonly ISettingsService _settings;
    private readonly IToastPresenter _presenter;
    private readonly INotificationTexts _texts;
    private readonly IDebugLog _log;
    private readonly TimeProvider _time;
    private readonly bool _notifyInitialUsages;
    private readonly TimeSpan _groupWindow;
    private readonly TimeSpan _quietPeriod;
    private readonly TimeSpan _logonSettleTime;
    private readonly Lock _sync = new();

    // Releases and "released" toasts of the quiet period, by app and device; older ones are pruned on every transition.
    private readonly Dictionary<(string AppId, DeviceKind Kind), DateTimeOffset> _lastStop = [];
    private readonly Dictionary<(string AppId, DeviceKind Kind), DateTimeOffset> _lastStopToast = [];
    private readonly Dictionary<string, PendingToast> _pendingStarts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PendingToast> _pendingStops = new(StringComparer.Ordinal);

    // Until when a start counts as in progress at logon; stays in the past when the initial usages are announced.
    private DateTimeOffset _logonSettledAt = DateTimeOffset.MinValue;
    private ITimer? _timer;
    private volatile bool _isPaused;
    private bool _disposed;

    /// <param name="settings">Source of <see cref="AppSettings.NotifyOnStart"/> and <see cref="AppSettings.NotifyOnStop"/>.</param>
    /// <param name="presenter">Shows and removes the toasts.</param>
    /// <param name="texts">Texts of the toasts.</param>
    /// <param name="log">Debug log.</param>
    /// <param name="time">Clock and timer of the group window.</param>
    /// <param name="notifyInitialUsages">
    /// False when started with <c>--autostart</c>: the usages found by the first read raise no toast (see the remarks).
    /// </param>
    /// <param name="groupWindow">See <see cref="DefaultGroupWindow"/>.</param>
    /// <param name="quietPeriod">See <see cref="DefaultQuietPeriod"/>.</param>
    /// <param name="logonSettleTime">
    /// See <see cref="DefaultLogonSettleTime"/>; not used when <paramref name="notifyInitialUsages"/> is true.
    /// </param>
    public NotificationService(
        ISettingsService settings,
        IToastPresenter presenter,
        INotificationTexts texts,
        IDebugLog log,
        TimeProvider time,
        bool notifyInitialUsages,
        TimeSpan groupWindow,
        TimeSpan quietPeriod,
        TimeSpan logonSettleTime)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(presenter);
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentOutOfRangeException.ThrowIfLessThan(groupWindow, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(quietPeriod, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(logonSettleTime, TimeSpan.Zero);

        _settings = settings;
        _presenter = presenter;
        _texts = texts;
        _log = log;
        _time = time;
        _notifyInitialUsages = notifyInitialUsages;
        _groupWindow = groupWindow;
        _quietPeriod = quietPeriod;
        _logonSettleTime = logonSettleTime;
    }

    /// <summary>"Pausar notificações" (pause notifications) from the tray: no toast while true.</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set => _isPaused = value;
    }

    /// <summary>Takes a transition of the aggregator. Call it from the aggregator's thread; it does not block.</summary>
    public void OnStateChanged(UsageStateChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);

        var removals = new List<string>();
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            var now = _time.GetUtcNow();
            Prune(now);
            if (change.IsInitial && !_notifyInitialUsages)
            {
                _logonSettledAt = now + _logonSettleTime;
            }

            if ((change.IsInitial && !_notifyInitialUsages) || now < _logonSettledAt)
            {
                if (change.Started.Count > 0)
                {
                    _log.Write($"Notifications: {change.Started.Count} usage(s) in progress at logon, no toast.");
                }
            }
            else
            {
                foreach (var usage in change.Started)
                {
                    QueueStart(usage, now);
                }
            }

            foreach (var usage in change.Stopped)
            {
                HandleStop(usage, change.Active, now, removals);
            }

            DropIgnored(change.Active);
            ScheduleTimer(now);
        }

        foreach (var tag in removals)
        {
            _presenter.Remove(tag);
        }
    }

    /// <summary>Drops the toasts still waiting and removes every toast of the app from the notification center.</summary>
    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _timer?.Dispose();
            _timer = null;
            _pendingStarts.Clear();
            _pendingStops.Clear();
        }

        _presenter.RemoveAll();
    }

    /// <summary>
    /// Tag of the toasts of an app: a short hash of its <see cref="DeviceUsage.AppId"/> (a full path can be longer than
    /// the 64 characters Windows accepts), the same in every run of the app.
    /// </summary>
    internal static string TagFor(string appId) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(appId)).AsSpan(0, 8));

    private void QueueStart(DeviceUsage usage, DateTimeOffset now)
    {
        if (usage.IsIgnored)
        {
            _log.Write($"Notifications: {usage.Kind} of '{usage.DisplayName}' started; app ignored, no toast.");
            return;
        }

        // Prune already dropped the releases older than the quiet period.
        if (_lastStop.ContainsKey((usage.AppId, usage.Kind)))
        {
            // The device came back right after it was released: no new toast, and the "released" toast still waiting
            // would be wrong now.
            RemoveDevice(_pendingStops, usage);
            _log.Write($"Notifications: {usage.Kind} of '{usage.DisplayName}' started again within the quiet period, no toast.");
            return;
        }

        AddDevice(_pendingStarts, usage, now);
    }

    private void HandleStop(DeviceUsage usage, IReadOnlyList<DeviceUsage> active, DateTimeOffset now, List<string> removals)
    {
        var key = (usage.AppId, usage.Kind);
        _lastStop[key] = now;
        RemoveDevice(_pendingStarts, usage);

        if (!active.Any(u => string.Equals(u.AppId, usage.AppId, StringComparison.Ordinal)))
        {
            // The app released every device: its "in use" toast is out of date.
            removals.Add(TagFor(usage.AppId));
        }

        if (!_settings.Current.NotifyOnStop)
        {
            return;
        }

        if (usage.IsIgnored)
        {
            _log.Write($"Notifications: {usage.Kind} of '{usage.DisplayName}' released; app ignored, no toast.");
            return;
        }

        if (_lastStopToast.ContainsKey(key))
        {
            _log.Write($"Notifications: {usage.Kind} of '{usage.DisplayName}' released again within the quiet period, no toast.");
            return;
        }

        AddDevice(_pendingStops, usage, now);
    }

    // An app ignored while its "in use" toast waits for the group window: the toast is no longer wanted.
    private void DropIgnored(IReadOnlyList<DeviceUsage> active)
    {
        foreach (var usage in active.Where(u => u.IsIgnored))
        {
            RemoveDevice(_pendingStarts, usage);
        }
    }

    private void AddDevice(Dictionary<string, PendingToast> pending, DeviceUsage usage, DateTimeOffset now)
    {
        if (!pending.TryGetValue(usage.AppId, out var toast))
        {
            toast = new PendingToast(usage.DisplayName, usage.PackageFamilyName, now + _groupWindow);
            pending.Add(usage.AppId, toast);
        }

        toast.Devices |= usage.Kind.ToUsageState();
    }

    private static void RemoveDevice(Dictionary<string, PendingToast> pending, DeviceUsage usage)
    {
        if (!pending.TryGetValue(usage.AppId, out var toast))
        {
            return;
        }

        toast.Devices &= ~usage.Kind.ToUsageState();
        if (toast.Devices == UsageState.Idle)
        {
            pending.Remove(usage.AppId);
        }
    }

    // Forgets releases older than the quiet period, so the dictionaries do not grow with every app ever seen.
    private void Prune(DateTimeOffset now)
    {
        PruneOlderThanQuietPeriod(_lastStop, now);
        PruneOlderThanQuietPeriod(_lastStopToast, now);
    }

    private void PruneOlderThanQuietPeriod(Dictionary<(string AppId, DeviceKind Kind), DateTimeOffset> times, DateTimeOffset now)
    {
        foreach (var (key, at) in times.ToList())
        {
            if (now - at >= _quietPeriod)
            {
                times.Remove(key);
            }
        }
    }

    private void ScheduleTimer(DateTimeOffset now)
    {
        var next = _pendingStarts.Values.Concat(_pendingStops.Values).Select(t => (DateTimeOffset?)t.Due).Min();
        if (next is null)
        {
            _timer?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            return;
        }

        var dueTime = next.Value - now;
        if (dueTime < TimeSpan.Zero)
        {
            dueTime = TimeSpan.Zero;
        }

        if (_timer is null)
        {
            _timer = _time.CreateTimer(OnTimer, null, dueTime, Timeout.InfiniteTimeSpan);
        }
        else
        {
            _timer.Change(dueTime, Timeout.InfiniteTimeSpan);
        }
    }

    private void OnTimer(object? state)
    {
        try
        {
            ShowDueToasts();
        }
        catch (Exception exception)
        {
            // A timer thread must never throw: the process would end.
            _log.Write("Notifications: showing the due toasts failed.", exception);
        }
    }

    private void ShowDueToasts()
    {
        var toasts = new List<ToastMessage>();
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            var now = _time.GetUtcNow();
            var settings = _settings.Current;
            foreach (var (appId, toast) in TakeDue(_pendingStarts, now))
            {
                if (CanShow(settings.NotifyOnStart, "start", toast))
                {
                    toasts.Add(StartedMessage(appId, toast));
                }
            }

            foreach (var (appId, toast) in TakeDue(_pendingStops, now))
            {
                if (CanShow(settings.NotifyOnStop, "stop", toast))
                {
                    RememberStopToast(appId, toast.Devices, now);
                    toasts.Add(StoppedMessage(appId, toast));
                }
            }

            ScheduleTimer(now);
        }

        foreach (var toast in toasts)
        {
            _presenter.Show(toast);
        }
    }

    private static List<KeyValuePair<string, PendingToast>> TakeDue(Dictionary<string, PendingToast> pending, DateTimeOffset now)
    {
        var due = pending.Where(p => p.Value.Due <= now).ToList();
        foreach (var (appId, _) in due)
        {
            pending.Remove(appId);
        }

        return due;
    }

    private bool CanShow(bool isEnabled, string kind, PendingToast toast)
    {
        if (!isEnabled)
        {
            _log.Write($"Notifications: {kind} toast of '{toast.DisplayName}' ({toast.Devices}) off in the settings.");
            return false;
        }

        if (_isPaused)
        {
            _log.Write($"Notifications: {kind} toast of '{toast.DisplayName}' ({toast.Devices}) dropped, notifications paused.");
            return false;
        }

        _log.Write($"Notifications: {kind} toast of '{toast.DisplayName}' ({toast.Devices}).");
        return true;
    }

    private void RememberStopToast(string appId, UsageState devices, DateTimeOffset now)
    {
        foreach (var kind in Enum.GetValues<DeviceKind>())
        {
            if (devices.HasFlag(kind.ToUsageState()))
            {
                _lastStopToast[(appId, kind)] = now;
            }
        }
    }

    // Both carry the app, so the presenter shows its icon (ATV-23).
    private ToastMessage StartedMessage(string appId, PendingToast toast) => new(
        TagFor(appId),
        _texts.Started(toast.Devices, toast.DisplayName),
        PrivacySettings.UriFor(toast.Devices)!,
        _texts.PrivacySettingsButton,
        appId,
        toast.PackageFamilyName);

    private ToastMessage StoppedMessage(string appId, PendingToast toast) => new(
        TagFor(appId),
        _texts.Stopped(toast.Devices, toast.DisplayName),
        PrivacySettings.UriFor(toast.Devices)!,
        ButtonText: null,
        appId,
        toast.PackageFamilyName);

    /// <summary>Devices of one app waiting for the end of the group window.</summary>
    private sealed class PendingToast(string displayName, string? packageFamilyName, DateTimeOffset due)
    {
        public string DisplayName { get; } = displayName;

        public string? PackageFamilyName { get; } = packageFamilyName;

        public DateTimeOffset Due { get; } = due;

        public UsageState Devices { get; set; }
    }
}
