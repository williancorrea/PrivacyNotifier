using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using CamMicIndicator.Core.Diagnostics;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Media.Audio;
using Windows.Win32.System.Com;
using Windows.Win32.System.Variant;

namespace CamMicIndicator.Core.Detection.Microphone;

/// <summary>
/// Audio capture sessions from WASAPI (Core Audio): the session managers of every active capture endpoint, their
/// sessions and the notifications of endpoints and sessions. It only enumerates sessions and listens: it never
/// initializes nor starts an audio client, so it never opens a microphone.
/// </summary>
/// <remarks>
/// Every member must be called on the same MTA thread (the provider's worker): WASAPI requires it to register the
/// session notifications, and the notifications must not be unregistered from inside a callback.
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "Thin COM wrapper over WASAPI; the logic lives in AudioSessionProvider.")]
public sealed class WasapiAudioSessionSource : IAudioSessionSource
{
    private readonly IDebugLog _log;
    private readonly Dictionary<string, EndpointWatcher> _endpoints = new(StringComparer.OrdinalIgnoreCase);
    private IMMDeviceEnumerator? _enumerator;
    private EndpointNotifications? _endpointNotifications;
    private Action? _onChanged;

    public WasapiAudioSessionSource(IDebugLog log)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
    }

    public void Start(Action onChanged)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        if (_enumerator is not null)
        {
            return;
        }

        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        var notifications = new EndpointNotifications(onChanged, _log);
        try
        {
            enumerator.RegisterEndpointNotificationCallback(notifications);
        }
        catch
        {
            Marshal.ReleaseComObject(enumerator);
            throw;
        }

        _enumerator = enumerator;
        _endpointNotifications = notifications;
        _onChanged = onChanged;
    }

    public IReadOnlyList<AudioSessionInfo> ReadSessions()
    {
        var enumerator = _enumerator ?? throw new InvalidOperationException("The audio session source is not started.");
        var sessions = new List<AudioSessionInfo>();
        var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        enumerator.EnumAudioEndpoints(EDataFlow.eCapture, DEVICE_STATE.DEVICE_STATE_ACTIVE, out var devices);
        try
        {
            devices.GetCount(out var count);
            for (uint i = 0; i < count; i++)
            {
                ReadEndpoint(devices, i, present, sessions);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(devices);
        }

        // Microphones removed or disabled since the last read.
        foreach (var endpointId in _endpoints.Keys.Where(id => !present.Contains(id)).ToList())
        {
            _endpoints[endpointId].Dispose();
            _endpoints.Remove(endpointId);
        }

        return sessions;
    }

    public void Stop()
    {
        var enumerator = _enumerator;
        if (enumerator is null)
        {
            return;
        }

        _enumerator = null;
        _onChanged = null;
        foreach (var endpoint in _endpoints.Values)
        {
            endpoint.Dispose();
        }

        _endpoints.Clear();
        try
        {
            enumerator.UnregisterEndpointNotificationCallback(_endpointNotifications!);
        }
        catch (COMException ex)
        {
            _log.Write("Failed to unregister the audio endpoint notifications.", ex);
        }
        finally
        {
            _endpointNotifications = null;
            Marshal.ReleaseComObject(enumerator);
        }
    }

    public void Dispose() => Stop();

    /// <summary>Reads one endpoint; a failure is logged and the other endpoints are still read.</summary>
    private void ReadEndpoint(IMMDeviceCollection devices, uint index, HashSet<string> present, List<AudioSessionInfo> sessions)
    {
        IMMDevice? device = null;
        try
        {
            devices.Item(index, out device);
            var endpointId = EndpointId(device);
            present.Add(endpointId);
            if (!_endpoints.TryGetValue(endpointId, out var watcher))
            {
                watcher = new EndpointWatcher(device, _onChanged!, _log);
                _endpoints.Add(endpointId, watcher);
                _log.Write($"Watching the audio sessions of '{watcher.Name}'.");
            }

            watcher.Read(device, sessions);
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException)
        {
            _log.Write(string.Create(CultureInfo.InvariantCulture, $"Failed to read capture endpoint #{index}; skipped."), ex);
        }
        finally
        {
            if (device is not null)
            {
                Marshal.ReleaseComObject(device);
            }
        }
    }

    private static unsafe string EndpointId(IMMDevice device)
    {
        device.GetId(out var id);
        try
        {
            return id.ToString();
        }
        finally
        {
            Marshal.FreeCoTaskMem((nint)id.Value);
        }
    }

    /// <summary>
    /// The session manager of one capture endpoint, with its session notification and the sessions being watched.
    /// </summary>
    private sealed class EndpointWatcher : IDisposable
    {
        private readonly IAudioSessionManager2 _manager;
        private readonly SessionNotifications _notifications;
        private readonly Action _onChanged;
        private readonly IDebugLog _log;
        private readonly Dictionary<string, WatchedSession> _sessions = new(StringComparer.Ordinal);

        public EndpointWatcher(IMMDevice device, Action onChanged, IDebugLog log)
        {
            _onChanged = onChanged;
            _log = log;
            Name = FriendlyName(device);
            _manager = Activate(device);
            _notifications = new SessionNotifications(onChanged, log);
            try
            {
                // Registered before the first GetSessionEnumerator, as the documentation asks, to get OnSessionCreated.
                _manager.RegisterSessionNotification(_notifications);
            }
            catch
            {
                Marshal.ReleaseComObject(_manager);
                throw;
            }
        }

        public string Name { get; }

        /// <summary>
        /// Reads the sessions of the endpoint with a session manager activated for this read, then keeps the watched
        /// sessions in step with them: new sessions start being watched, expired or vanished ones are released.
        /// </summary>
        /// <remarks>
        /// The long-lived <see cref="_manager"/> only delivers <c>OnSessionCreated</c>: its enumerator keeps a stale
        /// collection (the documentation warns about it, and in the manual tests a second Meet call on the same Chrome
        /// process was never seen), so the sessions and their states always come from a fresh manager, as in the PoC.
        /// </remarks>
        public void Read(IMMDevice device, List<AudioSessionInfo> sessions)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var manager = Activate(device);
            try
            {
                var enumerator = manager.GetSessionEnumerator();
                try
                {
                    enumerator.GetCount(out var count);
                    for (var i = 0; i < count; i++)
                    {
                        enumerator.GetSession(i, out var control);
                        ReadSession(control, seen, sessions);
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(enumerator);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(manager);
            }

            foreach (var instanceId in _sessions.Keys.Where(id => !seen.Contains(id)).ToList())
            {
                _sessions[instanceId].Dispose();
                _sessions.Remove(instanceId);
            }
        }

        public void Dispose()
        {
            foreach (var session in _sessions.Values)
            {
                session.Dispose();
            }

            _sessions.Clear();
            try
            {
                _manager.UnregisterSessionNotification(_notifications);
            }
            catch (COMException ex)
            {
                // Expected when the microphone was removed (the endpoint is already invalidated).
                _log.Write($"Failed to unregister the session notifications of '{Name}'.", ex);
            }
            finally
            {
                Marshal.ReleaseComObject(_manager);
            }
        }

        /// <summary>
        /// Reads one session of the fresh enumeration. A session not watched yet keeps this reference and gets its
        /// events registered (so its next state change is notified); otherwise the reference is released. A session
        /// that cannot be read is logged and skipped.
        /// </summary>
        private void ReadSession(IAudioSessionControl control, HashSet<string> seen, List<AudioSessionInfo> sessions)
        {
            var keep = false;
            try
            {
                var session = (IAudioSessionControl2)control;
                var state = State(session);
                if (state == AudioSessionStatus.Expired)
                {
                    return;
                }

                session.GetProcessId(out var processId);

                // IsSystemSoundsSession returns S_OK (0) for the "System Sounds" session and S_FALSE otherwise.
                var isSystemSounds = session.IsSystemSoundsSession().Value == 0;
                var instanceId = InstanceId(session);
                seen.Add(instanceId);
                sessions.Add(new AudioSessionInfo(Name, (int)processId, state, isSystemSounds));
                if (!_sessions.ContainsKey(instanceId))
                {
                    _sessions.Add(instanceId, new WatchedSession(session, new SessionEvents(_onChanged, _log)));
                    keep = true;
                }
            }
            catch (Exception ex) when (ex is COMException or InvalidCastException)
            {
                _log.Write($"Failed to read an audio session of '{Name}'; skipped.", ex);
            }
            finally
            {
                if (!keep)
                {
                    Marshal.ReleaseComObject(control);
                }
            }
        }

        private static IAudioSessionManager2 Activate(IMMDevice device)
        {
            device.Activate(typeof(IAudioSessionManager2).GUID, CLSCTX.CLSCTX_ALL, null, out var activated);
            return (IAudioSessionManager2)activated;
        }

        private static AudioSessionStatus State(IAudioSessionControl2 control)
        {
            control.GetState(out var state);
            return state switch
            {
                AudioSessionState.AudioSessionStateActive => AudioSessionStatus.Active,
                AudioSessionState.AudioSessionStateInactive => AudioSessionStatus.Inactive,
                _ => AudioSessionStatus.Expired,
            };
        }

        private static unsafe string InstanceId(IAudioSessionControl2 control)
        {
            control.GetSessionInstanceIdentifier(out var id);
            try
            {
                return id.ToString();
            }
            finally
            {
                Marshal.FreeCoTaskMem((nint)id.Value);
            }
        }

        private static unsafe string FriendlyName(IMMDevice device)
        {
            try
            {
                device.OpenPropertyStore(STGM.STGM_READ, out var store);
                try
                {
                    var key = PInvoke.PKEY_Device_FriendlyName;
                    store.GetValue(&key, out var value);
                    try
                    {
                        return value.vt == VARENUM.VT_LPWSTR ? value.pwszVal.ToString() : "(unnamed microphone)";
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
            catch (COMException)
            {
                return "(unknown microphone)";
            }
        }
    }

    /// <summary>A session with its registered events; disposing unregisters them and releases the session.</summary>
    private sealed class WatchedSession : IDisposable
    {
        private readonly SessionEvents _events;

        public WatchedSession(IAudioSessionControl2 control, SessionEvents events)
        {
            control.RegisterAudioSessionNotification(events);
            Control = control;
            _events = events;
        }

        public IAudioSessionControl2 Control { get; }

        public void Dispose()
        {
            try
            {
                Control.UnregisterAudioSessionNotification(_events);
            }
            catch (COMException)
            {
                // The session is already gone; nothing left to unregister.
            }
            finally
            {
                Marshal.ReleaseComObject(Control);
            }
        }
    }

    /// <summary>Calls the change callback without letting an exception go back into native code.</summary>
    private static void Notify(Action onChanged, IDebugLog log)
    {
        try
        {
            onChanged();
        }
        catch (Exception ex)
        {
            log.Write("Failed to handle an audio notification.", ex);
        }
    }

    /// <summary>Microphones added, removed, enabled or disabled. Called on a system thread.</summary>
    [ComVisible(true)]
    private sealed class EndpointNotifications(Action onChanged, IDebugLog log) : IMMNotificationClient
    {
        void IMMNotificationClient.OnDeviceStateChanged(PCWSTR pwstrDeviceId, DEVICE_STATE dwNewState) => Notify(onChanged, log);

        void IMMNotificationClient.OnDeviceAdded(PCWSTR pwstrDeviceId) => Notify(onChanged, log);

        void IMMNotificationClient.OnDeviceRemoved(PCWSTR pwstrDeviceId) => Notify(onChanged, log);

        void IMMNotificationClient.OnDefaultDeviceChanged(EDataFlow flow, ERole role, PCWSTR pwstrDefaultDeviceId)
        {
            // The default microphone does not change which sessions are capturing.
        }

        void IMMNotificationClient.OnPropertyValueChanged(PCWSTR pwstrDeviceId, PROPERTYKEY key)
        {
            // Property changes (names, formats) do not change which sessions are capturing.
        }
    }

    /// <summary>New sessions on one endpoint. Called on a system thread.</summary>
    [ComVisible(true)]
    private sealed class SessionNotifications(Action onChanged, IDebugLog log) : IAudioSessionNotification
    {
        void IAudioSessionNotification.OnSessionCreated(IAudioSessionControl NewSession)
        {
            // Only a signal: the next read finds the session through a fresh enumeration.
            try
            {
                Marshal.ReleaseComObject(NewSession);
            }
            catch (ArgumentException ex)
            {
                log.Write("Failed to release a new audio session reference.", ex);
            }

            Notify(onChanged, log);
        }
    }

    /// <summary>State changes of one session. Called on a system thread.</summary>
    [ComVisible(true)]
    private sealed class SessionEvents(Action onChanged, IDebugLog log) : IAudioSessionEvents
    {
        void IAudioSessionEvents.OnStateChanged(AudioSessionState NewState) => Notify(onChanged, log);

        void IAudioSessionEvents.OnSessionDisconnected(AudioSessionDisconnectReason DisconnectReason) => Notify(onChanged, log);

        unsafe void IAudioSessionEvents.OnDisplayNameChanged(PCWSTR NewDisplayName, Guid* EventContext)
        {
            // Not relevant to the usage.
        }

        unsafe void IAudioSessionEvents.OnIconPathChanged(PCWSTR NewIconPath, Guid* EventContext)
        {
            // Not relevant to the usage.
        }

        unsafe void IAudioSessionEvents.OnSimpleVolumeChanged(float NewVolume, BOOL NewMute, Guid* EventContext)
        {
            // Muting a session does not end the capture (known limitation, analysis 4.5).
        }

        unsafe void IAudioSessionEvents.OnChannelVolumeChanged(uint ChannelCount, float[] NewChannelVolumeArray, uint ChangedChannel, Guid* EventContext)
        {
            // Not relevant to the usage.
        }

        unsafe void IAudioSessionEvents.OnGroupingParamChanged(Guid* NewGroupingParam, Guid* EventContext)
        {
            // Not relevant to the usage.
        }
    }
}
