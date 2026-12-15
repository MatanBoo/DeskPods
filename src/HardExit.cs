using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

// v0.12.3: a clean exit. The host used to end with Environment.Exit, which shuts the .NET runtime down while the low-level mouse /
// keyboard hook (and Windows media / WinEvent callbacks) can still call into managed code; a call that lands in that window is
// reported by Windows as a crash (0xc0020001). Now the hooks are removed first (and waited for), the exit work runs once, and the
// process ends right away with code 0, without a second runtime shutdown.
static class HardExit
{
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr h, uint code);
    static readonly List<Action> before = new List<Action>(), work = new List<Action>(); static int ran;
    // stop something that calls back from Windows (hooks, watchers): runs first
    public static void BeforeExit(Action a) { lock (before) before.Add(a); }
    // exit work (e.g. restore the desktop icons): also runs on a normal process exit, but only once
    public static void OnExit(Action a) { lock (work) work.Add(a); AppDomain.CurrentDomain.ProcessExit += (s, e) => RunWork(); }
    public static void RunBefore() { List<Action> l; lock (before) { l = before.ToList(); before.Clear(); } foreach (var x in l) { try { x(); } catch { } } }
    public static void RunWork() { if (Interlocked.Exchange(ref ran, 1) == 1) return; List<Action> l; lock (work) l = work.ToList(); foreach (var x in l) { try { x(); } catch { } } }
    public static void Exit(int code)
    {
        RunBefore();
        RunWork();
        try { Console.Out.Flush(); } catch { }
        TerminateProcess(GetCurrentProcess(), (uint)code);
        Environment.Exit(code);   // not reached
    }

    // DeskPods.exe --exittest <outdir>: starts what runs in the host at exit time (a low-level mouse hook on its own thread, a Windows
    // media session query, desktop-widget windows with their timers, a folder watcher), then exits the same way the host does.
    // The caller checks the exit code (0) and the Windows event log. Nothing is shown on screen (windows are far off-screen).
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, LL proc, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int c, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint tid, uint msg, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string n);
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint msg; public IntPtr w, l; public uint t; public int x, y; }
    delegate IntPtr LL(int c, IntPtr w, IntPtr l);
    static LL keep; static IntPtr th; static int calls;
    public static int Cli(string[] a)
    {
        string outDir = a.Length > 1 ? a[1] : Path.GetTempPath(); var log = new List<string>();
        Action<string> note = s => { log.Add(DateTime.Now.ToString("HH:mm:ss.fff") + " " + s); try { File.WriteAllLines(Path.Combine(outDir, "exittest.txt"), log); } catch { } };
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        uint hookTid = 0; var hookDone = new ManualResetEvent(false);
        var t = new Thread(() =>
        {
            hookTid = GetCurrentThreadId(); keep = (c, w, l) => { Interlocked.Increment(ref calls); return CallNextHookEx(th, c, w, l); };
            th = SetWindowsHookEx(14, keep, GetModuleHandle(null), 0);
            MSG m; while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { }
            if (th != IntPtr.Zero) UnhookWindowsHookEx(th); th = IntPtr.Zero; hookDone.Set();
        });
        t.IsBackground = true; t.Start();
        BeforeExit(() => { PostThreadMessage(hookTid, 0x12, IntPtr.Zero, IntPtr.Zero); hookDone.WaitOne(1500); });
        OnExit(() => note("exit work ran"));
        DeskCard.NoPlace = true;
        var wins = new List<DeskCard>();
        app.Startup += (s, e) =>
        {
            try
            {
                foreach (var k in new[] { "clock", "timer", "perf", "calendar", "music" })
                {
                    var c = new WCfg { on = true }; DeskCard w = k == "clock" ? (DeskCard)new ClockWidget(c) : k == "timer" ? new TimerWidget(c) : k == "perf" ? new PerfWidget(c) : k == "calendar" ? (DeskCard)new CalendarWidget(c) : new MusicWidget(c);
                    w.Apply(c); w.Left = -30000; w.Top = -30000; w.ShowActivated = false; w.Show(); w.Left = -30000; wins.Add(w);
                }
                try { MediaCtl.Poll(null); } catch { }
                var fw = new FileSystemWatcher(Path.GetTempPath()) { EnableRaisingEvents = true }; BeforeExit(() => fw.Dispose());
                note("started: hook " + (th != IntPtr.Zero) + ", widgets " + wins.Count);
            }
            catch (Exception ex) { note("start error " + ex.GetType().Name + ": " + ex.Message); }
            var q = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) }; q.Tick += (s2, e2) => { q.Stop(); app.Shutdown(); }; q.Start();
        };
        app.Exit += (s, e) => { foreach (var w in wins) { try { w.Stop(); w.Close(); } catch { } } note("app exit, hook calls " + calls); };
        app.Run();
        note("exiting");
        Exit(0); return 0;
    }
}


