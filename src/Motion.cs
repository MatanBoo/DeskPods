using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Forms;

// ---------------------------------------------------------------- silky, vsync-paced, interruptible motion
static class Motion
{
    public static int Hz = 144;
    static bool inited;
    public static bool Sync = true; public static int Manual = 144;
    public static void Apply(Settings s)
    {
        Sync = s.animSync; Manual = Math.Max(30, Math.Min(360, s.animRate <= 0 ? 144 : s.animRate));
        L.Apply(s.language);
    }
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateDC(string drv, string dev, string port, IntPtr init);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out System.Drawing.Point p);
    static Dictionary<string, int> rates;
    static int DetectDev(string dev)
    {
        try { IntPtr dc = CreateDC(null, dev, null, IntPtr.Zero); if (dc == IntPtr.Zero) return 0; int r = GetDeviceCaps(dc, 116); DeleteDC(dc); return r > 1 ? r : 0; } catch { return 0; }
    }
    // forget cached per-monitor rates (display change / settings button)
    public static void Refresh() { rates = null; }
    static Dictionary<string, int> Rates()
    {
        var r = rates; if (r != null) return r;
        r = new Dictionary<string, int>();
        try { foreach (var s in System.Windows.Forms.Screen.AllScreens) { int hz = DetectDev(s.DeviceName); r[s.DeviceName] = hz > 1 ? hz : 60; } } catch { }
        rates = r; return r;
    }
    public static int RateOf(System.Windows.Forms.Screen s)
    {
        if (s == null) return Hz; int v; return Rates().TryGetValue(s.DeviceName, out v) ? v : Hz;
    }
    // "מסך 1: 144Hz" per monitor, primary first
    public static List<string> Describe()
    {
        var l = new List<string>();
        try
        {
            foreach (var s in System.Windows.Forms.Screen.AllScreens)
            {
                string n = s.DeviceName; int i = n.LastIndexOf("DISPLAY", StringComparison.OrdinalIgnoreCase); string num = i >= 0 ? n.Substring(i + 7) : (l.Count + 1).ToString();
                l.Add(L.T("מסך ") + num + ": " + RateOf(s) + "Hz" + (s.Primary ? L.T(" (ראשי)") : ""));
            }
        }
        catch { }
        return l;
    }
    // v0.9.5: mixed refresh rates (e.g. 144Hz + 75Hz). WPF renders every window on ONE composition clock (DWM, driven by the fastest
    // monitor). Capping an animation on the 75Hz monitor to DesiredFrameRate=75 makes WPF skip every ~2nd tick at an irregular beat
    // (144/75 = 1.92), which is exactly the stutter seen on the slower monitor. Pacing every animation at the FASTEST detected rate keeps
    // WPF on the composition clock, and DWM presents each monitor's own VSync cleanly (75Hz gets a fresh frame on every refresh).
    public static int PaceRate(IEnumerable<int> monitorRates)
    {
        int m = 0;
        if (monitorRates != null) foreach (var r in monitorRates) if (r > m && r <= 1000) m = r;
        return m >= 30 ? m : Math.Max(30, Math.Min(1000, Hz));
    }
    public static int MaxRate() { try { return PaceRate(Rates().Values); } catch { return Math.Max(30, Hz); } }
    // the rate an animation should run at: the manual value, or (auto sync) the fastest monitor's refresh rate on every monitor (see PaceRate)
    public static int RateFor(IAnimatable t)
    {
        if (!Sync) return Manual;
        return MaxRate();
    }
    // the refresh rate of the monitor an element lives on (display only; animations use RateFor)
    public static int MonitorRateFor(IAnimatable t)
    {
        System.Windows.Forms.Screen scr = null;
        try
        {
            var ue = t as UIElement;
            if (ue != null)
            {
                var w = Window.GetWindow(ue);
                if (w != null) { var h = new System.Windows.Interop.WindowInteropHelper(w).Handle; if (h != IntPtr.Zero) scr = System.Windows.Forms.Screen.FromHandle(h); }
            }
            if (scr == null) { System.Drawing.Point p; GetCursorPos(out p); scr = System.Windows.Forms.Screen.FromPoint(p); }
        }
        catch { }
        return Math.Max(30, Math.Min(1000, RateOf(scr)));
    }
    // frame-driven code (CompositionTarget.Rendering): never throttle below the composition clock in auto sync (no 144/75 beat on the slower monitor)
    public static double FrameGap() { try { return 1.0 / (Sync ? MaxRate() : Manual); } catch { return 1.0 / Math.Max(30, Hz); } }
    static IEasingFunction outEase, springEase;
    public static IEasingFunction Out { get { Init(); return outEase; } }
    public static IEasingFunction Spring { get { Init(); return springEase; } }

    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr dc, int i);

    public static void Init()
    {
        if (inited) return; inited = true;
        try
        {
            IntPtr dc = GetDC(IntPtr.Zero); int r = GetDeviceCaps(dc, 116); ReleaseDC(IntPtr.Zero, dc);
            if (r >= 50 && r <= 500) Hz = r;
        }
        catch { }
        try { Apply(Store.LoadSettings()); } catch { }
        // baked ease-out (cubic-bezier 0.16,1, 0.3,1) and a soft spring with a small overshoot — both used as-is (EasingMode.EaseIn)
        outEase = new CubicBezierEase(0.16, 1, 0.3, 1);
        springEase = new SoftSpringEase();
    }

    // snapshot the current (possibly already-animated) value and retarget; paced at the display refresh
    public static void To(IAnimatable t, DependencyProperty p, double dest, int ms, IEasingFunction ease)
    {
        Init();
        var d = t as DependencyObject; double from = dest;
        try { from = Convert.ToDouble(d.GetValue(p)); } catch { }
        if (Dormant) ms = 1;
        var a = new DoubleAnimation(from, dest, TimeSpan.FromMilliseconds(Math.Max(1, ms))) { EasingFunction = ease, FillBehavior = FillBehavior.HoldEnd };
        Timeline.SetDesiredFrameRate(a, RateFor(t));
        t.BeginAnimation(p, a, HandoffBehavior.SnapshotAndReplace);
    }
    public static void From(IAnimatable t, DependencyProperty p, double from, double dest, int ms, IEasingFunction ease)
    {
        Init();
        if (Dormant) ms = 1;
        var a = new DoubleAnimation(from, dest, TimeSpan.FromMilliseconds(Math.Max(1, ms))) { EasingFunction = ease, FillBehavior = FillBehavior.HoldEnd };
        Timeline.SetDesiredFrameRate(a, RateFor(t));
        t.BeginAnimation(p, a, HandoffBehavior.SnapshotAndReplace);
    }
    // every animation in the app goes through here: paced at the refresh rate chosen in Settings (auto = the fastest monitor), live
    // WPF only raises CompositionTarget.Rendering as often as its running animations ask for; with nothing animating it falls to ~30 per
    // second. Anything driven per frame (drag icon, drag landing frame, wheel scrolling) holds this pacer: an endless, invisible animation
    // paced at the monitor rate, so every frame of a 144 Hz screen gets a tick. Reference-counted; nothing runs when nobody holds it.
    static int paceRefs; static System.Windows.Media.TranslateTransform pacer;
    public static void Pace(bool on)
    {
        try
        {
            if (on) { if (paceRefs++ > 0) return; pacer = new System.Windows.Media.TranslateTransform(); var a = P(new DoubleAnimation(0, 1, TimeSpan.FromSeconds(1)) { RepeatBehavior = RepeatBehavior.Forever }); pacer.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, a); }
            else { if (paceRefs == 0) return; if (--paceRefs > 0) return; if (pacer != null) pacer.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, null); pacer = null; }
        }
        catch { }
    }
    public static T P<T>(T tl) where T : Timeline { try { Init(); Timeline.SetDesiredFrameRate(tl, RateFor(null)); } catch { } return tl; }
    // safety net for anything created without P(): the default pace of every WPF animation is the chosen rate instead of WPF's 60 fps.
    // (WPF allows this once per process, before the first animation; changes after that reach every animation through P / To / From)
    static bool defInstalled;
    public static void InstallDefaultRate()
    {
        if (defInstalled) return; defInstalled = true;
        try { Init(); Timeline.DesiredFrameRateProperty.OverrideMetadata(typeof(Timeline), new FrameworkPropertyMetadata((int?)RateFor(null))); } catch { }
    }
    // Game Mode: animations finish at once (nothing moves while a game runs)
    public static bool Dormant;
    public static void Cache(UIElement el)
    {
        try { double s = Glass.Dpi(); el.CacheMode = new BitmapCache { EnableClearType = false, RenderAtScale = Math.Max(1, s), SnapsToDevicePixels = true }; } catch { }
    }
}

