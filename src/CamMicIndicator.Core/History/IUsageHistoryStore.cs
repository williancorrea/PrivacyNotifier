namespace CamMicIndicator.Core.History;

/// <summary>Where the optional local history is kept (ATV-31). Thread-safe; failures are logged, never thrown.</summary>
public interface IUsageHistoryStore
{
    /// <summary>
    /// Raised after the stored records changed (added, removed by the retention or deleted), on the thread that changed
    /// them: a listener on the UI marshals it.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>True when there is something stored (the file exists).</summary>
    bool HasRecords { get; }

    /// <summary>Adds the records at the end. Returns false when they could not be written.</summary>
    bool Append(IReadOnlyList<UsageRecord> records);

    /// <summary>Every stored record, in the order they were added. Unreadable lines are skipped.</summary>
    IReadOnlyList<UsageRecord> ReadAll();

    /// <summary>Removes the records that ended before <paramref name="cutoffUtc"/>; returns how many were removed.</summary>
    int RemoveEndedBefore(DateTime cutoffUtc);

    /// <summary>Deletes the whole history. Returns false when it could not be deleted.</summary>
    bool DeleteAll();
}
