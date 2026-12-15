using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Overlay;

/// <summary>The Windows privacy page opened by a double click on the floating icon (ATV-14; analysis, section 5.5).</summary>
public static class PrivacySettings
{
    /// <summary>Settings → Privacy → Camera.</summary>
    public const string CameraUri = "ms-settings:privacy-webcam";

    /// <summary>Settings → Privacy → Microphone.</summary>
    public const string MicrophoneUri = "ms-settings:privacy-microphone";

    /// <summary>The camera page when the camera is in use (alone or with the microphone), else the microphone page; null when nothing is in use.</summary>
    public static string? UriFor(UsageState state)
    {
        if (state.HasFlag(UsageState.Camera))
        {
            return CameraUri;
        }

        return state.HasFlag(UsageState.Microphone) ? MicrophoneUri : null;
    }
}
