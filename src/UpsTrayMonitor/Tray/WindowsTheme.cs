using Microsoft.Win32;

namespace UpSTrayMonitor.Tray;

/// <summary>Reads the Windows application color mode.</summary>
public static class WindowsTheme
{
    private const string PersonalizeKey =
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    /// <summary>
    /// True when Windows is using its dark application theme. If the setting is
    /// unavailable, retain the application's original dark theme.
    /// </summary>
    public static bool IsDark
    {
        get
        {
            try
            {
                object? value = Registry.GetValue(PersonalizeKey, "AppsUseLightTheme", null);
                return value is null || Convert.ToInt32(value) == 0;
            }
            catch
            {
                return true;
            }
        }
    }
}
