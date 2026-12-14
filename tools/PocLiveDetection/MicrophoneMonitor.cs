using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Media.Audio;
using Windows.Win32.System.Com;
using Windows.Win32.System.Variant;

namespace PocLiveDetection;

/// <summary>
/// Lists the processes with an active audio capture session on any active capture endpoint (analysis, section 4.2).
/// It only enumerates sessions: it never opens a capture stream.
/// </summary>
internal sealed class MicrophoneMonitor : IDisposable
{
    private readonly IMMDeviceEnumerator _enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();

    public List<LiveUsage> ReadActive()
    {
        var active = new List<LiveUsage>();
        _enumerator.EnumAudioEndpoints(EDataFlow.eCapture, DEVICE_STATE.DEVICE_STATE_ACTIVE, out var devices);
        try
        {
            devices.GetCount(out var count);
            for (uint i = 0; i < count; i++)
            {
                devices.Item(i, out var device);
                try
                {
                    ReadDevice(device, active);
                }
                finally
                {
                    Marshal.ReleaseComObject(device);
                }
            }
        }
        finally
        {
            Marshal.ReleaseComObject(devices);
        }

        return active;
    }

    public void Dispose() => Marshal.ReleaseComObject(_enumerator);

    private static void ReadDevice(IMMDevice device, List<LiveUsage> active)
    {
        var deviceName = FriendlyName(device);
        device.Activate(typeof(IAudioSessionManager2).GUID, CLSCTX.CLSCTX_ALL, null, out var activated);
        var manager = (IAudioSessionManager2)activated;
        var sessions = manager.GetSessionEnumerator();
        try
        {
            sessions.GetCount(out var count);
            for (var i = 0; i < count; i++)
            {
                sessions.GetSession(i, out var control);
                try
                {
                    var usage = ReadSession((IAudioSessionControl2)control, deviceName);
                    if (usage is not null)
                    {
                        active.Add(usage);
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(control);
                }
            }
        }
        finally
        {
            Marshal.ReleaseComObject(sessions);
            Marshal.ReleaseComObject(manager);
        }
    }

    private static unsafe LiveUsage? ReadSession(IAudioSessionControl2 session, string deviceName)
    {
        AudioSessionState state;
        session.GetState(&state);
        // IsSystemSoundsSession returns S_OK (0) for the "System Sounds" session and S_FALSE otherwise.
        if (state != AudioSessionState.AudioSessionStateActive || session.IsSystemSoundsSession().Value == 0)
        {
            return null;
        }

        session.GetProcessId(out var processId);
        return processId == Environment.ProcessId
            ? null
            : new LiveUsage(LiveDevice.Microphone, deviceName, processId, ProcessNames.Resolve(processId));
    }

    private static unsafe string FriendlyName(IMMDevice device)
    {
        device.OpenPropertyStore(STGM.STGM_READ, out var store);
        try
        {
            var key = PInvoke.PKEY_Device_FriendlyName;
            store.GetValue(&key, out var value);
            try
            {
                return value.vt == VARENUM.VT_LPWSTR ? value.pwszVal.ToString() : "(unnamed capture device)";
            }
            finally
            {
                PInvoke.PropVariantClear(ref value);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }
}
