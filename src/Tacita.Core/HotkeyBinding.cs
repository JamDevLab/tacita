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

    private static readonly Dictionary<string, uint> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["backspace"] = 0x08,
        ["tab"] = 0x09,
        ["enter"] = 0x0D,
        ["pause"] = 0x13,
        ["escape"] = 0x1B,
        ["space"] = 0x20,
        ["pageup"] = 0x21,
        ["pagedown"] = 0x22,
        ["end"] = 0x23,
        ["home"] = 0x24,
        ["insert"] = 0x2D,
        ["delete"] = 0x2E,
        ["printscreen"] = 0x2C,
        ["scrolllock"] = 0x91,
        ["numlock"] = 0x90,
    };

    /// <summary>Default binding: Ctrl+Alt+M.</summary>
    public static HotkeyBinding Default => new(ModCtrl | ModAlt, 0x4D);

    public bool IsValid => Modifiers != 0 && VirtualKey != 0;

    /// <summary>Parses a binding such as "Ctrl+Alt+M" or "Shift+F13".</summary>
    public static bool TryParse(string? text, out HotkeyBinding binding, out string error)
    {
        binding = default;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "Hotkey is empty.";
            return false;
        }

        var parts = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2)
        {
            error = "A hotkey needs at least one modifier and one key, for example Ctrl+Alt+M.";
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

        if (modifiers == 0)
        {
            error = "At least one modifier (Ctrl, Alt, Shift or Win) is required.";
            return false;
        }

        if (!TryParseKey(parts[^1], out var virtualKey, out error))
        {
            return false;
        }

        binding = new HotkeyBinding(modifiers, virtualKey);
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

        foreach (var pair in NamedKeys)
        {
            if (pair.Value == virtualKey)
            {
                return pair.Key;
            }
        }

        return $"0x{virtualKey:X2}";
    }
}
