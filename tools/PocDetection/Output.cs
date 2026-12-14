namespace PocDetection;

/// <summary>
/// Writes timestamped lines to a text writer (the console) and, optionally, to a log file.
/// </summary>
internal sealed class Output : IDisposable
{
    private readonly TextWriter _writer;
    private readonly bool _useColors;
    private readonly StreamWriter? _file;
    private readonly HashSet<string> _warnings = [];

    public Output(TextWriter writer, bool useColors, string? logPath)
    {
        _writer = writer;
        _useColors = useColors;
        if (logPath is not null)
        {
            _file = new StreamWriter(logPath, append: true) { AutoFlush = true };
        }
    }

    public void Info(string text) => Line(text);

    /// <summary>
    /// Writes each distinct warning only once, so a permanent access error does not flood the output.
    /// </summary>
    public void Warn(string text)
    {
        if (_warnings.Add(text))
        {
            Line($"WARN {text}", ConsoleColor.DarkYellow);
        }
    }

    public void Line(string text, ConsoleColor? color = null)
    {
        var line = $"{DateTime.Now:HH:mm:ss.fff} {text}";
        if (_useColors && color is not null)
        {
            Console.ForegroundColor = color.Value;
            _writer.WriteLine(line);
            Console.ResetColor();
        }
        else
        {
            _writer.WriteLine(line);
        }

        _file?.WriteLine(line);
    }

    public void Dispose() => _file?.Dispose();
}
