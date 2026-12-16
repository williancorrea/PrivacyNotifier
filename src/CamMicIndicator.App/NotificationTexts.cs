using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Notifications;

namespace CamMicIndicator.App;

/// <summary><see cref="INotificationTexts"/> from the UI texts of <c>Strings.resx</c> (RNF09).</summary>
[ExcludeFromCodeCoverage(Justification = "Only formats the Strings.resx texts; the toast logic is in NotificationService.")]
internal sealed class NotificationTexts : INotificationTexts
{
    public string PrivacySettingsButton => Strings.ToastPrivacySettingsButton;

    public string Started(UsageState devices, string appName) => Format(
        devices switch
        {
            UsageState.Both => Strings.ToastBothStarted,
            UsageState.Camera => Strings.ToastCameraStarted,
            _ => Strings.ToastMicrophoneStarted,
        },
        appName);

    public string Stopped(UsageState devices, string appName) => Format(
        devices switch
        {
            UsageState.Both => Strings.ToastBothStopped,
            UsageState.Camera => Strings.ToastCameraStopped,
            _ => Strings.ToastMicrophoneStopped,
        },
        appName);

    private static string Format(string text, string appName) =>
        string.Format(CultureInfo.CurrentCulture, text, appName);
}
