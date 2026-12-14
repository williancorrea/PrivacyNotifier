using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace PocDetection;

/// <summary>
/// Waits for changes in the consent store keys using RegNotifyChangeKeyValue, with a safety poll.
/// </summary>
internal sealed partial class ConsentStoreWatcher : IDisposable
{
    public const string PollTrigger = "poll";

    private const uint RegNotifyChangeName = 0x00000001;
    private const uint RegNotifyChangeLastSet = 0x00000004;
    private const uint RegNotifyThreadAgnostic = 0x10000000;
    private const int ErrorSuccess = 0;

    private readonly List<Watch> _watches = [];
    private readonly Output _output;

    public ConsentStoreWatcher(ConsentStoreLocation location, Output output)
    {
        _output = output;
        foreach (var (hiveName, root) in location.Hives)
        {
            foreach (var (_, capability) in ConsentStoreLocation.Capabilities)
            {
                _watches.Add(new Watch($@"{hiveName}\{capability}", root, location.CapabilityPath(capability)));
            }
        }
    }

    /// <summary>
    /// Blocks until a watched key changes, the poll interval elapses or <paramref name="cancel"/> is set.
    /// </summary>
    /// <returns>The name of the key that changed, <see cref="PollTrigger"/>, or null when cancelled.</returns>
    public string? WaitForChange(TimeSpan pollInterval, WaitHandle cancel)
    {
        foreach (var watch in _watches.Where(w => !w.IsArmed))
        {
            watch.TryArm(_output);
        }

        var armed = _watches.Where(w => w.IsArmed).ToList();
        WaitHandle[] handles = [cancel, .. armed.Select(w => w.Signal)];

        var index = WaitHandle.WaitAny(handles, pollInterval);
        if (index == 0)
        {
            return null;
        }

        if (index == WaitHandle.WaitTimeout)
        {
            return PollTrigger;
        }

        // The notification is consumed once signaled: re-arm right away, before the caller re-reads,
        // so a change that happens during the read is not lost.
        var triggered = armed[index - 1];
        triggered.Disarm();
        triggered.TryArm(_output);
        return triggered.Name;
    }

    public void Dispose()
    {
        foreach (var watch in _watches)
        {
            watch.Dispose();
        }
    }

    [LibraryImport("advapi32.dll")]
    private static partial int RegNotifyChangeKeyValue(
        SafeRegistryHandle hKey,
        [MarshalAs(UnmanagedType.Bool)] bool bWatchSubtree,
        uint dwNotifyFilter,
        SafeWaitHandle hEvent,
        [MarshalAs(UnmanagedType.Bool)] bool fAsynchronous);

    private sealed class Watch(string name, RegistryKey root, string path) : IDisposable
    {
        private RegistryKey? _key;
        private bool _reportedMissing;
        private bool _reportedWatching;

        public string Name { get; } = name;

        public AutoResetEvent Signal { get; } = new(initialState: false);

        public bool IsArmed { get; private set; }

        public void TryArm(Output output)
        {
            _key ??= TryOpen(output);
            if (_key is null)
            {
                return;
            }

            var result = RegNotifyChangeKeyValue(
                _key.Handle,
                bWatchSubtree: true,
                RegNotifyChangeName | RegNotifyChangeLastSet | RegNotifyThreadAgnostic,
                Signal.SafeWaitHandle,
                fAsynchronous: true);

            if (result != ErrorSuccess)
            {
                // Usually ERROR_KEY_DELETED: reopen on the next attempt.
                output.Warn($"Cannot watch {Name} (error {result}); will retry.");
                CloseKey();
                return;
            }

            IsArmed = true;
            if (!_reportedWatching)
            {
                output.Info($"Watching {Name}");
                _reportedWatching = true;
            }
        }

        public void Disarm() => IsArmed = false;

        public void Dispose()
        {
            CloseKey();
            Signal.Dispose();
        }

        private RegistryKey? TryOpen(Output output)
        {
            RegistryKey? key;
            try
            {
                key = root.OpenSubKey(path, writable: false);
            }
            catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
            {
                output.Warn($"Cannot open {Name}: {ex.Message}");
                return null;
            }

            if (key is null && !_reportedMissing)
            {
                output.Info($"{Name} does not exist; it is checked again on every poll.");
                _reportedMissing = true;
            }

            return key;
        }

        private void CloseKey()
        {
            IsArmed = false;
            _key?.Dispose();
            _key = null;
        }
    }
}
