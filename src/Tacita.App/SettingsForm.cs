using System.Drawing;
using System.Windows.Forms;
using Tacita.Core;

namespace Tacita.App;

/// <summary>Small settings dialog with live key capture. No .resx, no designer files.</summary>
internal sealed class SettingsForm : Form
{
    private readonly TextBox _hotkeyBox;
    private readonly Label _hotkeyHint;
    private readonly CheckBox _enforceBox;
    private readonly CheckBox _soundBox;
    private readonly CheckBox _startupBox;
    private HotkeyBinding _binding;

    public SettingsForm(string hotkey, bool enforceMute, bool playSound, bool startWithWindows)
    {
        if (!HotkeyBinding.TryParse(hotkey, out _binding, out _) || !_binding.IsValid)
        {
            _binding = HotkeyBinding.Default;
        }

        Text = "Tacita settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(430, 246);
        AutoScaleMode = AutoScaleMode.Font;

        var hotkeyLabel = new Label
        {
            Text = "Hotkey",
            Location = new Point(16, 21),
            AutoSize = true,
        };

        _hotkeyBox = new TextBox
        {
            Location = new Point(110, 17),
            Width = 300,
            ReadOnly = true,
            Text = _binding.ToString(),
        };
        _hotkeyBox.KeyDown += OnHotkeyKeyDown;
        _hotkeyBox.Enter += (_, _) => _hotkeyBox.Text = "Press a key combination...";
        _hotkeyBox.Leave += (_, _) => _hotkeyBox.Text = _binding.ToString();

        _hotkeyHint = new Label
        {
            Location = new Point(110, 45),
            Size = new Size(300, 44),
            Text = "Click the box and press the new combination. " +
                   "Single keys work for F1-F24, the numpad and media keys.",
            ForeColor = SystemColors.GrayText,
        };

        _enforceBox = new CheckBox
        {
            Text = "Re-apply mute when another app unmutes the microphone",
            Location = new Point(16, 96),
            AutoSize = true,
            Checked = enforceMute,
        };

        _soundBox = new CheckBox
        {
            Text = "Play a sound on mute and unmute",
            Location = new Point(16, 122),
            AutoSize = true,
            Checked = playSound,
        };

        _startupBox = new CheckBox
        {
            Text = "Start with Windows",
            Location = new Point(16, 148),
            AutoSize = true,
            Checked = startWithWindows,
        };

        var ok = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Location = new Point(240, 200),
            Size = new Size(80, 28),
        };

        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(330, 200),
            Size = new Size(80, 28),
        };

        Controls.AddRange(new Control[]
        {
            hotkeyLabel,
            _hotkeyBox,
            _hotkeyHint,
            _enforceBox,
            _soundBox,
            _startupBox,
            ok,
            cancel,
        });

        AcceptButton = ok;
        CancelButton = cancel;
    }

    public HotkeyBinding Binding => _binding;

    public bool EnforceMute => _enforceBox.Checked;

    public bool PlaySound => _soundBox.Checked;

    public bool StartWithWindows => _startupBox.Checked;

    private void OnHotkeyKeyDown(object? sender, KeyEventArgs e)
    {
        e.Handled = true;
        e.SuppressKeyPress = true;

        if (e.KeyCode == Keys.Tab && e.Modifiers == Keys.None)
        {
            e.Handled = false;
            e.SuppressKeyPress = false;
            SelectNextControl(_hotkeyBox, forward: true, tabStopOnly: true, nested: true, wrap: true);
            return;
        }

        if (e.KeyCode == Keys.Escape && e.Modifiers == Keys.None)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        if (IsModifierKey(e.KeyCode))
        {
            _hotkeyHint.Text = $"{DescribeModifiers(e)} ... press a real key.";
            _hotkeyHint.ForeColor = SystemColors.GrayText;
            return;
        }

        var modifiers = 0u;
        if (e.Control)
        {
            modifiers |= HotkeyBinding.ModCtrl;
        }

        if (e.Alt)
        {
            modifiers |= HotkeyBinding.ModAlt;
        }

        if (e.Shift)
        {
            modifiers |= HotkeyBinding.ModShift;
        }

        if (Win32.IsKeyDown(0x5B) || Win32.IsKeyDown(0x5C))
        {
            modifiers |= HotkeyBinding.ModWin;
        }

        var candidate = new HotkeyBinding(modifiers, (uint)e.KeyCode);
        if (!HotkeyBinding.Validate(candidate, out var error))
        {
            _hotkeyHint.Text = error;
            _hotkeyHint.ForeColor = Color.Firebrick;
            return;
        }

        _binding = candidate;
        _hotkeyBox.Text = candidate.ToString();
        _hotkeyHint.Text = "Press OK to save. The new hotkey takes effect immediately.";
        _hotkeyHint.ForeColor = SystemColors.GrayText;
    }

    private static bool IsModifierKey(Keys key) =>
        key is Keys.ControlKey or Keys.LControlKey or Keys.RControlKey
            or Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey
            or Keys.Menu or Keys.LMenu or Keys.RMenu
            or Keys.LWin or Keys.RWin;

    private static string DescribeModifiers(KeyEventArgs e)
    {
        var parts = new List<string>(4);
        if (e.Control)
        {
            parts.Add("Ctrl");
        }

        if (e.Alt)
        {
            parts.Add("Alt");
        }

        if (e.Shift)
        {
            parts.Add("Shift");
        }

        if (Win32.IsKeyDown(0x5B) || Win32.IsKeyDown(0x5C))
        {
            parts.Add("Win");
        }

        return parts.Count == 0 ? "No modifier" : string.Join("+", parts);
    }
}
