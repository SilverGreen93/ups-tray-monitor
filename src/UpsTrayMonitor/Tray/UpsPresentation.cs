using System.Drawing;

namespace UpSTrayMonitor.Tray;

/// <summary>Shared formatting/colors for the tray tooltip and popup window.</summary>
public static class UpsPresentation
{
    // Keep the original dark palette and provide a contrasting light palette.
    // Properties read the Windows setting when the UI is created or refreshed
    // so every form uses the same theme.
    private static readonly Color DarkWindowBackground = Color.FromArgb(0x14, 0x17, 0x1E);
    private static readonly Color DarkCardBackground = Color.FromArgb(0x1D, 0x22, 0x2D);
    private static readonly Color DarkTextPrimary = Color.FromArgb(0xEA, 0xEE, 0xF5);
    private static readonly Color DarkTextSecondary = Color.FromArgb(0x98, 0xA2, 0xB5);

    private static readonly Color LightWindowBackground = Color.FromArgb(0xF7, 0xF8, 0xFA);
    private static readonly Color LightCardBackground = Color.FromArgb(0xE4, 0xE9, 0xF0);
    private static readonly Color LightTextPrimary = Color.FromArgb(0x20, 0x26, 0x2E);
    private static readonly Color LightTextSecondary = Color.FromArgb(0x53, 0x61, 0x73);

    public static Color WindowBackground =>
        WindowsTheme.IsDark ? DarkWindowBackground : LightWindowBackground;

    public static Color CardBackground =>
        WindowsTheme.IsDark ? DarkCardBackground : LightCardBackground;

    public static Color TextPrimary =>
        WindowsTheme.IsDark ? DarkTextPrimary : LightTextPrimary;

    public static Color TextSecondary =>
        WindowsTheme.IsDark ? DarkTextSecondary : LightTextSecondary;

    public static Color Online => WindowsTheme.IsDark
        ? Color.FromArgb(0x34, 0xC7, 0x59)
        : Color.FromArgb(0x14, 0x7D, 0x46);

    public static Color OnBattery => WindowsTheme.IsDark
        ? Color.FromArgb(0xF5, 0x9E, 0x0B)
        : Color.FromArgb(0xA1, 0x5C, 0x00);

    public static Color Critical => WindowsTheme.IsDark
        ? Color.FromArgb(0xE5, 0x48, 0x4D)
        : Color.FromArgb(0xC4, 0x3D, 0x43);

    public static Color Unknown => WindowsTheme.IsDark
        ? Color.FromArgb(0x7D, 0x87, 0x99)
        : Color.FromArgb(0x66, 0x70, 0x85);

    /// <summary>Text color used on the colored status pill.</summary>
    public static Color StatusTextColor => WindowsTheme.IsDark
        ? Color.FromArgb(0x10, 0x12, 0x18)
        : Color.White;

    /// <summary>Power value color while the user's manual max-power override is in use.</summary>
    public static Color PowerOverride => WindowsTheme.IsDark
        ? Color.FromArgb(0xFF, 0x9F, 0x43)
        : Color.FromArgb(0xB8, 0x5C, 0x00);

    public static Color Link => WindowsTheme.IsDark
        ? Color.FromArgb(0x6C, 0xB6, 0xFF)
        : Color.FromArgb(0x17, 0x69, 0xAA);

    // The tray icon is drawn independently of the tray's own background.
    public static Color IconBodyBackground => WindowsTheme.IsDark
        ? Color.FromArgb(0x24, 0x29, 0x33)
        : Color.FromArgb(0xDD, 0xE4, 0xEC);

    public static Color IconDetail => WindowsTheme.IsDark
        ? Color.FromArgb(0x12, 0x15, 0x1C)
        : Color.White;

    public static string StatusText(UpsSample? sample)
    {
        if (sample == null)
        {
            return "No data";
        }

        return sample.Status switch
        {
            UpsStatus.Online => "On line",
            UpsStatus.OnBattery => "On battery",
            UpsStatus.Critical => "Critical",
            _ => sample.HasData() ? "Online" : "No data",
        };
    }

