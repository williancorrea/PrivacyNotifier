namespace CamMicIndicator.Core.Apps;

/// <summary>
/// UI texts used in app names. Core has no UI texts (RNF09): the App implements it with its <c>Strings.resx</c>.
/// </summary>
public interface IAppNameTexts
{
    /// <summary>Name of a browser whose tab uses the device, e.g. <c>"Google Chrome (aba do navegador)"</c> (browser tab).</summary>
    string BrowserTab(string browserName);

    /// <summary>
    /// Name of a running process that cannot be inspected, e.g. <c>"Processo protegido (PID 1234)"</c> (protected process).
    /// </summary>
    string ProtectedProcess(int processId);
}
