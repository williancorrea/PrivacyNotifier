namespace CamMicIndicator.Core.IgnoredApps;

/// <summary>Asks the user before an ignore that goes further than one app (implemented in the App with a dialog).</summary>
public interface IIgnoreAppConfirmation
{
    /// <summary>
    /// The app is a browser: ignoring it silences every tab and site opened in it. True when the user goes ahead.
    /// </summary>
    bool ConfirmIgnoreBrowser(string displayName);
}
