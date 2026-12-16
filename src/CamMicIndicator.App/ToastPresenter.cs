using System.Diagnostics.CodeAnalysis;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Notifications;
using Microsoft.Toolkit.Uwp.Notifications;

namespace CamMicIndicator.App;

/// <summary>
/// <see cref="IToastPresenter"/> with the Windows toasts of an unpackaged app (Microsoft.Toolkit.Uwp.Notifications).
/// The click and the button use protocol activation (the Windows privacy page), so the app itself is never activated by
/// a toast. Windows decides how to show them ("Não perturbe" (do not disturb), focus modes, notification settings).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin wrapper over the Windows toast API; the decisions are in NotificationService.")]
internal sealed class ToastPresenter(IDebugLog log) : IToastPresenter
{
    // Every toast of the app is in one group; the tag tells the apps apart.
    private const string Group = "usage";

    public void Show(ToastMessage message)
    {
        try
        {
            var launch = new Uri(message.LaunchUri);
            var builder = new ToastContentBuilder()
                .AddText(message.Text)
                .SetProtocolActivation(launch);
            if (message.ButtonText is not null)
            {
                builder.AddButton(new ToastButton().SetContent(message.ButtonText).SetProtocolActivation(launch));
            }

            builder.Show(toast =>
            {
                toast.Tag = message.Tag;
                toast.Group = Group;
            });
        }
        catch (Exception exception)
        {
            // A toast that cannot be shown (e.g. notifications turned off for the app by policy) must not stop the detection.
            log.Write($"Could not show the toast '{message.Text}'.", exception);
        }
    }

    public void Remove(string tag)
    {
        try
        {
            ToastNotificationManagerCompat.History.Remove(tag, Group);
        }
        catch (Exception exception)
        {
            log.Write($"Could not remove the toast {tag} from the notification center.", exception);
        }
    }

    public void RemoveAll()
    {
        try
        {
            ToastNotificationManagerCompat.History.Clear();
        }
        catch (Exception exception)
        {
            log.Write("Could not clear the toasts of the app from the notification center.", exception);
        }
    }
}
