namespace PocDetection;

internal enum ChangeKind
{
    /// <summary>The app started using the device.</summary>
    Started,

    /// <summary>The app stopped using the device.</summary>
    Stopped,

    /// <summary>Still in use, but with a new start time (stopped and started again between two reads).</summary>
    Restarted,

    /// <summary>Not in use, but with a new start time (started and stopped between two reads).</summary>
    BriefUse,

    /// <summary>The entry disappeared from the registry (e.g. activity history cleared).</summary>
    Removed,
}

internal sealed record UsageChange(ChangeKind Kind, UsageEntry Entry);

internal static class SnapshotDiff
{
    public static List<UsageChange> Compare(IEnumerable<UsageEntry> previous, IEnumerable<UsageEntry> current)
    {
        var before = new Dictionary<string, UsageEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in previous)
        {
            before[entry.Key] = entry;
        }

        var changes = new List<UsageChange>();
        foreach (var entry in current)
        {
            before.Remove(entry.Key, out var old);
            var kind = Classify(old, entry);
            if (kind is not null)
            {
                changes.Add(new UsageChange(kind.Value, entry));
            }
        }

        changes.AddRange(before.Values.Select(entry => new UsageChange(ChangeKind.Removed, entry)));
        return changes;
    }

    private static ChangeKind? Classify(UsageEntry? old, UsageEntry entry)
    {
        var wasActive = old?.IsActive ?? false;
        var startChanged = entry.StartFileTime != (old?.StartFileTime ?? 0);

        return (wasActive, entry.IsActive) switch
        {
            (false, true) => ChangeKind.Started,
            (true, false) => ChangeKind.Stopped,
            (true, true) when startChanged => ChangeKind.Restarted,
            (false, false) when startChanged && entry.StartFileTime > 0 => ChangeKind.BriefUse,
            _ => null,
        };
    }
}
