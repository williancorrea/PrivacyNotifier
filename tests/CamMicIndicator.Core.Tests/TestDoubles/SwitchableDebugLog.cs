using CamMicIndicator.Core.Diagnostics;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Debug log that records every message written to it, whether it reports itself enabled or not.</summary>
internal sealed class SwitchableDebugLog(bool isEnabled) : IDebugLog
{
    private readonly Lock _sync = new();
    private readonly List<string> _messages = [];

    public bool IsEnabled { get; } = isEnabled;

    public IReadOnlyList<string> Messages
    {
        get
        {
            lock (_sync)
            {
                return [.. _messages];
            }
        }
    }

    public void Write(string message)
    {
        lock (_sync)
        {
            _messages.Add(message);
        }
    }

    public void Write(string message, Exception exception) => Write(message);
}
