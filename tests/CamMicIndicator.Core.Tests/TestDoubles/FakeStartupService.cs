using CamMicIndicator.Core.Startup;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Startup service with a settable state; Enable and Disable are recorded and move the state.</summary>
internal sealed class FakeStartupService(StartupState state) : IStartupService
{
    public StartupState State { get; set; } = state;

    public int EnableCalls { get; private set; }

    public int DisableCalls { get; private set; }

    public bool IsRegistered() => State != StartupState.Disabled;

    public bool IsDisabledByWindows() => State == StartupState.DisabledByWindows;

    public StartupState GetEffectiveState() => State;

    public bool Enable()
    {
        EnableCalls++;
        State = StartupState.Enabled;
        return true;
    }

    public bool Disable()
    {
        DisableCalls++;
        State = StartupState.Disabled;
        return true;
    }

    public void Reconcile(bool preferenceEnabled)
    {
    }
}
