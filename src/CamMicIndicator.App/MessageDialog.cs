using System.Diagnostics.CodeAnalysis;
using System.Windows;

namespace CamMicIndicator.App;

/// <summary>
/// The message boxes of the app: owned by the active window, when there is one, and laid out from right to left in Arabic
/// and Hebrew (ATV-35).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Only shows a message box.")]
internal static class MessageDialog
{
    public static MessageBoxResult Show(
        string text,
        string title,
        MessageBoxButton buttons,
        MessageBoxImage image,
        MessageBoxResult defaultResult)
    {
        var options = InterfaceCulture.IsRightToLeft
            ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign
            : MessageBoxOptions.None;
        var owner = ActiveWindow.Find();
        return owner is null
            ? MessageBox.Show(text, title, buttons, image, defaultResult, options)
            : MessageBox.Show(owner, text, title, buttons, image, defaultResult, options);
    }

    /// <summary>A question whose answer defaults to "No".</summary>
    public static bool Confirm(string text, string title, MessageBoxImage image) =>
        Show(text, title, MessageBoxButton.YesNo, image, MessageBoxResult.No) == MessageBoxResult.Yes;
}
