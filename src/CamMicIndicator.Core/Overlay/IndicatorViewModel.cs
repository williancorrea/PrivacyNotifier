using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CamMicIndicator.Core.Overlay;

/// <summary>
/// What the floating icon shows (ATV-12; analysis, section 5.4): the device symbols, the app counter, the pause mark and
/// when to pulse. The window only binds to it, so the rules stay testable without WPF.
/// </summary>
/// <remarks>
/// Not thread-safe: every member must be called on the UI thread, because the bindings read the properties there. The
/// aggregator raises its events on a background thread, so the caller marshals them before <see cref="Apply"/>.
/// </remarks>
public sealed class IndicatorViewModel : ObservableObject
{
    private UsageState _state;
    private IReadOnlyList<DeviceUsage> _activeApps = [];
    private int _appCount;
    private bool _isPaused;

    /// <summary>
    /// Raised by <see cref="Apply"/> after the properties changed, when a usage started and the icon is shown: the
    /// window plays the short pulse (it skips it when the Windows animations are off).
    /// </summary>
    public event EventHandler? PulseRequested;

    /// <summary>Devices in use; <see cref="UsageState.Idle"/> hides the icon (<see cref="FloatingIconVisibility"/>).</summary>
    public UsageState State
    {
        get => _state;
        private set
        {
            if (SetProperty(ref _state, value))
            {
                OnPropertyChanged(nameof(ShowsCamera));
                OnPropertyChanged(nameof(ShowsMicrophone));
                OnPropertyChanged(nameof(IsVisible));
            }
        }
    }

    /// <summary>Active usages, one per app and device, oldest first (as the aggregator gives them).</summary>
    public IReadOnlyList<DeviceUsage> ActiveApps
    {
        get => _activeApps;
        private set => SetProperty(ref _activeApps, value);
    }

    /// <summary>Distinct apps in use: an app using the camera and the microphone counts once.</summary>
    public int AppCount
    {
        get => _appCount;
        private set
        {
            if (SetProperty(ref _appCount, value))
            {
                OnPropertyChanged(nameof(ShowsAppCount));
            }
        }
    }

    /// <summary>
    /// Notifications paused (set by the tray, ATV-15): the icon keeps showing the usages, with a small pause mark.
    /// </summary>
    public bool IsPaused
    {
        get => _isPaused;
        set => SetProperty(ref _isPaused, value);
    }

    /// <summary>The camera symbol is drawn (alone, red circle; with the microphone, red pill).</summary>
    public bool ShowsCamera => _state.HasFlag(UsageState.Camera);

    /// <summary>The microphone symbol is drawn (alone, orange circle; with the camera, red pill).</summary>
    public bool ShowsMicrophone => _state.HasFlag(UsageState.Microphone);

    /// <summary>The counter is drawn only when more than one app is in use.</summary>
    public bool ShowsAppCount => _appCount > 1;

    /// <summary>The icon is shown for the current state.</summary>
    public bool IsVisible => FloatingIconVisibility.ShouldShow(_state);

    /// <summary>
    /// Takes a transition of the aggregator. A pulse is requested whenever a usage started and the icon stays visible,
    /// including the initial event with usages already in progress, so a new app is noticed even if the icon was shown.
    /// </summary>
    public void Apply(UsageStateChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);

        ActiveApps = change.Active;
        AppCount = CountApps(change.Active);
        State = change.Current;

        if (change.Started.Count > 0 && IsVisible)
        {
            PulseRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private static int CountApps(IReadOnlyList<DeviceUsage> usages) =>
        usages.Select(u => u.AppId).Distinct(StringComparer.Ordinal).Count();
}
