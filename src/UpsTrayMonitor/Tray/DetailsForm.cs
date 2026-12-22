using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;

namespace UpSTrayMonitor.Tray;

/// <summary>
/// Borderless popup shown when the tray icon is clicked.
/// Displays the same data as the hover tooltip, in more detail.
/// Toggled by a single click on the tray icon; closed via the tray icon or the X button.
/// </summary>
public sealed class DetailsForm : Form
{
    private const int FormWidth = 340;
    private const int TopBar = 28; // strip above the title row holding the close button
    private const int FormHeight = 336 + TopBar;

    private readonly Label _statusPill;
    private readonly Label _modelLabel;
    private readonly Label _batteryValue;
    private readonly ProgressBar _batteryBar;
    private readonly Label _inputValue;
    private readonly Label _batteryVoltValue;
    private readonly Label _loadValue;
    private readonly Label _powerValue;
    private readonly Label _runtimeValue;
    private readonly Label _footerSource;
    private readonly Label _footerTime;
    private readonly ToolTip _toolTip = new();

    private UpsSample? _lastSample;
    private bool _isOpen;

    /// <summary>True while the popup is actually on screen (i.e. <see cref="Form.Visible"/> is true).</summary>
    public bool IsOpen => _isOpen;

    /// <summary>
    /// Toggles the popup in response to a tray-icon click (or the "Show details" menu item).
    /// Visible → hide; hidden → show.
    ///
    /// We intentionally do NOT auto-hide on OnDeactivate. Clicking the tray icon deactivates
    /// the popup (firing OnDeactivate) BEFORE NotifyIcon.MouseClick fires, so a hide-on-
    /// deactivation would race with the toggle and make single-click unreliable (the click
    /// that should hide would instead re-show). Keeping the popup open until it's explicitly
    /// closed (tray click or X) makes the toggle a simple, correct visibility check.
    /// </summary>
    public void HandleTrayIconClick(UpsSample? sample)
    {
        if (IsOpen)
        {
            Hide();
        }
        else
        {
            Update(sample);
            ShowNearTray();
        }
    }

