using CamMicIndicator.Core.Detection.Microphone;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Audio session source driven by the test; it never touches WASAPI.</summary>
internal sealed class FakeAudioSessionSource : IAudioSessionSource
{
    private Action? _onChanged;

    public IReadOnlyList<AudioSessionInfo> Sessions { get; set; } = [];

    public int StartCount { get; private set; }

    public int ReadCount { get; private set; }

    public int StopCount { get; private set; }

    public int DisposeCount { get; private set; }

    public Exception? ThrowOnStart { get; set; }

    public Exception? ThrowOnRead { get; set; }

    public Exception? ThrowOnStop { get; set; }

    /// <summary>Raises a notification inside <see cref="Start"/>, before it returns or throws.</summary>
    public bool NotifyDuringStart { get; set; }

    /// <summary>Runs at the beginning of every <see cref="ReadSessions"/> call.</summary>
    public Action? OnRead { get; set; }

    public void Start(Action onChanged)
    {
        StartCount++;
        _onChanged = onChanged;
        if (NotifyDuringStart)
        {
            onChanged();
        }

        if (ThrowOnStart is not null)
        {
            throw ThrowOnStart;
        }
    }

    public IReadOnlyList<AudioSessionInfo> ReadSessions()
    {
        ReadCount++;
        OnRead?.Invoke();
        if (ThrowOnRead is not null)
        {
            throw ThrowOnRead;
        }

        return Sessions;
    }

    public void Stop()
    {
        StopCount++;
        if (ThrowOnStop is not null)
        {
            throw ThrowOnStop;
        }
    }

    public void Dispose() => DisposeCount++;

    /// <summary>Raises a change notification through the last stored callback, even after <see cref="Stop"/>.</summary>
    public void Notify() =>
        (_onChanged ?? throw new InvalidOperationException("The source was never started.")).Invoke();
}
