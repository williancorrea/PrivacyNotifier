namespace CamMicIndicator.Core.Termination;

/// <summary>Asks the user before an app is forced to close (implemented in the App with a dialog; ATV-36).</summary>
public interface IAppTerminationConfirmation
{
    /// <summary>
    /// True when the user goes ahead. The question names the app and its processes and warns that unsaved data is lost;
    /// for a browser (<paramref name="isBrowser"/>), that every tab and window may close.
    /// </summary>
    bool ConfirmTerminate(string displayName, IReadOnlyList<int> processIds, bool isBrowser);
}