// --bigtest <outdir> [MB]: encrypts one big dummy file (default 1024 MB, made in <outdir>) into a throwaway vault in <outdir>,
// the same way a drop into a locked folder does, and measures the time, the peak memory and how long the UI thread was ever stuck.
// Everything it creates is deleted at the end. Never touches a real folder or vault.
static class BigTest
{
    public static int Cli(string[] a)
    {
        string outDir = a.Length > 1 ? a[1] : Path.Combine(Path.GetTempPath(), "dp-bigtest"); Directory.CreateDirectory(outDir);
        int mb = 1024; if (a.Length > 2) int.TryParse(a[2], out mb);
        var log = new List<string>(); int code = 1;
        string work = Path.Combine(outDir, "work-" + DateTime.Now.ToString("HHmmss")); Directory.CreateDirectory(work);
        try
        {
            LockedVault.Root = Path.Combine(work, "vaults"); LockedVault.TempRoot = Path.Combine(work, "tmpv");
            string src = Path.Combine(work, "src"); Directory.CreateDirectory(src); string file = Path.Combine(src, "big-dummy.bin");
            var w0 = DateTime.UtcNow; var block = VaultCrypto.Random(4 << 20);
            using (var fs = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20)) for (int i = 0; i < mb / 4; i++) { block[0] = (byte)i; fs.Write(block, 0, block.Length); }
            log.Add("dummy file: " + mb + " MB written in " + (DateTime.UtcNow - w0).TotalSeconds.ToString("0.0") + " s");
            const string id = "lk_bigtest"; LockedVault.Create(id, "dummy-pass-big");
            var f = new FolderCfg { id = id, name = "big test", locked = true, apps = new List<AppCfg>() }; LockedVault.Attach(f);
            GC.Collect(); var me = System.Diagnostics.Process.GetCurrentProcess(); me.Refresh();
            long basePriv = me.PrivateMemorySize64, peakPriv = basePriv, peakWs = me.WorkingSet64; bool done = false;
            var sampler = new System.Threading.Thread(() => { while (!done) { try { me.Refresh(); peakPriv = Math.Max(peakPriv, me.PrivateMemorySize64); peakWs = Math.Max(peakWs, me.WorkingSet64); } catch { } System.Threading.Thread.Sleep(100); } }) { IsBackground = true };
            sampler.Start();
            // UI thread stand-in: a dispatcher that must keep ticking every 50 ms while the file is encrypted
            var disp = System.Windows.Threading.Dispatcher.CurrentDispatcher; double maxGap = 0; var last = DateTime.UtcNow;
            var tick = new System.Windows.Threading.DispatcherTimer(TimeSpan.FromMilliseconds(50), System.Windows.Threading.DispatcherPriority.Input, (s, e) => { var n = DateTime.UtcNow; maxGap = Math.Max(maxGap, (n - last).TotalMilliseconds); last = n; }, disp);
            var t0 = DateTime.UtcNow; List<AppCfg> added = null; Exception err = null;
            var frame = new System.Windows.Threading.DispatcherFrame();
            System.Threading.Tasks.Task.Factory.StartNew(() => LockedVault.Prepare(id, new List<string> { file }, null)).ContinueWith(t => disp.BeginInvoke(new Action(() =>
            {
                try { if (t.Exception != null) throw t.Exception.InnerException; int sk; added = LockedVault.Commit(f, t.Result, out sk); } catch (Exception ex) { err = ex; }
                frame.Continue = false;
            })));
            System.Windows.Threading.Dispatcher.PushFrame(frame);
            double secs = (DateTime.UtcNow - t0).TotalSeconds; tick.Stop(); done = true; sampler.Join(1000);
            bool ok = err == null && added != null && added.Count == 1 && !File.Exists(file);
            log.Add((ok ? "PASS" : "FAIL") + " encrypted + verified " + mb + " MB in " + secs.ToString("0.0") + " s (" + (mb / Math.Max(0.1, secs)).ToString("0") + " MB/s)" + (err != null ? " error: " + err.Message : ""));
            log.Add("memory (private bytes): before " + (basePriv >> 20) + " MB, peak " + (peakPriv >> 20) + " MB, extra " + ((peakPriv - basePriv) >> 20) + " MB; peak working set " + (peakWs >> 20) + " MB");
            bool memOk = (peakPriv - basePriv) < (64L << 20);
            log.Add((memOk ? "PASS" : "FAIL") + " memory stays bounded (extra < 64 MB, the file is never read whole)");
            bool uiOk = maxGap < 500;
            log.Add((uiOk ? "PASS" : "FAIL") + " the UI thread was never stuck (longest pause " + maxGap.ToString("0") + " ms)");
            code = ok && memOk && uiOk ? 0 : 1;
        }
        catch (Exception ex) { log.Add("FAIL " + ex); }
        finally { try { Directory.Delete(work, true); log.Add("cleanup: dummy files deleted"); } catch (Exception ex) { log.Add("cleanup failed: " + ex.Message); } }
        File.WriteAllLines(Path.Combine(outDir, "bigtest.txt"), log); return code;
    }
}
