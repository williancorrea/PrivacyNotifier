using CamMicIndicator.Core.Diagnostics;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Debug log that throws on messages containing a marker while <see cref="ThrowEnabled"/> is set.</summary>
internal sealed class ThrowingDebugLog(string marker) : IDebugLog
{
    public bool ThrowEnabled { get; set; } = true;

    public List<string> Messages { get; } = [];

    public bool IsEnabled => true;

    public void Write(string message)
    {
        Messages.Add(message);
        if (ThrowEnabled && message.Contains(marker, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Simulated log failure.");
        }
    }

    public void Write(string message, Exception exception) => Write(message);
}
