using System.Globalization;
using CamMicIndicator.Core.Apps;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>App name texts that mirror the pt-BR texts of <c>Strings.resx</c>.</summary>
internal sealed class FakeAppNameTexts : IAppNameTexts
{
    public string BrowserTab(string browserName) => $"{browserName} (aba do navegador)";

    public string ProtectedProcess(int processId) => string.Create(CultureInfo.InvariantCulture, $"Processo protegido (PID {processId})");
}
