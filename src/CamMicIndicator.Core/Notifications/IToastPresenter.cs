namespace CamMicIndicator.Core.Notifications;

/// <summary>A toast ready to be shown (ATV-17).</summary>
/// <param name="Tag">
/// Identifies the app the toast is about: a new toast with the same tag replaces the previous one in the notification
/// center, and <see cref="IToastPresenter.Remove"/> takes it away.
/// </param>
/// <param name="Text">The only line of the toast, e.g. <c>"Câmera em uso: Teams"</c> (camera in use).</param>
/// <param name="LaunchUri">Opened when the toast is clicked (the Windows privacy page of the device).</param>
/// <param name="ButtonText">Text of a button that also opens <paramref name="LaunchUri"/>; null for no button.</param>
/// <param name="AppId">
/// App the toast is about (see <see cref="Domain.AppIds"/>): the presenter shows its icon on the toast (ATV-23); null for
/// no app icon.
/// </param>
/// <param name="PackageFamilyName">Package family name of the app when it is packaged; null otherwise.</param>
public sealed record ToastMessage(
    string Tag,
    string Text,
    string LaunchUri,
    string? ButtonText,
    string? AppId = null,
    string? PackageFamilyName = null);

/// <summary>
/// Shows and removes the toasts of the app. The App implements it with the Windows toast API; Core decides only what to show.
/// </summary>
/// <remarks>
/// Called from any thread (the aggregator's and the timer's). Failures are logged by the implementation and never thrown:
/// a toast that cannot be shown must not stop the detection.
/// </remarks>
public interface IToastPresenter
{
    void Show(ToastMessage message);

    /// <summary>Removes the toast with <paramref name="tag"/> from the notification center, if it is still there.</summary>
    void Remove(string tag);

    /// <summary>Removes every toast of the app from the notification center.</summary>
    void RemoveAll();
}
