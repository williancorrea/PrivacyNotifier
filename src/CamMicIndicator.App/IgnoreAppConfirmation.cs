using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.IgnoredApps;

namespace CamMicIndicator.App;

/// <summary>
/// <see cref="IIgnoreAppConfirmation"/> with a message box (ATV-21): ignoring a browser silences every tab and site, so
/// the user confirms it. The answer defaults to "No".
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Only shows a message box; the rule of when to ask is in IgnoredAppsEditor.")]
internal sealed class IgnoreAppConfirmation : IIgnoreAppConfirmation
{
    public bool ConfirmIgnoreBrowser(string displayName)
    {
        var text = string.Format(CultureInfo.CurrentCulture, Strings.IgnoredAppsBrowserConfirm, displayName);
        var owner = ActiveWindow.Find();
        var result = owner is null
            ? MessageBox.Show(text, Strings.IgnoredAppsBrowserConfirmTitle, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No)
            : MessageBox.Show(owner, text, Strings.IgnoredAppsBrowserConfirmTitle, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        return result == MessageBoxResult.Yes;
    }
}
