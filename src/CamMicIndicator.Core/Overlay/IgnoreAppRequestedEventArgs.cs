namespace CamMicIndicator.Core.Overlay;

/// <summary>An app of the panel that the user asked not to be notified about (ATV-21).</summary>
public sealed class IgnoreAppRequestedEventArgs(string appId, string displayName) : EventArgs
{
    public string AppId { get; } = appId ?? throw new ArgumentNullException(nameof(appId));

    public string DisplayName { get; } = displayName ?? throw new ArgumentNullException(nameof(displayName));
}
