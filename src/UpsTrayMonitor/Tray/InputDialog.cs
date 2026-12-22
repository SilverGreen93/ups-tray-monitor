using System.Drawing;
using System.Media;

namespace UpSTrayMonitor.Tray;

/// <summary>
/// Minimal themed prompt for a non-negative whole number or a text value.
/// Matches the popup window's palette; Enter accepts, Esc cancels.
/// </summary>
internal sealed class InputDialog : Form
{
    private readonly TextBox _input;
    private readonly bool _numeric;
    private readonly int _currentNumber;
    private readonly int _maxNumber;

    /// <summary>The number the user entered (valid whenever <see cref="DialogResult"/> is OK).</summary>
    public int Number { get; private set; }

    /// <summary>The trimmed text the user entered, or null when the value was reset.</summary>
    public string? TextValue { get; private set; }

    public InputDialog(string title, string prompt, int current, int max, Point location)
        : this(title, prompt, location, true, current, max, null, 0)
    {
    }

    public InputDialog(string title, string prompt, string? current, int maxLength, Point location)
        : this(title, prompt, location, false, 0, 0, current, maxLength)
    {
    }

    private InputDialog(
        string title,
        string prompt,
        Point location,
        bool numeric,
        int currentNumber,
        int maxNumber,
        string? currentText,
        int maxLength)
    {
        _numeric = numeric;
        _currentNumber = currentNumber;
        _maxNumber = maxNumber;
        Number = currentNumber;
        TextValue = currentText;

        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ControlBox = false;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Location = location;
        BackColor = UpsPresentation.WindowBackground;
        ForeColor = UpsPresentation.TextPrimary;
        Font = new Font("Segoe UI", 9.5f);
        ClientSize = new Size(360, 140);

        // Auto-sized so long prompts (e.g. a UPS-reported power sentence) never clip;
        // the rest of the layout is placed relative to the prompt's measured height.
        var promptLabel = new Label
        {
            Text = prompt,
            ForeColor = UpsPresentation.TextSecondary,
            BackColor = UpsPresentation.WindowBackground,
            AutoSize = true,
            MaximumSize = new Size(ClientSize.Width - 32, 0),
            Location = new Point(16, 14),
        };
        Controls.Add(promptLabel);

        int inputY = promptLabel.Bottom + 12;

        _input = new TextBox
        {
            Location = new Point(16, inputY),
            Size = new Size(numeric ? 110 : ClientSize.Width - 32, 26),
            BackColor = UpsPresentation.CardBackground,
            ForeColor = UpsPresentation.TextPrimary,
        };
        if (numeric)
        {
            _input.KeyPress += (_, e) =>
            {
                if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
                {
                    e.Handled = true;
                }
            };
        }
        else
        {
            _input.MaxLength = maxLength;
        }
        Controls.Add(_input);

        if (numeric)
        {
            var unitLabel = new Label
            {
                Text = "W",
                ForeColor = UpsPresentation.TextSecondary,
                BackColor = UpsPresentation.WindowBackground,
                AutoSize = true,
                Location = new Point(132, inputY + 4),
            };
            Controls.Add(unitLabel);
        }

        ClientSize = new Size(360, inputY + 26 + 14 + 36);

        var okButton = MakeDialogButton("OK", new Point(ClientSize.Width - 178, ClientSize.Height - 40));
        okButton.ForeColor = UpsPresentation.TextPrimary;
        okButton.Click += (_, _) => Accept();
        var cancelButton = MakeDialogButton("Cancel", new Point(ClientSize.Width - 90, ClientSize.Height - 40));
        cancelButton.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };
        // Clears the override so the app falls back to whatever the UPS reports.
        var resetButton = MakeDialogButton("Reset", new Point(16, ClientSize.Height - 40));
        resetButton.Visible = numeric ? currentNumber > 0 : !string.IsNullOrWhiteSpace(currentText);
        resetButton.Click += (_, _) =>
        {
            if (numeric)
            {
                Number = 0;
            }
            else
            {
                TextValue = null;
            }
            DialogResult = DialogResult.OK;
            Close();
        };
        Controls.Add(okButton);
        Controls.Add(cancelButton);
        Controls.Add(resetButton);

        AcceptButton = okButton;
        CancelButton = cancelButton;

        if (numeric)
        {
            if (currentNumber > 0)
            {
                _input.Text = currentNumber.ToString();
            }
        }
        else if (!string.IsNullOrEmpty(currentText))
        {
            _input.Text = currentText;
        }

        Shown += (_, _) =>
        {
            _input.Focus();
            _input.SelectAll();
        };

        ThemeBinding.Register(this, ApplyTheme);
    }

    /// <summary>Reapplies the palette while the dialog is open.</summary>
    private void ApplyTheme()
    {
        BackColor = UpsPresentation.WindowBackground;
        ForeColor = UpsPresentation.TextPrimary;

        foreach (Control control in Controls)
        {
            switch (control)
            {
                case TextBox textBox:
                    textBox.BackColor = UpsPresentation.CardBackground;
                    textBox.ForeColor = UpsPresentation.TextPrimary;
                    break;

                case Button button:
                    button.BackColor = UpsPresentation.WindowBackground;
                    button.ForeColor = UpsPresentation.TextSecondary;
                    button.FlatAppearance.MouseOverBackColor = UpsPresentation.CardBackground;
                    button.FlatAppearance.MouseDownBackColor = UpsPresentation.CardBackground;
                    break;

                case Label label:
                    label.BackColor = UpsPresentation.WindowBackground;
                    label.ForeColor = UpsPresentation.TextSecondary;
                    break;
            }
        }

        if (AcceptButton is Button acceptButton)
        {
            acceptButton.ForeColor = UpsPresentation.TextPrimary;
        }
    }

    private void Accept()
    {
        if (_numeric)
        {
            // Empty input means "reset to 0"; anything else must parse.
            if (_input.Text.Trim().Length == 0)
            {
                Number = 0;
            }
            else if (!int.TryParse(_input.Text.Trim(), out int parsed) || parsed < 0 || parsed > _maxNumber)
            {
                Number = _currentNumber;
                SystemSounds.Beep.Play();
                return;
            }
            else
            {
                Number = parsed;
            }
        }
        else
        {
            // MaxLength already caps the raw input, so the trimmed value always fits.
            string value = _input.Text.Trim();
            TextValue = value.Length == 0 ? null : value;
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private static Button MakeDialogButton(string text, Point location)
    {
        var button = new Button
        {
            Text = text,
            Location = location,
            Size = new Size(80, 28),
            FlatStyle = FlatStyle.Flat,
            ForeColor = UpsPresentation.TextSecondary,
            BackColor = UpsPresentation.WindowBackground,
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = UpsPresentation.CardBackground;
        button.FlatAppearance.MouseDownBackColor = UpsPresentation.CardBackground;
        return button;
    }
}
