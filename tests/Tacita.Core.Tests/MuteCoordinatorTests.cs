using Tacita.Core;
using Xunit;

namespace Tacita.Core.Tests;

public sealed class MuteCoordinatorTests
{
    private sealed record Harness(
        MuteCoordinator Coordinator,
        FakeFactory Factory,
        FakeTarget Target,
        NullLog Log,
        ManualTime Clock) : IDisposable
    {
        public void Dispose() => Coordinator.Dispose();
    }

    private static Harness Create(bool muted = false, bool enforceMute = true)
    {
        var target = new FakeTarget { Muted = muted };
        var factory = new FakeFactory { Target = target };
        var log = new NullLog();
        var clock = new ManualTime();
        var coordinator = new MuteCoordinator(
            factory,
            log,
            new MuteCoordinatorOptions
            {
                EnforceMute = enforceMute,
                MinEnforceInterval = TimeSpan.FromMilliseconds(250),
                UnmuteOnDispose = false,
            },
            clock);

        return new Harness(coordinator, factory, target, log, clock);
    }

    [Fact]
    public void Start_adopts_the_current_device_state()
    {
        using var h = Create(muted: true);

        h.Coordinator.Start();

        Assert.Equal(MicState.Muted, h.Coordinator.Snapshot.Actual);
        Assert.Equal(MicState.Muted, h.Coordinator.Snapshot.Desired);
        Assert.Equal(0, h.Target.Writes);
    }

    [Fact]
    public void Toggle_mutes_and_unmutes_the_device()
    {
        using var h = Create();
        h.Coordinator.Start();

        h.Coordinator.Toggle();
        Assert.True(h.Target.Muted);
        Assert.Equal(MicState.Muted, h.Coordinator.Snapshot.Actual);

        h.Coordinator.Toggle();
        Assert.False(h.Target.Muted);
        Assert.Equal(MicState.Unmuted, h.Coordinator.Snapshot.Actual);
        Assert.Equal(2, h.Target.Writes);
    }

    [Fact]
    public void External_unmute_is_reverted_while_enforcing()
    {
        using var h = Create();
        h.Coordinator.Start();
        h.Coordinator.Toggle();

        h.Target.Muted = false;
        h.Clock.Advance(TimeSpan.FromSeconds(1));
        h.Coordinator.OnExternalChange();

        Assert.True(h.Target.Muted);
        Assert.Equal(2, h.Target.Writes);
    }

    [Fact]
    public void External_unmute_is_ignored_when_enforcement_is_off()
    {
        using var h = Create(enforceMute: false);
        h.Coordinator.Start();
        h.Coordinator.Toggle();

        h.Target.Muted = false;
        h.Clock.Advance(TimeSpan.FromSeconds(1));
        h.Coordinator.OnExternalChange();

        Assert.False(h.Target.Muted);
        Assert.Equal(1, h.Target.Writes);
    }

    [Fact]
    public void Enforcement_is_throttled_to_the_configured_interval()
    {
        using var h = Create();
        h.Coordinator.Start();
        h.Coordinator.Toggle();

        h.Target.Muted = false;
        h.Coordinator.OnExternalChange();
        Assert.False(h.Target.Muted);
        Assert.Equal(1, h.Target.Writes);

        h.Clock.Advance(TimeSpan.FromMilliseconds(300));
        h.Coordinator.OnExternalChange();

        Assert.True(h.Target.Muted);
        Assert.Equal(2, h.Target.Writes);
    }

    [Fact]
    public void An_external_mute_is_never_fought()
    {
        using var h = Create();
        h.Coordinator.Start();

        h.Target.Muted = true;
        h.Clock.Advance(TimeSpan.FromSeconds(1));
        h.Coordinator.OnExternalChange();

        Assert.True(h.Target.Muted);
        Assert.Equal(0, h.Target.Writes);
        Assert.Equal(MicState.Muted, h.Coordinator.Snapshot.Actual);
        Assert.Equal(MicState.Unmuted, h.Coordinator.Snapshot.Desired);
    }

