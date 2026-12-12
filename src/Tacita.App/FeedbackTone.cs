using System.Media;
using System.Text;

namespace Tacita.App;

/// <summary>
/// Short feedback tones generated at runtime: falling for mute, rising for unmute.
/// Several styles are available, all synthesised in memory, so no audio files ship
/// next to the exe and there is nothing to lose or break. Also supports custom .wav files.
/// </summary>
internal sealed class FeedbackTone : IDisposable
{
    public const string StyleTone = "tone";
    public const string StyleChirp = "chirp";
    public const string StyleBlip = "blip";
    public const string StyleClick = "click";
    public const string StyleCustom = "custom";

    /// <summary>Style names in display order, paired with the label used in the UI.</summary>
    public static readonly (string Id, string Label)[] Styles =
    {
        (StyleTone, "Tone (soft sweep)"),
        (StyleChirp, "Chirp (short, bright)"),
        (StyleBlip, "Blip (two notes)"),
        (StyleClick, "Click (subtle)"),
        (StyleCustom, "Custom .wav files..."),
    };

    private readonly Dictionary<string, ToneSet> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, CustomSoundSet> _customCache = new(StringComparer.OrdinalIgnoreCase);
    private bool _disposed;

    public static string Normalize(string? style)
    {
        if (!string.IsNullOrWhiteSpace(style))
        {
            foreach (var entry in Styles)
            {
                if (string.Equals(entry.Id, style, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.Id;
                }
            }
        }

        return StyleTone;
    }

    public void PlayMuted(string style, string? customMutePath = null) =>
        Play(style, muted: true, customPath: customMutePath);

    public void PlayUnmuted(string style, string? customUnmutePath = null) =>
        Play(style, muted: false, customPath: customUnmutePath);

    private void Play(string style, bool muted, string? customPath)
    {
        if (_disposed)
        {
            return;
        }

        var normalized = Normalize(style);

        if (normalized == StyleCustom && !string.IsNullOrWhiteSpace(customPath) && File.Exists(customPath))
        {
            PlayCustom(customPath);
            return;
        }

        var set = GetSet(normalized);
        try
        {
            (muted ? set.MutedPlayer : set.UnmutedPlayer).Play();
        }
        catch
        {
            // No audio device, or the shell is shutting down. Sound is optional feedback.
        }
    }

    private void PlayCustom(string path)
    {
        try
        {
            using var player = new SoundPlayer(path);
            player.Play();
        }
        catch
        {
            // Invalid file or no audio device.
        }
    }

    private ToneSet GetSet(string style)
    {
        if (_cache.TryGetValue(style, out var existing))
        {
            return existing;
        }

        var (mutedSegments, unmutedSegments) = Definition(style);
        var set = new ToneSet(BuildWave(mutedSegments), BuildWave(unmutedSegments));
        _cache[style] = set;
        return set;
    }

    private static (ToneSegment[] Muted, ToneSegment[] Unmuted) Definition(string style) => style switch
    {
        StyleChirp => (
            new[] { Seg(1100, 700, 55, 0.20) },
            new[] { Seg(700, 1100, 55, 0.20) }),
        StyleBlip => (
            new[] { Seg(760, 760, 40, 0.18), Seg(0, 0, 18, 0), Seg(540, 540, 52, 0.18) },
            new[] { Seg(540, 540, 40, 0.18), Seg(0, 0, 18, 0), Seg(760, 760, 52, 0.18) }),
        StyleClick => (
            new[] { Seg(340, 260, 32, 0.28) },
            new[] { Seg(420, 520, 32, 0.28) }),
        _ => (
            new[] { Seg(760, 470, 90, 0.22) },
            new[] { Seg(470, 760, 90, 0.22) }),
    };

    private static ToneSegment Seg(double startHz, double endHz, int milliseconds, double amplitude) =>
        new(startHz, endHz, milliseconds, amplitude);

    private static MemoryStream BuildWave(ToneSegment[] segments)
    {
        const int sampleRate = 44100;

        var sampleCount = 0;
        foreach (var segment in segments)
        {
            sampleCount += sampleRate * segment.Milliseconds / 1000;
        }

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

            foreach (var segment in segments)
            {
                var count = sampleRate * segment.Milliseconds / 1000;
                if (count == 0)
                {
                    continue;
                }

                var fadeSamples = Math.Max(1, sampleRate / 250); // 4 ms fade to avoid clicks
                for (var i = 0; i < count; i++)
                {
                    var progress = (double)i / count;
                    var frequency = segment.StartHz + ((segment.EndHz - segment.StartHz) * progress);
                    var envelope = Math.Min(
                        1.0,
                        Math.Min(i / (double)fadeSamples, (count - 1 - i) / (double)fadeSamples));
                    var value = Math.Sin(2 * Math.PI * frequency * i / sampleRate) * segment.Amplitude * envelope;
                    writer.Write((short)(value * short.MaxValue));
                }
            }
        }

        stream.Position = 0;
        return stream;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        foreach (var set in _cache.Values)
        {
            set.Dispose();
        }

        foreach (var set in _customCache.Values)
        {
            set.Dispose();
        }

        _cache.Clear();
        _customCache.Clear();
    }

    private readonly record struct ToneSegment(double StartHz, double EndHz, int Milliseconds, double Amplitude);

    private sealed class ToneSet : IDisposable
    {
        private readonly MemoryStream _mutedStream;
        private readonly MemoryStream _unmutedStream;

        public ToneSet(MemoryStream mutedStream, MemoryStream unmutedStream)
        {
            _mutedStream = mutedStream;
            _unmutedStream = unmutedStream;
            MutedPlayer = Create(mutedStream);
            UnmutedPlayer = Create(unmutedStream);
        }

        public SoundPlayer MutedPlayer { get; }

        public SoundPlayer UnmutedPlayer { get; }

        private static SoundPlayer Create(MemoryStream stream)
        {
            var player = new SoundPlayer(stream);
            try
            {
                player.Load();
            }
            catch
            {
                // Play() will try again and its failure is handled there.
            }

            return player;
        }

        public void Dispose()
        {
            MutedPlayer.Dispose();
            UnmutedPlayer.Dispose();
            _mutedStream.Dispose();
            _unmutedStream.Dispose();
        }
    }

    private sealed class CustomSoundSet : IDisposable
    {
        public SoundPlayer Player { get; }

        public CustomSoundSet(string path)
        {
            Player = new SoundPlayer(path);
        }

        public void Dispose() => Player.Dispose();
    }
}
