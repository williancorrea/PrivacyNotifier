using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Startup;

/// <summary>
/// Starts the app at logon through <c>HKCU\...\Run</c> (ATV-16; analysis, section 8.2). The value is
/// <c>"&lt;path&gt;" --autostart</c>, with the path in quotes. <c>Explorer\StartupApproved\Run</c>, where Windows keeps the
/// disable made by the user, is only read: the app never undoes that choice.
/// </summary>
public sealed class StartupService : IStartupService
{
    public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public const string ApprovedKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    /// <summary>Settings → Apps → Startup, where the user enables again an app disabled by Windows.</summary>
    public const string WindowsStartupSettingsUri = "ms-settings:startupapps";

    /// <summary>First byte of the StartupApproved value when enabled. The format is not documented.</summary>
    internal const byte ApprovedEnabledMarker = 0x02;

    /// <summary>First byte of the StartupApproved value when disabled by the user.</summary>
    internal const byte ApprovedDisabledMarker = 0x03;

    private const string DotnetHostFileName = "dotnet.exe";

    private readonly IRegistryReader _reader;
    private readonly IRegistryWriter _writer;
    private readonly IDebugLog _log;
    private readonly string _valueName;
    private readonly string? _command;

    /// <param name="reader">Reads the Run and StartupApproved values.</param>
    /// <param name="writer">Writes only the Run value.</param>
    /// <param name="log">Debug log.</param>
    /// <param name="valueName">Name of the value in both keys (<see cref="AppConstants.RunValueName"/>).</param>
    /// <param name="executablePath">
    /// The running executable (<see cref="Environment.ProcessPath"/>). When it is missing or is not the app itself (e.g.
    /// <c>dotnet.exe</c> running the DLL), the state is still read, but the Run value is never written.
    /// </param>
    public StartupService(
        IRegistryReader reader,
        IRegistryWriter writer,
        IDebugLog log,
        string valueName,
        string? executablePath)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentException.ThrowIfNullOrWhiteSpace(valueName);

        _reader = reader;
        _writer = writer;
        _log = log;
        _valueName = valueName;
        _command = BuildCommand(executablePath);
    }

    /// <summary>The Run value this executable writes, or null when it cannot register itself.</summary>
    public string? Command => _command;

    /// <summary><c>"&lt;path&gt;" --autostart</c>, or null when the path cannot be used in the Run value.</summary>
    internal static string? BuildCommand(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath)
            || !Path.IsPathFullyQualified(executablePath)
            || !Path.GetExtension(executablePath).Equals(".exe", StringComparison.OrdinalIgnoreCase)
            || Path.GetFileName(executablePath).Equals(DotnetHostFileName, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return $"\"{executablePath}\" {AppArguments.AutostartSwitch}";
    }

    public bool IsRegistered() => ReadRunValue() is string;

    public bool IsDisabledByWindows()
    {
        switch (_reader.GetValue(ApprovedKeyPath, _valueName))
        {
            case null:
                return false;
            case byte[] { Length: > 0 } data when data[0] == ApprovedDisabledMarker:
                return true;
            case byte[] { Length: > 0 } data when data[0] == ApprovedEnabledMarker:
                return false;
            case byte[] data:
                // Undocumented format: only the Run value counts (analysis, section 8.2.4).
                _log.Write($"Unexpected StartupApproved value ({data.Length} bytes, first {(data.Length > 0 ? data[0].ToString("X2") : "none")}); using only the Run value.");
                return false;
            case var other:
                _log.Write($"Unexpected StartupApproved value type {other.GetType().Name}; using only the Run value.");
                return false;
        }
    }

    public StartupState GetEffectiveState()
    {
        if (!IsRegistered())
        {
            return StartupState.Disabled;
        }

        return IsDisabledByWindows() ? StartupState.DisabledByWindows : StartupState.Enabled;
    }

    public bool Enable()
    {
        if (_command is null)
        {
            _log.Write("Startup not enabled: the process is not the app executable.");
            return false;
        }

        var written = _writer.SetString(RunKeyPath, _valueName, _command);
        _log.Write($"Startup Run value written={written}: {_command}");
        return written;
    }

    public bool Disable()
    {
        var deleted = _writer.DeleteValue(RunKeyPath, _valueName);
        _log.Write($"Startup Run value deleted={deleted}.");
        return deleted;
    }

    public void Reconcile(bool preferenceEnabled)
    {
        var current = ReadRunValue();
        if (!preferenceEnabled)
        {
            if (current is not null)
            {
                _log.Write("Startup preference is off but the Run value exists; deleting it.");
                Disable();
            }

            return;
        }

        if (_command is null)
        {
            _log.Write("Startup reconcile skipped: the process is not the app executable.");
            return;
        }

        if (current is string text && text.Equals(_command, StringComparison.OrdinalIgnoreCase))
        {
            LogWhenDisabledByWindows();
            return;
        }

        _log.Write(current is null ? "Startup preference is on and there is no Run value; writing it." : "Startup Run value differs from the current executable; writing it again.");
        Enable();
        LogWhenDisabledByWindows();
    }

    private object? ReadRunValue() => _reader.GetValue(RunKeyPath, _valueName);

    // The Run value can be written again (new path), but the disable stays: StartupApproved is never written.
    private void LogWhenDisabledByWindows()
    {
        if (IsDisabledByWindows())
        {
            _log.Write("Startup is disabled in the Windows startup settings; leaving it disabled.");
        }
    }
}