    [Fact]
    public void Write_failures_are_reported_and_do_not_throw()
    {
        using var h = Create();
        h.Coordinator.Start();
        h.Target.ThrowOnWrite = true;

        var ex = Record.Exception(() => h.Coordinator.Toggle());

        Assert.Null(ex);
        Assert.True(h.Coordinator.Snapshot.HasError);
        Assert.Equal(MicState.Unknown, h.Coordinator.Snapshot.Actual);
    }

    [Fact]
    public void Read_failures_are_reported_and_do_not_throw()
    {
        var target = new FakeTarget { ThrowOnRead = true };
        var factory = new FakeFactory { Target = target };
        using var coordinator = new MuteCoordinator(factory, new NullLog(), new MuteCoordinatorOptions { UnmuteOnDispose = false });

        var ex = Record.Exception(coordinator.Start);

        Assert.Null(ex);
        Assert.True(coordinator.Snapshot.HasError);
        Assert.Equal(MicState.Unknown, coordinator.Snapshot.Actual);
        Assert.Equal(MicState.Unknown, coordinator.Snapshot.Effective);
    }

    [Fact]
    public void A_missing_device_is_reported()
    {
        var factory = new FakeFactory { Target = null };
        using var coordinator = new MuteCoordinator(factory, new NullLog(), new MuteCoordinatorOptions { UnmuteOnDispose = false });

        var ex = Record.Exception(() =>
        {
            coordinator.Start();
            coordinator.Toggle();
        });

        Assert.Null(ex);
        Assert.True(coordinator.Snapshot.HasError);
        Assert.Contains("No capture device", coordinator.Snapshot.LastError);
    }

    [Fact]
    public void A_new_default_device_stays_muted_when_the_user_wants_mute()
    {
        using var h = Create();
        h.Coordinator.Start();
        h.Coordinator.Toggle();

        var replacement = new FakeTarget { Muted = false };
        h.Factory.Target = replacement;
        h.Coordinator.OnDeviceChanged();

        Assert.True(replacement.Muted);
        Assert.Equal(MicState.Muted, h.Coordinator.Snapshot.Actual);
    }

    private static FakeTarget SwitchTo(Harness h, string id, bool muted = false, bool oldStaysConnected = true)
    {
        if (oldStaysConnected)
        {
            h.Factory.Others.Add(h.Factory.Target!);
        }

        var replacement = new FakeTarget { Id = id, Muted = muted };
        h.Factory.Target = replacement;
        h.Coordinator.OnDeviceChanged();
        return replacement;
    }

    [Fact]
    public void The_previous_microphone_opens_with_the_next_unmute_and_not_before()
    {
        using var h = Create();
        h.Coordinator.Start();
        h.Coordinator.SetMuted(true);

        var replacement = SwitchTo(h, "headset");
        Assert.True(h.Target.Muted);

        h.Coordinator.BeginPushToTalk();
        h.Coordinator.EndPushToTalk();
        Assert.True(h.Target.Muted);

        h.Coordinator.SetMuted(false);
        Assert.False(h.Target.Muted);
        Assert.False(replacement.Muted);
    }

    [Fact]
    public void A_microphone_somebody_else_muted_stays_muted()
    {
        using var h = Create();
        h.Coordinator.Start();
        h.Coordinator.SetMuted(true);
        var mutedInWindows = SwitchTo(h, "muted-in-windows", muted: true);
        SwitchTo(h, "headset");

        h.Coordinator.SetMuted(false);

        Assert.True(mutedInWindows.Muted);
        Assert.False(h.Target.Muted);
    }

    [Fact]
    public void An_unplugged_microphone_opens_when_it_comes_back()
    {
        using var h = Create();
        h.Coordinator.Start();
        h.Coordinator.SetMuted(true);
        SwitchTo(h, "headset", oldStaysConnected: false);
        h.Coordinator.SetMuted(false);
        Assert.True(h.Target.Muted);

        h.Factory.Target = h.Target;
        h.Coordinator.OnDeviceChanged();

        Assert.False(h.Target.Muted);
        Assert.Equal(MicState.Unmuted, h.Coordinator.Snapshot.Desired);
    }

