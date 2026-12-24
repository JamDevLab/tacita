namespace Tacita.Core;

/// <summary>
/// A single capture endpoint that can be read and controlled.
/// Implementations talk to the operating system and may throw on device errors.
/// </summary>
public interface IMicTarget : IDisposable
{
    /// <summary>Stable endpoint identifier.</summary>
    string Id { get; }

    /// <summary>Human readable device name.</summary>
    string DisplayName { get; }

    /// <summary>Reads the live mute state from the device, not from a cached flag.</summary>
    bool IsMuted { get; }

    /// <summary>Sets the endpoint mute state.</summary>
    void SetMuted(bool muted);
}

/// <summary>Resolves the capture endpoint that should currently be controlled.</summary>
public interface IMicTargetFactory
{
    /// <summary>Returns the current default capture endpoint, or null when there is none.</summary>
    IMicTarget? Create();

    /// <summary>Returns the capture endpoint with this id, or null when it is not connected.</summary>
    IMicTarget? Open(string id);
}

/// <summary>Minimal logging abstraction so the core does not depend on a file or console.</summary>
public interface ITacitaLog
{
    void Info(string message);

    void Warn(string message);

    void Error(string message, Exception? exception = null);
}
