namespace CamMicIndicator.Core.Domain;

/// <summary>
/// What is in use right now (analysis, section 7.3). Flags, so camera and microphone can be in use at the same time and
/// a future sensor (e.g. location, ATV-33) adds one value instead of multiplying the states.
/// </summary>
[Flags]
public enum UsageState
{
    Idle = 0,
    Microphone = 1,
    Camera = 2,
    Both = Camera | Microphone,
}

/// <summary>Builds a <see cref="UsageState"/> from device usages.</summary>
public static class UsageStates
{
    /// <summary>The state flag that corresponds to one device kind.</summary>
    public static UsageState ToUsageState(this DeviceKind kind) => kind switch
    {
        DeviceKind.Camera => UsageState.Camera,
        DeviceKind.Microphone => UsageState.Microphone,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown device kind."),
    };

    /// <summary>Combines the kinds of all usages; <see cref="UsageState.Idle"/> when there is none.</summary>
    public static UsageState FromUsages(IEnumerable<DeviceUsage> usages)
    {
        ArgumentNullException.ThrowIfNull(usages);

        var state = UsageState.Idle;
        foreach (var usage in usages)
        {
            state |= usage.Kind.ToUsageState();
        }

        return state;
    }
}
