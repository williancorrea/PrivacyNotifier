namespace CamMicIndicator.Core.Settings;

/// <summary>When the floating icon is shown (RF11). Written to the settings file by name.</summary>
public enum FloatingIconMode
{
    /// <summary>Only while the camera or the microphone is in use (default).</summary>
    OnlyWhenActive,

    /// <summary>Always visible; gray when nothing is in use.</summary>
    Always,
}
