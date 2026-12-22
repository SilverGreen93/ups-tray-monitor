using System.Diagnostics;
using System.Reflection;

namespace UpSTrayMonitor.Tray;

public sealed class AboutForm : Form
{
    private const string GitHubUrl = "https://github.com/SilverGreen93/ups-tray-monitor";

    private readonly Label _appNameLabel;

    public AboutForm()
    {
        Text = "About UPS Tray Monitor";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(340, 190);
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ShowIcon = false;
        Font = new Font("Segoe UI", 9.5f);
        BackColor = UpsPresentation.WindowBackground;
        ForeColor = UpsPresentation.TextPrimary;

        _appNameLabel = new Label
        {
            Text = "UPS Tray Monitor",
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            ForeColor = UpsPresentation.TextPrimary,
            BackColor = UpsPresentation.WindowBackground,
            AutoSize = true,
            Location = new Point(24, 20),
        };
        Controls.Add(_appNameLabel);

        Version? version = Assembly.GetExecutingAssembly().GetName().Version;
        var versionLabel = new Label
        {
            Text = $"Version {version?.ToString(2) ?? "Unknown"}",
            ForeColor = UpsPresentation.TextSecondary,
            BackColor = UpsPresentation.WindowBackground,
            AutoSize = true,
            Location = new Point(24, 56),
        };
        Controls.Add(versionLabel);

        string copyright = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright
            ?? "© 2026 SilverGreen93";
        var copyrightLabel = new Label
        {
            Text = copyright,
            ForeColor = UpsPresentation.TextSecondary,
            BackColor = UpsPresentation.WindowBackground,
            AutoSize = true,
            Location = new Point(24, 82),
        };
        Controls.Add(copyrightLabel);

        var gitHubLink = new LinkLabel
        {
            Text = "GitHub",
            AutoSize = true,
            Location = new Point(24, 116),
            BackColor = UpsPresentation.WindowBackground,
            LinkColor = UpsPresentation.Link,
            ActiveLinkColor = UpsPresentation.Link,
            VisitedLinkColor = UpsPresentation.Link,
        };
        gitHubLink.LinkClicked += (_, _) =>
            Process.Start(new ProcessStartInfo(GitHubUrl) { UseShellExecute = true });
        Controls.Add(gitHubLink);

        var closeButton = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Size = new Size(84, 28),
            Location = new Point(ClientSize.Width - 24 - 84, ClientSize.Height - 18 - 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            FlatStyle = FlatStyle.Flat,
            ForeColor = UpsPresentation.TextPrimary,
            BackColor = UpsPresentation.WindowBackground,
        };
        closeButton.FlatAppearance.BorderSize = 0;
        closeButton.FlatAppearance.MouseOverBackColor = UpsPresentation.CardBackground;
        closeButton.FlatAppearance.MouseDownBackColor = UpsPresentation.CardBackground;
        Controls.Add(closeButton);
        AcceptButton = closeButton;

        ThemeBinding.Register(this, ApplyTheme);
    }

    /// <summary>Reapplies the palette while the About window is open.</summary>
    private void ApplyTheme()
    {
        BackColor = UpsPresentation.WindowBackground;
        ForeColor = UpsPresentation.TextPrimary;

        foreach (Control control in Controls)
        {
            switch (control)
            {
                case LinkLabel link:
                    link.BackColor = UpsPresentation.WindowBackground;
                    link.ForeColor = UpsPresentation.TextSecondary;
                    link.LinkColor = UpsPresentation.Link;
                    link.ActiveLinkColor = UpsPresentation.Link;
                    link.VisitedLinkColor = UpsPresentation.Link;
                    break;

                case Label label:
                    label.BackColor = UpsPresentation.WindowBackground;
                    label.ForeColor = ReferenceEquals(label, _appNameLabel)
                        ? UpsPresentation.TextPrimary
                        : UpsPresentation.TextSecondary;
                    break;

                case Button button:
                    button.BackColor = UpsPresentation.WindowBackground;
                    button.ForeColor = UpsPresentation.TextPrimary;
                    button.FlatAppearance.MouseOverBackColor = UpsPresentation.CardBackground;
                    button.FlatAppearance.MouseDownBackColor = UpsPresentation.CardBackground;
                    break;
            }
        }
    }
}
