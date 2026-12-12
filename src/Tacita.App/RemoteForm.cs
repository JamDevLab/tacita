using System.Drawing;
using System.Windows.Forms;
using Tacita.Core;

namespace Tacita.App;

/// <summary>
/// Small dialog for the optional HTTP remote control. Kept apart from the main settings so
/// that window stays short; the choices only take effect when the settings are saved.
/// </summary>
internal sealed class RemoteForm : Form
{
    private readonly Theme _theme = Theme.Detect();
    private readonly CheckBox _enabled;
    private readonly CheckBox _lan;
    private readonly CheckBox _unmute;
    private readonly NumericUpDown _port;
    private readonly TextBox _token;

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

        var table = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            Padding = new Padding(16, 14, 16, 12),
            BackColor = _theme.Card,
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _enabled = Check("Allow control over HTTP (off by default, applied after a restart)", current.Enabled);
        _lan = Check("Reachable from other devices on the network, not only this PC", current.AllowLan);
        _unmute = Check("Allow remote unmute (anyone with the token could open the microphone)", current.AllowUnmute);

        _port = new NumericUpDown
        {
            Minimum = 1024,
            Maximum = 65535,
            Value = Math.Clamp(current.Port, 1024, 65535),
            BackColor = _theme.Input,
            ForeColor = _theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Width = 100,
            Margin = new Padding(0, 4, 0, 4),
        };

        _token = new TextBox
        {
            Text = current.Token,
            ReadOnly = true,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = _theme.Input,
            ForeColor = _theme.Text,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 8, 4),
        };
        var copy = new FlatButton("Copy", _theme, false) { Margin = new Padding(0, 0, 6, 0) };
        copy.Click += (_, _) => Clipboard.SetText(_token.Text);
        var renew = new FlatButton("New", _theme, false) { Margin = new Padding(0) };
        renew.Click += (_, _) => _token.Text = RemoteApi.NewToken();
        var tokenButtons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = _theme.Card, Margin = new Padding(0) };
        tokenButtons.Controls.Add(copy);
        tokenButtons.Controls.Add(renew);

        var hint = new Label
        {
            Text = "Send the token as \"Authorization: Bearer <token>\".\r\n"
                + "GET /state returns {\"muted\":true}. POST /mute, /unmute and /toggle change it.\r\n"
                + "Over the network the connection is not encrypted, use it in a network you trust.",
            AutoSize = true,
            MaximumSize = new Size(480, 0),
            ForeColor = _theme.Subtle,
            Margin = new Padding(0, 8, 0, 4),
        };

        AddWide(table, _enabled, 0);
        AddWide(table, _lan, 1);
        AddWide(table, _unmute, 2);
        AddRow(table, 3, "Port", _port, null);
        AddRow(table, 4, "Token", _token, tokenButtons);
        AddWide(table, hint, 5);

        var ok = new FlatButton("OK", _theme, true) { DialogResult = DialogResult.OK };
        var cancel = new FlatButton("Cancel", _theme, false) { DialogResult = DialogResult.Cancel, Margin = new Padding(8, 0, 0, 0) };
        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(0, 10, 0, 0),
            BackColor = _theme.Background,
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);

        var root = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Padding = new Padding(12),
            BackColor = _theme.Background,
        };
        root.Controls.Add(table);
        root.Controls.Add(buttons);
        Controls.Add(root);

        AcceptButton = ok;
        CancelButton = cancel;
        _enabled.CheckedChanged += (_, _) => UpdateEnabled();
        UpdateEnabled();
    }

    /// <summary>The values as edited; the caller decides whether to keep them.</summary>
    public RemoteSettings Result => new()
    {
        Enabled = _enabled.Checked,
        AllowLan = _lan.Checked,
        AllowUnmute = _unmute.Checked,
        Port = (int)_port.Value,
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
            Win32.DwmSetWindowAttribute(Handle, 20, ref on, sizeof(int));
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Older Windows: keep the light chrome.
        }
    }

    private void UpdateEnabled()
    {
        _lan.Enabled = _unmute.Enabled = _port.Enabled = _enabled.Checked;
    }

    private CheckBox Check(string text, bool isChecked) => new()
    {
        Text = text,
        AutoSize = true,
        Checked = isChecked,
        ForeColor = _theme.Text,
        Margin = new Padding(0, 6, 0, 2),
    };

    private static void AddWide(TableLayoutPanel table, Control control, int row)
    {
        table.Controls.Add(control, 0, row);
        table.SetColumnSpan(control, 3);
    }

    private void AddRow(TableLayoutPanel table, int row, string label, Control main, Control? trailing)
    {
        table.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = _theme.Text,
        }, 0, row);
        table.Controls.Add(main, 1, row);
        if (trailing is null)
        {
            table.SetColumnSpan(main, 2);
        }
        else
        {
            table.Controls.Add(trailing, 2, row);
        }
    }
}
