using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.History;

/// <summary>Texts of the history window and of its settings (Strings.resx in the App; RNF09).</summary>
public interface IHistoryTexts
{
    /// <summary>First choice of the day filter, e.g. "Todos os dias" (every day).</summary>
    string AllDays { get; }

    /// <summary>The day filter for today, e.g. "Hoje" (today).</summary>
    string Today { get; }

    /// <summary>First choice of the device filter, e.g. "Câmera e microfone" (camera and microphone).</summary>
    string AllDevices { get; }

    /// <summary>First choice of the app filter, e.g. "Todos os apps" (every app).</summary>
    string AllApps { get; }

    /// <summary>Name of a device, e.g. "Câmera" (camera).</summary>
    string Device(DeviceKind kind);

    /// <summary>A day of the day filter, e.g. "16/12/2026".</summary>
    string Day(DateOnly day);

    /// <summary>Local date and time of a start or of an end on another day, e.g. "16/12/2026 14:05".</summary>
    string DateTime(DateTime local);

    /// <summary>Local time of an end on the day of its start, e.g. "14:35".</summary>
    string Time(DateTime local);

    /// <summary>Length of a usage, e.g. "1 h 05 min" or "less than a minute" in the language of the App.</summary>
    string Duration(TimeSpan duration);

    /// <summary>A choice of the retention, e.g. "30 dias" (30 days).</summary>
    string Retention(int days);
}
