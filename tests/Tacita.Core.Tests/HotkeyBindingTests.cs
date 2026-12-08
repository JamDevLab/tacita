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
    public void Parses_valid_bindings(string text, uint modifiers, uint virtualKey)
    {
        Assert.True(HotkeyBinding.TryParse(text, out var binding, out var error), error);
        Assert.Equal(modifiers, binding.Modifiers);
        Assert.Equal(virtualKey, binding.VirtualKey);
        Assert.True(binding.IsValid);
    }

    [Theory]
    [InlineData("M")]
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
}