    public DetailsForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(FormWidth, FormHeight);
        BackColor = UpsPresentation.WindowBackground;
        ForeColor = UpsPresentation.TextPrimary;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 9.5f);
        Region = new Region(RoundedRectangle(12));

        var closeButton = new Button
        {
            Location = new Point(FormWidth - 34, 2),
            Size = new Size(24, 24),
            FlatStyle = FlatStyle.Flat,
            ForeColor = UpsPresentation.TextSecondary,
            BackColor = UpsPresentation.WindowBackground,
        };
        closeButton.TabStop = false;
        closeButton.FlatAppearance.BorderSize = 0;
        closeButton.FlatAppearance.MouseOverBackColor = UpsPresentation.CardBackground;
        closeButton.FlatAppearance.MouseDownBackColor = UpsPresentation.CardBackground;
        closeButton.Click += (_, _) => Hide();

        // Drawn as two lines rather than a "×" glyph, which sits low in the
        // button box in most fonts.
        closeButton.Paint += (sender, e) =>
        {
            var b = (Button)sender!;
            const int arm = 5;
            float cx = (b.Width - 1) / 2f, cy = (b.Height - 1) / 2f;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(b.ForeColor, 1.5f);
            e.Graphics.DrawLine(pen, cx - arm, cy - arm, cx + arm, cy + arm);
            e.Graphics.DrawLine(pen, cx - arm, cy + arm, cx + arm, cy - arm);
        };
        Controls.Add(closeButton);

        // Show only Major.Minor (e.g. v1.0), not the full assembly version (1.0.0.0).
        Version? version = Assembly.GetExecutingAssembly().GetName().Version;
        string versionText = version is null ? "" : $"{version.Major}.{version.Minor}";
        var titleLabel = new Label
        {
            Text = string.IsNullOrEmpty(versionText) ? "UPS Tray Monitor" : $"UPS Tray Monitor {versionText}",
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = UpsPresentation.TextSecondary,
            BackColor = UpsPresentation.WindowBackground,
            AutoSize = true,
            Location = new Point(14, 7),
        };
        Controls.Add(titleLabel);

        _modelLabel = new Label
        {
            Text = "USB UPS",
            Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
            ForeColor = UpsPresentation.TextPrimary,
            BackColor = UpsPresentation.WindowBackground,
            AutoSize = false,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Size = new Size(FormWidth - 90, 32),
            Location = new Point(18, TopBar + 14),
        };
        Controls.Add(_modelLabel);

        // The large title is editable just like the Power value below.
        _toolTip.SetToolTip(_modelLabel,
            "Double-click to set a custom device name.\nReset restores the UPS-reported model.");
        _modelLabel.Cursor = Cursors.Hand;
        AttachEditableDoubleTap(_modelLabel, PromptDeviceName);

        _statusPill = new Label
        {
            Text = "—",
            AutoSize = true,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = UpsPresentation.StatusTextColor,
            BackColor = UpsPresentation.Unknown,
            Padding = new Padding(10, 4, 10, 4),
        };
        _statusPill.Location = new Point(FormWidth - 18 - _statusPill.PreferredWidth, TopBar + 16);
        Controls.Add(_statusPill);

        AddDivider(TopBar + 60);

        _batteryValue = AddRow(TopBar + 82, "Battery level");

        _batteryBar = new ProgressBar
        {
            Location = new Point(20, TopBar + 106),
            Size = new Size(FormWidth - 40, 10),
            Minimum = 0,
            Maximum = 100,
            Value = 0,
            Style = ProgressBarStyle.Continuous,
            ForeColor = UpsPresentation.Unknown,
            BackColor = UpsPresentation.CardBackground,
        };
        Controls.Add(_batteryBar);

        _inputValue = AddRow(TopBar + 134, "Input voltage");
        _batteryVoltValue = AddRow(TopBar + 168, "Battery voltage");
        _loadValue = AddRow(TopBar + 202, "Output load");
        _powerValue = AddRow(TopBar + 236, "Power");
        _runtimeValue = AddRow(TopBar + 270, "Runtime");

        // Double-clicking the Power value lets the user set a maximum power, used to
        // estimate Power (max x load%) when the UPS reports neither watts nor VA.
        _toolTip.AutoPopDelay = 10_000;
        _toolTip.SetToolTip(_powerValue,
            "Double-click to set the UPS maximum power (W).\nEstimates Power from load % when the UPS reports no measured power.");
        _powerValue.Cursor = Cursors.Hand;
        AttachEditableDoubleTap(_powerValue, PromptMaxPower);

        AddDivider(TopBar + 302);

        _footerSource = new Label
        {
            Text = "Source: —",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = UpsPresentation.TextSecondary,
            BackColor = UpsPresentation.WindowBackground,
            AutoSize = true,
            Location = new Point(20, TopBar + 312),
        };
        Controls.Add(_footerSource);

        _footerTime = new Label
        {
            Text = "",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = UpsPresentation.TextSecondary,
            BackColor = UpsPresentation.WindowBackground,
            AutoSize = true,
        };
        _footerTime.Location = new Point(FormWidth - 20 - _footerTime.PreferredWidth, TopBar + 312);
        Controls.Add(_footerTime);

        ThemeBinding.Register(this, ApplyTheme);
    }

    /// <summary>Positions the popup near the bottom-right of the work area (near the tray) and shows it.</summary>
    public void ShowNearTray()
    {
        Rectangle workArea = Screen.PrimaryScreen?.WorkingArea
                             ?? Rectangle.FromLTRB(0, 0, 1920, 1080);
        Location = new Point(workArea.Right - FormWidth - 14, workArea.Bottom - FormHeight - 14);
        Show();
        Activate();
    }

    public void Update(UpsSample? sample)
    {
        _lastSample = sample;
        bool hasData = sample != null && sample.HasData();
        Color color = UpsPresentation.StatusColor(sample);

        _statusPill.Text = hasData ? UpsPresentation.StatusText(sample) : "No data";
        _statusPill.BackColor = color;

        bool hasCustomName = !string.IsNullOrWhiteSpace(AppSettings.Current.DeviceName);
        _modelLabel.Text = CurrentDeviceName(sample);
        // Orange while the title shows the user's custom name instead of the reported model.
        _modelLabel.ForeColor = hasCustomName
            ? UpsPresentation.PowerOverride
            : UpsPresentation.TextPrimary;

        if (sample?.BatteryPercent is int percent)
        {
            _batteryValue.Text = percent + "%";
            _batteryBar.Visible = true;
            _batteryBar.Value = Math.Clamp(percent, 0, 100);
            _batteryBar.ForeColor = color;
        }
        else
        {
            _batteryValue.Text = "—";
            _batteryBar.Visible = false;
        }

        _inputValue.Text = sample?.InputVoltage is double v ? $"{v:0.#} V" : "—";
        _batteryVoltValue.Text = sample?.BatteryVoltage is double bv ? $"{bv:0.#} V" : "—";
        _loadValue.Text = sample?.LoadPercent is int load ? $"{load}%" : "—";
        _powerValue.Text = sample?.PowerText() ?? "—";
        // Orange while the Power value comes from the user's manual max-power override.
        _powerValue.ForeColor = sample != null && sample.PowerUsesOverride()
            ? UpsPresentation.PowerOverride
            : UpsPresentation.TextPrimary;
        _runtimeValue.Text = sample?.RuntimeMinutes is int minutes ? $"~{minutes} min" : "—";

        _footerSource.Text = "Source: " + (sample?.Provider ?? "none");
        string time = sample?.Timestamp is DateTime t && t != default
            ? t.ToString("HH:mm:ss")
            : "Waiting for data…";
        _footerTime.Text = time;

        // Re-anchor the right-aligned values AFTER their text changed.
        int[] rowYs = [TopBar + 82, TopBar + 134, TopBar + 168, TopBar + 202, TopBar + 236, TopBar + 270];
        Label[] rowValues = [_batteryValue, _inputValue, _batteryVoltValue, _loadValue, _powerValue, _runtimeValue];
        for (int i = 0; i < rowValues.Length; i++)
        {
            rowValues[i].Location = new Point(FormWidth - 20 - rowValues[i].PreferredWidth, rowYs[i]);
        }

        _statusPill.Location = new Point(FormWidth - 18 - _statusPill.PreferredWidth, TopBar + 16);
        _modelLabel.Width = Math.Max(80, _statusPill.Left - _modelLabel.Left - 12);
        _footerTime.Location = new Point(FormWidth - 20 - _footerTime.PreferredWidth, TopBar + 312);
    }

    /// <summary>Reapplies all colors without closing or recreating the popup.</summary>
    private void ApplyTheme()
    {
        BackColor = UpsPresentation.WindowBackground;
        ForeColor = UpsPresentation.TextPrimary;

        foreach (Control control in Controls)
        {
            switch (control)
            {
                case Button button:
                    button.BackColor = UpsPresentation.WindowBackground;
                    button.ForeColor = UpsPresentation.TextSecondary;
                    button.FlatAppearance.MouseOverBackColor = UpsPresentation.CardBackground;
                    button.FlatAppearance.MouseDownBackColor = UpsPresentation.CardBackground;
                    break;

                case ProgressBar progressBar:
                    progressBar.BackColor = UpsPresentation.CardBackground;
                    progressBar.ForeColor = UpsPresentation.StatusColor(_lastSample);
                    break;

                case Panel panel:
                    panel.BackColor = UpsPresentation.CardBackground;
                    break;

                case Label label when ReferenceEquals(label, _statusPill):
                    label.ForeColor = UpsPresentation.StatusTextColor;
                    label.BackColor = UpsPresentation.StatusColor(_lastSample);
                    break;

                case Label label when IsPrimaryLabel(label):
                    label.ForeColor = UpsPresentation.TextPrimary;
                    label.BackColor = UpsPresentation.WindowBackground;
                    break;

                case Label label:
                    label.ForeColor = UpsPresentation.TextSecondary;
                    label.BackColor = UpsPresentation.WindowBackground;
                    break;
            }
        }

        // Update also restores status-dependent colors and the override color.
        Update(_lastSample);
    }

    private bool IsPrimaryLabel(Label label) =>
        ReferenceEquals(label, _modelLabel)
        || ReferenceEquals(label, _batteryValue)
        || ReferenceEquals(label, _inputValue)
        || ReferenceEquals(label, _batteryVoltValue)
        || ReferenceEquals(label, _loadValue)
        || ReferenceEquals(label, _powerValue)
        || ReferenceEquals(label, _runtimeValue);

    // Note: we deliberately do NOT auto-hide on OnDeactivate. The popup stays open until
    // the user explicitly closes it (tray-icon click or the X button). This avoids the
    // WinForms race where clicking the tray icon deactivates the popup *before* the
    // MouseClick event fires, which made single-click toggle impossible.

    private static string CurrentDeviceName(UpsSample? sample)
    {
        string? customName = AppSettings.Current.DeviceName;
        if (!string.IsNullOrWhiteSpace(customName))
        {
            return customName;
        }

        string? reportedName = sample?.Model;
        return string.IsNullOrWhiteSpace(reportedName) ? "USB UPS" : reportedName;
    }

    /// <summary>Double-click on the device name: ask for a custom name and persist it.</summary>
    private void PromptDeviceName()
    {
        string current = AppSettings.Current.DeviceName ?? "";
        string? reported = _lastSample?.Model;
        string reportedLine = string.IsNullOrWhiteSpace(reported)
            ? "UPS reported model: none"
            : "UPS reported model: " + reported;
        string overrideLine = string.IsNullOrWhiteSpace(current) ? "" : $"\nCustom name in effect: {current}";

        var location = new Point(Left + (Width - 360) / 2, Top + 70);
        using var dialog = new InputDialog(
            "Device name",
            reportedLine + overrideLine + "\n\n" +
            "Enter a name to display in the title (up to " + AppSettings.MaxDeviceNameLength + " characters).\n" +
            "Leave empty to use the UPS-reported model.",
            current,
            AppSettings.MaxDeviceNameLength,
            location);

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        AppSettings.Current.DeviceName = dialog.TextValue;
        AppSettings.Current.Save();
        Update(_lastSample);
    }

    /// <summary>Double-click on the Power value: ask for a maximum power override and persist it.</summary>
    private void PromptMaxPower()
    {
        // Prefer what the UPS declares as its rated power; fall back to its
        // measured values. (Power itself may show a load % estimate - not useful here.)
        UpsSample? s = _lastSample;
        string reported =
            s?.RatedWatts is double rw && rw > 0 ? $"{rw:0} W"
            : s?.RatedVa is double rva && rva > 0 ? $"{rva:0} VA (apparent)"
            : s?.OutputWatts is double ow && ow > 0 ? $"{ow:0} W (measured)"
            : s?.OutputVa is double ov && ov > 0 ? $"{ov:0} VA (measured, apparent)"
            : "none - this UPS reports no rated power";

        int current = AppSettings.Current.MaxPowerWatts;
        string overrideLine = current > 0 ? $"\nManual override in effect: {current} W" : "";

        var location = new Point(Left + (Width - 360) / 2, Top + 70);
        using var dialog = new InputDialog(
            "UPS maximum power",
            "UPS reported power: " + reported + overrideLine + "\n\n" +
            "Enter the UPS maximum power in watts to estimate Power as max x load%.\n" +
            "Reset clears the override and uses only the value reported by the UPS.",
            current,
            AppSettings.MaxPowerLimitWatts,
            location);

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        AppSettings.Current.MaxPowerWatts = dialog.Number;
        AppSettings.Current.Save();

        // Re-render right away; the new override is picked up by PowerText().
        Update(_lastSample);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        _isOpen = Visible;
    }

    // ------------------------------------------------------------------ layout helpers

    /// <summary>Adds a caption/value row and returns the (right-aligned) value label.</summary>
    private Label AddRow(int y, string caption)
    {
        var label = new Label
        {
            Text = caption,
            ForeColor = UpsPresentation.TextSecondary,
            BackColor = UpsPresentation.WindowBackground,
            AutoSize = true,
            Location = new Point(20, y),
        };
        Controls.Add(label);

        var value = new Label
        {
            Text = "—",
            ForeColor = UpsPresentation.TextPrimary,
            BackColor = UpsPresentation.WindowBackground,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            AutoSize = true,
        };
        value.Location = new Point(FormWidth - 20 - value.PreferredWidth, y);
        Controls.Add(value);
        return value;
    }

    /// <summary>
    /// Runs <paramref name="action"/> when the label is double-clicked with the
    /// left button (fires on button release, unlike a raw second MouseDown).
    /// </summary>
    private static void AttachEditableDoubleTap(Label label, Action action)
    {
        label.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                action();
            }
        };
    }

    private void AddDivider(int y)
    {
        Controls.Add(new Panel
        {
            Location = new Point(20, y),
            Size = new Size(FormWidth - 40, 1),
            BackColor = UpsPresentation.CardBackground,
        });
    }

    private static GraphicsPath RoundedRectangle(int radius)
    {
        var bounds = new Rectangle(0, 0, FormWidth, FormHeight);
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