    public static Color StatusColor(UpsSample? sample)
    {
        if (sample == null)
        {
            return Unknown;
        }

        return sample.Status switch
        {
            UpsStatus.Online => Online,
            UpsStatus.OnBattery => OnBattery,
            UpsStatus.Critical => Critical,
            _ => sample.HasData() ? Online : Unknown,
        };
    }

    /// <summary>Tooltip text shown on hover (NotifyIcon limit: 128 chars).</summary>
    public static string BuildTooltip(UpsSample? sample)
    {
        if (sample == null || !sample.HasData())
        {
            return "UPS Monitor: no UPS data detected";
        }

        var lines = new List<string>(6)
        {
            "UPS: " + StatusText(sample),
        };

        if (sample.BatteryPercent != null)
        {
            lines.Add($"Battery: {sample.BatteryPercent}%");
        }

        if (sample.InputVoltage != null)
        {
            lines.Add($"Input: {sample.InputVoltage:0.#} V");
        }

        if (sample.BatteryVoltage != null)
        {
            lines.Add($"Battery: {sample.BatteryVoltage:0.#} V");
        }

        if (sample.LoadPercent != null)
        {
            lines.Add($"Load: {sample.LoadPercent}%");
        }

        if (sample.PowerText() is string power)
        {
            lines.Add($"Power: {power}");
        }

        if (sample.RuntimeMinutes != null)
        {
            lines.Add($"Runtime: ~{sample.RuntimeMinutes} min");
        }

        string text = string.Join("\n", lines);
        return text.Length <= 128 ? text : text[..127] + "…";
    }
}

/// <summary>Extension helpers for samples.</summary>
public static class SampleExtensions
{
    /// <summary>
    /// Output power, always in watts, using this precedence:
    /// UPS-measured active power; then load % x rated power, where the user's
    /// manually set maximum power (popup: double-click the Power value) replaces
    /// the UPS's rated value; then measured apparent power (VA) converted at a
    /// 0.6 power factor (typical for desktop/UPS loads); then load % x rated VA
    /// with the same conversion.
    /// </summary>
    public static string? PowerText(this UpsSample sample)
    {
        if (sample.OutputWatts is > 0)
        {
            return $"{sample.OutputWatts:0} W";
        }

        if (EffectiveRatedWatts(sample) is > 0 and double rated && sample.LoadPercent is int load)
        {
            return $"{rated * load / 100.0:0} W";
        }

        if (sample.OutputVa is > 0)
        {
            return $"{sample.OutputVa * 0.6:0} W";
        }

        if (sample.RatedVa is > 0 && sample.LoadPercent is int loadVa)
        {
            return $"{sample.RatedVa * 0.6 * loadVa / 100.0:0} W";
        }

        return sample.OutputWatts is null ? null : $"{sample.OutputWatts:0} W";
    }

    /// <summary>True while the displayed Power is derived from the user's manual max-power override.</summary>
    public static bool PowerUsesOverride(this UpsSample sample) =>
        AppSettings.Current.MaxPowerWatts > 0
        && sample.OutputWatts is not > 0
        && sample.LoadPercent != null;

    /// <summary>The rated (maximum) watts used for the load % estimate; the user's override replaces the UPS value.</summary>
    private static double? EffectiveRatedWatts(UpsSample sample) =>
        AppSettings.Current.MaxPowerWatts > 0 ? AppSettings.Current.MaxPowerWatts : sample.RatedWatts;

    public static bool HasData(this UpsSample sample) =>
        sample.Status != UpsStatus.Unknown
        || sample.BatteryPercent != null
        || sample.InputVoltage != null
        || sample.LoadPercent != null
        || sample.OutputWatts != null
        || sample.OutputVa != null
        || sample.RuntimeMinutes != null;
}
