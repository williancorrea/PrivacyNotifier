using System.Diagnostics;

namespace PocDetection;

/// <summary>
/// Runs the PoC: initial read, then watches the consent store and prints every change until cancelled.
/// </summary>
internal static class PocRunner
{
    public const int ExitOk = 0;
    public const int ExitInvalidArguments = 2;

    public static int Run(
        string[] args,
        ConsentStoreLocation location,
        WaitHandle cancel,
        TextWriter stdout,
        TextWriter stderr,
        bool useColors)
    {
        Options options;
        try
        {
            options = Options.Parse(args);
        }
        catch (ArgumentException ex)
        {
            stderr.WriteLine(ex.Message);
            stderr.WriteLine(Options.Usage);
            return ExitInvalidArguments;
        }

        if (options.ShowHelp)
        {
            stdout.WriteLine(Options.Usage);
            return ExitOk;
        }

        using var output = new Output(stdout, useColors, options.LogPath);
        output.Info($"PocDetection started (Windows {Environment.OSVersion.Version}, poll {options.PollInterval.TotalSeconds:0.##} s).");

        var reader = new ConsentStoreReader(location, output.Warn);
        if (options.ListCapabilities)
        {
            PrintCapabilities(output, reader.ListCapabilities());
            return ExitOk;
        }

        var snapshot = reader.ReadAll();
        PrintInitialRead(output, snapshot);

        if (!options.Once)
        {
            Watch(output, location, reader, snapshot, options.PollInterval, cancel);
        }

        return ExitOk;
    }

    /// <summary>
    /// Prints what changed between two reads; prints nothing when the reads are equivalent.
    /// </summary>
    internal static void Report(
        Output output,
        string trigger,
        long readMilliseconds,
        IEnumerable<UsageEntry> previous,
        List<UsageEntry> current,
        DateTime observedUtc)
    {
        var changes = SnapshotDiff.Compare(previous, current);
        if (changes.Count == 0)
        {
            return;
        }

        if (trigger == ConsentStoreWatcher.PollTrigger)
        {
            output.Line($"Change detected by POLL (notification missed?), read in {readMilliseconds} ms", ConsoleColor.Red);
        }
        else
        {
            output.Line($"Change detected by notification on {trigger}, read in {readMilliseconds} ms", ConsoleColor.Cyan);
        }

        foreach (var change in changes)
        {
            PrintChange(output, change, observedUtc);
        }

        PrintActiveSummary(output, current);
    }

    private static void Watch(
        Output output,
        ConsentStoreLocation location,
        ConsentStoreReader reader,
        List<UsageEntry> snapshot,
        TimeSpan pollInterval,
        WaitHandle cancel)
    {
        using var watcher = new ConsentStoreWatcher(location, output);
        output.Info("Waiting for changes. Press Ctrl+C to exit.");

        while (watcher.WaitForChange(pollInterval, cancel) is { } trigger)
        {
            var observedUtc = DateTime.UtcNow;
            var stopwatch = Stopwatch.StartNew();
            var current = reader.ReadAll();
            stopwatch.Stop();

            Report(output, trigger, stopwatch.ElapsedMilliseconds, snapshot, current, observedUtc);
            snapshot = current;
        }

        output.Info("PocDetection stopped.");
    }

    private static void PrintCapabilities(Output output, List<CapabilitySummary> capabilities)
    {
        output.Info($"Consent store capabilities: {capabilities.Count}.");
        foreach (var capability in capabilities)
        {
            output.Info($"  {capability.Hive} {capability.Capability,-32} entries={capability.Entries,4} active={capability.Active,2} latest={FileTime.FormatDate(capability.LatestStartFileTime)}");
        }
    }

    private static void PrintInitialRead(Output output, List<UsageEntry> entries)
    {
        var active = entries.Where(e => e.IsActive).ToList();
        output.Info($"Initial read: {entries.Count} entries, {active.Count} active.");
        foreach (var entry in active)
        {
            output.Line($"  * {Describe(entry)} start={FileTime.Format(entry.StartFileTime)}", ConsoleColor.Green);
        }

        PrintActiveSummary(output, entries);
    }

    private static void PrintChange(Output output, UsageChange change, DateTime observedUtc)
    {
        var entry = change.Entry;
        var (symbol, color, timing) = change.Kind switch
        {
            ChangeKind.Started => ("+", ConsoleColor.Green,
                $"start={FileTime.Format(entry.StartFileTime)} latency={FileTime.Latency(observedUtc, entry.StartFileTime)}"),
            ChangeKind.Restarted => ("~", ConsoleColor.Green,
                $"start={FileTime.Format(entry.StartFileTime)} latency={FileTime.Latency(observedUtc, entry.StartFileTime)} (stopped and started again)"),
            ChangeKind.Stopped => ("-", ConsoleColor.Yellow,
                $"stop={FileTime.Format(entry.StopFileTime)} latency={FileTime.Latency(observedUtc, entry.StopFileTime)}"),
            ChangeKind.BriefUse => ("!", ConsoleColor.Magenta,
                $"start={FileTime.Format(entry.StartFileTime)} stop={FileTime.Format(entry.StopFileTime)} (started and stopped between two reads)"),
            _ => ("x", ConsoleColor.DarkGray, "entry removed from the registry"),
        };

        output.Line($"  {symbol} {Describe(entry)} {timing}", color);
    }

    private static void PrintActiveSummary(Output output, List<UsageEntry> entries)
    {
        foreach (var device in Enum.GetValues<DeviceKind>())
        {
            var apps = entries
                .Where(e => e.IsActive && e.Device == device)
                .Select(e => e.DisplayName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            output.Info($"  Active {device}: {(apps.Count == 0 ? "none" : string.Join(", ", apps))}");
        }
    }

    private static string Describe(UsageEntry entry)
    {
        var source = entry.IsPackaged ? $"{entry.Hive}, packaged" : $"{entry.Hive}, Win32: {entry.AppId}";
        return $"{entry.Device,-21} {entry.DisplayName} [{source}]";
    }
}
