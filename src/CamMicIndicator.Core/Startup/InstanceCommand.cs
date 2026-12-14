namespace CamMicIndicator.Core.Startup;

/// <summary>
/// Requests that a second instance sends to the running one before exiting.
/// </summary>
public enum InstanceCommand
{
    /// <summary>The user opened the app by hand while it was already running (analysis, section 8.2.3).</summary>
    ShowSettings,
}

internal static class InstanceCommandText
{
    private const string ShowSettingsText = "show-settings";

    public static string ToText(InstanceCommand command) => command switch
    {
        InstanceCommand.ShowSettings => ShowSettingsText,
        _ => throw new ArgumentOutOfRangeException(nameof(command), command, "Unknown instance command."),
    };

    public static bool TryParse(string? text, out InstanceCommand command)
    {
        command = default;
        if (string.Equals(text, ShowSettingsText, StringComparison.Ordinal))
        {
            command = InstanceCommand.ShowSettings;
            return true;
        }

        return false;
    }
}
