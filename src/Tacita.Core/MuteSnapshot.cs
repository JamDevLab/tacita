namespace Tacita.Core;

/// <summary>Immutable view of what the user wants and what the device actually reports.</summary>
/// <param name="Desired">State the user asked for.</param>
/// <param name="Actual">State read back from the device.</param>
/// <param name="DeviceId">Endpoint id of the controlled device, if known.</param>
/// <param name="DeviceName">Name of the controlled device, if known.</param>
/// <param name="LastError">Last device error, or null when the device is healthy.</param>
public sealed record MuteSnapshot(
    MicState Desired,
    MicState Actual,
    string? DeviceId,
    string? DeviceName,
    string? LastError)
{
    /// <summary>What should be shown to the user: always the device truth, including "unknown".</summary>
    public MicState Effective => Actual;

    /// <summary>True when the device reports a muted microphone.</summary>
    public bool IsMuted => Effective == MicState.Muted;

    /// <summary>True when the last device operation failed.</summary>
    public bool HasError => LastError is not null;
}
