namespace CamMicIndicator.Core.Overlay;

/// <summary>An app of the panel that the user asked to force close (ATV-36).</summary>
public sealed class TerminateAppRequestedEventArgs(string appId, string displayName) : EventArgs
{
    public string AppId { get; } = appId ?? throw new ArgumentNullException(nameof(appId));

    public string DisplayName { get; } = displayName ?? throw new ArgumentNullException(nameof(displayName));
}
