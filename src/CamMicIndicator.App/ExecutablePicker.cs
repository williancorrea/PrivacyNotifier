using System.Diagnostics.CodeAnalysis;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.IgnoredApps;
using Microsoft.Win32;

namespace CamMicIndicator.App;

/// <summary><see cref="IExecutablePicker"/> with the open file dialog of Windows (ATV-21).</summary>
[ExcludeFromCodeCoverage(Justification = "Only shows the open file dialog; the use of the chosen path is in IgnoredAppsViewModel.")]
internal sealed class ExecutablePicker : IExecutablePicker
{
    public string? PickExecutable()
    {
        var dialog = new OpenFileDialog
        {
            Title = Strings.IgnoredAppsBrowseTitle,
            Filter = Strings.IgnoredAppsBrowseFilter,
            CheckFileExists = true,
            Multiselect = false,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        };
        var owner = ActiveWindow.Find();
        var chosen = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
        return chosen == true ? dialog.FileName : null;
    }
}
