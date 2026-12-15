namespace CamMicIndicator.Core.Settings;

/// <summary>Settings before and after a change made through <see cref="ISettingsService.Update"/>.</summary>
public sealed class SettingsChangedEventArgs(AppSettings previous, AppSettings current) : EventArgs
{
    public AppSettings Previous { get; } = previous ?? throw new ArgumentNullException(nameof(previous));

    public AppSettings Current { get; } = current ?? throw new ArgumentNullException(nameof(current));
}
