using System.Media;
using System.Text;

namespace Tacita.App;

/// <summary>
/// Short tones generated at runtime: falling for mute, rising for unmute.
/// Keeping them in memory means no extra files have to ship next to the exe.
/// </summary>
internal sealed class FeedbackTone : IDisposable
{
    private readonly MemoryStream _mutedStream;
    private readonly MemoryStream _unmutedStream;
    private readonly SoundPlayer _muted;
    private readonly SoundPlayer _unmuted;

    public FeedbackTone()
    {
        _mutedStream = BuildTone(startHz: 760, endHz: 470);
        _unmutedStream = BuildTone(startHz: 470, endHz: 760);
        _muted = new SoundPlayer(_mutedStream);
        _unmuted = new SoundPlayer(_unmutedStream);
    }

    public void PlayMuted() => Play(_muted);

    public void PlayUnmuted() => Play(_unmuted);

    private static void Play(SoundPlayer player)
    {
        try
        {
            player.Play();
        }
        catch
        {
            // No audio device, or the shell is shutting down. Sound is optional feedback.
        }
    }

    private static MemoryStream BuildTone(double startHz, double endHz)
    {
        const int sampleRate = 44100;
        const int milliseconds = 90;
        const double amplitude = 0.22;

        var sampleCount = sampleRate * milliseconds / 1000;
        var dataSize = sampleCount * sizeof(short);
        var stream = new MemoryStream(44 + dataSize);

        using (var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true))
        {
            writer.Write("RIFF"u8);
            writer.Write(36 + dataSize);
            writer.Write("WAVE"u8);
            writer.Write("fmt "u8);
            writer.Write(16);                          // size of the format chunk
            writer.Write((short)1);                    // PCM
            writer.Write((short)1);                    // mono
            writer.Write(sampleRate);
            writer.Write(sampleRate * sizeof(short));  // byte rate
            writer.Write((short)sizeof(short));        // block align
            writer.Write((short)16);                   // bits per sample
            writer.Write("data"u8);
            writer.Write(dataSize);

            var fadeSamples = sampleRate / 200; // 5 ms fade to avoid clicks
            for (var i = 0; i < sampleCount; i++)
            {
                var progress = (double)i / sampleCount;
                var frequency = startHz + ((endHz - startHz) * progress);
                var envelope = Math.Min(1.0, Math.Min(i / (double)fadeSamples, (sampleCount - 1 - i) / (double)fadeSamples));
                var value = Math.Sin(2 * Math.PI * frequency * i / sampleRate) * amplitude * envelope;
                writer.Write((short)(value * short.MaxValue));
            }
        }

        stream.Position = 0;
        return stream;
    }

    public void Dispose()
    {
        _muted.Dispose();
        _unmuted.Dispose();
        _mutedStream.Dispose();
        _unmutedStream.Dispose();
    }
}
