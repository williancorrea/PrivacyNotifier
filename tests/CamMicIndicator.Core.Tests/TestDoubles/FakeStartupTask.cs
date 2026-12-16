using CamMicIndicator.Core.Startup;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Startup task with a settable state and results, counting every call.</summary>
internal sealed class FakeStartupTask : IStartupTask
{
    public StartupTaskStatus State { get; set; } = StartupTaskStatus.Disabled;

    /// <summary>The state returned by <see cref="RequestEnable"/>.</summary>
    public StartupTaskStatus RequestEnableResult { get; set; } = StartupTaskStatus.Enabled;

    /// <summary>When true, <see cref="RequestEnable"/> also stores its result as <see cref="State"/>.</summary>
    public bool RequestEnableChangesState { get; set; } = true;

    public bool DisableResult { get; set; } = true;

    /// <summary>When true, a successful <see cref="Disable"/> sets <see cref="State"/> to disabled.</summary>
    public bool DisableChangesState { get; set; } = true;

    public int GetStateCalls { get; private set; }

    public int RequestEnableCalls { get; private set; }

    public int DisableCalls { get; private set; }

    public StartupTaskStatus GetState()
    {
        GetStateCalls++;
        return State;
    }

    public StartupTaskStatus RequestEnable()
    {
        RequestEnableCalls++;
        if (RequestEnableChangesState)
        {
            State = RequestEnableResult;
        }

        return RequestEnableResult;
    }

    public bool Disable()
    {
        DisableCalls++;
        if (DisableResult && DisableChangesState)
        {
            State = StartupTaskStatus.Disabled;
        }

        return DisableResult;
    }
}
