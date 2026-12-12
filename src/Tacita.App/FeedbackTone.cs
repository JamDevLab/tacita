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
    public const string StyleGlass = "glass";
    public const string StyleMarimba = "marimba";
    public const string StyleWalkie = "walkie";
    public const string StyleCustom = "custom";

    /// <summary>Used for new installs and for unknown or retired style names.</summary>
    public const string DefaultStyle = StylePulse;

    /// <summary>Style names in display order, paired with the label used in the UI.</summary>
    public static readonly (string Id, string Label)[] Styles =
    {
        (StylePulse, "Pulse (three quick notes)"),
        (StyleChime, "Chime (two soft bell notes)"),
        (StylePop, "Pop (water drop)"),
        (StyleGlass, "Glass (bright ping)"),
        (StyleMarimba, "Marimba (wooden)"),
        (StyleWalkie, "Walkie (radio beeps)"),
        (StyleCustom, "Custom .wav files..."),
    };

    private readonly Dictionary<string, ToneSet> _cache = new(StringComparer.OrdinalIgnoreCase);
    private bool _disposed;
    private int _volume = 100;

    /// <summary>Volume of the built-in sounds, 0 to 100. Custom .wav files play as recorded.</summary>
    public int Volume
    {
        get => _volume;
        set
        {
            value = Math.Clamp(value, 0, 100);
            if (value == _volume)
            {
                return;
            }

            _volume = value;
            foreach (var set in _cache.Values)
            {
                set.Dispose();
            }

            _cache.Clear();
        }
    }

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
        var set = new ToneSet(ToneSynth.BuildWav(muted, _volume / 100.0), ToneSynth.BuildWav(unmuted, _volume / 100.0));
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
            new[] { new ToneNote(0, 520, 260, 90, 0.75, 35, 0.15) },
            new[] { new ToneNote(0, 300, 760, 90, 0.75, 35, 0.15) }),

        // Pulse (default): C major arpeggio, C5 E5 G5 up for unmute, G5 E5 C5 down for mute.
        StylePulse => (
            new[] { Pluck(0, 783.99), Pluck(60, 659.25), Pluck(120, 523.25) },
            new[] { Pluck(0, 523.25), Pluck(60, 659.25), Pluck(120, 783.99) }),

        // High, glassy notes (E6 / B5) with strong overtones.
        StyleGlass => (
            new[] { Glass(0, 1318.5), Glass(80, 987.8) },
            new[] { Glass(0, 987.8), Glass(80, 1318.5) }),

        // Short wooden notes (A4 / E4) with a fast decay.
        StyleMarimba => (
            new[] { new ToneNote(0, 440, 440, 140, 0.65, 38, 0.10, 0.28), new ToneNote(85, 329.6, 329.6, 180, 0.65, 48, 0.10, 0.28) },
            new[] { new ToneNote(0, 329.6, 329.6, 140, 0.65, 38, 0.10, 0.28), new ToneNote(85, 440, 440, 180, 0.65, 48, 0.10, 0.28) }),

        // Two short radio-style beeps; odd harmonics give the slightly square sound.
        _ => (
            new[] { new ToneNote(0, 1600, 1600, 55, 0.40, 0, 0, 0.33), new ToneNote(85, 1200, 1200, 55, 0.40, 0, 0, 0.33) },
            new[] { new ToneNote(0, 1200, 1200, 55, 0.40, 0, 0, 0.33), new ToneNote(85, 1600, 1600, 55, 0.40, 0, 0, 0.33) }),
    };

    private static ToneNote Bell(double offsetMs, double hz) =>
        new(offsetMs, hz, hz, 300, 0.60, 75, 0.30, 0.08);

    private static ToneNote Glass(double offsetMs, double hz) =>
        new(offsetMs, hz, hz, 260, 0.45, 60, 0.45, 0.22);

    private static ToneNote Pluck(double offsetMs, double hz) =>
        new(offsetMs, hz, hz, 120, 0.50, 35, 0.20);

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
