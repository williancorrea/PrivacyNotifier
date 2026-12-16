using System.Diagnostics.CodeAnalysis;
using System.Windows;

namespace CamMicIndicator.App;

/// <summary>The window of the app that has the activation, to own a dialog; the floating icon is never active.</summary>
[ExcludeFromCodeCoverage(Justification = "Reads the WPF window list.")]
internal static class ActiveWindow
{
    public static Window? Find() =>
        Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
}
