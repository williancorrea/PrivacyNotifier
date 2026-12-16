using CamMicIndicator.Core.Diagnostics;

namespace CamMicIndicator.Core.Notifications;

/// <summary>
/// PNG files of the app icons shown on the toasts (ATV-23): a toast takes its logo from a file, not from memory. One
/// file per app in a folder of the app under <c>%LOCALAPPDATA%</c> (RNF02), written once and deleted on exit
/// (<see cref="DeleteAll"/>); the startup deletes what a crash left behind.
/// </summary>
/// <remarks>Thread-safe: the toasts are shown from the timer thread of the <see cref="NotificationService"/>.</remarks>
/// <param name="folder">Folder of the files; created on the first write.</param>
/// <param name="log">Debug log.</param>
public sealed class ToastIconFiles(string folder, IDebugLog log)
{
    private const string Extension = ".png";

    private readonly string _folder = string.IsNullOrWhiteSpace(folder)
        ? throw new ArgumentException("The folder of the toast icons is required.", nameof(folder))
        : folder;

    private readonly IDebugLog _log = log ?? throw new ArgumentNullException(nameof(log));
    private readonly Lock _sync = new();
    private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);

    /// <summary>Folder of the files.</summary>
    public string Folder => _folder;

    /// <summary>
    /// The file of the icon of <paramref name="appId"/>, written by <paramref name="writePng"/> the first time. Returns
    /// null when <paramref name="writePng"/> has no image (it returns false) or the file cannot be written; a failure is
    /// logged and tried again on the next toast.
    /// </summary>
    /// <param name="appId">App of the toast (see <see cref="Domain.AppIds"/>).</param>
    /// <param name="writePng">Writes the icon as PNG to the stream; false when the app has no icon.</param>
    public string? GetOrCreate(string appId, Func<Stream, bool> writePng)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appId);
        ArgumentNullException.ThrowIfNull(writePng);

        lock (_sync)
        {
            if (_files.TryGetValue(appId, out var existing))
            {
                return existing;
            }

            var path = Path.Combine(_folder, NotificationService.TagFor(appId) + Extension);
            try
            {
                Directory.CreateDirectory(_folder);
                bool written;
                using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read))
                {
                    written = writePng(stream);
                }

                if (!written)
                {
                    File.Delete(path);
                    return null;
                }

                _files.Add(appId, path);
                return path;
            }
            catch (Exception ex)
            {
                _log.Write($"Could not write the toast icon of '{appId}'; the toast goes without it.", ex);
                TryDelete(path);
                return null;
            }
        }
    }

    /// <summary>Deletes the folder and every icon in it. Failures are logged, never thrown.</summary>
    public void DeleteAll()
    {
        lock (_sync)
        {
            _files.Clear();
            try
            {
                if (Directory.Exists(_folder))
                {
                    Directory.Delete(_folder, recursive: true);
                    _log.Write("Toast icons deleted.");
                }
            }
            catch (Exception ex)
            {
                _log.Write($"Could not delete the toast icons in '{_folder}'.", ex);
            }
        }
    }

    private void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex)
        {
            _log.Write($"Could not delete the partial toast icon '{path}'.", ex);
        }
    }
}