    [Fact]
    public void Dispose_also_opens_the_previous_microphone()
    {
        var old = new FakeTarget { Id = "old" };
        var factory = new FakeFactory { Target = old };
        var coordinator = new MuteCoordinator(factory, new NullLog());
        coordinator.Start();
        coordinator.SetMuted(true);
        factory.Others.Add(old);
        factory.Target = new FakeTarget { Id = "new" };
        coordinator.OnDeviceChanged();

        coordinator.Dispose();

        Assert.False(old.Muted);
        Assert.False(factory.Target.Muted);
    }

    [Fact]
    public void Losing_the_last_microphone_makes_the_state_unknown()
    {
        using var h = Create(muted: true);
        h.Coordinator.Start();

        h.Factory.Target = null;
        h.Coordinator.OnDeviceChanged();

        Assert.Equal(MicState.Unknown, h.Coordinator.Snapshot.Actual);
    }

    [Fact]
    public void A_new_default_device_is_adopted_when_the_user_wants_sound()
    {
        using var h = Create();
        h.Coordinator.Start();

        var replacement = new FakeTarget { Muted = true };
        h.Factory.Target = replacement;
        h.Coordinator.OnDeviceChanged();

        Assert.True(replacement.Muted);
        Assert.Equal(MicState.Muted, h.Coordinator.Snapshot.Actual);
        Assert.Equal(MicState.Muted, h.Coordinator.Snapshot.Desired);
    }

    [Fact]
    public void Dispose_opens_the_microphone()
    {
        var target = new FakeTarget();
        var factory = new FakeFactory { Target = target };
        var coordinator = new MuteCoordinator(factory, new NullLog(), new MuteCoordinatorOptions { UnmuteOnDispose = true });

        coordinator.Start();
        coordinator.Toggle();
        Assert.True(target.Muted);

        coordinator.Dispose();

        Assert.False(target.Muted);
    }

    [Fact]
    public void Changed_is_raised_for_start_and_toggle()
    {
        using var h = Create();
        var snapshots = new List<MuteSnapshot>();
        h.Coordinator.Changed += (_, snapshot) => snapshots.Add(snapshot);

        h.Coordinator.Start();
        h.Coordinator.Toggle();

        Assert.Equal(2, snapshots.Count);
        Assert.False(snapshots[0].IsMuted);
        Assert.True(snapshots[1].IsMuted);
    }

    [Fact]
    public void A_throwing_change_handler_does_not_break_control()
    {
        using var h = Create();
        h.Coordinator.Changed += (_, _) => throw new InvalidOperationException("handler exploded");

        var ex = Record.Exception(() =>
        {
            h.Coordinator.Start();
            h.Coordinator.Toggle();
        });

        Assert.Null(ex);
        Assert.True(h.Target.Muted);
    }

    [Fact]
    public void SetMuted_is_idempotent()
    {
        using var h = Create();
        h.Coordinator.Start();

        h.Coordinator.SetMuted(true);
        h.Coordinator.SetMuted(true);

        Assert.Equal(1, h.Target.Writes);
    }

    [Fact]
    public void A_failed_write_is_retried_on_the_next_notification()
    {
        using var h = Create();
        h.Coordinator.Start();
        h.Target.ThrowOnWrite = true;

        h.Coordinator.Toggle();
        Assert.True(h.Coordinator.Snapshot.HasError);

        h.Target.ThrowOnWrite = false;
        h.Clock.Advance(TimeSpan.FromSeconds(1));
        h.Coordinator.OnExternalChange();

        Assert.True(h.Target.Muted);
        Assert.False(h.Coordinator.Snapshot.HasError);
    }

