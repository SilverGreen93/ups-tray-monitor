using System.Windows.Forms;

namespace UpSTrayMonitor.Tray;

/// <summary>Connects a form's palette refresh method to the Windows theme notification.</summary>
internal static class ThemeBinding
{
    public static void Register(Form form, Action applyTheme)
    {
        EventHandler? handler = null;
        handler = (_, _) =>
        {
            if (form.IsDisposed || form.Disposing)
            {
                return;
            }

            if (form.InvokeRequired)
            {
                if (!form.IsHandleCreated)
                {
                    return;
                }

                try
                {
                    form.BeginInvoke(new Action(applyTheme));
                }
                catch (InvalidOperationException)
                {
                    // The window handle was destroyed while the notification was queued.
                }

                return;
            }

            applyTheme();
        };

        WindowsTheme.Changed += handler;
        form.Disposed += (_, _) => WindowsTheme.Changed -= handler;

        // Also cover a change that happened before this form subscribed.
        applyTheme();
    }
}