// cubic-bezier easing (EaseInCore is the final curve; construct already-ease-out control points)
class CubicBezierEase : EasingFunctionBase
{
    readonly double x1, y1, x2, y2;
    public CubicBezierEase(double x1, double y1, double x2, double y2) { this.x1 = x1; this.y1 = y1; this.x2 = x2; this.y2 = y2; EasingMode = EasingMode.EaseIn; }
    protected override Freezable CreateInstanceCore() { return new CubicBezierEase(x1, y1, x2, y2); }
    protected override double EaseInCore(double t)
    {
        if (t <= 0) return 0; if (t >= 1) return 1;
        double u = t;
        for (int i = 0; i < 8; i++)
        {
            double x = Bx(u) - t, dx = BxD(u); if (Math.Abs(dx) < 1e-6) break;
            u -= x / dx; if (u < 0) u = 0; else if (u > 1) u = 1;
        }
        return By(u);
    }
    double Bx(double u) { double m = 1 - u; return 3 * m * m * u * x1 + 3 * m * u * u * x2 + u * u * u; }
    double By(double u) { double m = 1 - u; return 3 * m * m * u * y1 + 3 * m * u * u * y2 + u * u * u; }
    double BxD(double u) { double m = 1 - u; return 3 * m * m * x1 + 6 * m * u * (x2 - x1) + 3 * u * u * (1 - x2); }
}

