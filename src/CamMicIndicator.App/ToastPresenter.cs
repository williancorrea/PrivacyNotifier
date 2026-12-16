using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows.Media.Imaging;
using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Notifications;
using Microsoft.Toolkit.Uwp.Notifications;

namespace CamMicIndicator.App;

/// <summary>
/// <see cref="IToastPresenter"/> with the Windows toasts (Microsoft.Toolkit.Uwp.Notifications), in the MSIX package or
/// unpackaged (ATV-29).
/// The click and the button use protocol activation (the Windows privacy page), so the app itself is never activated by
/// a toast. Windows decides how to show them ("Não perturbe" (do not disturb), focus modes, notification settings).
/// The toast shows the icon of its app as the logo (ATV-23): the icon is saved once as a PNG in
/// <see cref="ToastIconFiles"/>, because a toast reads its logo from a file; without an icon the toast keeps the logo of
/// this app.
/// </summary>
/// <param name="log">Debug log.</param>
/// <param name="icons">Loads the app icons.</param>
/// <param name="iconFiles">The PNG files of the icons, deleted on exit.</param>
/// <param name="iconLocation">Turns an icon file into the URI the toast can read.</param>
[ExcludeFromCodeCoverage(Justification = "Thin wrapper over the Windows toast API; the decisions are in NotificationService, AppIconResolver and ToastIconFiles.")]
internal sealed class ToastPresenter(
    IDebugLog log,
    IAppIconResolver<BitmapSource> icons,
    ToastIconFiles iconFiles,
    ToastIconLocation iconLocation) : IToastPresenter
{
    // Every toast of the app is in one group; the tag tells the apps apart.
    private const string Group = "usage";

    // The logo of a toast is 48 DIPs; 96 px stays sharp up to 200 %.
    private const int IconSizePx = 96;

    // The toasts are shown from a timer thread: an icon slower than this goes on the next toast of the app.
    private static readonly TimeSpan IconTimeout = TimeSpan.FromSeconds(2);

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

            var logo = IconFileFor(message);
            if (logo is not null)
            {
                builder.AddAppLogoOverride(iconLocation.ToUri(logo), ToastGenericAppLogoCrop.Default);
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

    // The PNG of the icon of the app, or null to keep the logo of this app.
    private string? IconFileFor(ToastMessage message)
    {
        if (message.AppId is not { } appId)
        {
            return null;
        }

        return iconFiles.GetOrCreate(appId, stream => WriteIcon(appId, message.PackageFamilyName, stream));
    }

    private bool WriteIcon(string appId, string? packageFamilyName, Stream stream)
    {
        var task = icons.GetIconAsync(appId, packageFamilyName, IconSizePx);
        if (!task.Wait(IconTimeout))
        {
            log.Write($"The icon of '{appId}' took too long; the toast goes without it.");
            return false;
        }

        if (task.Result is not { } icon)
        {
            return false;
        }

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(icon));
        encoder.Save(stream);
        return true;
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
