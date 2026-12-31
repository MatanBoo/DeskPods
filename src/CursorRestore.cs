using System;
using System.Runtime.InteropServices;

// Always-safe Windows cursor restore. Glide (and a crash of Glide) can leave the system
// cursors replaced or hidden. DeskPods calls this on host start when Glide is not running,
// and after every stop of the Glide process DeskPods started.
static class CursorRestore
{
    public const uint SPI_SETCURSORS = 0x0057;
    public static int Calls;   // selftest

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);
    [DllImport("user32.dll")] static extern int ShowCursor(bool bShow);
    [DllImport("user32.dll")] static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

    public static bool GlideWindowPresent()
    {
        try { return FindWindow("GlideCursor", null) != IntPtr.Zero; } catch { return false; }
    }

    // SPI_SETCURSORS reloads the user's cursor scheme. ShowCursor(true) until the display
    // counter is no longer negative, so a blank/invisible cursor cannot stick.
    public static void Apply()
    {
        Calls++;
        try { SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, 0); } catch { }
        try
        {
            for (int i = 0; i < 16; i++)
            {
                int n = ShowCursor(true);
                if (n >= 0) break;
            }
        }
        catch { }
    }

    // Host start: if Glide is not running, put the normal cursor back in case a previous
    // crash left the system cursors replaced.
    public static void IfGlideNotRunning()
    {
        if (GlideWindowPresent()) return;
        Apply();
    }
}
