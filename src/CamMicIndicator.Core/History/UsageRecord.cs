using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.History;

/// <summary>
/// One finished usage in the optional local history (ATV-31): which app used which device, from when to when. Only
/// metadata, never audio, video or screen content.
/// </summary>
/// <param name="Kind">Device that was used.</param>
/// <param name="AppId">Normalized app identity (see <see cref="AppIds"/>), used by the app filter.</param>
/// <param name="DisplayName">Name shown to the user when the usage ended.</param>
/// <param name="StartUtc">When the usage started, in UTC.</param>
/// <param name="EndUtc">When the usage ended (or the app closed while it was going on), in UTC.</param>
public sealed record UsageRecord(
    DeviceKind Kind,
    string AppId,
    string DisplayName,
    DateTime StartUtc,
    DateTime EndUtc);
