using System.Diagnostics.CodeAnalysis;
using System.Windows;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.History;

namespace CamMicIndicator.App;

/// <summary>
/// <see cref="IHistoryDeleteConfirmation"/> with message boxes (ATV-31). A deletion cannot be undone, so the answer
/// defaults to "No".
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Only shows message boxes; the rules of when to ask are in the history view models.")]
internal sealed class HistoryDeleteConfirmation : IHistoryDeleteConfirmation
{
    public bool ConfirmDeleteAll() => Ask(Strings.HistoryDeleteConfirm, MessageBoxImage.Warning);

    public bool ConfirmDeleteOnDisable() => Ask(Strings.HistoryDeleteOnDisableConfirm, MessageBoxImage.Question);

    private static bool Ask(string text, MessageBoxImage image)
    {
        var owner = ActiveWindow.Find();
        var result = owner is null
            ? MessageBox.Show(text, Strings.HistoryDeleteConfirmTitle, MessageBoxButton.YesNo, image, MessageBoxResult.No)
            : MessageBox.Show(owner, text, Strings.HistoryDeleteConfirmTitle, MessageBoxButton.YesNo, image, MessageBoxResult.No);
        return result == MessageBoxResult.Yes;
    }
}
