using Tacita.Core;
using Xunit;

namespace Tacita.Core.Tests;

public sealed class HotkeyBindingTests
{
    [Theory]
    [InlineData("Ctrl+Alt+M", 0x0003u, 0x4Du)]
    [InlineData("ctrl+alt+m", 0x0003u, 0x4Du)]
    [InlineData("Shift+F13", 0x0004u, 0x7Cu)]
    [InlineData("Win+Space", 0x0008u, 0x20u)]
    [InlineData("Ctrl+Shift+Alt+Win+9", 0x000Fu, 0x39u)]
    [InlineData("Control+ScrollLock", 0x0002u, 0x91u)]
    [InlineData("NumpadAdd", 0x0000u, 0x6Bu)]
    [InlineData("F13", 0x0000u, 0x7Cu)]
    [InlineData("Ctrl+NumpadAdd", 0x0002u, 0x6Bu)]
    [InlineData("MediaPlayPause", 0x0000u, 0xB3u)]
    public void Parses_valid_bindings(string text, uint modifiers, uint virtualKey)
    {
        Assert.True(HotkeyBinding.TryParse(text, out var binding, out var error), error);
        Assert.Equal(modifiers, binding.Modifiers);
        Assert.Equal(virtualKey, binding.VirtualKey);
        Assert.True(binding.IsValid);
    }

    [Theory]
    [InlineData("M")]
    [InlineData("A")]
    [InlineData("1")]
    [InlineData("Space")]
    [InlineData("Ctrl")]
    [InlineData("Ctrl+Shift")]
    [InlineData("Ctrl+Alt+")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Hyper+M")]
    [InlineData("Ctrl+Mouse1")]
    [InlineData("Ctrl+F25")]
    [InlineData("Ctrl+Alt+F0")]
    public void Rejects_invalid_bindings(string text)
    {
        Assert.False(HotkeyBinding.TryParse(text, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void ToString_uses_a_stable_order()
    {
        var binding = new HotkeyBinding(
            HotkeyBinding.ModWin | HotkeyBinding.ModShift | HotkeyBinding.ModAlt | HotkeyBinding.ModCtrl,
            0x4D);

        Assert.Equal("Ctrl+Alt+Shift+Win+M", binding.ToString());
    }

    [Theory]
    [InlineData("Ctrl+Alt+M")]
    [InlineData("Shift+F13")]
    [InlineData("Win+Space")]
    [InlineData("NumpadAdd")]
    [InlineData("MediaPlayPause")]
    public void ToString_round_trips(string text)
    {
        Assert.True(HotkeyBinding.TryParse(text, out var binding, out _));
        Assert.True(HotkeyBinding.TryParse(binding.ToString(), out var again, out _));
        Assert.Equal(binding, again);
    }

    [Fact]
    public void Default_binding_is_ctrl_alt_m()
    {
        var binding = HotkeyBinding.Default;

        Assert.True(binding.IsValid);
        Assert.Equal("Ctrl+Alt+M", binding.ToString());
    }

    [Theory]
    [InlineData(0x6Bu)] // NumpadAdd
    [InlineData(0x70u)] // F1
    [InlineData(0x87u)] // F24
    [InlineData(0x13u)] // Pause
    [InlineData(0x91u)] // ScrollLock
    [InlineData(0xADu)] // VolumeMute
    [InlineData(0xB3u)] // MediaPlayPause
    public void Standalone_is_safe_for_non_typing_keys(uint virtualKey)
    {
        Assert.True(HotkeyBinding.IsSafeStandaloneKey(virtualKey));
    }

    [Theory]
    [InlineData(0x41u)] // A
    [InlineData(0x31u)] // 1
    [InlineData(0x20u)] // Space
    [InlineData(0x1Bu)] // Escape
    public void Standalone_is_rejected_for_typing_keys(uint virtualKey)
    {
        Assert.False(HotkeyBinding.IsSafeStandaloneKey(virtualKey));
    }

    [Fact]
    public void Validate_explains_why_a_lone_letter_is_rejected()
    {
        Assert.False(HotkeyBinding.Validate(new HotkeyBinding(0, 0x41), out var error));
        Assert.Contains("swallowed", error);
    }

    [Fact]
    public void Numpad_keys_have_readable_names()
    {
        Assert.Equal("NumpadAdd", new HotkeyBinding(0, 0x6B).ToString());
        Assert.Equal("Numpad9", new HotkeyBinding(0, 0x69).ToString());
        Assert.Equal("NumpadDivide", new HotkeyBinding(0, 0x6F).ToString());
    }
}
