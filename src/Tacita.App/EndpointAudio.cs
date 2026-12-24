using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using Tacita.Core;

namespace Tacita.App;

/// <summary>
/// A capture endpoint driven through the Windows Core Audio API. State is always read back
/// from the endpoint, never cached.
/// </summary>
internal sealed class EndpointAudioTarget : IMicTarget
{
    private readonly MMDevice _device;
    private readonly AudioEndpointVolume _volume;
    private bool _disposed;

    public EndpointAudioTarget(MMDevice device)
    {
        _device = device;
        _volume = device.AudioEndpointVolume;
        _volume.OnVolumeNotification += OnVolumeNotification;
    }

    /// <summary>Raised when any app or the OS changes the endpoint mute state.</summary>
    public event EventHandler? ExternalChange;

    public string Id => _device.ID;

    public string DisplayName => _device.FriendlyName;

    public bool IsMuted => _volume.Mute;

    public void SetMuted(bool muted) => _volume.Mute = muted;

    private void OnVolumeNotification(AudioVolumeNotificationData data) =>
        ExternalChange?.Invoke(this, EventArgs.Empty);

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        try
        {
            _volume.OnVolumeNotification -= OnVolumeNotification;
        }
        catch
        {
            // The device may already be gone.
        }

        try
        {
            _device.Dispose();
        }
        catch
        {
        }
    }
}

/// <summary>Resolves the default communications microphone, falling back to the multimedia default.</summary>
internal sealed class SoundEndpointTargetFactory : IMicTargetFactory, IDisposable
{
    private static readonly Role[] CaptureRoles = { Role.Communications, Role.Multimedia };

    private readonly ITacitaLog _log;
    private readonly MMDeviceEnumerator _enumerator;
    private readonly NotificationClient _client;
    private string? _preferredDeviceId;
    private bool _disposed;

    public SoundEndpointTargetFactory(ITacitaLog log)
    {
        _log = log;
        _enumerator = new MMDeviceEnumerator();
        _client = new NotificationClient(this, log);

        try
        {
            var result = _enumerator.RegisterEndpointNotificationCallback(_client);
            if (result != 0)
            {
                _log.Warn($"Endpoint notifications not registered (HRESULT 0x{result:X8}).");
            }
        }
        catch (Exception ex)
        {
            // Device changes are then detected on the next mute change or restart.
            _log.Warn($"Endpoint notifications not available: {ex.Message}");
        }
    }

    public void SetPreferredDevice(string? deviceId)
    {
        _preferredDeviceId = string.IsNullOrWhiteSpace(deviceId) ? null : deviceId;
    }

    /// <summary>Raised on a COM thread when another app changes the endpoint volume or mute state.</summary>
    public event EventHandler? VolumeChanged;

    /// <summary>Raised on a COM thread when the default or a device state changes.</summary>
    public event EventHandler? DeviceChanged;

    public IMicTarget? Create()
    {
        // Try preferred device first
        if (!string.IsNullOrWhiteSpace(_preferredDeviceId))
        {
            try
            {
                var device = _enumerator.GetDevice(_preferredDeviceId);
                if (device.DataFlow == DataFlow.Capture && device.State == DeviceState.Active)
                {
                    var target = new EndpointAudioTarget(device);
                    target.ExternalChange += (_, _) => VolumeChanged?.Invoke(this, EventArgs.Empty);
                    _log.Info($"Controlling preferred capture device '{target.DisplayName}'.");
                    return target;
                }
                else
                {
                    _log.Warn($"Preferred device {_preferredDeviceId} not available, falling back to default.");
                }
            }
            catch (Exception ex)
            {
                _log.Warn($"Could not open preferred device {_preferredDeviceId}: {ex.Message}");
            }
        }

        // Fall back to default roles
        foreach (var role in CaptureRoles)
        {
            MMDevice device;
            try
            {
                device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, role);
            }
            catch (Exception ex)
            {
                _log.Info($"No default capture device for role {role}: {ex.Message}");
                continue;
            }

            var target = new EndpointAudioTarget(device);
            target.ExternalChange += (_, _) => VolumeChanged?.Invoke(this, EventArgs.Empty);
            _log.Info($"Controlling capture device '{target.DisplayName}' ({role}).");
            return target;
        }

        return null;
    }

    public IMicTarget? Open(string id)
    {
        var device = _enumerator.GetDevice(id);
        if (device.State == DeviceState.Active)
        {
            return new EndpointAudioTarget(device);
        }

        device.Dispose();
        return null;
    }

    /// <summary>Returns all active capture devices for the settings UI.</summary>
    public IReadOnlyList<(string Id, string Name)> GetCaptureDevices()
    {
        var list = new List<(string, string)>();
        try
        {
            var devices = _enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);
            foreach (var device in devices)
            {
                list.Add((device.ID, device.FriendlyName));
                device.Dispose();
            }
        }
        catch (Exception ex)
        {
            _log.Warn($"Could not enumerate capture devices: {ex.Message}");
        }
        return list;
    }

    internal void NotifyDeviceChanged()
    {
        DeviceChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        try
        {
            _enumerator.UnregisterEndpointNotificationCallback(_client);
        }
        catch
        {
        }

        try
        {
            _enumerator.Dispose();
        }
        catch
        {
        }
    }

    private sealed class NotificationClient : IMMNotificationClient
    {
        private readonly SoundEndpointTargetFactory _factory;
        private readonly ITacitaLog _log;

        public NotificationClient(SoundEndpointTargetFactory factory, ITacitaLog log)
        {
            _factory = factory;
            _log = log;
        }

        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
        {
            if (flow == DataFlow.Capture)
            {
                Raise($"default capture device is now {defaultDeviceId}");
            }
        }

        public void OnDeviceAdded(string deviceId)
        {
        }

        public void OnDeviceRemoved(string deviceId) => Raise($"device removed ({deviceId})");

        public void OnDeviceStateChanged(string deviceId, DeviceState newState) =>
            Raise($"device state {newState} ({deviceId})");

        public void OnPropertyValueChanged(string deviceId, PropertyKey key)
        {
        }

        private void Raise(string reason)
        {
            _log.Info($"Audio notification: {reason}.");
            _factory.NotifyDeviceChanged();
        }
    }
}
