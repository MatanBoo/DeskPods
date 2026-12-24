using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;

// Idle RAM, covered-desktop throttling, and conservative working-set trim.
// Nothing here injects into another process or changes Windows beyond DeskPods' own windows and caches.
static class IdlePower
{
    public static volatile bool Covered;
    public static volatile bool Quiet;
    public static int CoverChanges;
    static DispatcherTimer watch;
    static HostApp host;
    static bool lastCovered;
    static readonly uint SelfPid = (uint)Process.GetCurrentProcess().Id;
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int n);

    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Native.RECT r);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref Native.MONITORINFO mi);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern IntPtr GetTopWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);

    public static bool SkipUiRefresh { get { return Quiet || Covered; } }

    public static void Attach(HostApp h)
    {
        host = h;
        if (watch != null) return;
        watch = new DispatcherTimer(DispatcherPriority.Background, h.App.Dispatcher) { Interval = TimeSpan.FromMilliseconds(1200) };
        watch.Tick += (s, e) => Probe();
        watch.Start();
        Probe();
    }

    public static void Probe()
    {
        bool covered = false;
        try { covered = DesktopCovered(); } catch { }
        Apply(covered);
    }

    public static void Apply(bool covered)
    {
        if (covered == lastCovered && Covered == covered) { Quiet = covered || GameModeLite(); return; }
        lastCovered = covered;
        Covered = covered;
        CoverChanges++;
        Quiet = covered || GameModeLite();
        try { Motion.Dormant = Quiet; } catch { }
        try { DeskCard.Quiet = Quiet; } catch { }
        try { if (Modules.IsLoaded(Modules.Widgets)) WidgetHost.SetQuiet(Quiet); } catch { }
        if (host == null) return;
        if (covered)
        {
            try { FolderWindow.DropPrefetch(); } catch { }
            host.App.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            {
                if (Covered || GameModeLite()) { try { host.ReleaseIdle(); } catch { } }
            }));
        }
        else if (!GameModeLite())
        {
            try { host.ScheduleTrim(); } catch { }
        }
    }

    static bool GameModeLite()
    {
        try { return Modules.IsLoaded(Modules.GameMode) && GameMode.Lite; } catch { return false; }
    }

    // Pure rule used by --selftest: a foreground window covers the desktop when it is fullscreen
    // or maximized on its monitor, and it is not the desktop, the taskbar, or DeskPods itself.
    public static bool WindowCoversDesktop(bool visible, bool iconic, bool ours, string cls, bool fullscreen, bool zoomed)
    {
        if (!visible || iconic || ours) return false;
        if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd") return false;
        return fullscreen || zoomed;
    }

    public static bool DesktopCovered()
    {
        try { if (Modules.IsLoaded(Modules.GameMode) && GameMode.Active) return true; } catch { }
        IntPtr fg = GetForegroundWindow();
        if (fg == IntPtr.Zero) return false;
        if (!WindowCoversOne(fg)) return false;
        // Dual monitors: only throttle when every monitor's desktop is covered.
        try
        {
            if (GetSystemMetrics(80) <= 1) return true;   // SM_CMONITORS
            var screens = System.Windows.Forms.Screen.AllScreens;
            if (screens == null || screens.Length <= 1) return true;
            foreach (var scr in screens)
            {
                if (!MonitorCovered(scr.Bounds.Left, scr.Bounds.Top, scr.Bounds.Right, scr.Bounds.Bottom)) return false;
            }
            return true;
        }
        catch { return true; }
    }

    static bool WindowCoversOne(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !IsWindowVisible(hwnd) || IsIconic(hwnd)) return false;
        uint pid; GetWindowThreadProcessId(hwnd, out pid);
        bool ours = pid == SelfPid;
        var cls = new StringBuilder(64); GetClassName(hwnd, cls, 64);
        Native.RECT r; GetWindowRect(hwnd, out r);
        var mi = new Native.MONITORINFO(); mi.cb = Marshal.SizeOf(typeof(Native.MONITORINFO));
        bool full = false, zoom = IsZoomed(hwnd);
        if (GetMonitorInfo(MonitorFromWindow(hwnd, 2), ref mi))
            full = r.l <= mi.mon.l && r.t <= mi.mon.t && r.r >= mi.mon.r && r.b >= mi.mon.b;
        bool work = false;
        if (GetMonitorInfo(MonitorFromWindow(hwnd, 2), ref mi))
            work = r.l <= mi.work.l + 2 && r.t <= mi.work.t + 2 && r.r >= mi.work.r - 2 && r.b >= mi.work.b - 2;
        return WindowCoversDesktop(true, false, ours, cls.ToString(), full, zoom || work);
    }

    static bool MonitorCovered(int l, int t, int r, int b)
    {
        IntPtr h = GetTopWindow(IntPtr.Zero);
        int guard = 0;
        while (h != IntPtr.Zero && guard++ < 400)
        {
            try
            {
                if (IsWindowVisible(h) && !IsIconic(h))
                {
                    int ex = GetWindowLong(h, -20);
                    if ((ex & 0x80) == 0)   // skip TOOLWINDOW
                    {
                        Native.RECT wr; GetWindowRect(h, out wr);
                        bool covers = wr.l <= l + 2 && wr.t <= t + 2 && wr.r >= r - 2 && wr.b >= b - 2;
                        if (covers && WindowCoversOne(h)) return true;
                    }
                }
            }
            catch { }
            h = GetWindow(h, 2); // GW_HWNDNEXT
        }
        return false;
    }
}

// Bounded icon cache: keep recently used bitmaps, drop the rest after idle. Never a full wipe on the open path.
static class IconCacheOpt
{
    public const int Cap = 72;
    public const int IdleKeep = 28;
}
