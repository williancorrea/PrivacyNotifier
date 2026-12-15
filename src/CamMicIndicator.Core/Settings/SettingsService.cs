using System.Text.Json;
using System.Text.Json.Serialization;
using CamMicIndicator.Core.Diagnostics;

namespace CamMicIndicator.Core.Settings;

/// <summary>
/// Reads and writes the settings file (analysis, section 8.1).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><see cref="Load"/>: a missing or unreadable file gives the defaults; an invalid file (bad JSON, empty, "null")
/// is renamed to "settings.json.bak" and the defaults are used. Comments and trailing commas are accepted, unknown
/// properties are ignored and values out of range are adjusted. Loading never throws because of the file.</item>
/// <item><see cref="ISettingsService.Update"/>: the change is current at once and saved after <c>saveDelay</c>; each new
/// change restarts the delay, so a burst of changes writes the file once. <see cref="Dispose"/> writes what is
/// pending.</item>
/// <item>Atomic write: the JSON goes to "settings.json.tmp", is flushed to disk and replaces the file with
/// <see cref="File.Replace(string, string, string?)"/>. If the process dies while writing, the previous file stays
/// intact. A failed write is logged and retried on the next change, <see cref="Flush"/> or <see cref="Dispose"/>.</item>
/// <item>Thread-safe. <see cref="ISettingsService.SettingsChanged"/> is raised on the caller's thread, outside the
/// lock; an exception of a handler reaches the caller of <see cref="Update"/>.</item>
/// </list>
/// </remarks>
public sealed class SettingsService : ISettingsService, IDisposable
{
    /// <summary>Default delay between the last change and the write.</summary>
    public static readonly TimeSpan DefaultSaveDelay = TimeSpan.FromMilliseconds(500);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    private readonly string _directory;
    private readonly IDebugLog _log;
    private readonly TimeProvider _time;
    private readonly TimeSpan _saveDelay;

    // Serializes the file access (load and saves). Taken before _sync, never inside it.
    private readonly Lock _fileSync = new();

    // Guards the fields below.
    private readonly Lock _sync = new();
    private AppSettings _current = AppSettings.Default;
    private ITimer? _timer;
    private bool _dirty;
    private bool _disposed;

