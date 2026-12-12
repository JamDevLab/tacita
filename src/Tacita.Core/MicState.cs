namespace Tacita.Core;

/// <summary>Microphone state as reported by the device.</summary>
public enum MicState
{
    /// <summary>The device state could not be read.</summary>
    Unknown = 0,

    /// <summary>The microphone is open and apps can capture audio.</summary>
    Unmuted = 1,

    /// <summary>The microphone is muted at the endpoint, so every app is muted.</summary>
    Muted = 2,
}
