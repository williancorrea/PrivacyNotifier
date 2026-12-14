using System.Text;

namespace PocDetection.Tests.Support;

/// <summary>
/// Thread-safe text writer that keeps every written line, for asserting on the PoC output.
/// </summary>
internal sealed class LineWriter : TextWriter
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

    private readonly Lock _sync = new();
    private readonly List<string> _lines = [];
    private readonly StringBuilder _pending = new();

    public override Encoding Encoding => Encoding.UTF8;

    public IReadOnlyList<string> Lines
    {
        get
        {
            lock (_sync)
            {
                return [.. _lines];
            }
        }
    }

    public override void Write(char value)
    {
        lock (_sync)
        {
            if (value == '\n')
            {
                _lines.Add(_pending.ToString().TrimEnd('\r'));
                _pending.Clear();
            }
            else
            {
                _pending.Append(value);
            }
        }
    }

    public override void WriteLine(string? value)
    {
        lock (_sync)
        {
            _lines.Add(value ?? string.Empty);
        }
    }

    public bool Contains(string fragment) => Lines.Any(line => line.Contains(fragment, StringComparison.Ordinal));

    public int Count(string fragment) => Lines.Count(line => line.Contains(fragment, StringComparison.Ordinal));

    /// <summary>
    /// Waits until a line containing <paramref name="fragment"/> is written by another thread.
    /// </summary>
    public bool WaitFor(string fragment) => SpinWait.SpinUntil(() => Contains(fragment), DefaultTimeout);
}
