using System.Diagnostics.CodeAnalysis;

namespace PocLiveDetection;

[ExcludeFromCodeCoverage(Justification = "Entry point: only wires Ctrl+C and the console to LiveRunner.")]
internal static class Program
{
    [MTAThread]
    private static int Main(string[] args)
    {
        using var cancel = new ManualResetEvent(initialState: false);
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cancel.Set();
        };

        return LiveRunner.Run(args, cancel, Console.Out, Console.Error, useColors: !Console.IsOutputRedirected);
    }
}
