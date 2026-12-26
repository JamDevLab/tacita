namespace Tacita.Core;

/// <summary>
/// Owns the intended and observed microphone state and reconciles them with the device.
/// Every device access runs under one lock, so notifications arriving on COM threads
/// cannot interleave with a toggle. Events are raised outside the lock.
/// </summary>
public sealed class MuteCoordinator : IDisposable
{
    private readonly IMicTargetFactory _factory;
    private readonly MuteCoordinatorOptions _options;
    private readonly ITacitaLog _log;
    private readonly TimeProvider _clock;
    private readonly object _gate = new();

    private IMicTarget? _target;
    private MicState _desired = MicState.Unmuted;
    private MicState _actual = MicState.Unknown;
    private string? _lastError;
    private DateTimeOffset _lastWriteAt = DateTimeOffset.MinValue;
    private bool _enforceMute;
    private bool _pushToTalkActive;
    private MicState _pushToTalkRestore = MicState.Unmuted;
    private bool _disposed;

    // Microphones Tacita muted and has not opened again. After a device switch the old one is still in here.
    private readonly HashSet<string> _mutedByUs = new(StringComparer.OrdinalIgnoreCase);

    public MuteCoordinator(
        IMicTargetFactory factory,
        ITacitaLog log,
        MuteCoordinatorOptions? options = null,
        TimeProvider? clock = null)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _options = options ?? MuteCoordinatorOptions.Default;
        _clock = clock ?? TimeProvider.System;
        _enforceMute = _options.EnforceMute;
        UnmuteOnDispose = _options.UnmuteOnDispose;
    }

    /// <summary>
    /// Re-apply mute when something else unmutes the microphone. Can be changed at runtime.
    /// </summary>
    public bool EnforceMute
    {
        get => _enforceMute;
        set => _enforceMute = value;
    }

    /// <summary>Open the microphone on dispose. Switched off before a restart, so a muted microphone stays muted.</summary>
    public bool UnmuteOnDispose { get; set; }

    /// <summary>Raised after a state change that is worth showing to the user.</summary>
    public event EventHandler<MuteSnapshot>? Changed;

    /// <summary>Current desired and observed state.</summary>
    public MuteSnapshot Snapshot
    {
        get
        {
            lock (_gate)
            {
                return BuildSnapshot();
            }
        }
    }

    /// <summary>Adopts the device state and starts tracking it.</summary>
    public void Start()
    {
        Execute(() =>
        {
            AcquireTarget();
            RefreshActual();
            _desired = _options.Start switch
            {
                StartState.Muted => MicState.Muted,
                StartState.Unmuted => MicState.Unmuted,
                _ => _actual == MicState.Unknown ? MicState.Unmuted : _actual,
            };
            ApplyDesired(force: _options.Start != StartState.Adopt);
            _log.Info($"Started: desired={_desired}, actual={_actual}, device={_target?.DisplayName ?? "none"}.");
            return BuildSnapshot();
        });
    }

    /// <summary>Flips the microphone between muted and open.</summary>
    public void Toggle()
    {
        Execute(() =>
        {
            // A deliberate click wins over a push-to-talk hold that is still in progress.
            _pushToTalkActive = false;
            EnsureTarget();
            RefreshActual();
            _desired = _actual == MicState.Muted ? MicState.Unmuted : MicState.Muted;
            ApplyDesired(force: true);
            OpenLeftBehind();
            return BuildSnapshot();
        });
    }

    /// <summary>Mutes or opens the microphone. No-op when the state is already the requested one.</summary>
    public void SetMuted(bool muted)
    {
        Execute(() =>
        {
            // A deliberate click wins over a push-to-talk hold that is still in progress.
            _pushToTalkActive = false;
            var wanted = muted ? MicState.Muted : MicState.Unmuted;
            var before = _actual;
            EnsureTarget();
            RefreshActual();
            if (_desired == wanted && _actual == wanted && before == wanted)
            {
                return null;
            }

            _desired = wanted;
            ApplyDesired(force: true);
            OpenLeftBehind();
            return BuildSnapshot();
        });
    }

    /// <summary>
    /// Push-to-talk key pressed: opens the microphone and remembers the previous intent,
    /// so a key that was held while manually unmuted does not mute on release.
    /// </summary>
    public void BeginPushToTalk()
    {
        Execute(() =>
        {
            if (_pushToTalkActive)
            {
                return null;
            }

            _pushToTalkActive = true;
            _pushToTalkRestore = _desired;
            _desired = MicState.Unmuted;

            // The user is explicitly holding the key, so opening the mic is intended
            // even if another app muted it. Unsolicited unmutes are still never fought.
            EnsureTarget();
            RefreshActual();
            ApplyDesired(force: true);
            return BuildSnapshot();
        });
    }

    /// <summary>
    /// Push-to-talk key released: returns to the state that was active before the key was
    /// held. Releasing while muted always re-applies mute, even when enforcement is off.
    /// </summary>
    public void EndPushToTalk()
    {
        Execute(() =>
        {
            if (!_pushToTalkActive)
            {
                return null;
            }

            _pushToTalkActive = false;
            _desired = _pushToTalkRestore;

            if (_desired == MicState.Unmuted)
            {
                return BuildSnapshot();
            }

            EnsureTarget();
            RefreshActual();
            ApplyDesired(force: true);
            return BuildSnapshot();
        });
    }

    /// <summary>
    /// Called when the endpoint reports a change we did not make (another app, the OS mixer,
    /// or an app that muting/unmuting itself). Re-reads the device and enforces mute if needed.
    /// </summary>
    public void OnExternalChange()
    {
        Execute(() =>
        {
            var before = BuildSnapshot();
            EnsureTarget();
            RefreshActual();
            ApplyDesired(force: false);
            var after = BuildSnapshot();
            return after == before ? null : after;
        });
    }

    /// <summary>
    /// Called when a default device or the state of any audio device changed, also for devices
    /// Tacita does not control.
    /// </summary>
    public void OnDeviceChanged()
    {
        Execute(() =>
        {
            var previousId = BuildSnapshot().DeviceId;
            AcquireTarget();
            OpenLeftBehind(); // a microphone that was unplugged when the user unmuted may be back
            RefreshActual();

            var sameDevice = previousId is not null && previousId == BuildSnapshot().DeviceId;
            if (sameDevice && !(_enforceMute && _desired == MicState.Muted))
            {
                // Some other device changed. What an app did to this microphone stays as it is.
            }
            else if (_desired == MicState.Muted || _pushToTalkActive)
            {
                ApplyDesired(force: true);
            }
            else if (_actual != MicState.Unknown)
            {
                // A new device starts in whatever state it is in. Show that, do not change it.
                _desired = _actual;
            }

            _log.Info($"Capture device changed: device={_target?.DisplayName ?? "none"}, actual={_actual}.");
            return BuildSnapshot();
        });
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            if (UnmuteOnDispose)
            {
                try
                {
                    EnsureTarget();
                    RefreshActual();
                    if (_target is not null)
                    {
                        if (_actual != MicState.Unmuted)
                        {
                            _target.SetMuted(false);
                            _actual = _target.IsMuted ? MicState.Muted : MicState.Unmuted;
                            if (_actual == MicState.Unmuted)
                            {
                                _log.Info("Microphone left open on exit.");
                            }
                            else
                            {
                                _log.Warn("Microphone could not be opened on exit.");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _log.Error("Could not open the microphone on exit.", ex);
                }

                _pushToTalkActive = false;
                _desired = MicState.Unmuted;
                OpenLeftBehind();
            }

            DropTarget();
        }
    }

    private void Execute(Func<MuteSnapshot?> work)
    {
        MuteSnapshot? snapshot;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            snapshot = work();
        }

        if (snapshot is not null)
        {
            Raise(snapshot);
        }
    }

    private bool EnsureTarget()
    {
        if (_target is not null)
        {
            return true;
        }

        try
        {
            _target = _factory.Create();
        }
        catch (Exception ex)
        {
            _lastError = ex.Message;
            _log.Error("Could not resolve a capture device.", ex);
            return false;
        }

        if (_target is null)
        {
            _lastError = "No capture device found.";
            _log.Warn(_lastError);
            return false;
        }

        _lastError = null;
        return true;
    }

    private void AcquireTarget()
    {
        DropTarget();
        EnsureTarget();
    }

    private void DropTarget()
    {
        var target = _target;
        _target = null;
        if (target is null)
        {
            return;
        }

        try
        {
            target.Dispose();
        }
        catch (Exception ex)
        {
            _log.Warn($"Could not release the capture device: {ex.Message}");
        }
    }

    private void RefreshActual()
    {
        if (!ReadActual() && _target is not null)
        {
            // The handle can be stale, for example after the Windows audio service restarted.
            AcquireTarget();
            ReadActual();
        }
    }

    private bool ReadActual()
    {
        if (_target is null)
        {
            _actual = MicState.Unknown;
            return false;
        }

        try
        {
            _actual = _target.IsMuted ? MicState.Muted : MicState.Unmuted;
            _lastError = null;
            return true;
        }
        catch (Exception ex)
        {
            _actual = MicState.Unknown;
            _lastError = ex.Message;
            _log.Error("Could not read the microphone state.", ex);
            return false;
        }
    }

    private void ApplyDesired(bool force)
    {
        if (_target is null || _desired == MicState.Unknown)
        {
            return;
        }

        var desiredMuted = _desired == MicState.Muted;

        if (!force)
        {
            if (_actual == _desired)
            {
                return;
            }

            // Never fight an app or the user that deliberately mutes the mic.
            if (!desiredMuted)
            {
                return;
            }

            if (!_enforceMute)
            {
                return;
            }

            if (_clock.GetUtcNow() - _lastWriteAt < _options.MinEnforceInterval)
            {
                return;
            }
        }

        _lastWriteAt = _clock.GetUtcNow();

        try
        {
            if (desiredMuted && _actual == MicState.Unmuted)
            {
                _mutedByUs.Add(_target.Id);
            }

            _target.SetMuted(desiredMuted);
            _actual = _target.IsMuted ? MicState.Muted : MicState.Unmuted;
            _lastError = null;

            if (_actual != _desired)
            {
                _lastError = "Microphone reported a different state after the change.";
                _log.Warn($"Write of {_desired} was not confirmed; device reports {_actual}.");
            }
            else
            {
                if (!desiredMuted)
                {
                    _mutedByUs.Remove(_target.Id);
                }

                _log.Info($"Microphone set to {_desired}.");
            }
        }
        catch (Exception ex)
        {
            _actual = MicState.Unknown;
            _lastError = ex.Message;
            _log.Error($"Could not set the microphone to {_desired}.", ex);
            DropTarget();
        }
    }

    /// <summary>
    /// Opens every microphone Tacita muted, also those it no longer controls after a device switch.
    /// Only once the user wants sound: an app may still record from the old microphone. Push-to-talk
    /// does not count, because releasing the key mutes the current microphone only.
    /// </summary>
    private void OpenLeftBehind()
    {
        if (_desired != MicState.Unmuted || _pushToTalkActive)
        {
            return;
        }

        foreach (var id in _mutedByUs.ToArray())
        {
            try
            {
                using var target = _factory.Open(id);
                if (target is null)
                {
                    continue; // unplugged; tried again on the next device change
                }

                target.SetMuted(false);
                _mutedByUs.Remove(id);
            }
            catch (Exception ex)
            {
                _log.Warn($"Could not open a microphone muted earlier: {ex.Message}");
            }
        }
    }

    private MuteSnapshot BuildSnapshot()
    {
        string? id = null;
        string? name = null;

        if (_target is not null)
        {
            try
            {
                id = _target.Id;
                name = _target.DisplayName;
            }
            catch (Exception ex)
            {
                _lastError ??= ex.Message;
            }
        }

        return new MuteSnapshot(_desired, _actual, id, name, _lastError);
    }

    private void Raise(MuteSnapshot snapshot)
    {
        var handler = Changed;
        if (handler is null)
        {
            return;
        }

        try
        {
            handler(this, snapshot);
        }
        catch (Exception ex)
        {
            _log.Error("A state change handler threw.", ex);
        }
    }
}
