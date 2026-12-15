namespace CamMicIndicator.Core.Settings;

/// <summary>An app of the ignore list (RF12, ATV-21): its normalized app id and the name shown in the settings.</summary>
/// <param name="AppId">Normalized app id (see <c>AppIds</c>); compared without case.</param>
/// <param name="DisplayName">Name shown to the user.</param>
public sealed record IgnoredApp(string AppId, string DisplayName);
