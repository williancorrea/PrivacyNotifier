using CamMicIndicator.Core.History;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>History store in memory with call counters and configurable results.</summary>
internal sealed class InMemoryUsageHistoryStore : IUsageHistoryStore
{
    private readonly List<UsageRecord> _records = [];
    private readonly List<DateTime> _cutoffs = [];

    public event EventHandler? Changed;

    /// <summary>Records currently stored.</summary>
    public IReadOnlyList<UsageRecord> Records => _records;

    /// <summary>When set, <see cref="HasRecords"/> returns it instead of "something is stored".</summary>
    public bool? HasRecordsOverride { get; set; }

    public bool HasRecords => HasRecordsOverride ?? _records.Count > 0;

    public bool AppendResult { get; set; } = true;

    public bool DeleteAllResult { get; set; } = true;

    public int AppendCalls { get; private set; }

    public int ReadAllCalls { get; private set; }

    public int DeleteAllCalls { get; private set; }

    /// <summary>The cutoff of each <see cref="RemoveEndedBefore"/> call.</summary>
    public IReadOnlyList<DateTime> Cutoffs => _cutoffs;

    public void Seed(params UsageRecord[] records) => _records.AddRange(records);

    public void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

    public bool Append(IReadOnlyList<UsageRecord> records)
    {
        AppendCalls++;
        if (AppendResult)
        {
            _records.AddRange(records);
        }

        return AppendResult;
    }

    public IReadOnlyList<UsageRecord> ReadAll()
    {
        ReadAllCalls++;
        return [.. _records];
    }

    public int RemoveEndedBefore(DateTime cutoffUtc)
    {
        _cutoffs.Add(cutoffUtc);
        return _records.RemoveAll(r => r.EndUtc < cutoffUtc);
    }

    public bool DeleteAll()
    {
        DeleteAllCalls++;
        if (DeleteAllResult)
        {
            _records.Clear();
        }

        return DeleteAllResult;
    }
}