// critically-damped-ish spring with a ~8% overshoot, then a clean settle
class SoftSpringEase : EasingFunctionBase
{
    public SoftSpringEase() { EasingMode = EasingMode.EaseIn; }
    protected override Freezable CreateInstanceCore() { return new SoftSpringEase(); }
    protected override double EaseInCore(double t)
    {
        if (t <= 0) return 0; if (t >= 1) return 1;
        return 1 - Math.Exp(-8 * t) * Math.Cos(3.2 * t);
    }
}

// ---------------------------------------------------------------- crash safety net: log, recover where possible
static class Crash
{
    public static bool Fatal;
    static int burst; static DateTime burstAt = DateTime.MinValue;
    static string LogPath { get { return System.IO.Path.Combine(Store.Dir, "crash.log"); } }
    public static void Log(string where, Exception ex)
    {
        try
        {
            var fi = new FileInfo(LogPath); if (fi.Exists && fi.Length > 512 * 1024) { try { File.Delete(LogPath + ".old"); File.Move(LogPath, LogPath + ".old"); } catch { } }
            File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + where + "] " + (ex == null ? "(null)" : ex.ToString()) + "\r\n\r\n");
        }
        catch { }
    }
    public static void Note(string msg) { try { File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + msg + "\r\n"); } catch { } }
    public static void Install(System.Windows.Application app)
    {
        app.DispatcherUnhandledException += (s, e) =>
        {
            Log("dispatcher", e.Exception);
            // recover and keep the host alive; if it is a runaway loop (many in a few seconds) let it die so the guard restarts a clean host
            if ((DateTime.Now - burstAt).TotalSeconds > 10) { burst = 0; burstAt = DateTime.Now; }
            burst++;
            if (burst > 40) { Fatal = true; return; }
            e.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (s, e) => { Fatal = true; Log("appdomain" + (e.IsTerminating ? " (terminating)" : ""), e.ExceptionObject as Exception ?? new Exception(string.Format("{0}", e.ExceptionObject))); };
        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (s, e) => { Log("task", e.Exception); e.SetObserved(); };
    }
}

