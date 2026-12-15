namespace CamMicIndicator.Core.Tray;

/// <summary>
/// UI texts of the tray tooltip. Core has no UI texts (RNF09): the App implements it with its <c>Strings.resx</c>.
/// </summary>
public interface ITrayTexts
{
    /// <summary>Nothing in use, e.g. <c>"CamMic Indicator — nada em uso"</c> (nothing in use).</summary>
    string Idle { get; }

    /// <summary>Apps using the camera, e.g. <c>"Câmera: Teams"</c> (camera); <paramref name="apps"/> is already joined.</summary>
    string Camera(string apps);

    /// <summary>Apps using the microphone, e.g. <c>"Microfone: Teams, Discord"</c> (microphone).</summary>
    string Microphone(string apps);

    /// <summary>Extra line while the notifications are paused, e.g. <c>"Notificações pausadas"</c> (notifications paused).</summary>
    string Paused { get; }
}
