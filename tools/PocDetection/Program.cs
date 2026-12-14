using System.Diagnostics.CodeAnalysis;

namespace PocDetection;

[ExcludeFromCodeCoverage(Justification = "Entry point: only wires Ctrl+C and the console to PocRunner, which is tested.")]
internal static class Program
{
    private static int Main(string[] args)
    {
        using var cancel = new ManualResetEvent(initialState: false);
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cancel.Set();
        };

        return PocRunner.Run(
            args,
            ConsentStoreLocation.Default,
            cancel,
            Console.Out,
            Console.Error,
            useColors: !Console.IsOutputRedirected);
    }
}
