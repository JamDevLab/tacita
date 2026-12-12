using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Tacita.App;

/// <summary>Version, project link, licence and third-party credits.</summary>
internal sealed class AboutForm : Form
{
    private readonly Theme _theme = Theme.Detect();

    public AboutForm()
    {
        Text = $"About {AppInfo.Name}";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Font;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Font = new Font("Segoe UI", 9.5f);
        BackColor = _theme.Background;
        ForeColor = _theme.Text;
        Icon = TrayIcons.App;

        var panel = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Padding = new Padding(24, 20, 24, 16),
            BackColor = _theme.Background,
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 380));

        var title = new Label
        {
            Text = AppInfo.Name,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 20f),
            ForeColor = _theme.Accent,
        };
        var version = Plain($"Version {AppInfo.Version}", subtle: true);
        var tagline = Plain("System-wide microphone mute for Windows that reports the real device state.");
        tagline.MaximumSize = new Size(380, 0);
        tagline.Margin = new Padding(0, 10, 0, 10);

        panel.Controls.Add(title);
        panel.Controls.Add(version);
        panel.Controls.Add(tagline);
        panel.Controls.Add(Link("Project on GitHub", AppInfo.RepoUrl));
        panel.Controls.Add(Link("Report a problem", AppInfo.IssuesUrl));
        panel.Controls.Add(Link($"Licence: {AppInfo.LicenseName}", AppInfo.LicenseUrl));
        panel.Controls.Add(Link("Third-party components (NAudio, MIT)", AppInfo.ThirdPartyUrl));

        var notice = Plain("Developed with the help of AI tools.", subtle: true);
        notice.Margin = new Padding(0, 12, 0, 12);
        panel.Controls.Add(notice);

        var close = new FlatButton("Close", _theme, primary: true)
        {
            Anchor = AnchorStyles.Right,
            DialogResult = DialogResult.OK,
        };
        panel.Controls.Add(close);
        Controls.Add(panel);
        AcceptButton = close;
        CancelButton = close;
    }

    private Label Plain(string text, bool subtle = false) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = subtle ? _theme.Subtle : _theme.Text,
        Margin = new Padding(0, 2, 0, 2),
    };

    private LinkLabel Link(string text, string url)
    {
        var link = new LinkLabel
        {
            Text = text,
            AutoSize = true,
            LinkColor = _theme.Accent,
            ActiveLinkColor = _theme.AccentHover,
            VisitedLinkColor = _theme.Accent,
            LinkBehavior = LinkBehavior.HoverUnderline,
            Margin = new Padding(0, 3, 0, 3),
        };
        link.Links.Add(0, text.Length, url);
        link.LinkClicked += (_, e) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo((string)e.Link!.LinkData!) { UseShellExecute = true });
            }
            catch
            {
                // No default browser configured: nothing useful to do.
            }
        };
        return link;
    }
}
