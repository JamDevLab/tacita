namespace Tacita.Core;

/// <summary>
/// One synthesised note. <paramref name="DecayMs"/> &gt; 0 gives a plucked/bell-like
/// exponential decay (time constant), 0 keeps the level flat until the release fade.
/// Overtones are relative levels of the 2nd and 3rd harmonic and make the note less "beepy".
/// </summary>
public readonly record struct ToneNote(
    double OffsetMs,
    double StartHz,
    double EndHz,
    double LengthMs,
    double Amplitude,
    double DecayMs = 0,
    double Overtone2 = 0,
    double Overtone3 = 0);

/// <summary>Renders notes into a 16 bit mono PCM WAV in memory. Platform independent.</summary>
public static class ToneSynth
{
    public const int SampleRate = 44100;

    private const double AttackMs = 4;
    private const double MaxReleaseMs = 12;

    /// <param name="gain">Linear volume factor applied to the mix (1 = as written); the result is still clamped.</param>
    public static byte[] BuildWav(IReadOnlyList<ToneNote> notes, double gain = 1.0)
    {
        ArgumentNullException.ThrowIfNull(notes);
        if (notes.Count == 0)
        {
            throw new ArgumentException("At least one note is required.", nameof(notes));
        }

        var totalMs = 0.0;
        foreach (var note in notes)
        {
            if (note.LengthMs <= 0 || note.OffsetMs < 0)
            {
                throw new ArgumentException("Notes need a positive length and a non-negative offset.", nameof(notes));
            }

            totalMs = Math.Max(totalMs, note.OffsetMs + note.LengthMs);
        }

        var mix = new double[(int)(totalMs * SampleRate / 1000.0) + 1];
        foreach (var note in notes)
        {
            Render(note, mix);
        }

        for (var i = 0; i < mix.Length; i++)
        {
            mix[i] *= gain;
        }

        return ToWav(mix);
    }

    private static void Render(ToneNote note, double[] mix)
    {
        var start = (int)(note.OffsetMs * SampleRate / 1000.0);
        var count = Math.Max(1, (int)(note.LengthMs * SampleRate / 1000.0));
        var attack = Math.Max(1.0, AttackMs * SampleRate / 1000.0);
        var release = Math.Max(1.0, Math.Min(count / 2.0, MaxReleaseMs * SampleRate / 1000.0));
        var normalise = 1.0 + note.Overtone2 + note.Overtone3;
        var phase = 0.0;

        for (var i = 0; i < count && start + i < mix.Length; i++)
        {
            // Integrating the frequency keeps sweeps smooth; frequency * time would warble.
            var frequency = note.StartHz + ((note.EndHz - note.StartHz) * i / count);
            phase += 2 * Math.PI * frequency / SampleRate;

            var envelope = Math.Min(1.0, Math.Min(i / attack, (count - 1 - i) / release));
            if (note.DecayMs > 0)
            {
                envelope *= Math.Exp(-i * 1000.0 / (SampleRate * note.DecayMs));
            }

            var value = Math.Sin(phase)
                + (note.Overtone2 * Math.Sin(2 * phase))
                + (note.Overtone3 * Math.Sin(3 * phase));
            mix[start + i] += value / normalise * note.Amplitude * envelope;
        }
    }

    private static byte[] ToWav(double[] samples)
    {
        var dataSize = samples.Length * sizeof(short);
        using var stream = new MemoryStream(44 + dataSize);
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            writer.Write("RIFF"u8);
            writer.Write(36 + dataSize);
            writer.Write("WAVE"u8);
            writer.Write("fmt "u8);
            writer.Write(16);
            writer.Write((short)1);                    // PCM
            writer.Write((short)1);                    // mono
            writer.Write(SampleRate);
            writer.Write(SampleRate * sizeof(short));  // byte rate
            writer.Write((short)sizeof(short));        // block align
            writer.Write((short)16);
            writer.Write("data"u8);
            writer.Write(dataSize);

            foreach (var sample in samples)
            {
                var clamped = Math.Clamp(sample, -1.0, 1.0);
                writer.Write((short)(clamped * short.MaxValue));
            }
        }

        return stream.ToArray();
    }
}
