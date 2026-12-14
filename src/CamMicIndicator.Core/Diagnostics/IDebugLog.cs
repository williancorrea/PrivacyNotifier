namespace CamMicIndicator.Core.Diagnostics;

/// <summary>
/// Local debug log (analysis, section 9): off by default, never sent anywhere.
/// </summary>
public interface IDebugLog
{
    bool IsEnabled { get; }

    void Write(string message);

    void Write(string message, Exception exception);
}

/// <summary>Used when the debug log is off: writes nothing.</summary>
public sealed class NullDebugLog : IDebugLog
{
    public static NullDebugLog Instance { get; } = new();

    private NullDebugLog()
    {
    }

    public bool IsEnabled => false;

    public void Write(string message)
    {
    }

    public void Write(string message, Exception exception)
    {
    }
}
