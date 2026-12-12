using System.Media;
using Tacita.Core;

namespace Tacita.App;

/// <summary>
/// Short feedback sounds for mute and unmute. The built-in styles are synthesised in memory
/// by <see cref="ToneSynth"/>, so no audio files ship next to the exe. Mute always moves down,
/// unmute always moves up, so the direction tells you the state without looking.
/// Custom .wav files are supported as well.
/// </summary>
internal sealed class FeedbackTone : IDisposable
{
    public const string StyleChime = "chime";
    public const string StylePop = "pop";
    public const string StylePulse = "pulse";
    public const string StyleTone = "tone";
    public const string StyleClick = "click";
    public const string StyleCustom = "custom";

    /// <summary>Used for new installs and for unknown or retired style names (chirp, blip).</summary>
    public const string DefaultStyle = StyleChime;

    /// <summary>Style names in display order, paired with the label used in the UI.</summary>
    public static readonly (string Id, string Label)[] Styles =
    {
        (StyleChime, "Chime (two soft bell notes)"),
        (StylePop, "Pop (water drop)"),
        (StylePulse, "Pulse (three quick notes)"),
        (StyleTone, "Soft sweep"),
        (StyleClick, "Click (subtle)"),
        (StyleCustom, "Custom .wav files..."),
    };

    private readonly Dictionary<string, ToneSet> _cache = new(StringComparer.OrdinalIgnoreCase);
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

        return DefaultStyle;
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

        if (normalized == StyleCustom)
        {
            if (!string.IsNullOrWhiteSpace(customPath) && File.Exists(customPath))
            {
                PlayCustom(customPath);
                return;
            }

            // A missing custom file falls back to the default instead of staying silent.
            normalized = DefaultStyle;
        }

        try
        {
            var set = GetSet(normalized);
            (muted ? set.MutedPlayer : set.UnmutedPlayer).Play();
        }
        catch
        {
            // No audio device, or the shell is shutting down. Sound is optional feedback.
        }
    }

    private static void PlayCustom(string path)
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

        var (muted, unmuted) = Definition(style);
        var set = new ToneSet(ToneSynth.BuildWav(muted), ToneSynth.BuildWav(unmuted));
        _cache[style] = set;
        return set;
    }

    private static (ToneNote[] Muted, ToneNote[] Unmuted) Definition(string style) => style switch
    {
        // Two bell-like notes a fourth apart (G5 / D5), the second one rings a bit longer.
        StyleChime => (
            new[] { Bell(0, 784), Bell(95, 587.33) },
            new[] { Bell(0, 587.33), Bell(95, 784) }),

        // One short note that glides, like a drop landing (down) or rising (up).
        StylePop => (
            new[] { new ToneNote(0, 520, 260, 90, 0.40, 35, 0.15) },
            new[] { new ToneNote(0, 300, 760, 90, 0.40, 35, 0.15) }),

        // C major arpeggio: C5 E5 G5 going up for unmute, G5 E5 C5 going down for mute.
        StylePulse => (
            new[] { Pluck(0, 783.99), Pluck(60, 659.25), Pluck(120, 523.25) },
            new[] { Pluck(0, 523.25), Pluck(60, 659.25), Pluck(120, 783.99) }),

        StyleClick => (
            new[] { new ToneNote(0, 340, 260, 32, 0.28, 12) },
            new[] { new ToneNote(0, 420, 520, 32, 0.28, 12) }),

        _ => (
            new[] { new ToneNote(0, 760, 470, 110, 0.22, 60, 0.1) },
            new[] { new ToneNote(0, 470, 760, 110, 0.22, 60, 0.1) }),
    };

    private static ToneNote Bell(double offsetMs, double hz) =>
        new(offsetMs, hz, hz, 300, 0.30, 75, 0.30, 0.08);

    private static ToneNote Pluck(double offsetMs, double hz) =>
        new(offsetMs, hz, hz, 120, 0.22, 35, 0.20);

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

        _cache.Clear();
    }

    private sealed class ToneSet : IDisposable
    {
        private readonly MemoryStream _mutedStream;
        private readonly MemoryStream _unmutedStream;

        public ToneSet(byte[] muted, byte[] unmuted)
        {
            _mutedStream = new MemoryStream(muted);
            _unmutedStream = new MemoryStream(unmuted);
            MutedPlayer = Create(_mutedStream);
            UnmutedPlayer = Create(_unmutedStream);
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
}
