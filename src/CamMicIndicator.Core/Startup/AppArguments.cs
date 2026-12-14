namespace CamMicIndicator.Core.Startup;

/// <summary>
/// Command-line arguments of the app. Unknown arguments never stop the app: they are only reported.
/// </summary>
public sealed record AppArguments(bool IsAutostart, bool IsDebugLogEnabled, IReadOnlyList<string> UnknownArguments)
{
    /// <summary>Added to the Run value: the app was started by Windows at logon (analysis, section 8.2.3).</summary>
    public const string AutostartSwitch = "--autostart";

    /// <summary>Turns on the local debug log (analysis, section 9). Off by default.</summary>
    public const string DebugLogSwitch = "--debug-log";

    public static AppArguments Parse(IEnumerable<string> args)
    {
        var isAutostart = false;
        var isDebugLogEnabled = false;
        var unknown = new List<string>();

        foreach (var arg in args)
        {
            if (arg.Equals(AutostartSwitch, StringComparison.OrdinalIgnoreCase))
            {
                isAutostart = true;
            }
            else if (arg.Equals(DebugLogSwitch, StringComparison.OrdinalIgnoreCase))
            {
                isDebugLogEnabled = true;
            }
            else
            {
                unknown.Add(arg);
            }
        }

        return new AppArguments(isAutostart, isDebugLogEnabled, unknown);
    }
}
