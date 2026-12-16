using CamMicIndicator.Core.IgnoredApps;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Browser confirmation with a configurable answer; records the names it was asked about.</summary>
internal sealed class FakeIgnoreAppConfirmation : IIgnoreAppConfirmation
{
    private readonly List<string> _asked = [];

    public bool Answer { get; set; } = true;

    public IReadOnlyList<string> Asked => _asked;

    public bool ConfirmIgnoreBrowser(string displayName)
    {
        _asked.Add(displayName);
        return Answer;
    }
}
