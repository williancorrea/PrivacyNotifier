using CamMicIndicator.Core.IgnoredApps;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Executable picker that returns a configurable path (null means the user cancelled); counts the calls.</summary>
internal sealed class FakeExecutablePicker : IExecutablePicker
{
    public string? Path { get; set; }

    public int PickCount { get; private set; }

    public string? PickExecutable()
    {
        PickCount++;
        return Path;
    }
}
