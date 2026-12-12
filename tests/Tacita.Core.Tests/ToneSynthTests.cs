using Tacita.Core;
using Xunit;

namespace Tacita.Core.Tests;

public class ToneSynthTests
{
    private static short[] Samples(byte[] wav)
    {
        var result = new short[(wav.Length - 44) / 2];
        Buffer.BlockCopy(wav, 44, result, 0, result.Length * 2);
        return result;
    }

    [Fact]
    public void Writes_a_valid_mono_pcm_header()
    {
        var wav = ToneSynth.BuildWav(new[] { new ToneNote(0, 440, 440, 100, 0.3) });

        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
        Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(wav, 8, 4));
        Assert.Equal(wav.Length - 8, BitConverter.ToInt32(wav, 4));
        Assert.Equal(1, BitConverter.ToInt16(wav, 20));   // PCM
        Assert.Equal(1, BitConverter.ToInt16(wav, 22));   // mono
        Assert.Equal(ToneSynth.SampleRate, BitConverter.ToInt32(wav, 24));
        Assert.Equal(wav.Length - 44, BitConverter.ToInt32(wav, 40));
    }

    [Fact]
    public void Length_covers_the_latest_note_end()
    {
        var wav = ToneSynth.BuildWav(new[]
        {
            new ToneNote(0, 440, 440, 50, 0.3),
            new ToneNote(100, 660, 660, 200, 0.3),
        });

        var expected = 300 * ToneSynth.SampleRate / 1000;
        Assert.InRange(Samples(wav).Length, expected, expected + 2);
    }

    [Fact]
    public void Starts_and_ends_silently_so_nothing_clicks()
    {
        var samples = Samples(ToneSynth.BuildWav(new[] { new ToneNote(0, 600, 300, 120, 0.4, 40, 0.3, 0.1) }));

        Assert.True(Math.Abs((int)samples[0]) < 300);
        Assert.True(Math.Abs((int)samples[^2]) < 300);
    }

    [Fact]
    public void Overlapping_loud_notes_are_clamped_not_wrapped()
    {
        var samples = Samples(ToneSynth.BuildWav(new[]
        {
            new ToneNote(0, 440, 440, 100, 1.0),
            new ToneNote(0, 440, 440, 100, 1.0),
        }));

        Assert.Contains(samples, s => s >= short.MaxValue - 1);
    }

    [Fact]
    public void Gain_scales_the_peak()
    {
        var note = new[] { new ToneNote(0, 440, 440, 100, 0.4) };
        var full = Samples(ToneSynth.BuildWav(note)).Max(s => Math.Abs((int)s));
        var half = Samples(ToneSynth.BuildWav(note, 0.5)).Max(s => Math.Abs((int)s));

        Assert.InRange(half, (full / 2) - 2, (full / 2) + 2);
    }

    [Fact]
    public void Decay_makes_the_tail_quieter_than_the_start()
    {
        var samples = Samples(ToneSynth.BuildWav(new[] { new ToneNote(0, 800, 800, 300, 0.5, 40) }));
        var head = samples.Skip(200).Take(1000).Max(s => Math.Abs((int)s));
        var tail = samples.Skip(samples.Length - 3000).Take(1000).Max(s => Math.Abs((int)s));

        Assert.True(tail < head / 4);
    }

    [Fact]
    public void Rejects_empty_and_invalid_input()
    {
        Assert.Throws<ArgumentException>(() => ToneSynth.BuildWav(Array.Empty<ToneNote>()));
        Assert.Throws<ArgumentException>(() => ToneSynth.BuildWav(new[] { new ToneNote(0, 440, 440, 0, 0.3) }));
        Assert.Throws<ArgumentException>(() => ToneSynth.BuildWav(new[] { new ToneNote(-5, 440, 440, 10, 0.3) }));
    }
}
