using Tacita.Core;

namespace Tacita.Core.Tests;

internal sealed class FakeTarget : IMicTarget
{
    public string Id { get; init; } = "fake-device";

    public string DisplayName { get; init; } = "Fake Microphone";

    public bool Muted { get; set; }

    public int Writes { get; private set; }

    public bool ThrowOnRead { get; set; }

    public bool ThrowOnWrite { get; set; }

    public bool IsMuted => ThrowOnRead
        ? throw new InvalidOperationException("read failed")
        : Muted;

    public void SetMuted(bool muted)
    {
        if (ThrowOnWrite)
        {
            throw new InvalidOperationException("write failed");
        }

        Muted = muted;
        Writes++;
    }

    public void Dispose()
    {
    }
}

internal sealed class FakeFactory : IMicTargetFactory
{
    public FakeTarget? Target { get; set; } = new();

    public int Creates { get; private set; }

    public IMicTarget? Create()
    {
        Creates++;
        return Target;
    }

    /// <summary>Connected microphones that are not the current one.</summary>
    public List<FakeTarget> Others { get; } = new();

    public IMicTarget? Open(string id) => Others.Append(Target).FirstOrDefault(t => t?.Id == id);
}

internal sealed class NullLog : ITacitaLog
{
    public List<string> Messages { get; } = new();

    public void Info(string message) => Messages.Add($"INFO {message}");

    public void Warn(string message) => Messages.Add($"WARN {message}");

    public void Error(string message, Exception? exception = null) => Messages.Add($"ERROR {message}");
}

internal sealed class ManualTime : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;

    public void Advance(TimeSpan by) => Now += by;
}