    [Theory]
    [InlineData(StartState.Muted, false, true)]
    [InlineData(StartState.Muted, true, true)]
    [InlineData(StartState.Unmuted, true, false)]
    [InlineData(StartState.Unmuted, false, false)]
    [InlineData(StartState.Adopt, true, true)]
    [InlineData(StartState.Adopt, false, false)]
    public void Start_applies_the_requested_state(StartState start, bool deviceMuted, bool expectedMuted)
    {
        var target = new FakeTarget { Muted = deviceMuted };
        var factory = new FakeFactory { Target = target };
        using var coordinator = new MuteCoordinator(
            factory,
            new NullLog(),
            new MuteCoordinatorOptions { Start = start, UnmuteOnDispose = false });

        coordinator.Start();

        Assert.Equal(expectedMuted, target.Muted);
        Assert.Equal(expectedMuted ? MicState.Muted : MicState.Unmuted, coordinator.Snapshot.Desired);
        Assert.Equal(expectedMuted ? MicState.Muted : MicState.Unmuted, coordinator.Snapshot.Actual);
    }

    [Fact]
    public void Adopt_does_not_write_to_the_device()
    {
        var target = new FakeTarget { Muted = true };
        using var coordinator = new MuteCoordinator(
            new FakeFactory { Target = target },
            new NullLog(),
            new MuteCoordinatorOptions { UnmuteOnDispose = false });

        coordinator.Start();

        Assert.Equal(0, target.Writes);
    }

    [Fact]
    public void Push_to_talk_opens_the_mic_and_mutes_again_on_release()
    {
        using var h = Create();
        h.Coordinator.Start();
        h.Coordinator.SetMuted(true);

        h.Coordinator.BeginPushToTalk();

        Assert.False(h.Target.Muted);
        Assert.Equal(MicState.Unmuted, h.Coordinator.Snapshot.Actual);
        Assert.Equal(MicState.Unmuted, h.Coordinator.Snapshot.Desired);

        h.Coordinator.EndPushToTalk();

        Assert.True(h.Target.Muted);
        Assert.Equal(MicState.Muted, h.Coordinator.Snapshot.Desired);
    }

    [Fact]
    public void Push_to_talk_release_keeps_a_manual_unmute()
    {
        using var h = Create();
        h.Coordinator.Start();

        h.Coordinator.BeginPushToTalk();
        var writesWhileHolding = h.Target.Writes;
        h.Coordinator.EndPushToTalk();

        Assert.False(h.Target.Muted);
        Assert.Equal(MicState.Unmuted, h.Coordinator.Snapshot.Desired);
        Assert.Equal(writesWhileHolding, h.Target.Writes);
    }

    [Fact]
    public void Push_to_talk_release_without_press_does_nothing()
    {
        using var h = Create();
        h.Coordinator.Start();
        var writes = h.Target.Writes;

        h.Coordinator.EndPushToTalk();

        Assert.Equal(writes, h.Target.Writes);
        Assert.Equal(MicState.Unmuted, h.Coordinator.Snapshot.Desired);
    }

    [Fact]
    public void Toggle_during_push_to_talk_cancels_the_hold()
    {
        using var h = Create();
        h.Coordinator.Start();
        h.Coordinator.SetMuted(true);

        h.Coordinator.BeginPushToTalk();
        h.Coordinator.Toggle();
        Assert.True(h.Target.Muted);

        h.Coordinator.EndPushToTalk();

        Assert.True(h.Target.Muted);
        Assert.Equal(MicState.Muted, h.Coordinator.Snapshot.Desired);
    }

    [Fact]
    public void Push_to_talk_release_mutes_even_with_enforcement_off()
    {
        using var h = Create(enforceMute: false);
        h.Coordinator.Start();
        h.Coordinator.SetMuted(true);

        h.Coordinator.BeginPushToTalk();
        h.Coordinator.EndPushToTalk();

        Assert.True(h.Target.Muted);
    }

    [Fact]
    public void Repeated_push_to_talk_presses_do_not_stack()
    {
        using var h = Create();
        h.Coordinator.Start();
        h.Coordinator.SetMuted(true);

        h.Coordinator.BeginPushToTalk();
        h.Coordinator.BeginPushToTalk();
        h.Coordinator.EndPushToTalk();

        Assert.True(h.Target.Muted);
    }
}
