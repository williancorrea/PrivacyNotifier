using System.Globalization;

namespace CamMicIndicator.Core.Diagnostics;

/// <summary>
/// Appends timestamped lines to a local file. When the file grows past <see cref="MaxBytes"/>, it is renamed to
/// "*.old" (replacing the previous one), so the log never takes more than about twice that size.
/// A failure to write is swallowed: the log must never break the app.
/// </summary>
public sealed class FileDebugLog : IDebugLog
{
    public const long MaxBytes = 1024 * 1024;

    private readonly Lock _sync = new();
    private readonly string _path;
    private readonly TimeProvider _time;

    public FileDebugLog(string path, TimeProvider? time = null)
    {
        _path = path;
        _time = time ?? TimeProvider.System;
    }

    public bool IsEnabled => true;

    public string PreviousFilePath => _path + ".old";

    public void Write(string message) => Append(message);

    public void Write(string message, Exception exception) => Append($"{message}{Environment.NewLine}{exception}");

    private void Append(string text)
    {
        var line = string.Create(
            CultureInfo.InvariantCulture,
            $"{_time.GetLocalNow():yyyy-MM-dd HH:mm:ss.fff} [{Environment.CurrentManagedThreadId}] {text}{Environment.NewLine}");

        lock (_sync)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                RotateIfTooBig();
                File.AppendAllText(_path, line);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Nowhere else to report it: the debug log is the diagnostics channel itself.
            }
        }
    }

    private void RotateIfTooBig()
    {
        var file = new FileInfo(_path);
        if (file.Exists && file.Length >= MaxBytes)
        {
            File.Move(_path, PreviousFilePath, overwrite: true);
        }
    }
}
