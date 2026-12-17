namespace CamMicIndicator.Core;

/// <summary>
/// The only place where the (provisional) app name lives. Renaming the product means changing this file
/// and the AssemblyName of the App project.
/// </summary>
public static class AppConstants
{
    /// <summary>Product name shown to the user. Provisional: the repository is called PrivacyNotifier.</summary>
    public const string ProductName = "CamMic Indicator";

    /// <summary>Technical identifier: no spaces, used in names that the system stores.</summary>
    public const string AppId = "CamMicIndicator";

    /// <summary>Value name under HKCU\Software\Microsoft\Windows\CurrentVersion\Run (analysis, section 8.2.2).</summary>
    public const string RunValueName = AppId;

    /// <summary>
    /// <c>TaskId</c> of the <c>desktop:StartupTask</c> in the package manifest (ATV-29; <c>installer/msix/AppxManifest.xml</c>).
    /// </summary>
    public const string StartupTaskId = $"{AppId}Startup";

    /// <summary>Per-session mutex: each RDP session can run its own copy.</summary>
    public const string SingleInstanceMutexName = $@"Local\{AppId}.SingleInstance";

    /// <summary>Prefix of the local named pipe used by a second instance to talk to the first one.</summary>
    public const string SingleInstancePipePrefix = $"{AppId}.SingleInstance";

    public const string DebugLogFileName = "debug.log";

    /// <summary>%APPDATA%\CamMicIndicator: settings (analysis, section 8.1).</summary>
    public static string RoamingDataFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppId);

    /// <summary>%LOCALAPPDATA%\CamMicIndicator: machine-local files such as the debug log.</summary>
    public static string LocalDataFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppId);

    public static string DebugLogPath => Path.Combine(LocalDataFolder, "logs", DebugLogFileName);

    /// <summary>Name of the folder of the toast icons, in the local data folder of the app or of the package.</summary>
    public const string ToastIconsFolderName = "toast-icons";

    /// <summary>%LOCALAPPDATA%\CamMicIndicator\toast-icons: app icons of the toasts, deleted on exit (ATV-23).</summary>
    public static string ToastIconsFolder => Path.Combine(LocalDataFolder, ToastIconsFolderName);

    public const string SettingsFileName = "settings.json";

    /// <summary>%APPDATA%\CamMicIndicator\settings.json, the only place where the settings are written (ATV-10).</summary>
    public static string SettingsFilePath => Path.Combine(RoamingDataFolder, SettingsFileName);

    public const string HistoryFileName = "history.jsonl";

    /// <summary>%APPDATA%\CamMicIndicator\history.jsonl: the optional local history, written only when turned on (ATV-31).</summary>
    public static string HistoryFilePath => Path.Combine(RoamingDataFolder, HistoryFileName);
}