    /// <param name="filePath">Settings file (<see cref="AppConstants.SettingsFilePath"/>).</param>
    /// <param name="log">Debug log.</param>
    /// <param name="time">Timer of the delayed save.</param>
    /// <param name="saveDelay">Delay between the last change and the write (<see cref="DefaultSaveDelay"/>).</param>
    public SettingsService(string filePath, IDebugLog log, TimeProvider time, TimeSpan saveDelay)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        FilePath = Path.GetFullPath(filePath);
        _directory = Path.GetDirectoryName(FilePath)
            ?? throw new ArgumentException("The settings path must name a file.", nameof(filePath));
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _time = time ?? throw new ArgumentNullException(nameof(time));
        ArgumentOutOfRangeException.ThrowIfLessThan(saveDelay, TimeSpan.Zero);
        _saveDelay = saveDelay;
    }

    public event EventHandler<SettingsChangedEventArgs>? SettingsChanged;

    public string FilePath { get; }

    /// <summary>Where an invalid settings file is moved to.</summary>
    public string BackupFilePath => FilePath + ".bak";

    /// <summary>Temporary file of the atomic write.</summary>
    public string TemporaryFilePath => FilePath + ".tmp";

    public AppSettings Current => Volatile.Read(ref _current);

    /// <summary>
    /// Reads the file and makes it <see cref="Current"/>, without raising <see cref="SettingsChanged"/>. Meant to be
    /// called once, at startup, before the subscriptions; changes not yet saved are discarded.
    /// </summary>
    public void Load()
    {
        lock (_fileSync)
        {
            var loaded = ReadFile();
            lock (_sync)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                Volatile.Write(ref _current, loaded);
                _dirty = false;
            }
        }
    }

    public void Update(Func<AppSettings, AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);

        AppSettings previous;
        AppSettings current;
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            previous = _current;
            var changed = change(previous)
                ?? throw new InvalidOperationException("The settings change returned null.");
            current = Normalize(changed, "Settings change adjusted");
            Volatile.Write(ref _current, current);
            _dirty = true;
            _timer ??= _time.CreateTimer(_ => SaveFromTimer(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            _timer.Change(_saveDelay, Timeout.InfiniteTimeSpan);
        }

        SettingsChanged?.Invoke(this, new SettingsChangedEventArgs(previous, current));
    }

    public bool Flush()
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
        }

        return Save();
    }

    /// <summary>Stops the delayed save and writes the pending changes. A failure is only logged.</summary>
    public void Dispose()
    {
        ITimer? timer;
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            timer = _timer;
            _timer = null;
        }

        timer?.Dispose();
        Save();
    }

    private AppSettings ReadFile()
    {
        string json;
        try
        {
            if (!File.Exists(FilePath))
            {
                _log.Write($"Settings file '{FilePath}' not found; using the defaults.");
                return AppSettings.Default;
            }

            json = File.ReadAllText(FilePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The file may be valid but locked: it is not moved away.
            _log.Write($"Could not read the settings file '{FilePath}'; using the defaults.", ex);
            return AppSettings.Default;
        }

        var parsed = Parse(json);
        if (parsed is null)
        {
            BackUpInvalidFile();
            return AppSettings.Default;
        }

        if (parsed.Version > AppSettings.CurrentVersion)
        {
            _log.Write($"Settings file version {parsed.Version} is newer than {AppSettings.CurrentVersion}; unknown properties are ignored.");
        }

        var settings = Normalize(parsed, "Settings file adjusted");
        _log.Write($"Settings loaded from '{FilePath}'.");
        return settings;
    }

    private AppSettings? Parse(string json)
    {
        try
        {
            var parsed = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            if (parsed is null)
            {
                _log.Write($"Settings file '{FilePath}' holds no settings object.");
            }

            return parsed;
        }
        catch (JsonException ex)
        {
            _log.Write($"Settings file '{FilePath}' is invalid.", ex);
            return null;
        }
    }

    private void BackUpInvalidFile()
    {
        try
        {
            File.Move(FilePath, BackupFilePath, overwrite: true);
            _log.Write($"Invalid settings file moved to '{BackupFilePath}'; using the defaults.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Write($"Could not move the invalid settings file to '{BackupFilePath}'; using the defaults.", ex);
        }
    }

    private AppSettings Normalize(AppSettings settings, string context)
    {
        var corrections = new List<string>();
        var normalized = AppSettingsNormalizer.Normalize(settings, corrections);
        if (corrections.Count > 0)
        {
            _log.Write($"{context}: {string.Join("; ", corrections)}.");
        }

        return normalized;
    }

    private void SaveFromTimer()
    {
        try
        {
            Save();
        }
        catch (Exception ex)
        {
            // A timer callback has no caller: an unexpected failure is logged instead of ending the process.
            _log.Write("Unexpected failure in the delayed settings save.", ex);
        }
    }

    /// <summary>Writes the current settings when there are unsaved changes. Returns whether nothing is pending.</summary>
    private bool Save()
    {
        lock (_fileSync)
        {
            AppSettings snapshot;
            lock (_sync)
            {
                if (!_dirty)
                {
                    return true;
                }

                snapshot = _current;
                _dirty = false;
            }

            var written = false;
            try
            {
                written = TryWrite(snapshot);
            }
            finally
            {
                if (!written)
                {
                    lock (_sync)
                    {
                        _dirty = true;
                    }
                }
            }

            return written;
        }
    }

    private bool TryWrite(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(_directory);
            using (var stream = new FileStream(TemporaryFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, settings, JsonOptions);
                stream.Flush(flushToDisk: true);
            }

            if (File.Exists(FilePath))
            {
                File.Replace(TemporaryFilePath, FilePath, destinationBackupFileName: null);
            }
            else
            {
                File.Move(TemporaryFilePath, FilePath);
            }

            _log.Write($"Settings saved to '{FilePath}'.");
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Write($"Could not save the settings to '{FilePath}'; retrying on the next change.", ex);
            return false;
        }
    }
}