// ---------------------------------------------------------------- tray + single-instance settings IPC
static class Ipc
{
    public const string EvSettings = "Local\\DeskPodsOpenSettings";
    public const string EvNew = "Local\\DeskPodsNewFolder";
    public const string EvShow = "Local\\DeskPodsShowManager";
    static HostApp host; static ManagerWindow man; static NotifyIcon tray;
    static EventWaitHandle evS, evN, evM;

    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);

    public static void ListenHost(HostApp h)
    {
        host = h; Motion.Init();
        Take.StartGuard();   // watches this host: restarts it if it dies unexpectedly (limited), restores the desktop when it gives up
        evS = new EventWaitHandle(false, EventResetMode.AutoReset, EvSettings);
        evN = new EventWaitHandle(false, EventResetMode.AutoReset, EvNew);
        ThreadPool.RegisterWaitForSingleObject(evS, (o, to) => h.App.Dispatcher.BeginInvoke(new Action(() => ShowSettings(false))), null, -1, false);
        ThreadPool.RegisterWaitForSingleObject(evN, (o, to) => h.App.Dispatcher.BeginInvoke(new Action(() => ShowSettings(true))), null, -1, false);
        try
        {
            tray = new NotifyIcon();
            tray.Text = L.T("DeskPods");
            L.Changed += () => { try { var t = tray; if (t != null) t.Text = L.T("DeskPods"); } catch { } };
            tray.Icon = AppIcon.Tray();
            tray.Visible = true;
            tray.DoubleClick += (s, e) => h.App.Dispatcher.BeginInvoke(new Action(() => ShowSettings(false)));
            tray.MouseUp += (s, e) => { if (e.Button == MouseButtons.Right) h.App.Dispatcher.BeginInvoke(new Action(TrayMenu)); };
            h.App.Exit += (s, e) => { Take.MarkCleanExit(); HideTray(); };
            h.App.SessionEnding += (s, e) => Take.MarkCleanExit();
        }
        catch { }
        // keep the Run entry pointing at --host only, never the settings window
        try
        {
            if (h.Settings.hostMode && h.Settings.autostart)
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                    k.SetValue("DeskPods", "\"" + Store.Exe + "\" --host");
            }
        }
        catch { }
    }
    public static void ListenManager(Window w)
    {
        evM = new EventWaitHandle(false, EventResetMode.AutoReset, EvShow);
        ThreadPool.RegisterWaitForSingleObject(evM, (o, to) => w.Dispatcher.BeginInvoke(new Action(() =>
        {
            try { if (!w.IsVisible) w.Show(); w.Activate(); var h = new System.Windows.Interop.WindowInteropHelper(w).Handle; ShowWindow(h, 9); SetForegroundWindow(h); } catch { }
        })), null, -1, false);
    }
    // launched without --host: make sure a host is running (it is the thing that shows the folders), then show settings in it
    public static bool EnsureHostAndSignal()
    {
        try
        {
            var s = Store.LoadSettings();
            if (s.hostMode && !Store.HostRunning())
            {
                Crash.Note("[launch] no host running - starting one");
                Store.StartHost();
                for (int i = 0; i < 100 && !Store.HostRunning(); i++) Thread.Sleep(100);
                EventWaitHandle ev = null;
                for (int i = 0; i < 80 && ev == null; i++) { try { ev = EventWaitHandle.OpenExisting(EvSettings); } catch { Thread.Sleep(100); } }
                if (ev != null) { ev.Set(); return true; }
            }
        }
        catch (Exception ex) { Crash.Log("EnsureHostAndSignal", ex); }
        return SignalExisting();
    }
    // true if a host or a settings window is already running and was asked to show settings
    public static bool SignalExisting()
    {
        bool ok = false;
        try { Mutex unusedM; if (Mutex.TryOpenExisting("Local\\DeskPodsManager", out unusedM)) { unusedM.Dispose(); new EventWaitHandle(false, EventResetMode.AutoReset, EvShow).Set(); ok = true; } } catch { }
        try { if (Store.HostRunning()) { new EventWaitHandle(false, EventResetMode.AutoReset, EvSettings).Set(); ok = true; } } catch { }
        if (ok) ActivateByTitle();
        return ok;
    }
    static void ActivateByTitle()
    {
        try { IntPtr h = IntPtr.Zero; foreach (var t in L.All("DeskPods")) { h = FindWindow(null, t); if (h != IntPtr.Zero) break; } if (h != IntPtr.Zero) { ShowWindow(h, 9); SetForegroundWindow(h); } } catch { }
    }
    // "פתח את DeskPods": the main window, opened or brought to the front
    public static MItem CreatorItem(Action pre) { return new MItem(L.T("פתח את DeskPods"), "\uE8F4", () => { if (pre != null) pre(); OpenCreator(); }); }
    public static bool InHost { get { return host != null; } }
    public static void OpenCreator()
    {
        try
        {
            if (host != null) { ShowSettings(false); return; }
            Process.Start(new ProcessStartInfo(Store.Exe) { UseShellExecute = false });
        }
        catch (Exception ex) { Crash.Log("OpenCreator", ex); }
    }
    static bool DisposeTrue(Mutex m) { try { m.Dispose(); } catch { } return true; }
    public static void ShowWidget(string kind) { ShowSettings(false); if (man != null) man.OpenWidget(kind); }
    public static void ShowSettings(bool newFolder)
    {
        if (Environment.GetEnvironmentVariable("MF_TEST_NOSETTINGS") == "1") { Crash.Note("[test] settings window suppressed"); return; }
        try
        {
            Mutex unusedM; if (Mutex.TryOpenExisting("Local\\DeskPodsManager", out unusedM) && DisposeTrue(unusedM) && (man == null || !man.IsVisible))
            {
                try { new EventWaitHandle(false, EventResetMode.AutoReset, EvShow).Set(); } catch { }
                ActivateByTitle();
                return;
            }
        }
        catch { }
        if (host == null) return;
        if (man == null) { man = new ManagerWindow(true); man.HideOnClose = true; }
        if (newFolder) man.RequestNewFolder();
        if (!man.IsVisible) man.Show();
        man.Activate();
        try { var h = new System.Windows.Interop.WindowInteropHelper(man).Handle; ShowWindow(h, 9); SetForegroundWindow(h); } catch { }
    }
    // automatic update check found a newer release: a quiet tray notification; clicking it opens Settings and asks before installing
    // (DeskPods is never closed by surprise, e.g. in the middle of a drag)
    static EventHandler balloonClick;
    public static void UpdateBalloon(UpdateInfo u)
    {
        if (u == null) return;
        try { if (man != null) man.UpdateFound(u); } catch { }
        try
        {
            var t = tray; if (t == null) return;
            if (balloonClick != null) t.BalloonTipClicked -= balloonClick;
            balloonClick = (s, e) => { if (host == null) return; host.App.Dispatcher.BeginInvoke(new Action(() => { ShowSettings(false); if (man != null) man.PromptInstall(u); })); };
            t.BalloonTipClicked += balloonClick;
            t.ShowBalloonTip(15000, L.T("יש עדכון ל-DeskPods"), string.Format(L.T("גרסה {0} מוכנה. לחץ כאן כדי להתקין ולהפעיל מחדש."), "v" + u.Version), ToolTipIcon.Info);
        }
        catch { }
    }
    // a regular Windows folder on the desktop (takeover: placed + named right away; otherwise Explorer shows it)
    public static void NewWinFolder()
    {
        try
        {
            if (host != null && host.Desk.Active)
            {
                var wa = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
                host.Desk.NewWinFolderAt(new System.Windows.Point(wa.Left + wa.Width / 2, wa.Top + wa.Height / 2), true);
            }
            else System.IO.Directory.CreateDirectory(DeskHost.UniqueDesktopFolder());
        }
        catch (Exception ex) { Crash.Log("NewWinFolder", ex); }
    }
    static void TrayMenu()
    {
        try
        {
            // so the custom menu can take focus and dismiss when clicking elsewhere
            if (man != null && man.IsVisible) try { Native.SetForegroundWindow(new System.Windows.Interop.WindowInteropHelper(man).Handle); } catch { }
            var l = new List<MItem>();
            l.Add(Ipc.CreatorItem(null));
            l.Add(new MItem(L.T("יצירת תיקייה"), "\uE8F4", () => ShowSettings(true)));
            l.Add(new MItem(L.T("תיקיית Windows חדשה בשולחן העבודה"), "\uE8B7", () => NewWinFolder()));
            l.Add(MItem.Separator());
            l.Add(new MItem(L.T("יציאה"), "\uE7E8", new Action(ExitAll)) { Danger = true });
            MenuWindow.Open(l, null);
        }
        catch { }
    }
    static void HideTray() { try { if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; } } catch { } }
    public static void ExitAll()
    {
        HideTray();
        try { if (host != null && host.Desk.Active) host.Desk.Disable(); } catch { }
        try { Take.Force(); } catch { }
        try { if (host != null) host.App.Shutdown(); else if (System.Windows.Application.Current != null) System.Windows.Application.Current.Shutdown(); else Environment.Exit(0); } catch { Environment.Exit(0); }
    }
    
}


