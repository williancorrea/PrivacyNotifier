using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Settings service that applies each change in memory and counts the updates.</summary>
internal sealed class FakeSettingsService(AppSettings initial) : ISettingsService
{
    public event EventHandler<SettingsChangedEventArgs>? SettingsChanged;

    public AppSettings Current { get; private set; } = initial;

    public int UpdateCalls { get; private set; }

    public void Update(Func<AppSettings, AppSettings> change)
    {
        UpdateCalls++;
        var previous = Current;
        Current = change(previous);
        SettingsChanged?.Invoke(this, new SettingsChangedEventArgs(previous, Current));
    }

    public bool Flush() => true;
}
