using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CamMicIndicator.App.Resources;
using CamMicIndicator.Core.Apps;

namespace CamMicIndicator.App;

/// <summary><see cref="IAppNameTexts"/> from the UI texts of <c>Strings.resx</c> (RNF09).</summary>
[ExcludeFromCodeCoverage(Justification = "Only formats the Strings.resx texts; the naming logic is in AppInfoResolver.")]
internal sealed class AppNameTexts : IAppNameTexts
{
    public string BrowserTab(string browserName) =>
        string.Format(CultureInfo.CurrentCulture, Strings.AppNameBrowserTab, browserName);

    public string ProtectedProcess(int processId) =>
        string.Format(CultureInfo.CurrentCulture, Strings.AppNameProtectedProcess, processId);
}
