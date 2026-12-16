using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Notifications;

/// <summary>
/// UI texts of the toasts (ATV-17). Core has no UI texts (RNF09): the App implements it with its <c>Strings.resx</c>.
/// </summary>
public interface INotificationTexts
{
    /// <summary>
    /// An app started using <paramref name="devices"/> (<see cref="UsageState.Camera"/>, <see cref="UsageState.Microphone"/>
    /// or <see cref="UsageState.Both"/>), e.g. <c>"Câmera em uso: Teams"</c> (camera in use) or
    /// <c>"Câmera e microfone em uso: Teams"</c> (camera and microphone in use).
    /// </summary>
    string Started(UsageState devices, string appName);

    /// <summary>An app stopped using <paramref name="devices"/>, e.g. <c>"Câmera liberada: Teams"</c> (camera released).</summary>
    string Stopped(UsageState devices, string appName);

    /// <summary>Button of the "started" toast, e.g. <c>"Configurações de privacidade"</c> (privacy settings).</summary>
    string PrivacySettingsButton { get; }
}
