using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

// ---------------------------------------------------------------- internal measuring tool (no UI, no focus): signalled through Local\DeskPodsMemProbe.
// Measures memory while idle, with the Games folder open (off-screen, never activated) and after it closes, plus the frame pacing of the
// open animation and of a smooth scroll. Writes memprobe.log next to settings.json. Does nothing unless the event is signalled.
static class MemProbe
{
    static List<double> frames; static double lastT = -1;
    static void OnFrame(object s, EventArgs e)
    {
        var re = e as RenderingEventArgs; if (re == null || frames == null) return;
        double t = re.RenderingTime.TotalMilliseconds; if (t == lastT) return;
        if (lastT >= 0) frames.Add(t - lastT); lastT = t;
    }
    static void StartFrames() { frames = new List<double>(); lastT = -1; CompositionTarget.Rendering += OnFrame; }
    static string StopFrames(string what)
    {
        CompositionTarget.Rendering -= OnFrame; var f = frames ?? new List<double>(); frames = null;
        if (f.Count < 3) return what + ": frames=" + f.Count;
        var s = f.OrderBy(x => x).ToList(); double med = s[s.Count / 2], p95 = s[Math.Min(s.Count - 1, (int)(s.Count * 0.95))], avg = f.Average();
        int slow = f.Count(x => x > med * 1.6);
        return string.Format("{0}: frames={1} median={2:0.0}ms (~{3:0}fps) p95={4:0.0}ms max={5:0.0}ms slow(>1.6x median)={6}", what, f.Count, med, 1000 / med, p95, s[s.Count - 1], slow);
    }
    public static string Sample(string what)
    {
        var p = Process.GetCurrentProcess(); p.Refresh();
        return string.Format("{0}: private={1:0.0}MB workingset={2:0.0}MB managed={3:0.0}MB", what, p.PrivateMemorySize64 / 1048576.0, p.WorkingSet64 / 1048576.0, GC.GetTotalMemory(false) / 1048576.0);
    }
    public static void Listen(HostApp host)
    {
        try
        {
            var ev = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\DeskPodsMemProbe");
            ThreadPool.RegisterWaitForSingleObject(ev, (o, to) => host.App.Dispatcher.BeginInvoke(new Action(() => Run(host))), null, -1, false);
        }
        catch { }
    }
    // Local\DeskPodsLiteProbe: CPU + memory for 15 s normal, then 15 s in Game Mode lite (forced, nothing visible changes except the lighter look), then back
    public static void ListenLite(HostApp host)
    {
        try
        {
            var ev = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\DeskPodsLiteProbe");
            ThreadPool.RegisterWaitForSingleObject(ev, (o, to) => host.App.Dispatcher.BeginInvoke(new Action(() => RunLite(host))), null, -1, false);
        }
        catch { }
    }
    static string Cpu(string what, TimeSpan cpu0, DateTime t0)
    {
        var p = Process.GetCurrentProcess(); p.Refresh();
        double ms = (p.TotalProcessorTime - cpu0).TotalMilliseconds, wall = (DateTime.UtcNow - t0).TotalMilliseconds;
        return string.Format("{0}: cpu={1:0.00}% of one core ({2:0} ms in {3:0.0} s) threads={4} ", what, ms / wall * 100, ms, wall / 1000, p.Threads.Count) + Sample("mem");
    }
    static void RunLite(HostApp host)
    {
        if (busy) return;
        if (GameMode.Active) { Log("lite probe skipped: a game is running"); return; }
        try { var fw = FolderWindow.Visible; if (fw != null && fw.IsOpen) { Log("lite probe skipped: a folder is open"); return; } } catch { }
        busy = true; var d = host.App.Dispatcher;
        Log("---- lite probe (build " + File.GetLastWriteTime(System.Reflection.Assembly.GetExecutingAssembly().Location).ToString("MMdd HHmm") + ")");
        var c0 = Process.GetCurrentProcess().TotalProcessorTime; var t0 = DateTime.UtcNow;
        After(d, 15000, () =>
        {
            Log(Cpu("normal, 15 s", c0, t0));
            GameMode.ForceLite = true; try { host.EnterGameMode(); } catch { }
            After(d, 3000, () =>
            {
                var c1 = Process.GetCurrentProcess().TotalProcessorTime; var t1 = DateTime.UtcNow;
                After(d, 15000, () =>
                {
                    Log(Cpu("game mode lite, 15 s (after 3 s to settle)", c1, t1));
                    GameMode.ForceLite = false; try { host.LeaveGameMode(); } catch { }
                    Log("lite probe: back to normal"); busy = false;
                });
            });
        });
    }
    static void After(Dispatcher d, int ms, Action a) { var t = new DispatcherTimer(DispatcherPriority.Normal, d) { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += (s, e) => { t.Stop(); try { a(); } catch (Exception ex) { Log("error " + ex.Message); } }; t.Start(); }
    public static void Note(string s) { Log(s); }
    static void Log(string s) { try { File.AppendAllText(Path.Combine(Store.Dir, "memprobe.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + s + Environment.NewLine); } catch { } }
    static bool busy;
    static void Run(HostApp host)
    {
        if (busy) return; busy = true;
        var d = host.App.Dispatcher;
        int tier = RenderCapability.Tier >> 16;
        Log("---- probe (build " + File.GetLastWriteTime(System.Reflection.Assembly.GetExecutingAssembly().Location).ToString("MMdd HHmm") + ") render tier=" + tier + " pace=" + Motion.MaxRate() + "Hz");
        Log(Sample("idle (all folders closed)"));
        // drag frame: a simulated cursor path (a function, never real mouse input) drives the hidden landing frame for 1 s on the compositor clock
        long st0 = Stopwatch.GetTimestamp();
        Func<Native.POINT> path = () => { double f = (Stopwatch.GetTimestamp() - st0) / (double)Stopwatch.Frequency; return new Native.POINT { x = (int)(200 + 1400 * Math.Min(1, f)), y = (int)(400 + 250 * Math.Sin(f * 6)) }; };
        DeskDropPreview.Begin(null, null, "drag frame, simulated path (hidden, 1 s)", true, path, true);
        After(d, 1000, () =>
        {
            DeskDropPreview.End(true);
            // the drop surface grows to full size when an icon is pressed (still click-through); time it and the frames right after
            var sw = Stopwatch.StartNew(); StartFrames(); DesktopSurface.Warm(); double warm = sw.Elapsed.TotalMilliseconds;
            After(d, 400, () => { Log(StopFrames(string.Format("press -> drop surface ready ({0:0.0} ms on the UI thread), next 400 ms", warm))); After(d, 2600, () => RunGames(host)); });
        });
    }
    static void RunGames(HostApp host)
    {
        var d = host.App.Dispatcher;
        FolderWindow p = null;
        try { p = host.EnsurePopup(GamesHost.Id); } catch { }
        if (p == null) { Log("no Games folder"); busy = false; return; }
        FolderWindow.TestOffscreen = true; p.ShowActivated = false;
        StartFrames();
        host.Open(GamesHost.Id);
        After(d, 600, () =>
        {
            Log(StopFrames("open animation (first 600 ms)"));
            After(d, 400, () =>
            {
                StartFrames();
                if (p.Scroller != null) p.Scroller.ScrollBy(100000);
                After(d, 900, () =>
                {
                    Log(StopFrames("smooth scroll to the end (900 ms)") + (p.AppsScroll != null ? " offset=" + p.AppsScroll.VerticalOffset.ToString("0") + "/" + p.AppsScroll.ScrollableHeight.ToString("0") : ""));
                    After(d, 1500, () =>
                    {
                        Log(Sample("Games folder open (3.4 s)"));
                        p.Quit();
                        After(d, 400, () => { FolderWindow.TestOffscreen = false; p.ShowActivated = true; });
                        After(d, 3000, () => Log(Sample("closed (3 s later)")));
                        After(d, 30000, () => { Log(Sample("closed (30 s later)")); busy = false; });
                    });
                });
            });
        });
    }
}
