namespace Tacita.Core;

/// <summary>Behaviour switches for <see cref="MuteCoordinator"/>.</summary>
public sealed record MuteCoordinatorOptions
{
    /// <summary>
    /// Re-apply mute when another app or the OS unmutes the microphone while the user wants it muted.
    /// Unmuting is never forced, so Tacita does not fight an app that deliberately mutes the mic.
    /// </summary>
    public bool EnforceMute { get; init; } = true;

    /// <summary>Start muted instead of adopting the current device state.</summary>
    public bool StartMuted { get; init; }

    /// <summary>Minimum time between enforced writes, to avoid a write storm with a fighting app.</summary>
    public TimeSpan MinEnforceInterval { get; init; } = TimeSpan.FromMilliseconds(250);

    /// <summary>Open the microphone when the app exits, so the user is never left silently muted.</summary>
    public bool UnmuteOnDispose { get; init; } = true;

    public static MuteCoordinatorOptions Default { get; } = new();
}
