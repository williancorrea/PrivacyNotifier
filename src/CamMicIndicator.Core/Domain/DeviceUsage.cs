namespace CamMicIndicator.Core.Domain;

/// <summary>
/// One app using one device (analysis, section 4.6).
/// </summary>
/// <param name="Kind">Device in use.</param>
/// <param name="AppId">
/// Normalized app identity (see <see cref="AppIds"/>): the key used to remove duplicates and to match the ignore list.
/// Helper processes of the same app (e.g. Chrome) have different PIDs but the same <c>AppId</c>.
/// </param>
/// <param name="DisplayName">Name shown to the user; resolved by the AppInfoResolver (ATV-08).</param>
/// <param name="SinceUtc">When the provider first saw this usage, in UTC. Kept while the usage lasts.</param>
/// <param name="Source">Detection source, for the debug log (e.g. <c>"MediaFoundation"</c>, <c>"WASAPI"</c>).</param>
/// <param name="ProcessId">
/// Process using the device. Always set by the camera and microphone providers; optional for future sources without a PID.
/// </param>
/// <param name="PackageFamilyName">
/// Package family name when the process is a packaged app (e.g. <c>Microsoft.WindowsCamera_8wekyb3d8bbwe</c>), for the
/// AppInfoResolver (ATV-08); null for other processes. Not part of the usage identity (see <see cref="DeviceUsageSet"/>).
/// </param>
/// <param name="IsIgnored">
/// The app is in the ignore list (RF12, ATV-21): set by the aggregator, never by the providers. An ignored usage raises
/// no toast but is still shown by the floating icon, the panel and the tray. Not part of the usage identity.
/// </param>
public sealed record DeviceUsage(
    DeviceKind Kind,
    string AppId,
    string DisplayName,
    DateTime SinceUtc,
    string Source,
    int? ProcessId,
    string? PackageFamilyName = null,
    bool IsIgnored = false);
