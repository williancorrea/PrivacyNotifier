using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.Termination;

namespace CamMicIndicator.App;

/// <summary>
/// Message boxes of "Forçar encerramento..." (force close; ATV-36): the question before ending an app (the answer
/// defaults to "No") and the result. Like the other dialogs, they are ordinary windows that may take the focus; the
/// floating icon still never does (RNF04).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Only shows message boxes; the rules of when to ask and what to end are in AppTerminator.")]
internal sealed class AppTerminationDialogs : IAppTerminationConfirmation
{
    public bool ConfirmTerminate(string displayName, IReadOnlyList<int> processIds, bool isBrowser)
    {
        var pids = string.Join(", ", processIds.Select(pid => pid.ToString(CultureInfo.CurrentCulture)));
        var text = string.Format(CultureInfo.CurrentCulture, Strings.TerminateConfirm, displayName, pids);
        if (isBrowser)
        {
            text += Environment.NewLine + Environment.NewLine
                + string.Format(CultureInfo.CurrentCulture, Strings.TerminateConfirmBrowser, displayName);
        }

        return Show(text, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    /// <summary>Tells the user what happened; nothing for a cancelled request.</summary>
    public static void ShowResult(TerminationReport report)
    {
        var (format, image) = report.Outcome switch
        {
            TerminateOutcome.Terminated => (Strings.TerminateResultTerminated, MessageBoxImage.Information),
            TerminateOutcome.Requested => (Strings.TerminateResultRequested, MessageBoxImage.Information),
            TerminateOutcome.NotRunning => (Strings.TerminateResultNotRunning, MessageBoxImage.Information),
            TerminateOutcome.AccessDenied => (Strings.TerminateResultAccessDenied, MessageBoxImage.Warning),
            TerminateOutcome.Refused => (Strings.TerminateResultRefused, MessageBoxImage.Warning),
            TerminateOutcome.Failed => (Strings.TerminateResultFailed, MessageBoxImage.Error),
            _ => (null, MessageBoxImage.None),
        };
        if (format is null)
        {
            return;
        }

        var error = report.Processes.Values.FirstOrDefault(r => r.Outcome == TerminateOutcome.Failed)?.Win32Error ?? 0;
        var text = string.Format(CultureInfo.CurrentCulture, format, report.DisplayName, error);
        Show(text, MessageBoxButton.OK, image, MessageBoxResult.OK);
    }

    private static MessageBoxResult Show(string text, MessageBoxButton buttons, MessageBoxImage image, MessageBoxResult defaultResult)
    {
        var owner = ActiveWindow.Find();
        return owner is null
            ? MessageBox.Show(text, Strings.TerminateConfirmTitle, buttons, image, defaultResult)
            : MessageBox.Show(owner, text, Strings.TerminateConfirmTitle, buttons, image, defaultResult);
    }
}
