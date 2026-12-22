using System.Windows.Forms;
using Microsoft.Win32;

namespace UpSTrayMonitor.Tray;

/// <summary>Reads the Windows application color mode and notifies the UI when it changes.</summary>
public static class WindowsTheme
{
    private const int WmSettingChange = 0x001A;
    private const int WmThemeChanged = 0x031A;
    private const string PersonalizeKey =
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private static readonly object Sync = new();
    private static WindowsThemeMessageFilter? _messageFilter;
    private static SynchronizationContext? _uiContext;
    private static bool _lastIsDark = ReadIsDark();

    /// <summary>Raised on the UI thread when the Windows application theme changes.</summary>
    public static event EventHandler? Changed;

    /// <summary>
    /// True when Windows is using its dark application theme. If the setting is
    /// unavailable, retain the application's original dark theme.
    /// </summary>
    public static bool IsDark => ReadIsDark();

    /// <summary>Starts listening for Windows theme changes. Safe to call more than once.</summary>
    public static void Start()
    {
        lock (Sync)
        {
            if (_messageFilter != null)
            {
                return;
            }

            _uiContext = SynchronizationContext.Current;
            _messageFilter = new WindowsThemeMessageFilter();
            Application.AddMessageFilter(_messageFilter);
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            SystemEvents.PaletteChanged += OnPaletteChanged;
        }

        // Catch a change that happened while the listeners were being installed.
        Refresh();
    }

    /// <summary>Stops listening for Windows theme changes.</summary>
    public static void Stop()
    {
        WindowsThemeMessageFilter? filter;
        lock (Sync)
        {
            filter = _messageFilter;
            _messageFilter = null;
            _uiContext = null;
        }

        if (filter != null)
        {
            Application.RemoveMessageFilter(filter);
        }

        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        SystemEvents.PaletteChanged -= OnPaletteChanged;
    }

    private static void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e) => Refresh();

    private static void OnPaletteChanged(object? sender, EventArgs e) => Refresh();

    internal static void Refresh()
    {
        bool current = ReadIsDark();
        SynchronizationContext? context;
        lock (Sync)
        {
            if (current == _lastIsDark)
            {
                return;
            }

            _lastIsDark = current;
            context = _uiContext;
        }

        if (context == null)
        {
            PublishChanged();
            return;
        }

        // SystemEvents can arrive on a different thread. Posting also keeps
        // control updates out of the middle of a Windows message.
        context.Post(static _ => PublishChanged(), null);
    }

    private static void PublishChanged() => Changed?.Invoke(null, EventArgs.Empty);

    private static bool ReadIsDark()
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

    private sealed class WindowsThemeMessageFilter : IMessageFilter
    {
        public bool PreFilterMessage(ref Message m)
        {
            // Windows 10/11 broadcasts ImmersiveColorSet changes with
            // WM_SETTINGCHANGE. Handle all setting changes and re-read the
            // registry so this also works with other theme-notification variants.
            if (m.Msg is WmSettingChange or WmThemeChanged)
            {
                Refresh();
            }

            return false;
        }
    }
}
