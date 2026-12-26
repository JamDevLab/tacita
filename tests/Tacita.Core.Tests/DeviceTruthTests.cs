using Tacita.Core;
using Xunit;

namespace Tacita.Core.Tests;

/// <summary>Windows reports device changes for every endpoint, and a read can fail or be out of date.</summary>
public sealed class DeviceTruthTests
{
    private readonly FakeTarget _mic = new();
    private readonly FakeFactory _factory;
    private readonly ManualTime _clock = new();

    public DeviceTruthTests() => _factory = new FakeFactory { Target = _mic };

    private MuteCoordinator Started(bool enforceMute = true, bool unmuteOnDispose = false)
    {
        var coordinator = new MuteCoordinator(
            _factory,
            new NullLog(),
            new MuteCoordinatorOptions { EnforceMute = enforceMute, UnmuteOnDispose = unmuteOnDispose },
            _clock);
        coordinator.Start();
        return coordinator;
    }

    [Fact]
    public void An_unrelated_device_change_does_not_turn_another_apps_mute_into_ours()
    {
        using var coordinator = Started();
        _mic.Muted = true; // a call app mutes
        coordinator.OnExternalChange();
        coordinator.OnDeviceChanged(); // headphones are plugged in, the microphone is the same

        _mic.Muted = false; // the call app opens it again
        _clock.Advance(TimeSpan.FromSeconds(1));
        coordinator.OnExternalChange();

        Assert.False(_mic.Muted);
    }

    [Fact]
    public void An_unrelated_device_change_does_not_mute_when_enforcement_is_off()
    {
        using var coordinator = Started(enforceMute: false);
        coordinator.SetMuted(true);
        _mic.Muted = false;
        coordinator.OnExternalChange();

        coordinator.OnDeviceChanged();

        Assert.False(_mic.Muted);
    }

    [Fact]
    public void A_new_device_opens_while_the_push_to_talk_key_is_held()
    {
        using var coordinator = Started();
        coordinator.SetMuted(true);
        coordinator.BeginPushToTalk();
        var headset = new FakeTarget { Id = "headset", Muted = true };
        _factory.Target = headset;

        coordinator.OnDeviceChanged();
        Assert.False(headset.Muted);

        coordinator.EndPushToTalk();
        Assert.True(headset.Muted);
    }

    [Fact]
    public void Mute_is_written_when_the_device_was_opened_without_a_notification()
    {
        using var coordinator = Started();
        coordinator.SetMuted(true);
        _mic.Muted = false;

        coordinator.SetMuted(true);

        Assert.True(_mic.Muted);
    }

    [Fact]
    public void Dispose_opens_a_microphone_that_was_muted_without_a_notification()
    {
        var coordinator = Started(unmuteOnDispose: true);
        _mic.Muted = true;

        coordinator.Dispose();

        Assert.False(_mic.Muted);
    }

    [Fact]
    public void A_stale_device_is_opened_again_on_the_first_press()
    {
        using var coordinator = Started();
        _mic.ThrowOnRead = true; // for example after the Windows audio service restarted
        _mic.ThrowOnWrite = true;
        var fresh = new FakeTarget();
        _factory.Target = fresh;

        coordinator.Toggle();

        Assert.True(fresh.Muted);
        Assert.Equal(MicState.Muted, coordinator.Snapshot.Actual);
    }

    [Fact]
    public void A_restart_leaves_the_microphone_muted()
    {
        var coordinator = Started(unmuteOnDispose: true);
        coordinator.SetMuted(true);

        coordinator.UnmuteOnDispose = false;
        coordinator.Dispose();

        Assert.True(_mic.Muted);
    }
}
