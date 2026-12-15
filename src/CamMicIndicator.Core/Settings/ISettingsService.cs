namespace CamMicIndicator.Core.Settings;

/// <summary>Current user preferences, the way to change them and the notification of each change.</summary>
public interface ISettingsService
{
    /// <summary>Raised on the thread that called <see cref="Update"/>, after the new settings are current.</summary>
    event EventHandler<SettingsChangedEventArgs>? SettingsChanged;

    /// <summary>Current settings, always valid (values out of range already adjusted).</summary>
    AppSettings Current { get; }

    /// <summary>
    /// Applies a change, e.g. <c>Update(s =&gt; s with { IconSize = 48 })</c>. The result is validated, becomes
    /// <see cref="Current"/> at once, raises <see cref="SettingsChanged"/> and is saved a moment later, so a burst of
    /// changes writes the file only once. <paramref name="change"/> must not call back into the service.
    /// </summary>
    void Update(Func<AppSettings, AppSettings> change);

    /// <summary>Writes the pending changes now. Returns <see langword="false"/> when the file could not be written.</summary>
    bool Flush();
}
