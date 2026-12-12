using System.Drawing;
using System.Windows.Forms;
using Tacita.Core;

namespace Tacita.App;

/// <summary>
/// Small dialog for the optional HTTP remote control. Kept apart from the main settings so
/// that window stays short; the choices only take effect when the settings are saved.
/// Same look as the settings: one rounded card, no disabled controls (they are hard to read in dark mode).
/// </summary>
internal sealed class RemoteForm : Form
{
    private readonly Theme _theme = Theme.Detect();
    private readonly int _controlHeight;
    private readonly CheckBox _enabled;
    private readonly CheckBox _lan;
    private readonly CheckBox _unmute;
    private readonly TextBox _port;
    private readonly TextBox _token;
    private readonly Label _error;

    public RemoteForm(RemoteSettings current)
    {
        Text = "Remote control";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Font;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Font = new Font("Segoe UI", 9.5f);
        BackColor = _theme.Background;
        ForeColor = _theme.Text;
        Icon = TrayIcons.App;

        using (var probe = new TextBox { Font = Font, BorderStyle = BorderStyle.FixedSingle })
        {
            _controlHeight = probe.Height;
        }

        var card = new RoundedCard(_theme)
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            ColumnCount = 3,
            Padding = new Padding(16, 12, 16, 14),
            Margin = new Padding(0, 0, 0, 12),
        };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var header = new Label
        {
            Text = "REMOTE CONTROL",
            AutoSize = true,
            Font = new Font(Font.FontFamily, 8.5f, FontStyle.Bold),
            ForeColor = _theme.Accent,
            Margin = new Padding(0, 0, 0, 8),
        };
        Wide(card, header, 0);

        _enabled = Check("Allow control over HTTP", current.Enabled);
        _lan = Check("Reachable from other devices on the network", current.AllowLan);
        _unmute = Check("Allow remote unmute", current.AllowUnmute);

        Wide(card, _enabled, 1);
        Wide(card, Hint("Off by default. Tacita restarts to apply a change."), 2);
        Wide(card, _lan, 3);
        Wide(card, Hint("Without this, only programs on this PC can connect."), 4);
        Wide(card, _unmute, 5);
        Wide(card, Hint("Muting always works. Unmuting lets anyone with the token open the microphone."), 6);

        _port = Box(current.Port.ToString());
        _port.MaxLength = 5;
        _port.Width = 90;
        _port.Dock = DockStyle.Left;
        _port.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar);

        _token = Box(current.Token);
        _token.ReadOnly = true;
        _token.Dock = DockStyle.Fill;
        _token.Margin = new Padding(0, 3, 8, 3);

        var copy = Button("Copy");
        copy.Click += (_, _) => Clipboard.SetText(_token.Text);
        var renew = Button("New");
        renew.Click += (_, _) => _token.Text = RemoteApi.NewToken();
        var tokenButtons = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0),
            Anchor = AnchorStyles.Right,
            BackColor = _theme.Card,
        };
        copy.Margin = new Padding(0, 3, 6, 3);
        tokenButtons.Controls.Add(copy);
        tokenButtons.Controls.Add(renew);

        Row(card, 7, "Port", _port, null);
        Row(card, 8, "Token", _token, tokenButtons);

        Wide(card, Hint(
            "Send the token as \"Authorization: Bearer <token>\". GET /state returns {\"muted\":true}; "
            + "POST /mute, /unmute and /toggle change it. Over the network the connection is not encrypted, "
            + "so use it only in a network you trust."), 9);

        _error = Hint(string.Empty);
        _error.ForeColor = _theme.Error;
        Wide(card, _error, 10);

        var ok = Button("OK", primary: true);
        ok.Click += (_, _) => TryAccept();
        var cancel = Button("Cancel");
        cancel.DialogResult = DialogResult.Cancel;
        cancel.Margin = new Padding(8, 3, 0, 3);
        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(0),
            BackColor = _theme.Background,
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);

        var root = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Padding = new Padding(16, 16, 16, 12),
            BackColor = _theme.Background,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 500));
        root.Controls.Add(card);
        root.Controls.Add(buttons);
        Controls.Add(root);

        AcceptButton = ok;
        CancelButton = cancel;
    }

    /// <summary>The values as edited; the caller decides whether to keep them.</summary>
    public RemoteSettings Result => new()
    {
        Enabled = _enabled.Checked,
        AllowLan = _lan.Checked,
        AllowUnmute = _unmute.Checked,
        Port = int.TryParse(_port.Text, out var port) ? port : RemoteSettings.DefaultPort,
        Token = _token.Text,
    };

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!_theme.IsDark)
        {
            return;
        }

        try
        {
            var on = 1;
            // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE (Windows 10 20H1 and later).
            Win32.DwmSetWindowAttribute(Handle, 20, ref on, sizeof(int));
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Older Windows: keep the light chrome.
        }
    }

    private void TryAccept()
    {
        if (!int.TryParse(_port.Text, out var port) || port < 1024 || port > 65535)
        {
            _error.Text = "The port must be a number from 1024 to 65535.";
            return;
        }

        DialogResult = DialogResult.OK;
    }

    private CheckBox Check(string text, bool isChecked) => new()
    {
        Text = text,
        AutoSize = true,
        Checked = isChecked,
        ForeColor = _theme.Text,
        Margin = new Padding(0, 6, 0, 0),
    };

    private Label Hint(string text) => new()
    {
        Text = text,
        AutoSize = true,
        MaximumSize = new Size(440, 0),
        ForeColor = _theme.Subtle,
        Margin = new Padding(22, 0, 0, 2),
    };

    private TextBox Box(string text) => new()
    {
        Text = text,
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = _theme.Input,
        ForeColor = _theme.Text,
        Margin = new Padding(0, 3, 0, 3),
    };

    private FlatButton Button(string text, bool primary = false) =>
        new(text, _theme, primary) { FixedHeight = _controlHeight, Margin = new Padding(0, 3, 0, 3) };

    private static void Wide(TableLayoutPanel card, Control control, int row)
    {
        card.Controls.Add(control, 0, row);
        card.SetColumnSpan(control, 3);
    }

    private void Row(TableLayoutPanel card, int row, string label, Control main, Control? trailing)
    {
        card.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = _theme.Text,
            Margin = new Padding(0, 6, 0, 6),
        }, 0, row);
        card.Controls.Add(main, 1, row);
        if (trailing is null)
        {
            card.SetColumnSpan(main, 2);
        }
        else
        {
            card.Controls.Add(trailing, 2, row);
        }
    }
}
