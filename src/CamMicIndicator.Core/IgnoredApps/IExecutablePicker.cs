namespace CamMicIndicator.Core.IgnoredApps;

/// <summary>Lets the user choose an executable file (implemented in the App with the open file dialog).</summary>
public interface IExecutablePicker
{
    /// <summary>Full path of the chosen <c>.exe</c>; null when the user cancels.</summary>
    string? PickExecutable();
}