// ---------------------------------------------------------------- display-synced pump for drag visuals
// WPF raises CompositionTarget.Rendering from a coarse timer when nothing on screen needs re-rendering (a window that is only MOVED is
// not a re-render), which measured ~33 ticks per second on the 144 Hz screen: the drag icon and the blue landing frame trailed the cursor.
// This pump waits for each display refresh (DwmFlush = one tick per composed frame, 144 per second at 144 Hz) on its own thread and runs
// the registered movers there; they only read the cursor and move their window with one asynchronous native move (no WPF, no layout).
static class VsyncPump
{
    [DllImport("dwmapi.dll")] static extern int DwmFlush();
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    public const uint MoveFlags = 0x1 | 0x4 | 0x10 | 0x200 | 0x4000;   // NOSIZE | NOZORDER | NOACTIVATE | NOOWNERZORDER | ASYNCWINDOWPOS
    static readonly object gate = new object(); static readonly List<Action> movers = new List<Action>(); static Thread th;
    public static void Add(Action a)
    {
        lock (gate)
        {
            movers.Add(a);
            if (th == null) { th = new Thread(Loop) { IsBackground = true, Name = "DeskPods vsync pump", Priority = ThreadPriority.AboveNormal }; th.Start(); }
        }
    }
    public static void Remove(Action a) { lock (gate) movers.Remove(a); }
    static void Loop()
    {
        while (true)
        {
            Action[] now;
            lock (gate) { if (movers.Count == 0) { th = null; return; } now = movers.ToArray(); }
            bool ok = false; try { ok = DwmFlush() == 0; } catch { }
            if (!ok) Thread.Sleep(4);
            foreach (var a in now) { try { a(); } catch { } }
        }
    }
}
