using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CamMicIndicator.Core.Diagnostics;

namespace CamMicIndicator.Core.History;

/// <summary>
/// The local history as JSON Lines (ATV-31): one usage per line in <c>%APPDATA%\CamMicIndicator\history.jsonl</c>, e.g.
/// <c>{"kind":"Camera","appId":"...","displayName":"...","startUtc":"...","endUtc":"..."}</c>. Appending writes only the
/// new lines; the retention rewrites the file through a temporary file, so a crash keeps the previous one. Nothing here
/// leaves the machine.
/// </summary>
/// <remarks>Thread-safe: the recorder appends on the aggregator thread, the windows read and delete on the UI thread.</remarks>
public sealed class JsonLinesUsageHistoryStore : IUsageHistoryStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly IDebugLog _log;
    private readonly Lock _sync = new();

    /// <param name="filePath">The history file; its folder is created on the first write.</param>
    /// <param name="log">Debug log.</param>
    public JsonLinesUsageHistoryStore(string filePath, IDebugLog log)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(log);

        FilePath = filePath;
        _log = log;
    }

    public event EventHandler? Changed;

    public string FilePath { get; }

    /// <summary>The file written by the retention before it replaces <see cref="FilePath"/>.</summary>
    public string TemporaryFilePath => FilePath + ".tmp";

    public bool HasRecords
    {
        get
        {
            lock (_sync)
            {
                return File.Exists(FilePath);
            }
        }
    }

    public bool Append(IReadOnlyList<UsageRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        if (records.Count == 0)
        {
            return true;
        }

        lock (_sync)
        {
            try
            {
                CreateFolder();
                File.AppendAllLines(FilePath, records.Select(Serialize), Utf8NoBom);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _log.Write($"Could not add {records.Count} record(s) to the history.", ex);
                return false;
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public IReadOnlyList<UsageRecord> ReadAll()
    {
        lock (_sync)
        {
            return ReadAllLocked();
        }
    }

    public int RemoveEndedBefore(DateTime cutoffUtc)
    {
        int removed;
        lock (_sync)
        {
            var records = ReadAllLocked();
            var kept = records.Where(r => r.EndUtc >= cutoffUtc).ToList();
            removed = records.Count - kept.Count;
            if (removed == 0 || !TryRewrite(kept))
            {
                return 0;
            }
        }

        _log.Write($"History retention removed {removed} record(s).");
        Changed?.Invoke(this, EventArgs.Empty);
        return removed;
    }

    public bool DeleteAll()
    {
        lock (_sync)
        {
            try
            {
                // File.Delete throws when the folder is missing: nothing was ever recorded, so there is nothing to delete.
                if (Directory.Exists(Path.GetDirectoryName(Path.GetFullPath(FilePath))))
                {
                    File.Delete(TemporaryFilePath);
                    File.Delete(FilePath);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _log.Write("Could not delete the history.", ex);
                return false;
            }
        }

        _log.Write("History deleted.");
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private static string Serialize(UsageRecord record) => JsonSerializer.Serialize(record, JsonOptions);

    private void CreateFolder()
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(FilePath));
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }
    }

    private List<UsageRecord> ReadAllLocked()
    {
        string[] lines;
        try
        {
            if (!File.Exists(FilePath))
            {
                return [];
            }

            lines = File.ReadAllLines(FilePath, Utf8NoBom);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Write("Could not read the history.", ex);
            return [];
        }

        var records = new List<UsageRecord>(lines.Length);
        var skipped = 0;
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (TryParse(line) is { } record)
            {
                records.Add(record);
            }
            else
            {
                skipped++;
            }
        }

        if (skipped > 0)
        {
            _log.Write($"History: {skipped} unreadable line(s) skipped.");
        }

        return records;
    }

    // The JSON reader does not enforce the nullable annotations: a line without an app is unreadable.
    private static UsageRecord? TryParse(string line)
    {
        try
        {
            var record = JsonSerializer.Deserialize<UsageRecord>(line, JsonOptions);
            return record is { AppId: { Length: > 0 }, DisplayName: not null } && Enum.IsDefined(record.Kind)
                ? record
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Writes the kept records to the temporary file and swaps it in; nothing kept deletes the file.</summary>
    private bool TryRewrite(List<UsageRecord> kept)
    {
        try
        {
            if (kept.Count == 0)
            {
                File.Delete(FilePath);
                return true;
            }

            File.WriteAllLines(TemporaryFilePath, kept.Select(Serialize), Utf8NoBom);
            File.Move(TemporaryFilePath, FilePath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Write("Could not apply the history retention; the file is kept as it was.", ex);
            TryDeleteTemporary();
            return false;
        }
    }

    private void TryDeleteTemporary()
    {
        try
        {
            File.Delete(TemporaryFilePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Write("Could not delete the temporary history file.", ex);
        }
    }
}
