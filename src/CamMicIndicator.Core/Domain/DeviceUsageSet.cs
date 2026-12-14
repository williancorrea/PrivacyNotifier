namespace CamMicIndicator.Core.Domain;

/// <summary>
/// Compares lists of usages the way the providers must, to raise <see cref="IDeviceUsageProvider.UsageChanged"/> only
/// when something really changed.
/// </summary>
public static class DeviceUsageSet
{
    /// <summary>
    /// True when both lists hold the same usages, in any order and ignoring duplicates. A usage is identified by kind,
    /// app, process and source; <see cref="DeviceUsage.DisplayName"/> and <see cref="DeviceUsage.SinceUtc"/> are not
    /// part of the identity.
    /// </summary>
    public static bool AreEquivalent(IEnumerable<DeviceUsage> first, IEnumerable<DeviceUsage> second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        return first.Select(KeyOf).ToHashSet().SetEquals(second.Select(KeyOf));
    }

    private static (DeviceKind Kind, string AppId, int? ProcessId, string Source) KeyOf(DeviceUsage usage) =>
        (usage.Kind, usage.AppId, usage.ProcessId, usage.Source);
}
