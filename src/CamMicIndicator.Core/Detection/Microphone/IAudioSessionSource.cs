namespace CamMicIndicator.Core.Detection.Microphone;

/// <summary>State of an audio session (mirrors the WASAPI <c>AudioSessionState</c>).</summary>
public enum AudioSessionStatus
{
    /// <summary>The session exists, but none of its streams is running.</summary>
    Inactive,

    /// <summary>At least one stream of the session is running: the process is capturing audio.</summary>
    Active,

    /// <summary>The last stream of the session was released.</summary>
    Expired,
}

/// <summary>One audio capture session, as read from the system.</summary>
/// <param name="EndpointName">Friendly name of the microphone, for the debug log.</param>
/// <param name="ProcessId">Process that owns the session.</param>
/// <param name="State">Whether the session is capturing.</param>
/// <param name="IsSystemSounds">True for the "System Sounds" session, which is never a usage.</param>
public sealed record AudioSessionInfo(string EndpointName, int ProcessId, AudioSessionStatus State, bool IsSystemSounds);

/// <summary>
/// Source of audio capture sessions: WASAPI in the app, a fake in the tests. Every member is called on the
/// provider's worker thread (MTA), never concurrently.
/// </summary>
public interface IAudioSessionSource : IDisposable
{
    /// <summary>
    /// Starts listening to the system notifications (sessions created, session state changes, microphones added,
    /// removed, enabled or disabled). <paramref name="onChanged"/> is called on a system thread, possibly before this
    /// method returns, whenever the sessions may have changed; it must return quickly. Calling it again while started
    /// does nothing.
    /// </summary>
    /// <exception cref="Exception">The notifications could not be set up; everything acquired so far is released.</exception>
    void Start(Action onChanged);

    /// <summary>
    /// Reads the sessions of every active capture endpoint and keeps the notifications in step with them (new
    /// microphones and sessions start being watched, removed ones are released). A microphone or a session that cannot
    /// be read is logged and skipped.
    /// </summary>
    /// <exception cref="InvalidOperationException">Not started.</exception>
    /// <exception cref="Exception">The capture endpoints could not be listed.</exception>
    IReadOnlyList<AudioSessionInfo> ReadSessions();

    /// <summary>Stops listening and releases every COM object. Does nothing when not started.</summary>
    void Stop();
}
