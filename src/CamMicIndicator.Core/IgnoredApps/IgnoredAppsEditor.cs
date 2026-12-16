using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.IgnoredApps;

/// <summary>Result of <see cref="IgnoredAppsEditor.Add"/>.</summary>
public enum IgnoreAppResult
{
    /// <summary>The app went into the list.</summary>
    Added,

    /// <summary>The app was already in the list; nothing changed.</summary>
    AlreadyIgnored,

    /// <summary>The app cannot be ignored (<see cref="IgnoredAppList.CanIgnore"/>); nothing changed.</summary>
    NotAllowed,

    /// <summary>The user did not confirm the ignore of a browser; nothing changed.</summary>
    Cancelled,
}

/// <summary>
/// Adds apps to and removes apps from the ignore list of the settings (RF12, ATV-21), from the panel of the floating icon
/// and from the settings window. The change is saved by the <see cref="ISettingsService"/>; the caller refreshes the
/// aggregator when <see cref="ISettingsService.SettingsChanged"/> shows a new list.
/// </summary>
/// <remarks>Call it on the UI thread: a browser asks for a confirmation dialog.</remarks>
public sealed class IgnoredAppsEditor
{
    private readonly ISettingsService _settings;
    private readonly IIgnoreAppConfirmation _confirmation;
    private readonly IDebugLog _log;

    public IgnoredAppsEditor(ISettingsService settings, IIgnoreAppConfirmation confirmation, IDebugLog log)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(confirmation);
        ArgumentNullException.ThrowIfNull(log);

        _settings = settings;
        _confirmation = confirmation;
        _log = log;
    }

    /// <summary>
    /// Adds the app, after a confirmation when it is a browser (it silences every tab and site). The name is shown in
    /// the settings window.
    /// </summary>
    public IgnoreAppResult Add(string appId, string displayName)
    {
        ArgumentNullException.ThrowIfNull(appId);
        ArgumentNullException.ThrowIfNull(displayName);

        if (!IgnoredAppList.CanIgnore(appId))
        {
            _log.Write($"Ignore list: '{appId}' cannot be ignored.");
            return IgnoreAppResult.NotAllowed;
        }

        if (IgnoredAppList.Contains(_settings.Current.IgnoredApps, appId))
        {
            return IgnoreAppResult.AlreadyIgnored;
        }

        if (IgnoredAppList.IsBrowser(appId) && !_confirmation.ConfirmIgnoreBrowser(displayName))
        {
            _log.Write($"Ignore list: ignoring the browser '{appId}' not confirmed.");
            return IgnoreAppResult.Cancelled;
        }

        var app = new IgnoredApp(appId.Trim(), string.IsNullOrWhiteSpace(displayName) ? appId.Trim() : displayName);
        _settings.Update(s => s with { IgnoredApps = [.. s.IgnoredApps, app] });
        _log.Write($"Ignore list: '{app.AppId}' added.");
        return IgnoreAppResult.Added;
    }

    /// <summary>Removes the app; false when it was not in the list.</summary>
    public bool Remove(string appId)
    {
        ArgumentNullException.ThrowIfNull(appId);

        if (!IgnoredAppList.Contains(_settings.Current.IgnoredApps, appId))
        {
            return false;
        }

        _settings.Update(s => s with
        {
            IgnoredApps = [.. s.IgnoredApps.Where(a => !IgnoredAppList.AppIdComparer.Equals(a.AppId, appId))],
        });
        _log.Write($"Ignore list: '{appId}' removed.");
        return true;
    }
}
