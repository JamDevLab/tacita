using System.Globalization;

namespace Tacita.Core;

/// <summary>
/// A parsed global hotkey. The numeric values match the Windows RegisterHotKey API,
/// which keeps the core testable on any platform.
/// </summary>
public readonly record struct HotkeyBinding(uint Modifiers, uint VirtualKey)
{
    public const uint ModAlt = 0x0001;
    public const uint ModCtrl = 0x0002;
    public const uint ModShift = 0x0004;
    public const uint ModWin = 0x0008;

    private static readonly Dictionary<string, uint> ModifierNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ctrl"] = ModCtrl,
        ["control"] = ModCtrl,
        ["alt"] = ModAlt,
        ["shift"] = ModShift,
        ["win"] = ModWin,
        ["windows"] = ModWin,
        ["meta"] = ModWin,
    };

    private static readonly (string Name, uint VirtualKey)[] NamedKeyTable =
    {
        ("Backspace", 0x08),
        ("Tab", 0x09),
        ("Enter", 0x0D),
        ("Pause", 0x13),
        ("Escape", 0x1B),
        ("Space", 0x20),
        ("PageUp", 0x21),
        ("PageDown", 0x22),
        ("End", 0x23),
        ("Home", 0x24),
        ("PrintScreen", 0x2C),
        ("Insert", 0x2D),
        ("Delete", 0x2E),
        ("NumLock", 0x90),
        ("ScrollLock", 0x91),
        ("Numpad0", 0x60),
        ("Numpad1", 0x61),
        ("Numpad2", 0x62),
        ("Numpad3", 0x63),
        ("Numpad4", 0x64),
        ("Numpad5", 0x65),
        ("Numpad6", 0x66),
        ("Numpad7", 0x67),
        ("Numpad8", 0x68),
        ("Numpad9", 0x69),
        ("NumpadMultiply", 0x6A),
        ("NumpadAdd", 0x6B),
        ("NumpadSubtract", 0x6D),
        ("NumpadDecimal", 0x6E),
        ("NumpadDivide", 0x6F),
        ("VolumeMute", 0xAD),
        ("VolumeDown", 0xAE),
        ("VolumeUp", 0xAF),
        ("MediaNext", 0xB0),
        ("MediaPrevious", 0xB1),
        ("MediaStop", 0xB2),
        ("MediaPlayPause", 0xB3),
    };

    private static readonly Dictionary<string, uint> NamedKeys =
        NamedKeyTable.ToDictionary(entry => entry.Name, entry => entry.VirtualKey, StringComparer.OrdinalIgnoreCase);

    /// <summary>Default binding: Ctrl+Alt+M.</summary>
    public static HotkeyBinding Default => new(ModCtrl | ModAlt, 0x4D);

    public bool IsValid => VirtualKey != 0 && (Modifiers != 0 || IsSafeStandaloneKey(VirtualKey));

    /// <summary>
    /// Keys that are safe without a modifier because they do not type text: F1-F24, the
    /// numpad, Pause, ScrollLock and the media/volume keys. A lone "A" or "1" would be
    /// swallowed for every application, so the parser rejects those.
    /// </summary>
    public static bool IsSafeStandaloneKey(uint virtualKey) =>
        virtualKey is >= 0x70 and <= 0x87   // F1-F24
        || virtualKey is >= 0x60 and <= 0x6F // Numpad0-9, operators
        || virtualKey is 0x13 or 0x91        // Pause, ScrollLock
        || virtualKey is >= 0xAD and <= 0xB3; // media and volume keys

    /// <summary>Checks a binding that was captured directly from the keyboard.</summary>
    public static bool Validate(HotkeyBinding binding, out string error)
    {
        if (binding.VirtualKey == 0)
        {
            error = "No key was chosen.";
            return false;
        }

        if (binding.Modifiers == 0 && !IsSafeStandaloneKey(binding.VirtualKey))
        {
            error = $"'{KeyName(binding.VirtualKey)}' alone would be swallowed system-wide while typing. " +
                    "Add a modifier, or use F1-F24, a numpad key or a media key.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    /// <summary>Parses a binding such as "Ctrl+Alt+M", "Shift+F13" or "NumpadAdd".</summary>
    public static bool TryParse(string? text, out HotkeyBinding binding, out string error)
    {
        binding = default;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "Hotkey is empty.";
            return false;
        }

        var parts = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            error = "Hotkey is empty.";
            return false;
        }

        uint modifiers = 0;
        for (var i = 0; i < parts.Length - 1; i++)
        {
            if (!ModifierNames.TryGetValue(parts[i], out var modifier))
            {
                error = $"Unknown modifier '{parts[i]}'.";
                return false;
            }

            modifiers |= modifier;
        }

        if (!TryParseKey(parts[^1], out var virtualKey, out error))
        {
            return false;
        }

        var parsed = new HotkeyBinding(modifiers, virtualKey);
        if (!Validate(parsed, out error))
        {
            return false;
        }

        binding = parsed;
        return true;
    }

    public override string ToString()
    {
        var parts = new List<string>(5);

        if ((Modifiers & ModCtrl) != 0)
        {
            parts.Add("Ctrl");
        }

        if ((Modifiers & ModAlt) != 0)
        {
            parts.Add("Alt");
        }

        if ((Modifiers & ModShift) != 0)
        {
            parts.Add("Shift");
        }

        if ((Modifiers & ModWin) != 0)
        {
            parts.Add("Win");
        }

        parts.Add(KeyName(VirtualKey));
        return string.Join("+", parts);
    }

    private static bool TryParseKey(string token, out uint virtualKey, out string error)
    {
        virtualKey = 0;
        error = string.Empty;
        token = token.Trim();

        if (token.Length == 1)
        {
            var c = char.ToUpperInvariant(token[0]);
            if (c is >= 'A' and <= 'Z')
            {
                virtualKey = c;
                return true;
            }

            if (c is >= '0' and <= '9')
            {
                virtualKey = c;
                return true;
            }
        }

        if (token.Length is >= 2 and <= 3 && (token[0] is 'F' or 'f') &&
            int.TryParse(token[1..], NumberStyles.None, CultureInfo.InvariantCulture, out var f) &&
            f is >= 1 and <= 24)
        {
            virtualKey = (uint)(0x70 + f - 1);
            return true;
        }

        if (NamedKeys.TryGetValue(token, out virtualKey))
        {
            return true;
        }

        error = $"Unknown key '{token}'.";
        return false;
    }

    private static string KeyName(uint virtualKey)
    {
        if (virtualKey is >= 'A' and <= 'Z')
        {
            return ((char)virtualKey).ToString();
        }

        if (virtualKey is >= '0' and <= '9')
        {
            return ((char)virtualKey).ToString();
        }

        if (virtualKey is >= 0x70 and <= 0x87)
        {
            return $"F{virtualKey - 0x70 + 1}";
        }

        foreach (var entry in NamedKeyTable)
        {
            if (entry.VirtualKey == virtualKey)
            {
                return entry.Name;
            }
        }

        return $"0x{virtualKey:X2}";
    }
}
