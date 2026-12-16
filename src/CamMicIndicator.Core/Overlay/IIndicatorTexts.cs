namespace CamMicIndicator.Core.Overlay;

/// <summary>
/// UI texts of the floating icon tooltip and panel (ATV-14). Core has no UI texts (RNF09): the App implements it with its
/// <c>Strings.resx</c>. Every time is already in the local time zone.
/// </summary>
public interface IIndicatorTexts
{
    /// <summary>Name of the camera, e.g. <c>"Câmera"</c> (camera): panel header and tooltip line.</summary>
    string Camera { get; }

    /// <summary>Name of the microphone, e.g. <c>"Microfone"</c> (microphone): panel header and tooltip line.</summary>
    string Microphone { get; }

    /// <summary>
    /// Tooltip line of one device, e.g. <c>"Câmera: Teams (desde 14:32)"</c> (camera, since); <paramref name="apps"/> is
    /// already joined.
    /// </summary>
    string ToolTipLine(string device, string apps);

    /// <summary>One app of a tooltip line, e.g. <c>"Teams (desde 14:32)"</c> (since).</summary>
    string AppSince(string app, DateTime localSince);

    /// <summary>Start time of an app in the panel, e.g. <c>"desde 14:32"</c> (since).</summary>
    string Since(DateTime localSince);

    /// <summary>An app of the ignore list in the panel, e.g. <c>"Teams (ignorado)"</c> (ignored; ATV-21).</summary>
    string IgnoredApp(string app);
}
