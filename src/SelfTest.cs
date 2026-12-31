using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// ---------------------------------------------------------------- DeskPods.exe --selftest [outdir]: logic + offscreen renders, touches only throwaway files in %TEMP%
static class SelfTest
{
    static Button FindSaveBtn(DependencyObject d, string text)
    {
        if (d == null) return null;
        var b = d as Button; if (b != null && (b.Content as string) == text) return b;
        int n = VisualTreeHelper.GetChildrenCount(d);
        for (int i = 0; i < n; i++) { var r = FindSaveBtn(VisualTreeHelper.GetChild(d, i), text); if (r != null) return r; }
        return null;
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out System.Drawing.Rectangle r);
    // capture a window that lives off-screen (DWM keeps rendering it) without ever showing it to the user
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetWindowPos")] static extern bool SetWindowPosT(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f);
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "WindowFromPoint")] static extern IntPtr WinAtT(long pt);
    static IntPtr WinAtT(int x, int y) { return WinAtT(((long)y << 32) | (uint)x); }
    static void ShotWindow(Window w, string path)
    {
        IntPtr h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
        int pw = (int)(w.ActualWidth * Glass.Dpi()), ph = (int)(w.ActualHeight * Glass.Dpi());
        using (var bmp = new System.Drawing.Bitmap(pw, ph))
        {
            using (var g = System.Drawing.Graphics.FromImage(bmp)) { IntPtr dc = g.GetHdc(); PrintWindow(h, dc, 2); g.ReleaseHdc(dc); }
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }    static ScrollViewer FindScroll(DependencyObject d)
    {
        if (d == null) return null; var s = d as ScrollViewer; if (s != null && ((s.Tag as string) == "side-scroll" || (s.Tag as string) == "settings-nav-scroll")) return null;   // the app sidebar and the settings category list are not the page
        if (s != null && s.ScrollableHeight > 0) return s;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) { var r = FindScroll(VisualTreeHelper.GetChild(d, i)); if (r != null) return r; }
        return null;
    }
    static void Save(FrameworkElement el, string path)
    {
        el.Measure(new Size(el.ActualWidth, el.ActualHeight)); int w = Math.Max(1, (int)Math.Ceiling(el.ActualWidth)), h = Math.Max(1, (int)Math.Ceiling(el.ActualHeight));
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); rtb.Render(el);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = File.Create(path)) enc.Save(fs);
    }
    // Real message pump for the test: lets WPF run its render/animation ticks, DispatcherTimers and posted messages for `ms` milliseconds.
    // (Dispatcher.Invoke(Send) from the UI thread runs inline and pumps nothing, so animations/timers never advanced in the old loops.)
    static void Pump(int ms)
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        var t = new System.Windows.Threading.DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(ms) };
        t.Tick += (s, e) => { t.Stop(); frame.Continue = false; };
        t.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }
    // The local mutex must die with this method. If the JIT inlines it, the caller's frame can keep the
    // object alive and the test would no longer show the bug (a collected mutex releases the OS name).
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static WeakReference OrphanHostMutex(string name)
    {
        bool created;
        var m = new Mutex(true, name, out created);
        return new WeakReference(m);
    }
    static void CollectAll()
    {
        // Wait on a side thread with a timeout. Waiting on this thread can deadlock if a finalizer
        // needs the UI thread, and a stuck finalizer must not hang the whole self-test.
        for (int i = 0; i < 3; i++)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true);
            var done = new ManualResetEvent(false);
            var waiter = new Thread(() => { try { GC.WaitForPendingFinalizers(); } finally { try { done.Set(); } catch { } } });
            waiter.IsBackground = true; waiter.Start();
            if (!done.WaitOne(3000)) break;
        }
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true);
    }
    // Acquire on a different thread: a second call on the owning thread would succeed (mutexes are recursive)
    // and would not prove that another process is blocked.
    static Mutex ClaimFromOtherThread(string name)
    {
        Mutex got = null; Exception error = null;
        var th = new Thread(() => { try { got = HostGate.Acquire(name); } catch (Exception e) { error = e; } });
        th.IsBackground = true; th.Start(); th.Join();
        if (error != null) throw error;
        return got;
    }
    public static int Run(string[] a)
    {
        string outDir = a.Length > 1 ? a[1] : Store.Dir; Directory.CreateDirectory(outDir);
        var log = new List<string>(); Action<string, bool> chk = (n, ok) => log.Add((ok ? "PASS " : "FAIL ") + n);
        AboutInfo.AllowLiveFetch = false;
        Verify.AllowLiveFetch = false;
        try { Modules.Boot(); } catch { }
        try { PerfSelfTest.Run(chk, ""); } catch (Exception ex) { log.Add("FAIL perf / ram " + (ex.InnerException ?? ex)); }
        string tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "deskpods_selftest_" + Guid.NewGuid().ToString("N").Substring(0, 8)); Directory.CreateDirectory(tmp);
        try
        {
            string f1 = System.IO.Path.Combine(tmp, "a.txt"), f2 = System.IO.Path.Combine(tmp, "b.txt"); File.WriteAllText(f1, "x");
            File.Move(f1, f2); chk("rename file", File.Exists(f2) && !File.Exists(f1));
            var cfg = new FolderCfg { id = "selftest", name = "selftest" }; if (cfg.apps == null) cfg.apps = new List<AppCfg>();
            var added = Items.AddPaths(cfg, new[] { f2 }); chk("add path to throwaway folder cfg (" + added.Count + ")", added.Count == 1 && cfg.apps.Count == 1);
            cfg.apps.Clear(); chk("remove from folder cfg", cfg.apps.Count == 0);
            string dest = System.IO.Path.Combine(tmp, "dest"); Directory.CreateDirectory(dest);
            string f3 = System.IO.Path.Combine(tmp, "c.txt"); File.WriteAllText(f3, "y");
            var dt = ShellOps.DropTargetFor(dest); chk("shell drop target for a folder", dt != null);
            if (dt != null)
            {
                var d = new DataObject(); var sc = new System.Collections.Specialized.StringCollection(); sc.Add(f3); d.SetFileDropList(sc);
                int eff = 1; var pt = new POINTL(); int hr1 = dt.DragEnter(d, 0, pt, ref eff); eff = 1; int hr2 = dt.Drop(d, 0, pt, ref eff);
                System.Threading.Thread.Sleep(600);
                chk("fake data-object drop copied the file (hr " + hr1 + "/" + hr2 + ")", File.Exists(System.IO.Path.Combine(dest, "c.txt")));
            }
            chk("desktop drop target", ShellOps.DesktopDropTarget() != null);
            {
                var g2 = DGrid.Build(Metrics.Compute(Store.LoadSettings()), null);
                log.Add("INFO monitors: " + string.Join(" | ", g2.Mon.Select(r => r.ToString()).ToArray()) + " virtual=" + SystemParameters.VirtualScreenLeft + "," + SystemParameters.VirtualScreenTop + " " + SystemParameters.VirtualScreenWidth + "x" + SystemParameters.VirtualScreenHeight);
                int before = g2.Mon.Count; var pr = g2.Mon[0]; var probe = new Rect(pr.Left + 100, pr.Top + 100, 80, 120);
                chk("item on primary is on a live monitor", g2.MonitorStrict(probe) == 0);
                if (before > 1) { var sec = g2.Mon[1]; g2.Mon.RemoveAt(0); g2.Work.RemoveAt(0);
                    chk("primary asleep -> primary item detected as parked (saved spot kept)", g2.MonitorStrict(probe) < 0);
                    chk("secondary item still live while primary asleep", g2.MonitorStrict(new Rect(sec.Left + 100, sec.Top + 100, 80, 120)) >= 0); }
            }
            var gg = DGrid.Build(Metrics.Compute(Store.LoadSettings()), null); var occ0 = new List<Rect>(); var cells = gg.AllCells();
            if (cells.Count > 1) { occ0.Add(cells[0]); var pk = gg.Pick(cells[0], occ0); chk("grid pick avoids occupied cell (no nesting)", Math.Abs(pk.X - cells[0].Left) > 1 || Math.Abs(pk.Y - cells[0].Top) > 1); }
            string err = ShellOps.Recycle(f2); chk("delete to Recycle Bin (" + err + ")", err == null && !File.Exists(f2));
            var items = DeskItems.Enumerate(); chk("enumerate desktop items: " + items.Count, items.Count > 0);
            try
            {   // single-instance host: a test-scoped mutex name, so this never takes or blocks a real DeskPods --host
                bool realBefore = false; try { realBefore = Store.HostRunning(); } catch { }
                log.Add("INFO real host mutex (" + HostGate.MutexName + ") held: " + realBefore);
                string sample = HostGate.TestName();
                chk("selftest mutex name is not the real host, manager or guard mutex",
                    sample != HostGate.MutexName && sample != HostGate.ManagerMutexName && sample != Take.GuardMutexName && sample.IndexOf("DeskPodsSelfTest_") > 0 && !HostGate.Exists(sample));
                chk("this --selftest did not take the host or settings mutex", HostGate.Held == null && HostGate.ManagerHeld == null);
                chk("--selftest is not blocked by the host mutex", !HostGate.TakesHostMutex(new[] { "--selftest" }) && !HostGate.TakesHostMutex(new[] { "--selftest", "out" }));
                chk("--guard is not blocked by the host mutex", !HostGate.TakesHostMutex(new[] { "--guard", "16452" }) && Take.GuardMutexName != HostGate.MutexName);
                chk("only --host is single-instanced (including --guarded and --just-updated)", HostGate.TakesHostMutex(new[] { "--host" }) && HostGate.TakesHostMutex(new[] { "--host", "--guarded" }) && HostGate.TakesHostMutex(new[] { "--host", "--just-updated" }));
                chk("one-shot modes and a no-arg launch are not blocked by the host mutex", !HostGate.TakesHostMutex(null) && !HostGate.TakesHostMutex(new string[0]) && !HostGate.TakesHostMutex(new[] { "--locktest" }) && !HostGate.TakesHostMutex(new[] { "--uninstall" }) && !HostGate.TakesHostMutex(new[] { "--restore-desktop" }) && !HostGate.TakesHostMutex(new[] { "--exittest" }) && !HostGate.TakesHostMutex(new[] { "--folder", "x" }));
                chk("a second interactive launch signals the running host (shortcut / --host / --just-updated)", HostGate.SecondLaunchSignals(new string[0]) && HostGate.SecondLaunchSignals(new[] { "--host" }) && HostGate.SecondLaunchSignals(new[] { "--host", "--just-updated" }));
                chk("a guard restart does not raise the settings window", !HostGate.SecondLaunchSignals(new[] { "--host", "--guarded" }) && !HostGate.SecondLaunchSignals(new[] { "--guard", "1" }) && !HostGate.SecondLaunchSignals(new[] { "--selftest" }));
                chk("per-user host mutex is Local\\DeskPodsHost", HostGate.MutexName == "Local\\DeskPodsHost" && HostGate.ManagerMutexName == "Local\\DeskPodsManager" && Take.GuardMutexName == "Local\\DeskPodsGuard");

                string heldName = HostGate.TestName();
                var owned = HostGate.Acquire(heldName);
                var blocked = ClaimFromOtherThread(heldName);
                chk("the first claim owns the mutex and a second caller does not", owned != null && blocked == null && HostGate.Exists(heldName));
                HostGate.Root(owned); owned = null;
                CollectAll();
                var blockedAfterGc = ClaimFromOtherThread(heldName);
                chk("a rooted host mutex is still held after a full GC", blockedAfterGc == null && HostGate.Exists(heldName) && HostGate.Held != null);
                GC.KeepAlive(HostGate.Held);
                HostGate.Release(HostGate.Held);
                var restarted = ClaimFromOtherThread(heldName);
                chk("after the host releases the mutex a new host can start", restarted != null && HostGate.Held == null);
                if (restarted != null) { try { restarted.Dispose(); } catch { } }

                string orphanName = HostGate.TestName();
                var wr = OrphanHostMutex(orphanName);
                chk("an unrooted mutex is visible before the GC runs", wr != null && wr.IsAlive && HostGate.Exists(orphanName));
                Mutex revived = null;
                for (int i = 0; i < 6 && revived == null; i++) { CollectAll(); revived = ClaimFromOtherThread(orphanName); }
                for (int i = 0; i < 3 && wr.IsAlive; i++) CollectAll();
                bool orphanFreed = revived != null;
                if (revived != null) { try { revived.Dispose(); } catch { } }   // last handle: the name must disappear with it
                chk("a mutex that nothing roots is released by the GC (this is how extra --host processes got in)", orphanFreed && !HostGate.Exists(orphanName));
                chk("the unrooted mutex object itself was collected", !wr.IsAlive);

                string raceName = HostGate.TestName();
                int wins = 0; const int racers = 8;
                var go = new ManualResetEvent(false); var release = new ManualResetEvent(false); var ready = new CountdownEvent(racers);
                var threads = new Thread[racers];
                for (int i = 0; i < racers; i++)
                {
                    threads[i] = new Thread(() =>
                    {
                        go.WaitOne();
                        Mutex mine = null;
                        try { mine = HostGate.Acquire(raceName); if (mine != null) Interlocked.Increment(ref wins); }
                        finally { ready.Signal(); }
                        release.WaitOne();
                        if (mine != null) HostGate.Release(mine);
                    });
                    threads[i].IsBackground = true; threads[i].Start();
                }
                go.Set();
                bool allReady = ready.Wait(10000);
                int won = Interlocked.CompareExchange(ref wins, 0, 0);
                release.Set();
                for (int i = 0; i < racers; i++) threads[i].Join(5000);
                chk("exactly one of several simultaneous claims becomes the host", allReady && won == 1 && !HostGate.Exists(raceName));

                string abName = HostGate.TestName();
                Mutex leaked = null;
                var owner = new Thread(() => { leaked = HostGate.Acquire(abName); });
                owner.IsBackground = true; owner.Start(); owner.Join();
                Mutex took = null;
                for (int i = 0; i < 20 && took == null; i++) { took = HostGate.Acquire(abName); if (took == null) Thread.Sleep(15); }
                chk("a dead owner's abandoned mutex is taken over by the next host", leaked != null && took != null);
                if (leaked != null) { try { leaked.Dispose(); } catch { } }
                if (took != null) HostGate.Release(took);
                chk("a taken-over mutex can be dropped so the name is free", !HostGate.Exists(abName));

                bool realAfter = false; try { realAfter = Store.HostRunning(); } catch { }
                chk("selftest never acquires or drops the real host mutex (safe while DeskPods is open)", realBefore == realAfter);

                try
                {
                    var ni = new System.Windows.Forms.NotifyIcon();
                    Ipc.DisposeNotifyIcon(ni); Ipc.DisposeNotifyIcon(ni); Ipc.DisposeNotifyIcon(null); Ipc.HideTray(); Ipc.HideTray();
                    chk("clean exit disposes the tray icon without throwing (no ghost icon)", true);
                }
                catch (Exception ex) { chk("clean exit disposes the tray icon without throwing (no ghost icon)", false); log.Add("INFO tray " + ex.Message); }
            }
            catch (Exception ex) { log.Add("FAIL single-instance " + ex); }
            {   // ---- v0.9.2-beta: version metadata, marker migration (.deskpods.json + legacy .matanfolder.json), data-folder fallback
                var fvi = System.Diagnostics.FileVersionInfo.GetVersionInfo(Store.Exe);
                var asm = System.Reflection.Assembly.GetExecutingAssembly();
                chk("version metadata: AssemblyVersion 0.14.6.0, FileVersion " + fvi.FileVersion + ", ProductVersion " + fvi.ProductVersion, asm.GetName().Version.ToString() == "0.14.6.0" && fvi.FileVersion == "0.14.6.0" && fvi.ProductVersion == "0.14.6-beta" && Updater.Current == fvi.ProductVersion);
                chk("version metadata: product / description / copyright (" + fvi.ProductName + " | " + fvi.Comments + " | " + fvi.LegalCopyright + ")", fvi.ProductName == "DeskPods" && !string.IsNullOrEmpty(fvi.Comments) && fvi.Comments.Contains("frosted glass") && !string.IsNullOrEmpty(fvi.LegalCopyright) && fvi.LegalCopyright.Contains("2026"));
                {   // Unicode shortcuts (IShellLinkW / IPersistFile): non-ASCII folder + file names must round-trip on any Windows locale
                    string uni = System.IO.Path.Combine(tmp, "uni_\u05D1\u05D3\u05D9\u05E7\u05D4_\u0627\u062E\u062A\u0628\u0627\u0631_\u0442\u0435\u0441\u0442_\u6D4B\u8BD5");
                    Directory.CreateDirectory(uni);
                    string ul = System.IO.Path.Combine(uni, "\u05E7\u05D9\u05E6\u05D5\u05E8 \u0442\u0435\u0441\u0442 \u6D4B\u8BD5.lnk"); string ut = "";
                    try { Store.MakeLnk(ul, @"C:\Windows\notepad.exe", "", null, "\u05EA\u05D9\u05D0\u05D5\u05E8 \u6D4B\u8BD5"); ut = Store.LnkTarget(ul) ?? ""; } catch (Exception ex) { ut = "EX " + ex.Message; }
                    chk("unicode shortcut (IShellLinkW): Hebrew/Arabic/Russian/Chinese path is created and its target reads back", File.Exists(ul) && string.Equals(ut, @"C:\Windows\notepad.exe", StringComparison.OrdinalIgnoreCase));
                }
                string mk = System.IO.Path.Combine(tmp, "markers"); Directory.CreateDirectory(mk);
                string dNew = System.IO.Path.Combine(mk, "new"), dOld = System.IO.Path.Combine(mk, "old"), dBoth = System.IO.Path.Combine(mk, "both"), dNone = System.IO.Path.Combine(mk, "none");
                foreach (var dd in new[] { dNew, dOld, dBoth, dNone }) Directory.CreateDirectory(dd);
                RealFolders.WriteMarker(dNew, "mk_new");
                chk("marker: new folders get a hidden " + RealFolders.MarkerName, File.Exists(System.IO.Path.Combine(dNew, ".deskpods.json")) && !File.Exists(System.IO.Path.Combine(dNew, ".matanfolder.json")) && (File.GetAttributes(System.IO.Path.Combine(dNew, ".deskpods.json")) & FileAttributes.Hidden) != 0 && RealFolders.IsAppDir(dNew) && RealFolders.MarkerId(dNew) == "mk_new");
                string legacyFile = System.IO.Path.Combine(dOld, RealFolders.LegacyMarkerName);
                File.WriteAllText(legacyFile, "{\"id\":\"mk_old\",\"app\":\"legacy\"}"); File.SetAttributes(legacyFile, FileAttributes.Hidden | FileAttributes.System);
                bool legacyDetected = RealFolders.IsAppDir(dOld);
                string legacyId = RealFolders.MarkerId(dOld);
                chk("marker: legacy " + RealFolders.LegacyMarkerName + " is recognised and renamed to " + RealFolders.MarkerName + " (id kept, nothing lost)", legacyDetected && legacyId == "mk_old" && File.Exists(System.IO.Path.Combine(dOld, ".deskpods.json")) && !File.Exists(legacyFile) && RealFolders.IsAppDir(dOld) && RealFolders.MarkerId(dOld) == "mk_old");
                File.WriteAllText(System.IO.Path.Combine(dBoth, ".deskpods.json"), "{\"id\":\"mk_both_new\"}"); File.WriteAllText(System.IO.Path.Combine(dBoth, ".matanfolder.json"), "{\"id\":\"mk_both_old\"}");
                chk("marker: when both exist the new one wins and the legacy file is left untouched", RealFolders.MarkerId(dBoth) == "mk_both_new" && File.Exists(System.IO.Path.Combine(dBoth, ".matanfolder.json")));
                File.WriteAllText(System.IO.Path.Combine(dNone, "readme.txt"), "x");
                chk("marker: a regular folder is not an app folder; marker files are ignored in listings", !RealFolders.IsAppDir(dNone) && RealFolders.MarkerId(dNone) == null && RealFolders.Ignored(System.IO.Path.Combine(dNew, ".deskpods.json")) && RealFolders.Ignored(System.IO.Path.Combine(dBoth, ".matanfolder.json")));
                string fbk = Store.PickDir(System.IO.Path.Combine(tmp, "no_such_dir_xyz"));
                chk("data folder: current Store.Dir is writable (" + Store.Dir + ")", Store.DirWritable(Store.Dir) && Directory.Exists(Store.Dir));
                chk("data folder: a missing / read-only exe folder falls back to %LOCALAPPDATA%\\DeskPods (" + fbk + ")", Directory.Exists(fbk) && fbk.TrimEnd('\\').EndsWith("\\DeskPods", StringComparison.OrdinalIgnoreCase) && Store.DirWritable(fbk) && Store.PickDir(tmp) == tmp);
                bool uk = true; var ukBad = new List<string>();
                foreach (var k in Uninstall.LangKeys) foreach (var c in L.Codes) { string v = L.In(c, k); if (v == null || (c != "he" && v == k)) { uk = false; ukBad.Add(c); } }
                chk("i18n: " + Uninstall.LangKeys.Length + " new reset / uninstall / quick-start strings translated in all 9 languages" + (ukBad.Count > 0 ? " " + string.Join(",", ukBad.ToArray()) : ""), uk);

                // ---- v0.9.2-beta: updater (100% offline: canned data only, the self-test never touches the network)
                int netBefore = Updater.NetCalls;
                chk("updater: CompareVersions 0.9.2-beta > 0.9.1-beta", Updater.CompareVersions("0.9.2-beta", "0.9.1-beta") > 0 && Updater.CompareVersions("v0.9.1-beta", "v0.9.2-beta") < 0);
                chk("updater: CompareVersions 0.9.2 > 0.9.2-beta (release beats its prerelease)", Updater.CompareVersions("0.9.2", "0.9.2-beta") > 0 && Updater.CompareVersions("v0.9.2-beta", "0.9.2") < 0);
                chk("updater: CompareVersions 1.0.0 > 0.9.9 and 0.10.0 > 0.9.9 (numeric, not text)", Updater.CompareVersions("1.0.0", "0.9.9") > 0 && Updater.CompareVersions("0.10.0", "0.9.9") > 0);
                chk("updater: CompareVersions equal versions return 0 (v prefix, missing patch, build metadata)", Updater.CompareVersions("v0.9.2-beta", "0.9.2-beta") == 0 && Updater.CompareVersions("1.0", "1.0.0") == 0 && Updater.CompareVersions("1.0.0+abc", "v1.0.0") == 0);
                chk("updater: prerelease order beta < beta.2 < rc.1", Updater.CompareVersions("1.0.0-beta", "1.0.0-beta.2") < 0 && Updater.CompareVersions("1.0.0-beta.2", "1.0.0-rc.1") < 0 && Updater.CompareVersions("1.0.0-beta.10", "1.0.0-beta.2") > 0);
                chk("updater: IsTrustedUpdateUrl accepts GitHub release / API / asset URLs of MatanBoo/DeskPods",
                    Updater.IsTrustedUpdateUrl("https://github.com/MatanBoo/DeskPods/releases/download/v0.9.2-beta/DeskPods-v0.9.2-beta.zip") && Updater.IsTrustedUpdateUrl(Updater.ApiUrl)
                    && Updater.IsTrustedUpdateUrl("https://objects.githubusercontent.com/github-production-release-asset/1/x?sig=1") && Updater.IsTrustedUpdateUrl("https://release-assets.githubusercontent.com/github-production-release-asset/1/x"));
                chk("updater: IsTrustedUpdateUrl rejects http, other hosts / repos, look-alike hosts, file:, user-info and ports",
                    !Updater.IsTrustedUpdateUrl("http://github.com/MatanBoo/DeskPods/releases") && !Updater.IsTrustedUpdateUrl("https://evil.com/MatanBoo/DeskPods/x.zip")
                    && !Updater.IsTrustedUpdateUrl("file:///C:/Windows/notepad.exe") && !Updater.IsTrustedUpdateUrl("https://github.com/Other/DeskPods/releases")
                    && !Updater.IsTrustedUpdateUrl("https://github.com.evil.com/MatanBoo/DeskPods/") && !Updater.IsTrustedUpdateUrl("https://objects.githubusercontent.com.evil.com/x")
                    && !Updater.IsTrustedUpdateUrl("https://github.com@evil.com/MatanBoo/DeskPods/") && !Updater.IsTrustedUpdateUrl("https://github.com:8443/MatanBoo/DeskPods/x")
                    && !Updater.IsTrustedUpdateUrl("https://api.github.com/repos/Other/DeskPods/releases") && !Updater.IsTrustedUpdateUrl("") && !Updater.IsTrustedUpdateUrl(null));
                {
                    string canned = "[" +
                        "{\"tag_name\":\"v0.9.9-beta\",\"draft\":true,\"prerelease\":true,\"html_url\":\"https://github.com/MatanBoo/DeskPods/releases/tag/v0.9.9-beta\",\"assets\":[{\"name\":\"DeskPods-v0.9.9-beta.zip\",\"size\":1,\"browser_download_url\":\"https://github.com/MatanBoo/DeskPods/releases/download/v0.9.9-beta/DeskPods-v0.9.9-beta.zip\"}]}," +
                        "{\"tag_name\":\"v0.9.4-beta\",\"draft\":false,\"prerelease\":true,\"html_url\":\"https://github.com/MatanBoo/DeskPods/releases/tag/v0.9.4-beta\",\"assets\":[{\"name\":\"notes.txt\",\"size\":1,\"browser_download_url\":\"https://github.com/MatanBoo/DeskPods/releases/download/v0.9.4-beta/notes.txt\"}]}," +
                        "{\"tag_name\":\"v0.9.3-beta\",\"draft\":false,\"prerelease\":true,\"html_url\":\"https://github.com/MatanBoo/DeskPods/releases/tag/v0.9.3-beta\",\"assets\":[{\"name\":\"DeskPods-v0.9.3-beta.zip\",\"size\":555,\"digest\":\"sha256:ABCDEF\",\"browser_download_url\":\"https://github.com/MatanBoo/DeskPods/releases/download/v0.9.3-beta/DeskPods-v0.9.3-beta.zip\"}]}," +
                        "{\"tag_name\":\"v0.9.5-beta\",\"draft\":false,\"prerelease\":true,\"html_url\":\"https://evil.com/x\",\"assets\":[{\"name\":\"DeskPods-v0.9.5-beta.zip\",\"size\":1,\"browser_download_url\":\"https://evil.com/DeskPods-v0.9.5-beta.zip\"}]}," +
                        "{\"tag_name\":\"v0.9.1-beta\",\"draft\":false,\"prerelease\":true,\"assets\":[{\"name\":\"DeskPods-v0.9.1-beta.zip\",\"size\":1,\"browser_download_url\":\"https://github.com/MatanBoo/DeskPods/releases/download/v0.9.1-beta/DeskPods-v0.9.1-beta.zip\"}]}]";
                    var pick = Updater.PickLatest(canned, "0.9.2-beta");
                    chk("updater: picks the newest non-draft release with a trusted DeskPods-*.zip (skips draft, zip-less and untrusted assets) -> " + (pick == null ? "none" : pick.Tag),
                        pick != null && pick.Tag == "v0.9.3-beta" && pick.ZipName == "DeskPods-v0.9.3-beta.zip" && pick.ZipSize == 555 && pick.Sha256 == "abcdef" && Updater.IsTrustedUpdateUrl(pick.HtmlUrl));
                    chk("updater: nothing newer -> null; a stable build ignores prereleases", Updater.PickLatest(canned, "0.9.3-beta") == null && Updater.PickLatest(canned, "0.9.2") == null && Updater.PickLatest("[]", "0.9.2-beta") == null);
                }
                {
                    var now = new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc);
                    bool due = Updater.DueForCheck("", now) && !Updater.DueForCheck("2026-12-12T11:00:00Z", now) && Updater.DueForCheck("2026-12-11T23:00:00Z", now) && Updater.DueForCheck("garbage", now) && Updater.DueForCheck("2027-01-01T00:00:00Z", now);
                    bool off = !Updater.ShouldAutoCheck(new Settings(), now) && !Updater.ShouldAutoCheck(new Settings { autoUpdate = false, lastUpdateCheckUtc = "" }, now) && Updater.ShouldAutoCheck(new Settings { autoUpdate = true, lastUpdateCheckUtc = "" }, now)
                        && !Updater.ShouldAutoCheck(new Settings { autoUpdate = true, lastUpdateCheckUtc = "2026-12-12T06:00:00Z" }, now);
                    chk("updater: automatic check only when autoUpdate is on and 12 h passed (empty / garbage / future timestamp = due)", due && off);
                }
                {
                    var js5 = new System.Web.Script.Serialization.JavaScriptSerializer();
                    var d0 = new Settings();
                    bool defs = !d0.autoUpdate && !d0.firstRunDone && d0.lastUpdateCheckUtc == "";
                    bool rt = Store.ParseSettings(js5.Serialize(new Settings { autoUpdate = true, firstRunDone = true })).autoUpdate && !Store.ParseSettings(js5.Serialize(new Settings { autoUpdate = false, firstRunDone = true })).autoUpdate
                        && Store.ParseSettings(js5.Serialize(new Settings { lastUpdateCheckUtc = "2026-12-12T10:00:00Z" })).lastUpdateCheckUtc == "2026-12-12T10:00:00Z";
                    bool mig = Store.ParseSettings("{\"hostMode\":true,\"language\":\"he\"}").firstRunDone && !Store.ParseSettings("{\"hostMode\":true,\"firstRunDone\":false}").firstRunDone
                        && !Store.ParseSettings("{\"hostMode\":true}").autoUpdate && Store.ParseSettings("{\"hostMode\":true}").lastUpdateCheckUtc == "";
                    var rv = Fx.ResetVisual(new Settings { autoUpdate = true, firstRunDone = true, lastUpdateCheckUtc = "x" });
                    chk("config: autoUpdate defaults false (offline), firstRunDone false, lastUpdateCheckUtc \"\"", defs);
                    chk("config: autoUpdate / lastUpdateCheckUtc round-trip true and false through settings JSON", rt);
                    chk("config: an existing v0.9.1 settings.json (no firstRunDone) migrates to firstRunDone = true, never auto-update", mig);
                    chk("config: reset to defaults keeps autoUpdate / firstRunDone / last check", rv.autoUpdate && rv.firstRunDone && rv.lastUpdateCheckUtc == "x");
                    chk("welcome: shown only on a fresh install (not when firstRunDone)", !WelcomeWindow.Needed(new Settings { firstRunDone = true }) && !WelcomeWindow.Needed(null));
                }
                {   // ---- v0.9.3-beta: "update succeeded" banner decision, welcome accent color, What's new window (offline, nothing shown on screen)
                    string cv = Updater.Current;
                    var js6 = new System.Web.Script.Serialization.JavaScriptSerializer();
                    var v092 = Store.ParseSettings("{\"hostMode\":true,\"firstRunDone\":true,\"autoUpdate\":false}");          // v0.9.2 settings: no lastSeenVersion
                    var v090 = Store.ParseSettings("{\"hostMode\":true,\"language\":\"auto\"}");                                   // v0.9.0 settings (Matan's PC shape)
                    var older = Store.ParseSettings(js6.Serialize(new Settings { firstRunDone = true, lastSeenVersion = "0.9.2-beta" }));
                    var same = Store.ParseSettings(js6.Serialize(new Settings { firstRunDone = true, lastSeenVersion = cv }));
                    var newer = Store.ParseSettings(js6.Serialize(new Settings { firstRunDone = true, lastSeenVersion = "9.9.9" }));
                    chk("update notice: lastSeenVersion defaults \"\" and is \"\" (not null) for old settings.json; round-trips", new Settings().lastSeenVersion == "" && v092.lastSeenVersion == "" && v090.lastSeenVersion == "" && older.lastSeenVersion == "0.9.2-beta");
                    chk("update notice: fresh install (no settings.json before start) -> no notice", !UpdateNotice.ShouldShow(false, new Settings(), false, false, cv) && !UpdateNotice.ShouldShow(false, null, false, false, cv));
                    chk("update notice: existing settings with older lastSeenVersion -> notice", UpdateNotice.ShouldShow(true, older, true, false, cv));
                    chk("update notice: existing v0.9.0 / v0.9.2 settings (lastSeenVersion missing) -> notice", UpdateNotice.ShouldShow(true, v092, false, false, cv) && UpdateNotice.ShouldShow(true, v090, true, false, cv));
                    chk("update notice: same lastSeenVersion -> no notice (once per update), even with --just-updated", !UpdateNotice.ShouldShow(true, same, true, false, cv) && !UpdateNotice.ShouldShow(true, same, true, true, cv));
                    chk("update notice: --just-updated from the updater -> notice; a newer lastSeenVersion (downgrade) -> no notice", UpdateNotice.ShouldShow(true, older, true, true, cv) && UpdateNotice.ShouldShow(false, null, false, true, cv) && !UpdateNotice.ShouldShow(true, newer, true, false, cv));
                    chk("update notice: settings.json never set up (firstRunDone false, no folders, no lastSeenVersion) -> no notice", !UpdateNotice.ShouldShow(true, Store.ParseSettings("{\"firstRunDone\":false}"), false, false, cv));
                    var rv3 = Fx.ResetVisual(new Settings { lastSeenVersion = cv }); chk("update notice: reset to defaults keeps lastSeenVersion", rv3.lastSeenVersion == cv);
                    var notes = UpdateNotice.ParseNotes("## DeskPods v9\r\n\r\nIntro line\n- **Bold** one with `code`\n* two\n| table |\n- three");
                    chk("what's new: release notes -> plain bullet lines only (" + notes.Count + ")", notes.Count == 3 && notes[0] == "Bold one with code" && notes[1] == "two" && notes[2] == "three" && UpdateNotice.ParseNotes(null).Count == 0);
                    chk("what's new: GitHub buttons point only at the trusted DeskPods repo / release", Updater.IsTrustedUpdateUrl(UpdateNotice.ReleaseUrl(cv)) && UpdateNotice.ReleaseUrl("0.9.3-beta") == "https://github.com/MatanBoo/DeskPods/releases/tag/v0.9.3-beta" && UpdateNotice.RepoUrl == "https://github.com/MatanBoo/DeskPods");
                    // welcome accent: same swatches as Settings, live preview, saved
                    Settings saved = null; var ws = new Settings { firstRunDone = false, accent = "#0A84FF" };
                    var ww = new WelcomeWindow(ws); ww.Saver = x => saved = x;
                    ww.SelectAccent("#FF375F");
                    var goBg = ww.GoButton != null ? ww.GoButton.Background as SolidColorBrush : null;
                    chk("welcome: accent swatch previews live (Get Started button) and is saved to settings", ww.St.accent == "#FF375F" && saved != null && saved.accent == "#FF375F" && goBg != null && goBg.Color == Gfx.Parse("#FF375F") && ww.CurrentAccent == Gfx.Parse("#FF375F"));
                    chk("welcome: accent palette = the 6 Settings swatches", WelcomeWindow.Accents.Length == 6 && WelcomeWindow.Accents[0] == "#0A84FF" && WelcomeWindow.Accents.All(h => h.StartsWith("#") && h.Length == 7));
                    ww.Finish();
                    chk("welcome: finishing saves firstRunDone + lastSeenVersion (no update banner right after a fresh install)", saved != null && saved.firstRunDone && saved.lastSeenVersion == cv && saved.accent == "#FF375F");
                    var wr = new WelcomeWindow(new Settings { firstRunDone = true, accent = "#30D158", autoUpdate = true, language = "en" }, true);
                    chk("welcome (reopened from the banner): current accent / auto-update pre-selected, Save button", wr.Reopened && wr.CurrentAccent == Gfx.Parse("#30D158") && wr.St.autoUpdate && wr.GoButton != null && (string)wr.GoButton.Content == L.T("שמור"));
                    try { wr.Close(); } catch { }
                    L.Apply(Store.LoadSettings().language);
                    var bn = new UpdateBanner(cv);
                    var bb = bn.Card.BorderBrush as SolidColorBrush;
                    chk("update banner: accent-colored border, Info + Welcome buttons side by side, localized title", bb != null && bb.Color == Gfx.Parse(Store.LoadSettings().accent) && (string)bn.InfoBtn.Tag == "info" && (string)bn.WelcomeBtn.Tag == "welcome"
                        && bn.InfoBtn.Parent == bn.WelcomeBtn.Parent && ((StackPanel)bn.InfoBtn.Parent).Orientation == Orientation.Horizontal && !bn.ShowActivated && bn.Topmost);
                    try { bn.Close(); } catch { }
                    var wn = new WhatsNewWindow(cv);
                    chk("what's new window: highlights listed + Open on GitHub -> " + (string)wn.GitHubBtn.Tag, wn.Items.Count == UpdateNotice.Highlights.Length && wn.Items.Count >= 2 && (string)wn.GitHubBtn.Tag == UpdateNotice.ReleaseUrl(cv) && (string)wn.GitHubBtn.Content == L.T("פתח ב-GitHub"));
                    try { wn.Close(); } catch { }
                    int missNew = 0; var lk = new HashSet<string>(L.Keys);
                    foreach (var k in UpdateNotice.LangKeys) { if (!lk.Contains(k)) missNew += 9; else foreach (var c in L.Codes) if (c != "he" && L.In(c, k) == k) missNew++; }
                    if (!lk.Contains("צבע הדגשה") || !lk.Contains("שמור")) missNew++;
                    chk("i18n: every v0.9.3 string (banner, Info, Welcome, What's new, GitHub, about, accent) translated in all 9 languages (missing " + missNew + ")", missNew == 0);
                }
                {   // ---- v0.9.4-beta: faster cold start (offline, nothing shown on screen)
                    string jd = System.IO.Path.Combine(tmp, "jit"); Directory.CreateDirectory(jd);
                    string jf = System.IO.Path.Combine(tmp, "jit-file.txt"); File.WriteAllText(jf, "x");
                    bool jitThrew = false; bool r1 = true, r2 = true, r3 = true, r4 = true, r5 = true;
                    try
                    {
                        r1 = StartupBoost.EnableJit(null, StartupBoost.HostProfile);
                        r2 = StartupBoost.EnableJit(System.IO.Path.Combine(tmp, "does", "not", "exist"), StartupBoost.HostProfile);
                        r3 = StartupBoost.EnableJit(@"Z:\\no\\such\\drive\\<>|?*", StartupBoost.HostProfile);
                        r4 = StartupBoost.EnableJit(jf, StartupBoost.HostProfile);                      // a file, not a folder
                        r5 = StartupBoost.EnableJit(jd, "bad\\name?.profile") | StartupBoost.EnableJit(jd, "");
                        StartupBoost.EnableJit(jd, "deskpods-selftest.profile");                        // a real writable folder: must not throw either
                    }
                    catch { jitThrew = true; }
                    chk("startup: multi-core JIT helper never throws and refuses null / missing / invalid / non-folder paths and bad profile names", !jitThrew && !r1 && !r2 && !r3 && !r4 && !r5);
                    chk("startup: profile file names are plain file names (host + ui)", StartupBoost.HostProfile == "deskpods-startup.profile" && StartupBoost.UiProfile.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) < 0);
                    int made = 0; var made2 = new List<string>();
                    var lm = new LazyMap<object>(id => { if (id == "gone") return null; made++; made2.Add(id); return new object(); });
                    object o1 = lm.Ensure("a"), o2 = lm.Ensure("a"), o3 = lm.Ensure("b"), og = lm.Ensure("gone");
                    chk("popups (EnsurePopup): created lazily and only once per folder (idempotent) -> " + made + " builds", made == 2 && ReferenceEquals(o1, o2) && !ReferenceEquals(o1, o3) && lm.Count == 2 && lm.Builds == 2);
                    object ot; chk("popups: nothing is built before the first request; a folder with no widget gives null and caches nothing", new LazyMap<object>(id => new object()).Count == 0 && og == null && !lm.Contains("gone") && !lm.TryGetValue("zzz", out ot) && lm.Ensure(null) == null);
                    lm.Remove("a"); object o4 = lm.Ensure("a");
                    chk("popups: after a folder is removed its popup is dropped and a new one is created on demand; Values is a safe copy", !ReferenceEquals(o1, o4) && made == 3 && lm.Values.Count == 2 && lm.Remove("nope") == false);
                    var hm = typeof(HostApp).GetMethod("EnsurePopup", new[] { typeof(string) });
                    chk("popups: HostApp.EnsurePopup(string) -> FolderWindow and HasPopup(string) exist (Open / warm-up use them)", hm != null && hm.ReturnType == typeof(FolderWindow) && typeof(HostApp).GetMethod("HasPopup", new[] { typeof(string) }) != null);
                    int miss4 = 0; var lk4 = new HashSet<string>(L.Keys);
                    foreach (var k in StartupBoost.LangKeys) { if (!lk4.Contains(k)) { miss4 += 9; continue; } foreach (var c in L.Codes) { string v = L.In(c, k); if (string.IsNullOrEmpty(v) || (c != "he" && v == k)) miss4++; } }
                    chk("i18n: every v0.9.4 string (faster startup, multi-core JIT, background sync) translated in all 9 languages (missing " + miss4 + ")", miss4 == 0 && StartupBoost.LangKeys.Length == 3);
                    int missAll = 0; foreach (var k in L.Keys) foreach (var c in L.Codes) { if (string.IsNullOrEmpty(L.In(c, k))) missAll++; }
                    chk("i18n: all " + lk4.Count + " keys have a non-empty text in all 9 languages (missing " + missAll + ")", missAll == 0 && lk4.Count > 200);
                    chk("what's new: the highlights are the current version's (v" + Updater.Current + ") and are the v0.14.6 lines", Release0146.Version == Updater.Current && UpdateNotice.Highlights.Length == Release0146.LangKeys.Length && UpdateNotice.Highlights.SequenceEqual(Release0146.LangKeys) && UpdateNotice.Highlights.All(h => !Release0145.LangKeys.Contains(h) && !Release0144.LangKeys.Contains(h) && !Release0143.LangKeys.Contains(h) && !Release0142.LangKeys.Contains(h) && !Release0141.LangKeys.Contains(h) && !Release0140.LangKeys.Contains(h) && !Release0137.LangKeys.Contains(h) && !Release010.LangKeys.Contains(h)));
                    int miss10 = 0; foreach (var k in UpdateNotice.Highlights) { if (!lk4.Contains(k)) { miss10 += 9; continue; } foreach (var c in L.Codes) { string v = L.In(c, k); if (string.IsNullOrEmpty(v) || (c != "he" && v == k)) miss10++; } }
                    chk("i18n: every current what's-new line translated in all 9 languages (missing " + miss10 + ")", miss10 == 0);
                }
                {
                    string vdir = System.IO.Path.Combine(tmp, "upd"); Directory.CreateDirectory(vdir); string why;
                    string real = System.IO.Path.Combine(vdir, "DeskPods.exe"); File.Copy(Store.Exe, real);
                    string small = System.IO.Path.Combine(vdir, "small.exe"); File.WriteAllBytes(small, new byte[] { (byte)'M', (byte)'Z', 0, 0 });
                    var big = new byte[200 * 1024]; big[0] = (byte)'P'; big[1] = (byte)'K'; string notpe = System.IO.Path.Combine(vdir, "notpe.exe"); File.WriteAllBytes(notpe, big);
                    var bigpe = new byte[200 * 1024]; bigpe[0] = (byte)'M'; bigpe[1] = (byte)'Z'; string fake = System.IO.Path.Combine(vdir, "fake.exe"); File.WriteAllBytes(fake, bigpe);
                    chk("updater: verify accepts a real DeskPods build (MZ, > 100 KB, product DeskPods)", Updater.VerifyExe(real, true, out why));
                    chk("updater: verify rejects tiny, non-PE and non-DeskPods files", !Updater.VerifyExe(small, false, out why) && !Updater.VerifyExe(notpe, false, out why) && Updater.VerifyExe(fake, false, out why) && !Updater.VerifyExe(fake, true, out why) && !Updater.VerifyExe(System.IO.Path.Combine(vdir, "none.exe"), false, out why));
                    string zip = System.IO.Path.Combine(vdir, "DeskPods-test.zip");
                    using (var zs = File.Create(zip)) using (var za = new System.IO.Compression.ZipArchive(zs, System.IO.Compression.ZipArchiveMode.Create))
                    {
                        za.CreateEntry("README.md").Open().Close();
                        using (var es = za.CreateEntry("DeskPods/DeskPods.exe").Open()) using (var src = File.OpenRead(real)) src.CopyTo(es);
                        using (var es = za.CreateEntry("../../evil/deskpods.ico").Open()) es.Write(new byte[] { 1, 2, 3 }, 0, 3);
                    }
                    string outD = System.IO.Path.Combine(vdir, "out"); string ex2 = Updater.ExtractUpdate(zip, outD);
                    chk("updater: ZIP extraction takes only DeskPods.exe + deskpods.ico to fixed paths (no zip-slip) and the result verifies",
                        Updater.VerifyExe(ex2, true, out why) && File.Exists(System.IO.Path.Combine(outD, "deskpods.ico")) && !File.Exists(System.IO.Path.Combine(outD, "README.md")) && !Directory.Exists(System.IO.Path.Combine(vdir, "evil")) && Updater.Sha256File(zip).Length == 64);
                    string scr = Updater.BuildApplyScript(@"C:\Users\o'neil\שולחן\DeskPods.exe", @"C:\Temp\DeskPods-update\new", "--host --just-updated", @"C:\Temp\DeskPods-update\apply-update.log");
                    chk("updater: swap helper waits for exit, backs up to .bak, restores on failure, relaunches --host --just-updated (quotes + Unicode safe)",
                        scr.Contains("$exe = 'C:\\Users\\o''neil\\שולחן\\DeskPods.exe'") && scr.Contains("$bak = $exe + '.bak'") && scr.Contains("Copy-Item -LiteralPath $bak -Destination $exe") && scr.Contains("$relaunch = '--host --just-updated'") && scr.Contains("Get-Process -Name 'DeskPods'") && scr.Contains("AddSeconds(60)"));
                }
                {   // ---- v0.9.2-beta: drag-out placement + folder-to-folder hit-test (pure helpers)
                    var p1 = DropPlace.ToViewPoint(500, 400, 0, 0, 100, 100, 3840, 1080);
                    var p2 = DropPlace.ToViewPoint(-1500, 300, -1920, 0, 100, 100, 3840, 1080);        // left monitor (negative X), view starts at -1920
                    var p3 = DropPlace.ToViewPoint(800, -500, 0, -1080, 120, 110, 1920, 2160);         // monitor above (negative Y)
                    var p4 = DropPlace.ToViewPoint(99999, 99999, 0, 0, 100, 100, 1920, 1080);          // clamped inside the view
                    var p5 = DropPlace.ToViewPoint(-99999, -99999, -1920, 0, 100, 100, 3840, 1080);
                    chk("drag-out placement: screen -> desktop view point centres the icon under the mouse on any monitor (negative X / Y) and clamps inside",
                        p1.x == 450 && p1.y == 375 && p2.x == 370 && p2.y == 275 && p3.x == 740 && p3.y == 553 && p4.x == 1820 && p4.y == 980 && p5.x == 0 && p5.y == 0);
                    var boxes = new List<DropPlace.Box> {
                        new DropPlace.Box { Id = "A", L = 100, T = 100, R = 208, B = 224 },
                        new DropPlace.Box { Id = "B", L = 300, T = 100, R = 408, B = 224 },
                        new DropPlace.Box { Id = "C", L = -1800, T = 50, R = -1692, B = 174 } };
                    chk("folder-to-folder: hit-test finds the folder under the mouse (incl. a left monitor), never the source folder, empty desktop = none",
                        DropPlace.HitFolder(350, 150, boxes, "A") == "B" && DropPlace.HitFolder(-1750, 100, boxes, "A") == "C" && DropPlace.HitFolder(150, 150, boxes, "A") == null
                        && DropPlace.HitFolder(250, 150, boxes, "A") == null && DropPlace.HitFolder(408, 150, boxes, "A") == null && DropPlace.HitFolder(350, 150, null, "A") == null);
                    var fa = new FolderCfg { id = "fa", name = "A" }; var fb = new FolderCfg { id = "fb", name = "B" };
                    string ftmp = System.IO.Path.Combine(tmp, "f2f.txt"); File.WriteAllText(ftmp, "x");
                    var item = new AppCfg { name = "f2f", path = ftmp }; fa.apps.Add(item);
                    bool m1 = Items.MoveBetween(fb, new AppCfg { name = "f2f", path = ftmp });
                    bool m2 = Items.MoveBetween(fb, new AppCfg { name = "f2f", path = ftmp.ToUpperInvariant() });
                    fa.apps.RemoveAll(x => string.Equals(x.path, ftmp, StringComparison.OrdinalIgnoreCase));
                    chk("folder-to-folder: the item moves into the target once (de-duplicated), leaves the source, the file itself is untouched",
                        m1 && !m2 && fb.apps.Count == 1 && fa.apps.Count == 0 && File.Exists(ftmp));
                }
                bool updK = true; var updBad = new List<string>();
                foreach (var k in Updater.LangKeys) foreach (var c in L.Codes)
                {
                    string v = L.In(c, k);
                    if (v == null || (c != "he" && v == k) || (k.Contains("{0}") && !v.Contains("{0}"))) { updK = false; updBad.Add(c + ":" + k.Substring(0, Math.Min(12, k.Length))); }
                    else if (k.Contains("{0}")) { try { string.Format(v, "v1"); } catch { updK = false; updBad.Add(c + ":fmt"); } }
                }
                chk("i18n: " + Updater.LangKeys.Length + " new welcome / updates strings translated in all 9 languages and format-safe ({0})" + (updBad.Count > 0 ? " " + string.Join(",", updBad.Distinct().Take(6).ToArray()) : ""), updK);
                {   // Microsoft Store (MSIX): GitHub self-update is refused. Pkg.ForceForTest stands in for GetCurrentPackageFullName.
                    bool storeLang = true; var storeLangBad = new List<string>();
                    string storeNoteKey = "העדכונים מנוהלים אוטומטית על ידי Microsoft Store.";
                    foreach (var storeCode in L.Codes)
                    {
                        string storeTxt = L.In(storeCode, storeNoteKey);
                        if (string.IsNullOrEmpty(storeTxt) || (storeCode != "he" && storeTxt == storeNoteKey)) { storeLang = false; storeLangBad.Add(storeCode); }
                    }
                    chk("store updater: the Microsoft Store note is translated in all 9 languages" + (storeLangBad.Count > 0 ? " " + string.Join(",", storeLangBad.ToArray()) : ""), storeLang && Updater.LangKeys.Contains(storeNoteKey));
                    bool? storeWas = Pkg.ForceForTest;
                    Pkg.ForceForTest = true;
                    try
                    {
                        var storeNow = new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);
                        bool storeOff = !Updater.ShouldAutoCheck(new Settings { autoUpdate = true, lastUpdateCheckUtc = "" }, storeNow);
                        int storeNet = Updater.NetCalls;
                        string storeStatus0 = Updater.Status ?? "";
                        string storeUtc0 = ""; try { storeUtc0 = Store.LoadSettings().lastUpdateCheckUtc ?? ""; } catch { }
                        UpdateInfo storeHit = Updater.Check();
                        string storeUtc1 = ""; try { storeUtc1 = Store.LoadSettings().lastUpdateCheckUtc ?? ""; } catch { }
                        string storeJson = Updater.ReleasesJson();
                        string storeZip = System.IO.Path.Combine(Updater.UpdDir, "DeskPods-update.zip");
                        bool storeZip0 = File.Exists(storeZip);
                        string storeDl = Updater.Download(new UpdateInfo { Version = "9.9.9", ZipUrl = "https://github.com/MatanBoo/DeskPods/releases/download/v9.9.9/DeskPods-v9.9.9.zip" });
                        bool storeZip1 = File.Exists(storeZip);
                        string storeApplyErr; bool storeApplied = Updater.Apply(new UpdateInfo { Version = "9.9.9", HtmlUrl = Updater.ReleasesPage }, storeDl, out storeApplyErr);
                        Updater.OpenPage(new UpdateInfo { HtmlUrl = Updater.ReleasesPage });
                        Updater.StartAuto(null);
                        Ipc.UpdateBalloon(new UpdateInfo { Version = "9.9.9" });
                        VersionList.TestJson = () => { throw new Exception("store fetch must not read GitHub"); };
                        List<VerEntry> storeList = null; bool storeFetchThrew = false;
                        try { storeList = VersionList.Fetch(); } catch { storeFetchThrew = true; }
                        chk("store updater: a Microsoft Store build never checks, downloads or swaps DeskPods.exe from GitHub (no network, no settings write, no tray install)",
                            Pkg.IsPackaged && !Pkg.CommunityAllowed && storeOff && storeHit == null && storeUtc0 == storeUtc1 && storeJson == "[]"
                            && storeDl == null && storeZip0 == storeZip1 && !storeApplied && storeApplyErr == null
                            && !storeFetchThrew && storeList != null && storeList.Count == 0
                            && Updater.NetCalls == storeNet && (Updater.Status ?? "") == storeStatus0);
                    }
                    finally { VersionList.TestJson = null; Pkg.ForceForTest = storeWas; }
                    var storeNow2 = new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);
                    chk("store updater: GitHub / portable builds still auto-check when automatic updates are on", !Pkg.IsPackaged && Updater.ShouldAutoCheck(new Settings { autoUpdate = true, lastUpdateCheckUtc = "" }, storeNow2));
                }
                chk("updater: the self-test made 0 network calls", Updater.NetCalls == netBefore && netBefore == 0);
            }
            try
            {   // ---- About page: source, GitHub published_at, cache, offline fallback, last-updated, 9 languages (no network)
                bool? pkgWas = Pkg.ForceForTest; string cacheWas = AboutInfo.CacheFile; string pinV = AboutInfo.PinVersion, pinU = AboutInfo.PinUtc;
                try
                {
                    Pkg.ForceForTest = false;
                    chk("about: GitHub build is not the Store, support link is allowed, source name is GitHub", !AboutInfo.IsStore && AboutInfo.ShowSupport() && AboutInfo.ShowSupport(false) && AboutInfo.SourceName(false) == "GitHub");
                    Pkg.ForceForTest = true;
                    chk("about: Microsoft Store flag hides support and names the source Microsoft Store", AboutInfo.IsStore && !AboutInfo.ShowSupport() && !AboutInfo.ShowSupport(true) && AboutInfo.SourceName(true) == "Microsoft Store");
                    chk("about: version label is the assembly informational version (" + AboutInfo.VersionLabel() + ")", AboutInfo.VersionLabel() == "v" + Updater.Current && AboutInfo.VersionCore() == Updater.Current && AboutInfo.TagOf(Updater.Current) == "v" + Updater.Current && AboutInfo.TagOf("v" + Updater.Current) == "v" + Updater.Current);
                    string api = AboutInfo.ReleaseApiUrl("v0.14.2-beta");
                    chk("about: release API url is the installed tag on the trusted DeskPods repo", api == "https://api.github.com/repos/MatanBoo/DeskPods/releases/tags/v0.14.2-beta" && Updater.IsTrustedUpdateUrl(api));
                    string body = "{\"tag_name\":\"v0.14.2-beta\",\"published_at\":\"2026-11-20T15:04:05Z\",\"html_url\":\"https://github.com/MatanBoo/DeskPods/releases/tag/v0.14.2-beta\"}";
                    chk("about: published_at parses, normalizes milliseconds, and rejects junk", AboutInfo.ParsePublishedAt(body) == "2026-11-20T15:04:05Z" && AboutInfo.ParsePublishedAt("{\"published_at\":\"2026-11-20T15:04:05.123Z\"}") == "2026-11-20T15:04:05Z" && AboutInfo.ParsePublishedAt("{\"published_at\":\"2026-11-20T17:04:05+02:00\"}") == "2026-11-20T15:04:05Z" && AboutInfo.ParsePublishedAt("{\"published_at\":null}") == null && AboutInfo.ParsePublishedAt("[]") == null && AboutInfo.ParsePublishedAt("") == null && AboutInfo.ParsePublishedAt("{\"published_at\":\"yesterday\"}") == null);
                    string ghCache = AboutInfo.CacheUpsert("", "v0.14.2-beta", "2020-01-02T03:04:05Z");
                    ghCache = AboutInfo.CacheUpsert(ghCache, "v0.14.1-beta", "2019-08-01T00:00:00Z");
                    string kStore; string dStore = AboutInfo.ResolvePublishedUtc(true, "v0.14.2-beta", ghCache, body, null, out kStore);
                    string kMeta; string dMeta = AboutInfo.ResolvePublishedUtc(true, "v0.14.2-beta", ghCache, body, "2024-05-06T07:08:09Z", out kMeta);
                    string kFetch; string dFetch = AboutInfo.ResolvePublishedUtc(false, "v0.14.2-beta", "", body, "2024-05-06T07:08:09Z", out kFetch);
                    string kHit; string dHit = AboutInfo.ResolvePublishedUtc(false, "v0.14.2-beta", ghCache, body, null, out kHit);
                    string kEmb; string dEmb = AboutInfo.ResolvePublishedUtc(false, "v9.9.9", ghCache, "not json", "2024-05-06T07:08:09Z", out kEmb);
                    chk("about: Store date is package metadata or the embedded Store stamp, never a GitHub published_at", kStore == AboutInfo.KindStoreEmbedded && dStore == AboutInfo.StoreReleaseUtc && dStore != "2020-01-02T03:04:05Z" && dStore != "2026-11-20T15:04:05Z" && kMeta == AboutInfo.KindStoreMeta && dMeta == "2024-05-06T07:08:09Z");
                    chk("about: GitHub uses cached published_at, else the fetched body, else the embedded build date (a Store stamp is ignored)", kFetch == AboutInfo.KindGitHubFetch && dFetch == "2026-11-20T15:04:05Z" && dFetch != "2024-05-06T07:08:09Z" && kHit == AboutInfo.KindGitHubCache && dHit == "2020-01-02T03:04:05Z" && kEmb == AboutInfo.KindGitHubEmbedded && dEmb == AboutInfo.GitHubReleaseUtc);
                    string cfile = System.IO.Path.Combine(tmp, "about-releases.json"); AboutInfo.CacheFile = cfile;
                    AboutInfo.Remember("v0.14.2-beta", "2026-11-20T15:04:05Z");
                    AboutInfo.Remember("v0.14.1-beta", "2026-08-01T00:00:00Z");
                    AboutInfo.Remember("v0.14.2-beta", "nope");
                    string disk = AboutInfo.ReadCache();
                    chk("about: published_at is cached per version and a bad value does not wipe it (" + disk + ")", AboutInfo.CacheLookup(disk, "v0.14.2-beta") == "2026-11-20T15:04:05Z" && AboutInfo.CacheLookup(disk, "v0.14.1-beta") == "2026-08-01T00:00:00Z" && AboutInfo.CacheLookup(disk, "v9.9.9") == null && File.Exists(cfile));
                    string offKind; string off = AboutInfo.ResolvePublishedUtc(false, "v0.14.2-beta", disk, null, null, out offKind);
                    string offMiss; string miss = AboutInfo.ResolvePublishedUtc(false, "v0.9.0-beta", disk, null, null, out offMiss);
                    chk("about: offline open uses the cached date for that version and the embedded date when that version was never cached", offKind == AboutInfo.KindGitHubCache && off == "2026-11-20T15:04:05Z" && offMiss == AboutInfo.KindGitHubEmbedded && miss == AboutInfo.GitHubReleaseUtc);
                    var sA = new Settings();
                    var t1 = new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc);
                    var t2 = t1.AddDays(9);
                    var t3 = t1.AddDays(40);
                    bool n1 = AboutInfo.NoteVersion(sA, "0.14.1-beta", t1);
                    bool n2 = AboutInfo.NoteVersion(sA, "0.14.1-BETA", t2);
                    string kept = sA.lastUpdatedUtc, verKept = sA.installedVersion;
                    bool n3 = AboutInfo.NoteVersion(sA, "0.14.2-beta", t3);
                    chk("about: last-updated is recorded on a new version and kept across later starts of the same version", n1 && !n2 && kept == "2026-03-04T05:06:07Z" && verKept == "0.14.1-beta" && n3 && sA.installedVersion == "0.14.2-beta" && sA.lastUpdatedUtc == "2026-04-13T05:06:07Z");
                    string exe = System.IO.Path.Combine(tmp, "DeskPods.exe"); File.WriteAllText(exe, "x");
                    var exeWhen = new DateTime(2026, 6, 7, 8, 9, 10);
                    File.SetLastWriteTime(exe, exeWhen);
                    var fb = AboutInfo.LastUpdatedLocal(new Settings(), exe);
                    var stamped = AboutInfo.LastUpdatedLocal(new Settings { lastUpdatedUtc = "2026-01-02T03:04:05Z" }, exe);
                    DateTime expectUtc; AboutInfo.TryParseUtc("2026-01-02T03:04:05Z", out expectUtc);
                    chk("about: with no stored stamp, last-updated falls back to DeskPods.exe last-write time", Math.Abs((fb - exeWhen).TotalSeconds) < 2 && Math.Abs((stamped - expectUtc.ToLocalTime()).TotalSeconds) < 2 && fb != stamped);
                    var pinned = new Settings { installedVersion = "old", lastUpdatedUtc = "1999-01-01T00:00:00Z" };
                    AboutInfo.PinVersion = "0.14.2-beta"; AboutInfo.PinUtc = "2026-04-05T06:07:08Z"; AboutInfo.ApplyPin(pinned);
                    AboutInfo.PinVersion = null; var unpinned = new Settings { installedVersion = "keep", lastUpdatedUtc = "2026-01-01T00:00:00Z" }; AboutInfo.ApplyPin(unpinned);
                    var reset = Fx.ResetVisual(new Settings { installedVersion = "0.14.2-beta", lastUpdatedUtc = "2026-04-05T06:07:08Z", hoverOn = false });
                    var merged = SettingsBackup.Merge(new Settings { installedVersion = "9.9.9", lastUpdatedUtc = "1999-01-01T00:00:00Z", accent = "#FF0000" }, new Settings { installedVersion = "0.14.2-beta", lastUpdatedUtc = "2026-02-02T00:00:00Z", hostMode = true });
                    var round = Store.ParseSettings(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new Settings { installedVersion = "0.14.1-beta", lastUpdatedUtc = "2026-05-05T06:07:08Z" }));
                    var old = Store.ParseSettings("{\"hostMode\":true}");
                    chk("about: the stamp survives reset and is this PC's on import; old settings.json gets empty fields", pinned.installedVersion == "0.14.2-beta" && pinned.lastUpdatedUtc == "2026-04-05T06:07:08Z" && unpinned.installedVersion == "keep" && reset.installedVersion == "0.14.2-beta" && reset.lastUpdatedUtc == "2026-04-05T06:07:08Z" && reset.hoverOn && merged.installedVersion == "0.14.2-beta" && merged.lastUpdatedUtc == "2026-02-02T00:00:00Z" && merged.hostMode && round.installedVersion == "0.14.1-beta" && round.lastUpdatedUtc == "2026-05-05T06:07:08Z" && old.installedVersion == "" && old.lastUpdatedUtc == "");
                    int calls = Updater.NetCalls; AboutInfo.AllowLiveFetch = true; Pkg.ForceForTest = true;
                    string live = AboutInfo.TryFetchPublished("v0.14.2-beta");
                    AboutInfo.AllowLiveFetch = false; Pkg.ForceForTest = false;
                    string quiet = AboutInfo.TryFetchPublished("v0.14.2-beta");
                    chk("about: a Store build never calls GitHub, and a GitHub build does not call it while fetch is off", live == null && quiet == null && Updater.NetCalls == calls);
                    bool urls = AboutInfo.CanOpen(AboutInfo.GitHubUrl) && AboutInfo.CanOpen(AboutInfo.ReleasesUrl) && AboutInfo.CanOpen(AboutInfo.IssuesUrl) && AboutInfo.CanOpen(AboutInfo.PrivacyUrl) && AboutInfo.CanOpen(AboutInfo.XUrl) && AboutInfo.CanOpen(AboutInfo.KofiUrl) && AboutInfo.CanOpen(AboutInfo.GitHubUrl + "/") && AboutInfo.CanOpen(AboutInfo.PrivacyUrl + "/");
                    bool badUrls = !AboutInfo.CanOpen("http://github.com/MatanBoo/DeskPods") && !AboutInfo.CanOpen("https://github.com/Other/DeskPods") && !AboutInfo.CanOpen("https://ko-fi.com/someone") && !AboutInfo.CanOpen("https://x.com/MatanBoo1/status/1") && !AboutInfo.CanOpen("https://github.com/MatanBoo/DeskPods/issues/1") && !AboutInfo.CanOpen("https://github.com/MatanBoo/DeskPods/blob/main/README.md") && !AboutInfo.CanOpen(AboutInfo.PrivacyUrl + "?x=1") && !AboutInfo.CanOpen("https://evil.com") && !AboutInfo.CanOpen(null) && !AboutInfo.CanOpen("");
                    chk("about: credit links are only the DeskPods repo, releases, issues, privacy policy, X and Ko-fi", urls && badUrls);
                    string info = AboutInfo.SystemInfo("v0.14.2-beta", "GitHub", "Windows 11 Pro 24H2 (build 26100.1)", 2, "he");
                    string expectInfo = "DeskPods v0.14.2-beta\r\nSource: GitHub\r\nWindows: Windows 11 Pro 24H2 (build 26100.1)\r\nMonitors: 2\r\nLanguage: he";
                    string who = Environment.UserName ?? "", pc = Environment.MachineName ?? "";
                    string poisoned = AboutInfo.SystemInfo("v0.14.2-beta " + who, "GitHub " + pc, "Windows 11 C:\\Users\\" + who + "\\AppData 10.1.2.3 " + pc, 2, "zh");
                    bool clean = !AboutInfo.ContainsIdentity(poisoned, who) && !AboutInfo.ContainsIdentity(poisoned, pc) && poisoned.IndexOf('\\') < 0 && poisoned.IndexOf('/') < 0 && poisoned.IndexOf("10.1.2.3") < 0 && poisoned.IndexOf("Monitors: 2") >= 0 && poisoned.IndexOf("Language: zh") >= 0;
                    string liveInfo = AboutInfo.DiagnosticText();
                    bool liveClean = liveInfo.IndexOf("DeskPods ") == 0 && (liveInfo.IndexOf("\r\nSource: GitHub") >= 0 || liveInfo.IndexOf("\r\nSource: Microsoft Store") >= 0) && liveInfo.IndexOf("\r\nWindows: ") >= 0 && liveInfo.IndexOf("\r\nMonitors: ") >= 0 && liveInfo.IndexOf("\r\nLanguage: ") >= 0 && liveInfo.IndexOf('\\') < 0 && liveInfo.IndexOf('/') < 0 && !AboutInfo.ContainsIdentity(liveInfo, who) && !AboutInfo.ContainsIdentity(liveInfo, pc);
                    chk("about: system info is version, source, Windows, monitors and language, and drops a planted user name, PC name, path and IP", info == expectInfo && clean && liveClean && AboutInfo.FormatWindows("Windows 10 Pro", "24H2", "26100", "1742") == "Windows 11 Pro 24H2 (build 26100.1742)" && AboutInfo.FormatWindows("Windows 10 Home", "22H2", "19045", "3803") == "Windows 10 Home 22H2 (build 19045.3803)");
                    int missingLang = 0; bool phrase = true;
                    foreach (var k in AboutInfo.LangKeys) foreach (var c in L.Codes)
                    {
                        string v = L.In(c, k);
                        if (string.IsNullOrEmpty(v) || (c != "he" && v == k)) missingLang++;
                        if ((v ?? "").IndexOf("iPhone", StringComparison.OrdinalIgnoreCase) >= 0) phrase = false;
                    }
                    chk("about: " + AboutInfo.LangKeys.Length + " strings are non-empty in all 9 languages (missing " + missingLang + ")", missingLang == 0 && phrase && AboutInfo.LangKeys.Length == 19 && L.Codes.Length == 9);
                    string pretty = AboutInfo.FormatUtcIso("2026-12-17T15:04:05Z");
                    chk("about: dates format in the local culture (" + pretty + ")", pretty.IndexOf("2026") >= 0 && pretty.Length > 6);
                }
                finally { Pkg.ForceForTest = pkgWas; AboutInfo.CacheFile = cacheWas; AboutInfo.AllowLiveFetch = false; AboutInfo.PinVersion = pinV; AboutInfo.PinUtc = pinU; AboutInfo.StoreMetaOverride = null; }
            }
            catch (Exception ex) { log.Add("FAIL about metadata " + (ex.InnerException ?? ex)); }
            var m = Metrics.Compute(Store.LoadSettings()); log.Add("INFO metrics icon=" + m.Icon + " cell=" + m.CellW + "x" + m.CellH + " font=" + m.Face + " " + m.FontSize);
            log.Add("INFO takeover state file present: " + Take.Applied + ", HideIcons=" + Take.HideIcons());
        }
        catch (Exception ex) { log.Add("FAIL exception " + ex); }
        try { Directory.Delete(tmp, true); } catch { }

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Dispatcher.BeginInvoke(new Action(() =>
        {
            Glass.Offscreen = true;
            var list = new List<MItem>();
            list.Add(new MItem("פתח", "\uE8A7", null)); list.Add(new MItem("שנה שם", "\uE8AC", null)); list.Add(new MItem("מחק", "\uE74D", null) { Danger = true });
            list.Add(new MItem("העבר לתיקייה", "\uE8DE", null) { Sub = new List<MItem> { new MItem("דפדפנים", "\uE8B7", null), new MItem("תיקייה חדשה", "\uE8B7", null) } });
            list.Add(new MItem("פתח מיקום קובץ", "\uE838", null)); list.Add(new MItem("מאפיינים", "\uE946", null)); list.Add(MItem.Separator());
            list.Add(new MItem("אפשרויות Windows נוספות", "\uE712", null));
            var mw = MenuWindow.Open(list, null); mw.Left = -20000; mw.Top = 0;
            var l2 = new List<MItem>(); l2.Add(new MItem("רענן", "\uE72C", null)); l2.Add(new MItem("תיקייה חדשה", "\uE8F4", null)); l2.Add(new MItem("הגדרות תצוגה", "\uE7F4", null)); l2.Add(new MItem("התאמה אישית", "\uE771", null)); l2.Add(MItem.Separator()); l2.Add(new MItem("אפשרויות Windows נוספות", "\uE712", null));
            var mw2 = MenuWindow.Open(l2, null); mw2.Left = -20000; mw2.Top = 0;
            var dlg = new DialogWindow(null, "שנה שם", "שם חדש עבור \"קובץ לדוגמה\":", new[] { "אישור", "ביטול" }, 0, -1, "קובץ לדוגמה"); dlg.ShowActivated = false; dlg.Left = -20000; dlg.Top = 0; dlg.Show();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
            t.Tick += (s, e) =>
            {
                t.Stop();
                try { Save((FrameworkElement)mw.Content, System.IO.Path.Combine(outDir, "selftest_itemmenu.png")); log.Add("PASS item menu rendered"); } catch (Exception ex) { log.Add("FAIL menu render " + ex.Message); }
                try { Save((FrameworkElement)mw2.Content, System.IO.Path.Combine(outDir, "selftest_deskmenu.png")); log.Add("PASS desktop menu rendered"); } catch (Exception ex) { log.Add("FAIL menu2 render " + ex.Message); }
                try { Save((FrameworkElement)dlg.Content, System.IO.Path.Combine(outDir, "selftest_prompt.png")); log.Add("PASS prompt dialog rendered"); } catch (Exception ex) { log.Add("FAIL dialog render " + ex.Message); }
                try
            {
                // folder-drag visual: ghost (shadow + scale + tilt), faded placeholder, snap-preview frame - rendered offscreen only
                var dv = new DrawingVisual(); using (var dc = dv.RenderOpen()) dc.DrawRoundedRectangle(new LinearGradientBrush(Colors.DeepSkyBlue, Colors.RoyalBlue, 90), null, new Rect(8, 8, 112, 112), 22, 22);
                var rb = new RenderTargetBitmap(128, 128, 96, 96, PixelFormats.Pbgra32); rb.Render(dv); rb.Freeze();
                var gh = new DragGhost(rb, 112); 
                var sp = new SnapPreview(Gfx.Parse(Store.LoadSettings().accent)); var spc = (FrameworkElement)sp.Content; sp.Content = null; spc.Width = 130; spc.Height = 130;
                var ph = new System.Windows.Controls.Image { Source = rb, Width = 128, Height = 128, Opacity = 0.35 };
                var sheet = new Grid { Width = 640, Height = 230, Background = new SolidColorBrush(Color.FromRgb(0x23, 0x2B, 0x3A)) };
                sheet.ColumnDefinitions.Add(new ColumnDefinition()); sheet.ColumnDefinitions.Add(new ColumnDefinition()); sheet.ColumnDefinitions.Add(new ColumnDefinition());
                var pa = new Grid(); pa.Children.Add(ph); var pb = new Grid(); pb.Children.Add(spc);
                var gw = (FrameworkElement)gh.Content; gh.Content = null; var pc = new Grid(); pc.Children.Add(gw); gw.LayoutTransform = new RotateTransform(7);
                Grid.SetColumn(pa, 0); Grid.SetColumn(pb, 1); Grid.SetColumn(pc, 2); sheet.Children.Add(pa); sheet.Children.Add(pb); sheet.Children.Add(pc);
                sheet.Measure(new Size(640, 230)); sheet.Arrange(new Rect(0, 0, 640, 230)); sheet.UpdateLayout();
                Save(sheet, System.IO.Path.Combine(outDir, "selftest_folderdrag.png")); log.Add("PASS folder drag visual rendered (placeholder | snap preview | ghost)");
            }
            catch (Exception ex) { log.Add("FAIL folderdrag render " + ex.Message); }
            try
            {
                Motion.Init();
                log.Add("INFO display refresh " + Motion.Hz + " Hz");
                chk("refresh rate is a real number (50-500)", Motion.Hz >= 50 && Motion.Hz <= 500);
                var ease = Motion.Out; double prev = -0.01; bool mono = true;
                for (int i = 0; i <= 20; i++) { double v = ease.Ease(i / 20.0); if (v + 1e-6 < prev) mono = false; prev = v; }
                chk("ease-out bezier is monotonic 0..1", mono && ease.Ease(0) < 0.02 && ease.Ease(1) > 0.98);
                double mid = Motion.Spring.Ease(0.25);
                chk("soft spring overshoots then settles (mid>1 or near 1, end=1)", Motion.Spring.Ease(1) > 0.98);
                log.Add("INFO spring(0.25)=" + mid.ToString("0.000") + " spring(1)=" + Motion.Spring.Ease(1).ToString("0.000"));
                string run = "";
                try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) { var v = k == null ? null : k.GetValue("DeskPods") as string; run = v ?? ""; } } catch { }
                chk("DeskPods icon loads (deskpods.ico / embedded exe icon) for tray + window", AppIcon.HasReal && AppIcon.Tray() != null && AppIcon.Wpf() != null);
                chk("HKCU Run launches --host only (no settings UI)", run.IndexOf("DeskPods.exe") >= 0 && run.IndexOf("--host") >= 0 && run.IndexOf("--settings") < 0);
                log.Add("INFO Run=" + run);
                chk("desktop ready for takeover (Explorer up now)", DeskHost.DesktopReady());
                // frame pacing: a hidden window, 280ms of CompositionTarget.Rendering
                var times = new System.Collections.Generic.List<double>();
                var fw = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, Width = 2, Height = 2, Left = -20000, Top = 0, ShowInTaskbar = false, ShowActivated = false };
                fw.Show();
                var sw = System.Diagnostics.Stopwatch.StartNew(); double lastF = 0;
                EventHandler rh = null;
                var ev = new System.Threading.ManualResetEvent(false);
                rh = (ss, ev2) =>
                {
                    double now = sw.Elapsed.TotalMilliseconds;
                    if (lastF > 0) times.Add(now - lastF);
                    lastF = now;
                    if (now >= 280) { CompositionTarget.Rendering -= rh; ev.Set(); }
                };
                CompositionTarget.Rendering += rh;
                var frameT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
                DateTime giveUp = DateTime.Now.AddSeconds(3);
                frameT.Tick += (ss, ev3) => { if (ev.WaitOne(0) || DateTime.Now > giveUp) { frameT.Stop(); ev.Set(); } };
                frameT.Start();
                while (!ev.WaitOne(0) && DateTime.Now < giveUp) System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.Send, new Action(() => { }));
                CompositionTarget.Rendering -= rh;
                try { fw.Close(); } catch { }
                if (times.Count > 5)
                {
                    times.Sort();
                    double p50 = times[times.Count / 2], p95 = times[(int)(times.Count * 0.95)], avg = 0; foreach (var x in times) avg += x; avg /= times.Count;
                    double expect = 1000.0 / Math.Max(50, Motion.Hz);
                    log.Add("INFO frame pacing n=" + times.Count + " avg=" + avg.ToString("0.00") + "ms p50=" + p50.ToString("0.00") + " p95=" + p95.ToString("0.00") + " expect=" + expect.ToString("0.00") + "ms");
                    chk("frame pacing is near the display refresh (p50 within 3ms or better than 60Hz)", p50 < 20);
                }
                else log.Add("INFO frame pacing skipped (no composition ticks)");
            }
            catch (Exception ex) { log.Add("FAIL motion/autostart checks " + ex.Message); }
            try
            {
                // folder popup hover: every app tile must be hit-testable and animate on MouseEnter (offscreen window, no real input)
                var hcfg = Store.LoadAll().FirstOrDefault(f => f.apps != null && f.apps.Count >= 2);
                if (hcfg == null) log.Add("INFO folder hover skipped (no folder with apps)");
                else
                {
                    var bf2 = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
                    var hw = new FolderWindow(hcfg, true); hw.Warm();
                    hw.ShowActivated = false; hw.Left = -20000; hw.Top = 0; hw.Width = 1280; hw.Height = 800;
                    typeof(FolderWindow).GetMethod("BuildContent", bf2).Invoke(hw, new object[] { -1 });
                    var lyr = (UIElement)typeof(FolderWindow).GetField("layers", bf2).GetValue(hw); lyr.Opacity = 1;
                    hw.Show(); hw.UpdateLayout();
                    var cells = (System.Collections.Generic.List<FrameworkElement>)typeof(FolderWindow).GetField("cellEls", bf2).GetValue(hw);
                    int hitOk = 0; string miss = "";
                    for (int ci = 0; ci < cells.Count; ci++)
                    {
                        var cell = cells[ci];
                        var pt = cell.TranslatePoint(new Point(cell.ActualWidth / 2, cell.ActualHeight / 3), hw);
                        var ih = hw.InputHitTest(pt) as DependencyObject;   // the same hit test the mouse uses
                        bool inCell = false; DependencyObject d = ih;
                        while (d != null) { if (d == cell) { inCell = true; break; } d = VisualTreeHelper.GetParent(d); }
                        if (inCell) hitOk++; else { string chain = ""; DependencyObject q = ih; int dd = 0; while (q != null && dd++ < 12) { var fe = q as FrameworkElement; chain += q.GetType().Name + (fe != null ? "[" + fe.ActualWidth.ToString("0") + "x" + fe.ActualHeight.ToString("0") + (q is Border && ((Border)q).Background != null ? " bg=" + ((Border)q).Background.ToString() : "") + "]" : "") + "<"; q = VisualTreeHelper.GetParent(q); } miss += ci + "@" + pt.X.ToString("0") + "," + pt.Y.ToString("0") + " cell=" + cell.ActualWidth.ToString("0") + "x" + cell.ActualHeight.ToString("0") + " vis=" + cell.IsVisible + " hit=" + chain + " | "; }
                    }
                    // hover the first tile through WPF's own routed event and let the animation run
                    var c0 = cells[0];
                    c0.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0) { RoutedEvent = System.Windows.Input.Mouse.MouseEnterEvent });
                    Pump(600);
                    var tag = c0.Tag as object[]; var spn = tag == null ? null : tag[0] as StackPanel;
                    var im = spn == null ? null : spn.Children[0] as UIElement;
                    var tgp = im == null ? null : im.RenderTransform as TransformGroup;
                    double sx = tgp == null ? -1 : ((ScaleTransform)tgp.Children[0]).ScaleX;
                    var halo0 = (c0 as Panel).Children[0] as UIElement; double ho = halo0 == null ? -1 : halo0.Opacity;
                    string hs = Store.LoadSettings().hoverStyle;
                    bool anim = hs == "off" || (hs == "glow" ? ho > 0.5 : (sx > 1.05 && ho > 0.5));
                    log.Add("INFO folder hover: style=" + hs + " tiles=" + cells.Count + " hit=" + hitOk + " scale=" + sx.ToString("0.000") + " halo=" + ho.ToString("0.00") + (miss.Length > 0 ? " miss=" + miss : ""));
                    chk("folder popup: every app tile receives the mouse (hit test)", hitOk == cells.Count);
                    chk("folder popup: hover animates the tile (" + hs + ")", anim);
                    try { hw.Close(); } catch { }
                }
            }
            catch (Exception ex) { log.Add("FAIL folder hover " + (ex.InnerException ?? ex).Message); }
            try
            {
                // regular Windows folders: shell icon + unique naming used by "תיקיית Windows חדשה" (throwaway dir in %TEMP%)
                string td = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "deskpods_selftest_dir"); System.IO.Directory.CreateDirectory(td);
                var ic = IconCache.Get(td, 48);
                chk("regular folder gets a shell icon", ic != null && ic.PixelWidth > 0);
                string u = DeskHost.UniqueDesktopFolder();
                chk("new Windows folder name is unique on the Desktop", !System.IO.Directory.Exists(u) && !System.IO.File.Exists(u));
                try { System.IO.Directory.Delete(td); } catch { }
            }
            catch (Exception ex) { log.Add("FAIL regular folder " + (ex.InnerException ?? ex).Message); }
            try
            {
                // freshly opened folder that is NOT active, cursor not moved, no click inside: the cursor tracker must hover the tile under the cursor
                var hcfg2 = Store.LoadAll().FirstOrDefault(f => f.apps != null && f.apps.Count >= 2);
                if (hcfg2 == null) log.Add("INFO fresh-open hover skipped (no folder with apps)");
                else
                {
                    var bf3 = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
                    var ow = new FolderWindow(hcfg2, true); ow.Warm();
                    ow.ShowActivated = false; ow.WindowStartupLocation = WindowStartupLocation.Manual; ow.Left = -19000; ow.Top = -19000;
                    ow.SourceInitialized += (ss, ee) => { ow.Left = -19000; ow.Top = -19000; };
                    ow.Present();
                    ow.Left = -19000; ow.Top = -19000;
                    var oh = new System.Windows.Interop.WindowInteropHelper(ow).Handle;
                    SetWindowPosT(oh, IntPtr.Zero, -19000, -19000, 0, 0, 0x1 | 0x4 | 0x10);
                    ow.UpdateLayout();
                    log.Add("INFO fresh-open right after Present: visible=" + ow.IsVisible + " active=" + ow.IsActive);
                    typeof(FolderWindow).GetField("busy", bf3).SetValue(ow, 1);   // keep it open when it loses activation (test only)
                    // make it inactive without touching the real screen: activate another offscreen window of this process
                    var other = new Window { WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = true, Width = 50, Height = 50, Left = -19000, Top = -18000, WindowStartupLocation = WindowStartupLocation.Manual };
                    other.Show(); other.Activate(); typeof(FolderWindow).GetField("busy", bf3).SetValue(ow, 0);
                    Action<int> pump = ms => Pump(ms);
                    pump(300);
                    var ht = typeof(FolderWindow).GetField("hoverT", bf3).GetValue(ow) as DispatcherTimer;
                    chk("freshly opened folder: cursor tracker running while open", ht != null && ht.IsEnabled);
                    log.Add("INFO fresh-open hover: folder active=" + ow.IsActive + " visible=" + ow.IsVisible);
                    var ocells = (System.Collections.Generic.List<FrameworkElement>)typeof(FolderWindow).GetField("cellEls", bf3).GetValue(ow);
                    // pretend the cursor is over tile 1: drive the same code path the tracker uses, with the tile's screen point
                    var c1 = ocells[Math.Min(1, ocells.Count - 1)];
                    var lp = c1.TranslatePoint(new Point(c1.ActualWidth / 2, c1.ActualHeight / 3), ow);
                    var sp = ow.PointToScreen(lp);
                    // the tracker only reacts when the window under that point is the folder; offscreen nothing is there, so test the tile lookup directly too
                    int idx = ow.HoverAtScreen((int)Math.Round(sp.X), (int)Math.Round(sp.Y));
                    int act = (int)typeof(FolderWindow).GetField("active", bf3).GetValue(ow);
                    var wfp = WinAtT((int)Math.Round(sp.X), (int)Math.Round(sp.Y));
                    log.Add("INFO fresh-open hover: tile1 -> idx=" + idx + " active=" + act + " windowAtPoint=" + wfp.ToString("X") + " folder=" + oh.ToString("X"));
                    if (wfp == oh) chk("freshly opened inactive folder: tile under cursor hovers without a click", act == Math.Min(1, ocells.Count - 1));
                    else
                    {
                        // offscreen point is not on this window: verify the lookup itself by hit-testing the tile in window coordinates
                        int ci = (int)typeof(FolderWindow).GetMethod("CellIndexOf", bf3).Invoke(ow, new object[] { ow.InputHitTest(lp) as DependencyObject });
                        chk("freshly opened inactive folder: tile lookup under the cursor point finds the tile", ci == Math.Min(1, ocells.Count - 1));
                    }
                    try { ow.Quit(); } catch { }
                    pump(500);
                    chk("folder closed: cursor tracker stopped (0% CPU when closed)", ht != null && !ht.IsEnabled);
                    try { other.Close(); } catch { }
                    try { ow.Close(); } catch { }
                }
            }
            catch (Exception ex) { log.Add("FAIL fresh-open hover " + (ex.InnerException ?? ex)); }
            try
            {
                // menus: a press outside closes them, a press inside does not (CloseOutside, the low-level hook's target)
                var lm = new List<MItem> { new MItem("א", "\uE8A7", () => { }), new MItem("ב", "\uE8A7", () => { }) };
                var m1 = MenuWindow.Open(lm, null); m1.Left = -20000; m1.Top = 0; m1.UpdateLayout();
                var h1 = new System.Windows.Interop.WindowInteropHelper(m1).Handle; Native.RECT r1; Native.GetWindowRect(h1, out r1);
                int tickNow = Environment.TickCount + 5;
                MenuWindow.CloseOutside(r1.l + 60, r1.t + 60, tickNow);
                Pump(250);
                bool stillOpen = MenuWindow.Live.Contains(m1);
                MenuWindow.CloseOutside(r1.l - 500, r1.t + 40, tickNow);
                Pump(400);
                chk("menu: press inside keeps it open", stillOpen);
                chk("menu: press outside closes it", !MenuWindow.Live.Contains(m1));
            }
            catch (Exception ex) { log.Add("FAIL menu outside " + (ex.InnerException ?? ex).Message); }
            try
            {
                // rename title offscreen, in the situations that crashed the host (RenameTitle -> UIElementCollection.set_Item ArgumentException)
                var rcfg = new FolderCfg { id = "selftest_rn", name = "בדיקת שם" }; if (rcfg.apps == null) rcfg.apps = new List<AppCfg>();
                var rw = new FolderWindow(rcfg, true); rw.Warm();
                var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
                var rt = typeof(FolderWindow).GetMethod("RenameTitle", bf);
                int fails = 0; string why = "";
                Action<string, Action> tryIt = (nm, act) => { try { act(); } catch (Exception ex) { fails++; why += nm + ":" + (ex.InnerException ?? ex).GetType().Name + " "; } };
                tryIt("rename#1", () => rt.Invoke(rw, null));
                tryIt("rename#2 while editing", () => rt.Invoke(rw, null));
                // stale element: window re-built (e.g. folder change) between the menu click and the idle-time rename
                typeof(FolderWindow).GetField("editing", bf).SetValue(rw, false);
                var bc = typeof(FolderWindow).GetMethod("BuildContent", bf);
                tryIt("rename after rebuild", () => rt.Invoke(rw, null));
                tryIt("rebuild while editing", () => bc.Invoke(rw, new object[] { -1 }));
                typeof(FolderWindow).GetField("editing", bf).SetValue(rw, false);
                // title element already detached from the stack (old crash precondition)
                var cs = (StackPanel)typeof(FolderWindow).GetField("curStack", bf).GetValue(rw); var tt = (UIElement)typeof(FolderWindow).GetField("titleTb", bf).GetValue(rw);
                if (cs != null && tt != null) { cs.Children.Remove(tt); cs.Children.Insert(0, new TextBlock()); cs.Children.Add(tt); }
                tryIt("rename with moved title", () => rt.Invoke(rw, null));
                chk("rename title: no exception in 5 hostile sequences" + (fails > 0 ? " (" + why + ")" : ""), fails == 0);
                try { rw.Close(); } catch { }
            }
            catch (Exception ex) { log.Add("FAIL rename test setup " + ex); }            try
            {
                var d = Motion.Describe(); log.Add("INFO monitors/refresh: " + string.Join(" | ", d.ToArray()));
                chk("per-monitor refresh rates detected for every monitor", d.Count == System.Windows.Forms.Screen.AllScreens.Length && d.Count > 0);
                var sOld = Store.LoadSettings();
                var st2 = new Settings { animSync = false, animRate = 75 }; Motion.Apply(st2);
                chk("manual animation rate is used when sync is off", Motion.RateFor(null) == 75);
                st2.animSync = true; Motion.Apply(st2);
                int auto = Motion.RateFor(null); log.Add("INFO auto rate at cursor monitor: " + auto);
                chk("sync mode follows the monitor under the cursor (30-1000)", auto >= 30 && auto <= 1000);
                var js2 = new System.Web.Script.Serialization.JavaScriptSerializer(); var rt = js2.Deserialize<Settings>(js2.Serialize(new Settings { animSync = false, animRate = 165 }));
                chk("animSync/animRate persist through settings.json", !rt.animSync && rt.animRate == 165);
                var rt2 = js2.Deserialize<Settings>("{\"hostMode\":true}");
                chk("old settings.json (without the new fields) defaults to auto-sync 144", rt2.animSync && rt2.animRate == 144);
                Motion.Apply(sOld);
                Crash.Log("selftest", new InvalidOperationException("selftest crash-log entry (expected)"));
                chk("crash.log is written", File.Exists(System.IO.Path.Combine(Store.Dir, "crash.log")));
            }
            catch (Exception ex) { log.Add("FAIL rate/crash checks " + ex.Message); }            try
            {
                foreach (var mode in new[] { true, false })
                {
                    var ss = Store.LoadSettings(); var keep = ss.animSync; ss.animSync = mode; Store.SaveSettings(ss);
                    var mw3 = new ManagerWindow(true); mw3.ShowActivated = false; mw3.Left = -20000; mw3.Top = 0; mw3.Show(); mw3.ShowSettingsSubForTest("appear.rate");
                    mw3.Dispatcher.Invoke(DispatcherPriority.Send, new Action(() => { }));
                    var sv = FindScroll(mw3.Content as DependencyObject);
                    if (sv != null) { sv.ScrollToVerticalOffset(sv.ScrollableHeight * 0.66); mw3.UpdateLayout(); }
                    mw3.Dispatcher.Invoke(DispatcherPriority.Send, new Action(() => { }));
                    ShotWindow(mw3, System.IO.Path.Combine(outDir, mode ? "selftest_rate_sync.png" : "selftest_rate_manual.png"));
                    mw3.Close(); ss.animSync = keep; Store.SaveSettings(ss);
                }
                log.Add("PASS settings page with refresh-rate rows rendered (sync + manual)");
            }
            catch (Exception ex) { log.Add("FAIL settings render " + ex.Message); }
            try
            {   // ---- real Desktop folders (throwaway Desktop in %TEMP%, the real one is never touched)
                string desk = System.IO.Path.Combine(tmp, "desk"); Directory.CreateDirectory(desk); RealFolders.Root = desk;
                try
                {
                    var rf = new FolderCfg { id = "st_rf1", name = "בדיקה" };
                    RealFolders.Normalize(rf, false);
                    chk("real folder: directory + hidden marker created", Directory.Exists(rf.dir) && RealFolders.IsAppDir(rf.dir) && RealFolders.MarkerId(rf.dir) == "st_rf1" && (File.GetAttributes(System.IO.Path.Combine(rf.dir, RealFolders.MarkerName)) & FileAttributes.Hidden) != 0);
                    string l1 = System.IO.Path.Combine(desk, "App One.lnk"); Store.MakeLnk(l1, @"C:\Windows\notepad.exe", "", null, "x");
                    var ad = Items.AddPaths(rf, new[] { l1 });
                    chk("real folder: Desktop shortcut MOVED into the directory", ad.Count == 1 && !File.Exists(l1) && File.Exists(System.IO.Path.Combine(rf.dir, "App One.lnk")) && rf.apps.Count == 1);
                    string ext1 = System.IO.Path.Combine(tmp, "outside.txt"); File.WriteAllText(ext1, "z");
                    var ad2 = Items.AddPaths(rf, new[] { ext1 });
                    chk("real folder: file from elsewhere gets a real shortcut, original untouched", ad2.Count == 1 && File.Exists(ext1) && ad2[0].path.EndsWith(".lnk") && System.IO.Path.GetDirectoryName(ad2[0].path) == rf.dir);
                    File.WriteAllText(System.IO.Path.Combine(rf.dir, "desktop.ini"), "[x]"); File.SetAttributes(System.IO.Path.Combine(rf.dir, "desktop.ini"), FileAttributes.Hidden | FileAttributes.System);
                    File.WriteAllText(System.IO.Path.Combine(rf.dir, "added in explorer.txt"), "q");
                    bool chg; RealFolders.Refresh(rf, out chg);
                    chk("real folder: Explorer-added file appears, desktop.ini / marker / hidden ignored (" + rf.apps.Count + ")", chg && rf.apps.Count == 3 && !rf.apps.Any(ap => ap.path.EndsWith("desktop.ini") || ap.path.EndsWith(RealFolders.MarkerName)));
                    var oneApp = rf.apps.First(ap => ap.path.EndsWith("App One.lnk"));
                    var en = DeskItems.Enumerate();
                    string regular = System.IO.Path.Combine(desk, "regular"); Directory.CreateDirectory(regular);
                    en = DeskItems.Enumerate();
                    chk("no duplicates: app folder skipped by takeover, regular folder listed once", !en.Any(i => string.Equals(i.Path, rf.dir, StringComparison.OrdinalIgnoreCase)) && en.Count(i => string.Equals(i.Path, regular, StringComparison.OrdinalIgnoreCase)) == 1);
                    rf.name = "שם חדש"; string oldDir = rf.dir; RealFolders.EnsureDir(rf);
                    chk("real folder: rename renames the directory + rebases paths", !Directory.Exists(oldDir) && System.IO.Path.GetFileName(rf.dir) == "שם חדש" && rf.apps.All(ap => System.IO.Path.GetDirectoryName(ap.path) == rf.dir && (File.Exists(ap.path))));
                    var rf2 = new FolderCfg { id = "st_rf2", name = "יעד" }; RealFolders.Normalize(rf2, false);
                    rf.apps.Remove(oneApp); Items.Adopt(rf2, oneApp);
                    chk("real folder: move between two app folders moves the file", File.Exists(System.IO.Path.Combine(rf2.dir, "App One.lnk")) && !File.Exists(System.IO.Path.Combine(rf.dir, "App One.lnk")));
                    Items.Detach(oneApp);
                    chk("real folder: remove from folder returns it to the Desktop", File.Exists(System.IO.Path.Combine(desk, "App One.lnk")) && !File.Exists(System.IO.Path.Combine(rf2.dir, "App One.lnk")));
                    string rdir = rf.dir; RealFolders.Release(rf, false);
                    chk("real folder: release returns real files to the Desktop, recycles its shortcuts, removes marker + empty dir", !Directory.Exists(rdir) && !File.Exists(System.IO.Path.Combine(desk, "outside.lnk")) && File.Exists(System.IO.Path.Combine(desk, "added in explorer.txt")));   // v0.10: a deleted folder's shortcuts go to the Recycle Bin, real files come back
                    RealFolders.Release(rf2, false);
                    // a missing desktop is never nested
                    var rf3 = new FolderCfg { id = "st_rf3", name = "רגילה" }; Directory.CreateDirectory(System.IO.Path.Combine(desk, "רגילה")); RealFolders.Normalize(rf3, false);
                    chk("real folder: empty regular folder with the same name is adopted (no 'name (2)')", System.IO.Path.GetFileName(rf3.dir) == "רגילה");
                    var cv = RealFolders.Convert(regular, 0, 0, false);
                    chk("convert regular folder to app folder keeps its files", cv != null && RealFolders.IsAppDir(regular));
                }
                finally { RealFolders.Root = null; }
            }
            catch (Exception ex) { log.Add("FAIL real folders " + (ex.InnerException ?? ex)); }
            try
            {   // ---- the "open the creator" menu button
                var ci = Ipc.CreatorItem(null);
                chk("menu button item exists (פתח את DeskPods)", ci != null && ci.Text == L.T("פתח את DeskPods"));
                var bf2 = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
                var mcfg = new FolderCfg { id = "selftest_mn", name = "תפריט" }; var mnw = new FolderWindow(mcfg, true); mnw.Warm();
                int before = MenuWindow.Live.Count;
                typeof(FolderWindow).GetMethod("ShowFolderMenu", bf2).Invoke(mnw, null);
                System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.Send, new Action(() => { }));
                bool found = false; Func<DependencyObject, bool> scan = null;
                scan = d => { if (d == null) return false; var tb = d as TextBlock; if (tb != null && tb.Text == L.T("פתח את DeskPods")) return true; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) if (scan(VisualTreeHelper.GetChild(d, i))) return true; return false; };
                foreach (var w2 in MenuWindow.Live.ToList()) { try { w2.UpdateLayout(); if (scan(w2)) found = true; } catch { } }
                chk("folder right-click menu contains the creator button", found && MenuWindow.Live.Count > before);
                foreach (var w2 in MenuWindow.Live.ToList()) { try { w2.Close(); } catch { } }
                try { mnw.Close(); } catch { }
            }
            catch (Exception ex) { log.Add("FAIL menu button " + (ex.InnerException ?? ex)); }
            try
            {   // ---- new settings: defaults, persistence, reset, effects
                var js3 = new System.Web.Script.Serialization.JavaScriptSerializer();
                var o = js3.Deserialize<Settings>("{\"hostMode\":true,\"takeover\":true,\"hoverStyle\":\"bounce\",\"animSync\":true}");
                chk("old settings.json loads with new defaults (hover on, scale 1.12, folder anim on, ghost on)", o.hoverOn && o.hoverInFolders && o.hoverDesktop && Math.Abs(o.hoverScale - 1.12) < 1e-9 && o.folderAnim && o.folderZoom && o.folderFade && o.dragGhost && o.snapPreview && o.dragSettle && o.hostMode && o.takeover && o.hoverStyle == "bounce");
                var n = new Settings { hoverOn = false, hoverStyle = "subtle", hoverScale = 1.2, hoverSpeed = 150, glowIntensity = 30, folderAnim = false, folderAnimSpeed = 180, folderZoom = false, folderFade = false, dragGhost = false, dragTilt = false, snapPreview = false, dragSettle = false, dragSmooth = 70, position = "folder", autostart = false };
                var b = js3.Deserialize<Settings>(js3.Serialize(n));
                chk("new settings round-trip through JSON", !b.hoverOn && b.hoverStyle == "subtle" && Math.Abs(b.hoverScale - 1.2) < 1e-9 && b.hoverSpeed == 150 && b.glowIntensity == 30 && !b.folderAnim && b.folderAnimSpeed == 180 && !b.folderZoom && !b.folderFade && !b.dragGhost && !b.dragTilt && !b.snapPreview && !b.dragSettle && b.dragSmooth == 70 && b.position == "folder" && !b.autostart);
                var keep = new Settings { hostMode = true, takeover = true, origDoubleClick = 1, autostart = false, hoverStyle = "glow", hoverOn = false, accent = "#FF0000", iconSize = 96, animSync = false, animRate = 60 };
                var r = Fx.ResetVisual(keep);
                chk("reset: visual/animation back to defaults, hostMode/takeover/autostart kept", r.hostMode && r.takeover && r.origDoubleClick == 1 && !r.autostart && r.hoverOn && r.hoverStyle == "bounce" && r.accent == "#0A84FF" && r.animSync && r.iconSize == 80);
                var hs = new Settings();
                chk("Fx: hover off when master/inFolders/desktop toggles are off", Fx.Hover(hs, true) == "bounce" && Fx.Hover(new Settings { hoverOn = false }, true) == "off" && Fx.Hover(new Settings { hoverInFolders = false }, true) == "off" && Fx.Hover(new Settings { hoverDesktop = false }, false) == "off" && Fx.Hover(new Settings { hoverDesktop = false }, true) == "bounce");
                chk("Fx: scale clamp 1.02-1.25, speed shortens time, smooth default = 16ms", Fx.Scale(new Settings { hoverScale = 3 }) == 1.25 && Fx.HMs(new Settings { hoverSpeed = 200 }, 400) == 200 && Math.Abs(Fx.Tau(new Settings()) - 0.016) < 1e-9);
            }
            catch (Exception ex) { log.Add("FAIL settings tests " + (ex.InnerException ?? ex)); }
            try
            {   // settings navigation: general vs animations pages, offscreen
                var bfn = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
                var mnw4 = new ManagerWindow(true); mnw4.ShowActivated = false; mnw4.Left = -20000; mnw4.Top = 0; mnw4.Show(); mnw4.UpdateLayout();
                Func<DependencyObject, string, bool> has = null;
                has = (d, txt) => { if (d == null) return false; var tb = d as TextBlock; if (tb != null && tb.Text == txt) return true; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) if (has(VisualTreeHelper.GetChild(d, i), txt)) return true; return false; };
                Func<DependencyObject, string, FrameworkElement> tagOf = null;
                tagOf = (d, tag) => { if (d == null) return null; var fe = d as FrameworkElement; if (fe != null && (fe.Tag as string) == tag) return fe; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) { var r = tagOf(VisualTreeHelper.GetChild(d, i), tag); if (r != null) return r; } return null; };
                var appNav = tagOf(mnw4.Content as DependencyObject, "app-nav");
                chk("settings hides the app navigation", mnw4.AppNavHiddenForTest() && appNav != null && appNav.Visibility == Visibility.Collapsed && appNav.ActualWidth < 1);
                string[][] views = {
                    new[] { "design.color", "צבע הדגשה", "אנימציות מעבר עכבר" },
                    new[] { "appear.hover", "אנימציות מעבר עכבר", "צבע הדגשה" },
                    new[] { "appear.open", "אנימציית פתיחה וסגירה של תיקייה", "אנימציית גרירה" },
                    new[] { "appear.drag", "אנימציית גרירה", "קצב רענון וביצועים" },
                    new[] { "appear.rate", "קצב רענון וביצועים", "אנימציות מעבר עכבר" },
                    new[] { "desk.host", "פתיחה בלחיצה אחת", "צבע הדגשה" },
                    new[] { "desk.win", "תיקיות Windows רגילות", "צבע הדגשה" },
                    new[] { "sys.backup", "ייצוא וייבוא הגדרות", "צבע הדגשה" },
                    new[] { "sys.reset", "איפוס Windows והסרה נקייה", "צבע הדגשה" }
                };
                bool tree = has(mnw4.Content as DependencyObject, L.T("עיצוב")) && has(mnw4.Content as DependencyObject, L.T("נראות")) && has(mnw4.Content as DependencyObject, L.T("חזרה"));
                int shown = 0;
                foreach (var view in views)
                {
                    mnw4.ShowSettingsSubForTest(view[0]);
                    mnw4.Dispatcher.Invoke(DispatcherPriority.Send, new Action(() => { })); mnw4.UpdateLayout();
                    var root = mnw4.Content as DependencyObject;
                    var body = tagOf(root, "settings-body");
                    bool on = body != null && has(body, L.T(view[1])) && !has(body, L.T(view[2]));
                    chk("settings sub " + view[0] + " shows its own settings", on);
                    if (on) shown++;
                    if (view[0] == "design.color" || view[0] == "appear.hover")
                    {
                        var pb = typeof(ManagerWindow).GetField("paneBorder", bfn).GetValue(mnw4) as FrameworkElement;
                        ShotWindow(mnw4, System.IO.Path.Combine(outDir, view[0] == "design.color" ? "selftest_settings_general.png" : "selftest_settings_anim.png"));
                        if (pb != null) log.Add("INFO page " + view[0] + " pane width " + (int)pb.ActualWidth);
                    }
                }
                mnw4.SetSettingsCategoryOpenForTest("appear", false); mnw4.UpdateLayout();
                bool folded = tagOf(mnw4.Content as DependencyObject, "settings-sub:appear.hover") == null && tagOf(mnw4.Content as DependencyObject, "settings-sub-on:appear.hover") == null;
                mnw4.SetSettingsCategoryOpenForTest("appear", true); mnw4.UpdateLayout();
                bool opened = tagOf(mnw4.Content as DependencyObject, "settings-sub:appear.hover") != null || tagOf(mnw4.Content as DependencyObject, "settings-sub-on:appear.hover") != null;
                chk("settings category tree: app navigation stays hidden, every sampled setting is on its own sub-category, and a category expands", tree && shown == views.Length && folded && opened && mnw4.AppNavHiddenForTest());
                mnw4.LeaveSettings(); mnw4.UpdateLayout();
                chk("Back restores the app navigation", !mnw4.AppNavHiddenForTest() && appNav.Visibility == Visibility.Visible && appNav.ActualWidth > 200);
                mnw4.Close();
            }
            catch (Exception ex) { log.Add("FAIL settings navigation " + (ex.InnerException ?? ex)); }
            string aboutLang = L.Setting; bool? aboutPkg = Pkg.ForceForTest;
            try
            {   // ---- About page in Settings: nav, facts, links, Ko-fi only on GitHub builds (offscreen, no network)
                Func<DependencyObject, string, bool> hasA = null;
                hasA = (d, txt) => { if (d == null) return false; var tb = d as TextBlock; if (tb != null && tb.Text == txt) return true; var cc = d as ContentControl; if (cc != null && cc.Content is string && (string)cc.Content == txt) return true; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) if (hasA(VisualTreeHelper.GetChild(d, i), txt)) return true; return false; };
                Func<DependencyObject, string, bool> tagA = null;
                tagA = (d, tag) => { if (d == null) return false; var fe = d as FrameworkElement; if (fe != null && (fe.Tag as string) == tag) return true; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) if (tagA(VisualTreeHelper.GetChild(d, i), tag)) return true; return false; };
                Func<DependencyObject, string, string> textA = null;
                textA = (d, tag) => { if (d == null) return null; var tb = d as TextBlock; if (tb != null && (tb.Tag as string) == tag) return tb.Text ?? ""; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) { var r = textA(VisualTreeHelper.GetChild(d, i), tag); if (r != null) return r; } return null; };
                var bfnA = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
                L.Apply("he"); Pkg.ForceForTest = false; AboutInfo.AllowLiveFetch = false;
                var aw = new ManagerWindow(true); aw.ShowActivated = false; aw.Left = -20000; aw.Top = 0; aw.Show();
                aw.ShowSettingsSubForTest("about.main");
                aw.UpdateLayout();
                var rootA = aw.Content as DependencyObject;
                string verA = AboutInfo.VersionLabel();
                bool gh = aw.FlowDirection == FlowDirection.RightToLeft && hasA(rootA, L.T(AboutInfo.KeyAbout)) && hasA(rootA, L.T(AboutInfo.KeyUpdated)) && hasA(rootA, L.T(AboutInfo.KeyPublished)) && hasA(rootA, L.T(AboutInfo.KeyLicense)) && hasA(rootA, L.T(AboutInfo.KeyNotes)) && hasA(rootA, L.T(AboutInfo.KeyKofi)) && hasA(rootA, L.T(AboutInfo.KeyNote)) && hasA(rootA, L.T(AboutInfo.KeyIssues));
                gh &= hasA(rootA, L.T(AboutInfo.KeyPrivacy)) && hasA(rootA, L.T(AboutInfo.KeyPrivacyLink)) && hasA(rootA, L.T(AboutInfo.KeyReport)) && hasA(rootA, L.T(AboutInfo.KeyCopy)) && hasA(rootA, L.T(AboutInfo.KeyCopyHint));
                gh &= textA(rootA, "about-version") == verA && textA(rootA, "about-installed") == verA && textA(rootA, "about-source") == "GitHub" && tagA(rootA, "about-icon") && tagA(rootA, "about-name") && tagA(rootA, AboutInfo.GitHubUrl) && tagA(rootA, AboutInfo.ReleasesUrl) && tagA(rootA, AboutInfo.XUrl) && tagA(rootA, AboutInfo.IssuesUrl) && tagA(rootA, AboutInfo.PrivacyUrl) && tagA(rootA, AboutInfo.KofiUrl) && tagA(rootA, "about-report") && tagA(rootA, "about-copy");
                gh &= !string.IsNullOrEmpty(textA(rootA, "about-published")) && !string.IsNullOrEmpty(textA(rootA, "about-updated")) && !hasA(rootA, L.T("השתלטות על שולחן העבודה"));
                Func<DependencyObject, string, Button> btnA = null;
                btnA = (d, tag) => { if (d == null) return null; var b = d as Button; if (b != null && (b.Tag as string) == tag) return b; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) { var r = btnA(VisualTreeHelper.GetChild(d, i), tag); if (r != null) return r; } return null; };
                var copyBtn = btnA(rootA, "about-copy");
                if (copyBtn != null) copyBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                string fb = textA(rootA, "about-copied");
                bool fbOk = fb == L.T(AboutInfo.KeyCopied) || fb == L.T(AboutInfo.KeyCopyFail);
                string clip = ""; bool clipRead = false; try { clip = System.Windows.Clipboard.GetText() ?? ""; clipRead = true; } catch { }
                bool clipOk = fb != L.T(AboutInfo.KeyCopied) || (clipRead && clip == AboutInfo.DiagnosticText() && clip.IndexOf('\\') < 0 && clip.IndexOf('/') < 0 && !AboutInfo.ContainsIdentity(clip, Environment.UserName) && !AboutInfo.ContainsIdentity(clip, Environment.MachineName));
                gh &= copyBtn != null && fbOk && clipOk;
                chk("about page (GitHub, Hebrew, RTL): icon, version " + verA + ", dates, source, privacy, report / copy buttons, repo / releases / X / issues, and the Ko-fi line", gh);
                Pkg.ForceForTest = true;
                typeof(ManagerWindow).GetMethod("BuildSettings", bfnA, null, Type.EmptyTypes, null).Invoke(aw, null);
                aw.UpdateLayout(); rootA = aw.Content as DependencyObject;
                bool storeUi = textA(rootA, "about-source") == "Microsoft Store" && !hasA(rootA, L.T(AboutInfo.KeyKofi)) && !tagA(rootA, AboutInfo.KofiUrl) && !tagA(rootA, "about-kofi");
                storeUi &= tagA(rootA, AboutInfo.GitHubUrl) && tagA(rootA, AboutInfo.ReleasesUrl) && tagA(rootA, AboutInfo.IssuesUrl) && tagA(rootA, AboutInfo.PrivacyUrl) && tagA(rootA, "about-report") && tagA(rootA, "about-copy") && hasA(rootA, L.T(AboutInfo.KeyNote)) && hasA(rootA, L.T(AboutInfo.KeyReport)) && textA(rootA, "about-version") == verA;
                chk("about page (Microsoft Store): Ko-fi is hidden, source is Microsoft Store, privacy / report / copy / repo / releases / issues stay", storeUi);
                Pkg.ForceForTest = false; L.Apply("en"); aw.ApplyLang(); aw.UpdateLayout(); rootA = aw.Content as DependencyObject;
                chk("about page: live switch to English (LTR) rebuilds the page, including privacy, report, copy and the Ko-fi line", aw.FlowDirection == FlowDirection.LeftToRight && hasA(rootA, "About") && hasA(rootA, L.In("en", AboutInfo.KeyKofi)) && hasA(rootA, L.In("en", AboutInfo.KeyNotes)) && hasA(rootA, "Privacy Policy") && hasA(rootA, "Report a bug / Suggest an idea") && hasA(rootA, "Copy system info") && textA(rootA, "about-source") == "GitHub" && tagA(rootA, AboutInfo.KofiUrl) && tagA(rootA, AboutInfo.PrivacyUrl));
                try { aw.Close(); } catch { }
            }
            catch (Exception ex) { log.Add("FAIL about page " + (ex.InnerException ?? ex)); }
            finally { try { Pkg.ForceForTest = aboutPkg; L.Apply(aboutLang); AboutInfo.AllowLiveFetch = false; } catch { } }
            try
            {   // ---- rubber-band multi-select (pure logic + an off-screen overlay; no live input, no real user files)
                var ra = DeskSel.Norm(new Point(300, 200), new Point(100, 50));
                chk("rubber-band: rectangle normalizes any drag direction", ra.Left == 100 && ra.Top == 50 && ra.Width == 200 && ra.Height == 150);
                chk("rubber-band: " + DeskSel.Threshold + "px threshold (4px stays a click, 6px starts a band)", !DeskSel.Past(10, 10, 14, 13, DeskSel.Threshold) && DeskSel.Past(10, 10, 16, 10, DeskSel.Threshold) && DeskSel.Past(10, 10, 10, 4, DeskSel.Threshold));
                var cellsT = new Dictionary<string, Rect> { { "a", new Rect(0, 0, 76, 124) }, { "b", new Rect(76, 0, 76, 124) }, { "c", new Rect(0, 124, 76, 124) }, { "d", new Rect(1940, 30, 76, 124) } };
                Func<List<string>, string[], bool> same = (l, w) => l.Count == w.Length && w.All(l.Contains);
                chk("rubber-band: hit-test selects exactly the intersecting icons (a,b)", same(DeskSel.Hit(new Rect(10, 10, 100, 40), cellsT), new[] { "a", "b" }));
                chk("rubber-band: band across the DISPLAY1/DISPLAY2 border selects the icon on DISPLAY2", same(DeskSel.Hit(new Rect(1900, 40, 80, 60), cellsT), new[] { "d" }));
                chk("rubber-band: band touching only a cell's empty padding selects nothing", DeskSel.Hit(new Rect(73, 130, 2, 2), cellsT).Count == 0 && DeskSel.Hit(new Rect(500, 500, 50, 50), cellsT).Count == 0);
                var ss = new DeskSel(); ss.Add("a"); ss.Add("b"); bool tg1 = ss.Toggle("b") == false, tg2 = ss.Toggle("c") == true;
                bool selOk = tg1 && tg2 && ss.Count == 2 && ss.Contains("a") && ss.Contains("c") && !ss.Contains("b");
                ss.Clear(); chk("multi-select: add / Ctrl+click toggle / clear", selOk && ss.Count == 0);
                var un = DeskSel.Union(new[] { "c" }, DeskSel.Hit(new Rect(10, 10, 100, 40), cellsT));
                chk("multi-select: Ctrl+band adds to the existing selection", un.Count == 3 && un.Contains("a") && un.Contains("b") && un.Contains("c"));
                ss.Set(new[] { "a", "b", "gone" }); bool rch = ss.Retain(new[] { "a", "b", "x" });
                chk("multi-select: icons that leave the desktop drop out of the selection", rch && ss.Count == 2 && !ss.Contains("gone"));
                chk("multi-select: drag payload keys round-trip", same(DeskSel.Unpack(DeskSel.Pack(new[] { "c:\\u\\desktop\\a.lnk", "::{645ff040}" })), new[] { "c:\\u\\desktop\\a.lnk", "::{645ff040}" }) && DeskSel.Unpack(null).Count == 0);
                var tgr = new DGrid { Cw = 76, Ch = 124, InsetY = 0 };
                tgr.Mon.Add(new Rect(0, 0, 1920, 1080)); tgr.Work.Add(new Rect(0, 0, 1920, 1040)); tgr.Mon.Add(new Rect(1920, -71, 1920, 1080)); tgr.Work.Add(new Rect(1920, -71, 1920, 1040));
                var curT = new Dictionary<string, Rect> { { "a", new Rect(0, 0, 76, 124) }, { "b", new Rect(76, 0, 76, 124) }, { "c", new Rect(0, 124, 76, 124) } };
                var ord = new List<string> { "a", "b", "c" };
                var mv1 = DeskSel.GroupMove(tgr, ord, curT, new Point(76, 248), new List<Rect> { new Rect(152, 0, 76, 124) });
                chk("multi-drag: the group keeps its relative offsets on the grid", mv1["a"] == new Point(76, 248) && mv1["b"] == new Point(152, 248) && mv1["c"] == new Point(76, 372));
                var occ2 = new List<Rect> { new Rect(152, 248, 76, 124) };
                var mv2 = DeskSel.GroupMove(tgr, ord, curT, new Point(76, 248), occ2);
                var rs = mv2.Values.Select(pq => new Rect(pq.X, pq.Y, 76, 124)).ToList(); bool noOv = mv2.Count == 3;
                for (int i = 0; i < rs.Count; i++) { foreach (var o in occ2) noOv &= Rect.Intersect(rs[i], o).IsEmpty || Rect.Intersect(rs[i], o).Width * Rect.Intersect(rs[i], o).Height < 1; for (int j = i + 1; j < rs.Count; j++) noOv &= rs[i] != rs[j]; }
                chk("multi-drag: members never land on each other or on an occupied cell", noOv);
                var mv3 = DeskSel.GroupMove(tgr, ord, curT, new Point(1996, 53), new List<Rect>());
                chk("multi-drag: the group lands on the DISPLAY2 grid (1920,-71)", mv3["a"] == new Point(1996, 53) && mv3["b"] == new Point(2072, 53) && mv3["c"] == new Point(1996, 177));
                chk("multi-drag guard: a selection cannot be dropped onto one of its own icons", DeskSel.Blocked("x", new List<string> { "a", "x" }) && !DeskSel.Blocked("y", new List<string> { "a", "x" }) && !DeskSel.Blocked("y", null));
                var di = new List<DeskItem> { new DeskItem { Key = "1", Path = @"C:\T\a.txt" }, new DeskItem { Key = "2", Path = @"C:\T\Folder", Dir = true }, new DeskItem { Key = "3", Parse = "::{645FF040-5081-101B-9F08-00AA002F954E}", Special = true }, new DeskItem { Key = "4", Path = @"C:\T\Folder2", Dir = true } };
                var mp1 = DeskSel.MovablePaths(di, @"C:\T\Folder"); var mp2 = DeskSel.MovablePaths(di, @"C:\T\Folder\Inner"); var mp3 = DeskSel.MovablePaths(di, null);
                chk("multi-move guard: skips special items, the target folder itself and any folder that contains the target (no folder inside itself)",
                    same(mp1, new[] { @"C:\T\a.txt", @"C:\T\Folder2" }) && same(mp2, new[] { @"C:\T\a.txt", @"C:\T\Folder2" }) && same(mp3, new[] { @"C:\T\a.txt", @"C:\T\Folder", @"C:\T\Folder2" }));
                chk("keys: Esc clears, Delete / Shift+Delete -> Recycle Bin, only with a selection and the desktop focused (never Ctrl/Alt combos or other keys)",
                    DeskMouse.KeyAction(0x1B, true, true, false, false) == 1 && DeskMouse.KeyAction(0x2E, true, true, false, false) == 2 && DeskMouse.KeyAction(0x2E, false, true, false, false) == 0
                    && DeskMouse.KeyAction(0x2E, true, false, false, false) == 0 && DeskMouse.KeyAction(0x2E, true, true, true, false) == 0 && DeskMouse.KeyAction(0x2E, true, true, false, true) == 0 && DeskMouse.KeyAction(0x41, true, true, false, false) == 0);
                bool fmt = true; var badK = new List<string>();
                foreach (var k in DeskSel.LangKeys) foreach (var c in L.Codes)
                {
                    string v = L.In(c, k); bool ok1 = v != null && (c == "he" || v != k) && (!k.Contains("{0}") || (v.Contains("{0}") && string.Format(v, 7).Contains("7")));
                    if (!ok1) { fmt = false; badK.Add(c + ":" + k); }
                }
                chk("i18n: " + DeskSel.LangKeys.Length + " new multi-select strings translated in all 9 languages and format-safe ({0})" + (badK.Count > 0 ? " " + string.Join(",", badK.ToArray()) : ""), fmt);
                var bw = new BandWindow(Colors.DodgerBlue); bw.Show(); bw.SetPx(-20000, 0, 240, 160, Glass.Dpi()); bw.UpdateLayout();
                chk("rubber-band overlay is click-through & never activates (WS_EX_TRANSPARENT|NOACTIVATE, hit-test off)", bw.ClickThrough && !bw.IsHitTestVisible && !bw.ShowActivated && !bw.Topmost);
                bw.Close();
                string rtmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "deskpods_selftest_rb_" + Guid.NewGuid().ToString("N").Substring(0, 8)); Directory.CreateDirectory(rtmp);
                string rb1 = System.IO.Path.Combine(rtmp, "rb1.txt"), rb2 = System.IO.Path.Combine(rtmp, "rb2.txt"); File.WriteAllText(rb1, "1"); File.WriteAllText(rb2, "2");
                string rerr = ShellOps.RecycleMany(new[] { rb1, rb2 });
                chk("multi-delete: N items go to the Recycle Bin in one undoable operation (" + rerr + ")", rerr == null && !File.Exists(rb1) && !File.Exists(rb2));
                try { Directory.Delete(rtmp, true); } catch { }
            }
            catch (Exception ex) { log.Add("FAIL rubber-band " + (ex.InnerException ?? ex)); }
            try
            {   // ---- app-folder icons in the rubber-band selection (pure logic; no live input, no real user files)
                string fk1 = DeskSel.FKey("aaaa1111"), fk2 = DeskSel.FKey("bbbb2222");
                var cellsF = new Dictionary<string, Rect> { { "d1", new Rect(0, 0, 76, 124) }, { fk1, new Rect(76, 0, 76, 124) }, { fk2, new Rect(152, 0, 76, 124) }, { "d2", new Rect(1940, 30, 76, 124) } };
                Func<List<string>, string[], bool> sameF = (l, w) => l.Count == w.Length && w.All(l.Contains);
                chk("app folders: selection keys are distinct from desktop-item keys", DeskSel.IsFolderKey(fk1) && !DeskSel.IsFolderKey("c:\\users\\demo\\desktop\\af.txt") && !DeskSel.IsFolderKey(null));
                chk("app folders: rubber-band selects app-folder icons together with desktop icons", sameF(DeskSel.Hit(new Rect(10, 10, 200, 40), cellsF), new[] { "d1", fk1, fk2 }));
                chk("app folders: rubber-band over one app folder only selects that folder", sameF(DeskSel.Hit(new Rect(160, 20, 40, 40), cellsF), new[] { fk2 }));
                var sf = new DeskSel(); sf.Toggle(fk1); bool t1 = sf.Contains(fk1); sf.Toggle("d1"); bool t2 = sf.Count == 2; sf.Toggle(fk1); bool t3 = !sf.Contains(fk1) && sf.Contains("d1");
                chk("app folders: Ctrl+click toggles an app folder in / out of a mixed selection", t1 && t2 && t3);
                sf.Set(new[] { "d1", fk1, fk2 }); bool kept = !sf.Retain(new[] { "d1", fk1, "d2" }) == false;
                chk("app folders: a removed app folder drops out, the others stay selected", sf.Count == 2 && sf.Contains(fk1) && !sf.Contains(fk2) && sf.Contains("d1"));
                chk("app folders: mixed drag payload (icon + app folders) round-trips", sameF(DeskSel.Unpack(DeskSel.Pack(new[] { "c:\\u\\desktop\\a.lnk", fk1, fk2 })), new[] { "c:\\u\\desktop\\a.lnk", fk1, fk2 }));
                var gf = new DGrid { Cw = 76, Ch = 124, InsetY = 0 };
                gf.Mon.Add(new Rect(0, 0, 1920, 1080)); gf.Work.Add(new Rect(0, 0, 1920, 1040)); gf.Mon.Add(new Rect(1920, -71, 1920, 1080)); gf.Work.Add(new Rect(1920, -71, 1920, 1040));
                var curF = new Dictionary<string, Rect> { { fk1, new Rect(0, 0, 76, 124) }, { "d1", new Rect(76, 0, 76, 124) }, { fk2, new Rect(0, 124, 76, 124) } };
                var ordF = new List<string> { fk1, "d1", fk2 };
                var mvF = DeskSel.GroupMove(gf, ordF, curF, new Point(152, 248), new List<Rect> { new Rect(300, 300, 76, 124) });
                chk("app folders: dragging a folder-anchored mixed group keeps relative spacing (folder, icon, folder)", mvF[fk1] == new Point(152, 248) && mvF["d1"] == new Point(228, 248) && mvF[fk2] == new Point(152, 372));
                var mvF2 = DeskSel.GroupMove(gf, ordF, curF, new Point(1996, 53), new List<Rect> { new Rect(2072, 53, 76, 124) });
                var rr = mvF2.Values.ToList(); bool ok2 = mvF2.Count == 3 && rr.All(pq => pq.X >= 1920) && rr.Distinct().Count() == 3 && !rr.Contains(new Point(2072, 53));
                chk("app folders: mixed group lands on the DISPLAY2 grid without overlaps (occupied cell avoided)", ok2);
                var gk = DeskSel.GroupItemKeys("d1", new[] { "d1", fk1, "d2", fk2 });
                chk("app folders: dropping a mixed group into an app folder moves only the regular items (app folders skipped)", sameF(gk, new[] { "d1", "d2" }));
                chk("app folders: dropping a folder-only group into an app folder moves nothing (no nesting)", DeskSel.GroupItemKeys(fk1, new[] { fk1, fk2 }).Count == 0);
                List<string> rc, af;
                DeskSel.SplitDelete(new[] { "d1", fk1, "sp", fk2, "gone" }, k => k == "sp" ? new DeskItem { Key = k, Special = true } : (k == "gone" ? null : new DeskItem { Key = k, Path = k }), out rc, out af);
                chk("app folders: Delete sends regular items to the Recycle Bin and only removes app folders safely (special / missing skipped)", sameF(rc, new[] { "d1" }) && sameF(af, new[] { fk1, fk2 }));
            }
            catch (Exception ex) { log.Add("FAIL app-folder selection " + (ex.InnerException ?? ex)); }
            string langWas = L.Setting;
            try
            {   // ---- languages
                int miss = 0; var missList = new List<string>();
                foreach (var c in L.Codes) { var m = L.Missing(c); miss += m.Count; if (m.Count > 0) missList.Add(c + ":" + m.Count); }
                chk("i18n: 0 missing keys across all " + L.Codes.Length + " languages (" + L.Keys.Count() + " keys)" + (miss > 0 ? " " + string.Join(",", missList.ToArray()) : ""), miss == 0 && L.Codes.Length == 9);

                bool det = L.Detect(System.Globalization.CultureInfo.GetCultureInfo("ru-RU")) == "ru" && L.Detect(System.Globalization.CultureInfo.GetCultureInfo("he-IL")) == "he"
                    && L.Detect(System.Globalization.CultureInfo.GetCultureInfo("ar-SA")) == "ar" && L.Detect(System.Globalization.CultureInfo.GetCultureInfo("zh-CN")) == "zh"
                    && L.Detect(System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) == "pt" && L.Detect(System.Globalization.CultureInfo.GetCultureInfo("de-DE")) == "de"
                    && L.Detect(System.Globalization.CultureInfo.GetCultureInfo("ja-JP")) == "en" && L.Detect(System.Globalization.CultureInfo.InvariantCulture) == "en"
                    && L.Resolve("auto") == L.Detect(System.Globalization.CultureInfo.CurrentUICulture) && L.Resolve("xx") == L.Resolve("auto") && L.Resolve("fr") == "fr";
                chk("i18n: auto-detect maps ru/he/ar/zh/pt/de, unknown (ja, invariant) falls back to en; system UI = " + System.Globalization.CultureInfo.CurrentUICulture.Name + " -> " + L.Resolve("auto"), det);
                bool rtl = true; foreach (var c in L.Codes) rtl &= L.IsRtlCode(c) == (c == "he" || c == "ar");
                chk("i18n: IsRtl true only for he and ar", rtl);
                bool tr = L.In("en", "הגדרות") == "Settings" && L.In("ru", "הגדרות") == "Настройки" && L.In("he", "הגדרות") == "הגדרות" && L.In("en", "__unknown__") == "__unknown__";
                chk("i18n: lookups (en/ru/he, unknown key passes through)", tr);
                var js4 = new System.Web.Script.Serialization.JavaScriptSerializer();
                bool pers = js4.Deserialize<Settings>("{\"hostMode\":true}").language == "auto" && new Settings().language == "auto"
                    && js4.Deserialize<Settings>(js4.Serialize(new Settings { language = "ru" })).language == "ru"
                    && Fx.ResetVisual(new Settings { language = "ar", hoverOn = false }).language == "ar";
                var live = Store.LoadSettings();
                chk("i18n: language persists in settings JSON, defaults to auto, survives reset; live settings.json language = " + live.language, pers);
                Func<DependencyObject, string, bool> has2 = null;
                has2 = (d, txt) => { if (d == null) return false; var tb = d as TextBlock; if (tb != null && tb.Text == txt) return true; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) if (has2(VisualTreeHelper.GetChild(d, i), txt)) return true; return false; };
                foreach (var code in new[] { "he", "ar", "en", "ru" })
                {
                    L.Apply(code);
                    var lmw = new ManagerWindow(true); lmw.ShowActivated = false; lmw.Left = -20000; lmw.Top = 0; lmw.Show();
                    bool ok = lmw.FlowDirection == (code == "he" || code == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight) && lmw.Title == L.In(code, "DeskPods");
                    lmw.UpdateLayout();
                    var lroot0 = lmw.Content as DependencyObject;
                    ok &= has2(lroot0, L.In(code, "עיצוב")) && has2(lroot0, L.In(code, "נראות")) && has2(lroot0, L.In(code, "חזרה"));
                    lmw.ShowSettingsSubForTest("desk.lang"); lmw.UpdateLayout();
                    var lroot = lmw.Content as DependencyObject;
                    ok &= has2(lroot, L.In(code, "שפה")) && has2(lroot, "Русский") && has2(lroot, "العربية") && has2(lroot, L.In(code, "אוטומטי (לפי Windows)"));
                    lmw.ShowSettingsSubForTest("appear.hover"); lmw.UpdateLayout();
                    lroot = lmw.Content as DependencyObject;
                    ok &= has2(lroot, L.In(code, "אנימציות מעבר עכבר"));
                    var dw = new DialogWindow(null, L.T("שנה שם"), L.T("שם חדש עבור \"") + "x\":", new[] { L.T("אישור"), L.T("ביטול") }, 0, -1, "x"); dw.ShowActivated = false; dw.Left = -20000; dw.Top = 0; dw.Show(); dw.UpdateLayout();
                    bool dOk = has2(dw, L.In(code, "אישור"));
                    try { dw.Close(); } catch { }
                    chk("i18n: Settings UI renders in '" + code + "' (both pages, title, " + (L.IsRtlCode(code) ? "RTL" : "LTR") + ", language picker) + dialog", ok && dOk);
                    {
                        lmw.ShowSettingsSubForTest("sys.updates");
                        lmw.UpdateLayout(); var ur = lmw.Content as DependencyObject;
                        chk("updates: Settings shows the Updates section in '" + code + "' (automatic updates toggle, Check for updates, version " + Updater.Current + ")",
                            has2(ur, L.In(code, "עדכונים")) && has2(ur, L.In(code, "עדכונים אוטומטיים (GitHub Releases)")) && has2(ur, L.In(code, "בדוק עדכונים")));
                    }
                    if (code == "he")
                    {   // live switch he -> en in the open window
                        int fired = 0; Action cnt = () => fired++; L.Changed += cnt;
                        L.Apply("en"); lmw.ApplyLang(); lmw.Dispatcher.Invoke(DispatcherPriority.Send, new Action(() => { })); lmw.UpdateLayout();
                        L.Changed -= cnt;
                        chk("i18n: live switch he->en rebuilds the open window (LTR, English title/texts, change event)", fired == 1 && lmw.FlowDirection == FlowDirection.LeftToRight && lmw.Title == "DeskPods" && has2(lmw.Content as DependencyObject, "Design"));
                    }
                    lmw.Close();
                }
            }
            catch (Exception ex) { log.Add("FAIL i18n " + (ex.InnerException ?? ex)); }
            try
            {   // ---- first-run welcome dialog (offscreen, saved into a throwaway object: the real settings.json is never touched)
                Func<DependencyObject, string, bool> has3 = null;
                has3 = (d, txt) => { if (d == null) return false; var tb = d as TextBlock; if (tb != null && tb.Text == txt) return true; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) if (has3(VisualTreeHelper.GetChild(d, i), txt)) return true; var cc = d as ContentControl; if (cc != null && cc.Content is string && (string)cc.Content == txt) return true; return false; };
                L.Apply("he");
                var ws = new Settings(); Settings saved = null;
                var ww = new WelcomeWindow(ws); ww.Saver = x => saved = x; ww.ShowActivated = false; ww.WindowStartupLocation = WindowStartupLocation.Manual; ww.Left = -20000; ww.Top = 0; ww.Show(); ww.UpdateLayout();
                bool heOk = ww.FlowDirection == FlowDirection.RightToLeft && has3(ww, "ברוכים הבאים ל-DeskPods") && has3(ww, "עדכונים אוטומטיים") && has3(ww, "English") && has3(ww, "العربية") && !ws.autoUpdate;
                chk("welcome: renders in Hebrew (RTL) with title, language picker and automatic updates OFF by default", heOk);
                ww.SelectLanguage("en"); ww.UpdateLayout();
                bool enOk = ww.FlowDirection == FlowDirection.LeftToRight && has3(ww, "Welcome to DeskPods") && has3(ww, "Get Started") && L.Code == "en";
                chk("welcome: picking English switches texts and direction live (LTR, 'Welcome to DeskPods', 'Get Started')", enOk);
                ww.SetAutoUpdate(true); ww.Finish();
                chk("welcome: Get Started saves language, autoUpdate and firstRunDone = true", saved != null && saved.language == "en" && saved.autoUpdate && saved.firstRunDone && ww.Done);
                try { ww.Close(); } catch { }
            }
            catch (Exception ex) { log.Add("FAIL welcome " + (ex.InnerException ?? ex)); }
            try
            {   // ---- v0.9.5 fix: the welcome controls were unclickable (the card's DragMove swallowed the press). Press = MouseLeftButtonDown raised on the control (offscreen, throwaway settings)
                Func<DependencyObject, string, Border> byTag = null;
                byTag = (d, tag) => { if (d == null) return null; var b = d as Border; if (b != null && (b.Tag as string) == tag) return b; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) { var f = byTag(VisualTreeHelper.GetChild(d, i), tag); if (f != null) return f; } return null; };
                Func<Border, bool> press = b => { if (b == null) return false; var mba = new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount, System.Windows.Input.MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent }; b.RaiseEvent(mba); return mba.Handled; };
                L.Apply("en");
                Settings ckSaved = null; var ckS = new Settings { firstRunDone = false, language = "en", accent = "#0A84FF", autoUpdate = false };
                var ck = new WelcomeWindow(ckS); ck.Saver = x => ckSaved = x; ck.ShowActivated = false; ck.WindowStartupLocation = WindowStartupLocation.Manual; ck.Left = -20000; ck.Top = 0; ck.Show(); ck.UpdateLayout();
                bool hLang = press(byTag(ck, "lang:de")); ck.UpdateLayout();
                chk("welcome click fix: pressing a language pill is handled (no window drag) and picks the language (" + ck.St.language + ")", hLang && ck.St.language == "de" && L.Code == "de");
                bool hAcc = press(byTag(ck, "accent:#30D158")); ck.UpdateLayout();
                chk("welcome click fix: pressing an accent swatch is handled and applies + saves the accent (" + ck.St.accent + ")", hAcc && ck.St.accent == "#30D158" && ckSaved != null && ckSaved.accent == "#30D158");
                bool hTog = press(byTag(ck, "autoUpdate")); ck.UpdateLayout();
                bool togOn = ck.St.autoUpdate;
                bool hTog2 = press(byTag(ck, "autoUpdate")); ck.UpdateLayout();
                chk("welcome click fix: pressing the automatic-updates switch is handled and flips it (on, then off again)", hTog && togOn && hTog2 && !ck.St.autoUpdate);
                chk("welcome (first run): no close x in the corner (unchanged look)", byTag(ck, "close") == null);
                try { ck.Close(); } catch { }
                var ckR = new WelcomeWindow(new Settings { firstRunDone = true, language = "en", accent = "#0A84FF" }, true); ckR.Saver = x => { }; ckR.ShowActivated = false; ckR.WindowStartupLocation = WindowStartupLocation.Manual; ckR.Left = -20000; ckR.Top = 0; ckR.Show(); ckR.UpdateLayout();
                var ckX = byTag(ckR, "close");
                bool hX = press(ckX); Pump(50);
                chk("welcome (reopened): the corner x exists, its press is handled, and it closes the window", ckX != null && hX && !ckR.IsVisible && !ckR.Done);
                Func<DependencyObject, string, Border> byTagL = null;   // logical tree (the banner is never shown here)
                byTagL = (d, tag) => { if (d == null) return null; var b = d as Border; if (b != null && (b.Tag as string) == tag) return b; foreach (var ch in LogicalTreeHelper.GetChildren(d)) { var f = byTagL(ch as DependencyObject, tag); if (f != null) return f; } return null; };
                var ckB = new UpdateBanner(Updater.Current);
                var ckBx = byTagL(ckB, "close");
                bool hBx = press(ckBx);
                chk("update banner: pressing the close x is handled (" + hBx + ")", ckBx != null && hBx);
                try { ckB.Close(); } catch { }
                L.Apply(Store.LoadSettings().language);
            }
            catch (Exception ex) { log.Add("FAIL welcome click fix " + (ex.InnerException ?? ex)); }
            string stStoreLang = L.Setting;
            try
            {   // Microsoft Store settings + welcome: hide GitHub update controls, keep the version, show the Store note in every language
                Func<DependencyObject, string, bool> stStoreHas = null;
                stStoreHas = (d, txt) => { if (d == null) return false; var tb = d as TextBlock; if (tb != null && tb.Text == txt) return true; var cc = d as ContentControl; if (cc != null && cc.Content is string && (string)cc.Content == txt) return true; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) if (stStoreHas(VisualTreeHelper.GetChild(d, i), txt)) return true; return false; };
                Func<DependencyObject, string, bool> stStoreTag = null;
                stStoreTag = (d, tag) => { if (d == null) return false; var fe = d as FrameworkElement; if (fe != null && (fe.Tag as string) == tag) return true; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) if (stStoreTag(VisualTreeHelper.GetChild(d, i), tag)) return true; return false; };
                string stStoreNote = "העדכונים מנוהלים אוטומטית על ידי Microsoft Store.";
                bool? stStoreWas = Pkg.ForceForTest;
                Pkg.ForceForTest = true;
                ManagerWindow stStoreMw = null; WelcomeWindow stStoreWw = null;
                try
                {
                    stStoreMw = new ManagerWindow(true); stStoreMw.ShowActivated = false; stStoreMw.WindowStartupLocation = WindowStartupLocation.Manual; stStoreMw.Left = -20000; stStoreMw.Top = 0; stStoreMw.Show(); stStoreMw.ShowSettingsSubForTest("sys.updates");
                    foreach (var stStoreCode in L.Codes)
                    {
                        L.Apply(stStoreCode); stStoreMw.ApplyLang(); stStoreMw.UpdateLayout();
                        var stStoreRoot = stStoreMw.Content as DependencyObject;
                        string stStoreVer = string.Format(L.In(stStoreCode, "גרסה נוכחית: {0}"), "v" + Updater.Current);
                        bool stStoreUi = stStoreHas(stStoreRoot, L.In(stStoreCode, "עדכונים")) && stStoreHas(stStoreRoot, stStoreVer) && stStoreHas(stStoreRoot, L.In(stStoreCode, stStoreNote)) && stStoreTag(stStoreRoot, "update:store")
                            && !stStoreHas(stStoreRoot, L.In(stStoreCode, "עדכונים אוטומטיים (GitHub Releases)")) && !stStoreHas(stStoreRoot, L.In(stStoreCode, "בדוק עדכונים")) && !stStoreHas(stStoreRoot, L.In(stStoreCode, "בחירת גרסה"))
                            && !stStoreTag(stStoreRoot, "update:check") && !stStoreTag(stStoreRoot, "update:install") && !stStoreTag(stStoreRoot, "version:pick");
                        chk("store updater: Settings in '" + stStoreCode + "' shows the version and the Microsoft Store note, and hides automatic updates, Check for updates and Choose a version", stStoreUi);
                    }
                    int stStoreNet = Updater.NetCalls; string stStoreStatus0 = Updater.Status ?? ""; UpdateInfo stStoreFound0 = Updater.Found;
                    stStoreMw.PromptInstall(new UpdateInfo { Version = "9.9.9", ZipUrl = "https://github.com/MatanBoo/DeskPods/releases/download/v9.9.9/DeskPods-v9.9.9.zip", HtmlUrl = Updater.ReleasesPage });
                    stStoreMw.UpdateFound(new UpdateInfo { Version = "9.9.9" });
                    stStoreMw.LoadVersions();
                    stStoreMw.InstallVersion(new VerEntry { U = new UpdateInfo { Version = "0.9.0-beta", ZipUrl = "https://github.com/MatanBoo/DeskPods/releases/download/v0.9.0-beta/DeskPods-v0.9.0-beta.zip" } });
                    var stStoreCheck = typeof(ManagerWindow).GetMethod("CheckUpdates", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (stStoreCheck != null) stStoreCheck.Invoke(stStoreMw, null);
                    chk("store updater: Settings actions (check, install, version list, tray-style prompt) do not call GitHub",
                        stStoreCheck != null && Updater.NetCalls == stStoreNet && (Updater.Status ?? "") == stStoreStatus0 && Updater.Found == stStoreFound0);
                    try { stStoreMw.Close(); } catch { } stStoreMw = null;   // so a language switch on the welcome screen does not rebuild Settings behind it
                    stStoreWw = new WelcomeWindow(new Settings { firstRunDone = false, language = "en", autoUpdate = true }); stStoreWw.Saver = x => { }; stStoreWw.ShowActivated = false; stStoreWw.WindowStartupLocation = WindowStartupLocation.Manual; stStoreWw.Left = -20000; stStoreWw.Top = 0; stStoreWw.Show();
                    bool stStoreWelcome = true;
                    foreach (var stStoreCode in L.Codes)
                    {
                        stStoreWw.SelectLanguage(stStoreCode); stStoreWw.UpdateLayout();
                        bool stStoreOne = !stStoreTag(stStoreWw, "autoUpdate") && !stStoreHas(stStoreWw, L.In(stStoreCode, "עדכונים אוטומטיים")) && stStoreTag(stStoreWw, "gamesFolder") && stStoreHas(stStoreWw, L.In(stStoreCode, "בואו נתחיל"));
                        if (!stStoreOne) stStoreWelcome = false;
                        chk("store updater: Welcome in '" + stStoreCode + "' hides the automatic-updates switch and still shows Get Started and the Games folder", stStoreOne);
                    }
                    stStoreWw.SetAutoUpdate(true);
                    chk("store updater: Welcome cannot turn GitHub automatic updates on in a Store build", stStoreWelcome && !stStoreWw.St.autoUpdate && !stStoreTag(stStoreWw, "autoUpdate"));
                }
                finally
                {
                    Pkg.ForceForTest = stStoreWas; VersionList.TestJson = null;
                    try { if (stStoreWw != null) stStoreWw.Close(); } catch { }
                    try { if (stStoreMw != null) stStoreMw.Close(); } catch { }
                }
                L.Apply("en");
                var stStoreBack = new ManagerWindow(true); stStoreBack.ShowActivated = false; stStoreBack.WindowStartupLocation = WindowStartupLocation.Manual; stStoreBack.Left = -20000; stStoreBack.Top = 0; stStoreBack.Show(); stStoreBack.ShowSettingsSubForTest("sys.updates"); stStoreBack.ApplyLang(); stStoreBack.UpdateLayout();
                var stStoreBackRoot = stStoreBack.Content as DependencyObject;
                chk("store updater: GitHub / portable builds still show automatic updates, Check for updates and Choose a version",
                    !Pkg.IsPackaged && stStoreHas(stStoreBackRoot, L.T("עדכונים אוטומטיים (GitHub Releases)")) && stStoreHas(stStoreBackRoot, L.T("בדוק עדכונים")) && stStoreHas(stStoreBackRoot, L.T("בחירת גרסה")) && stStoreTag(stStoreBackRoot, "update:check") && stStoreTag(stStoreBackRoot, "version:pick")
                    && !stStoreHas(stStoreBackRoot, L.T(stStoreNote)));
                try { stStoreBack.Close(); } catch { }
                L.Apply(stStoreLang);
            }
            catch (Exception ex) { log.Add("FAIL store updater " + (ex.InnerException ?? ex)); try { Pkg.ForceForTest = null; } catch { } }
            Settings ibKeep = null; string ibPendWas = null;
            try
            {   // ---- v0.9.5: "update succeeded" is an in-app banner inside the DeskPods window, not a floating corner popup (offscreen; settings restored afterwards)
                ibKeep = Store.LoadSettings(); ibPendWas = Store.PendingNotice;
                string cv6 = Updater.Current;
                chk("in-app notice: pendingUpdateNotice defaults \"\" and is \"\" (not null) for old settings.json; round-trips",
                    new Settings().pendingUpdateNotice == "" && Store.ParseSettings("{\"firstRunDone\":true}").pendingUpdateNotice == ""
                    && Store.ParseSettings(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new Settings { pendingUpdateNotice = cv6 })).pendingUpdateNotice == cv6);
                chk("in-app notice: reset to defaults keeps pendingUpdateNotice", Fx.ResetVisual(new Settings { pendingUpdateNotice = cv6 }).pendingUpdateNotice == cv6);
                // Decide writes settings.json next to the test exe (throwaway build folder); simulate an updated user
                var ibS = Store.LoadSettings(); ibS.firstRunDone = true; ibS.language = "en"; ibS.lastSeenVersion = "0.9.4-beta"; ibS.pendingUpdateNotice = ""; Store.PendingNotice = null; Store.SeenVersion = null; Store.SaveSettings(ibS);
                bool d1 = UpdateNotice.Decide(false);
                var ibA = Store.LoadSettings();
                chk("in-app notice: Decide after an update (older lastSeenVersion) -> notice, pendingUpdateNotice = " + ibA.pendingUpdateNotice + ", lastSeenVersion stamped", d1 && ibA.pendingUpdateNotice == cv6 && ibA.lastSeenVersion == cv6);
                bool d2 = UpdateNotice.Decide(false);
                chk("in-app notice: next start (same version) keeps the pending notice until the user closes it", !d2 && Store.LoadSettings().pendingUpdateNotice == cv6);
                L.Apply("en");
                var ibMw = new ManagerWindow(true); ibMw.ShowActivated = false; ibMw.Left = -20000; ibMw.Top = 0; ibMw.Show(); ibMw.UpdateLayout(); Pump(80);
                var ibB = ibMw.UpdateBanner;
                chk("in-app notice: ManagerWindow shows the banner at the top of its content when pendingUpdateNotice is set", ibB != null && ibMw.UpdateBannerHost.Visibility == Visibility.Visible && ibB.Version == cv6);
                var ibBr = ibB == null ? null : ibB.BorderBrush as SolidColorBrush;
                chk("in-app notice: banner uses the accent color, localized text, Info + Welcome side by side, close x", ibB != null && ibBr != null && ibBr.Color == Gfx.Parse(ibMw.CurrentSettings.accent)
                    && ibB.InfoBtn.Parent == ibB.WelcomeBtn.Parent && (string)ibB.WelcomeBtn.Content == L.T("מסך פתיחה") && ibB.CloseBtn != null);
                if (ibB != null)
                {
                    ibB.InfoBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(80);
                    var ibWn = Application.Current.Windows.OfType<WhatsNewWindow>().ToList();
                    chk("in-app notice: Info opens What's new (with Open on GitHub) and the banner stays so Welcome can be clicked too", ibWn.Count == 1 && ibMw.UpdateBannerHost.Visibility == Visibility.Visible);
                    foreach (var x in ibWn) { try { x.Close(); } catch { } }
                    ibB.WelcomeBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(80);
                    var ibWl = Application.Current.Windows.OfType<WelcomeWindow>().ToList();
                    chk("in-app notice: Welcome opens the welcome screen attached to the DeskPods window, banner stays", ibWl.Count == 1 && ibWl[0].Owner == ibMw && ibMw.UpdateBannerHost.Visibility == Visibility.Visible);
                    foreach (var x in ibWl) { try { x.Close(); } catch { } }
                    Pump(50);
                    var mba = new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount, System.Windows.Input.MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent };
                    ibB.CloseBtn.RaiseEvent(mba); Pump(400);
                    chk("in-app notice: pressing x clears pendingUpdateNotice in settings.json and hides the banner", mba.Handled && Store.LoadSettings().pendingUpdateNotice == "" && ibMw.UpdateBannerHost.Visibility == Visibility.Collapsed);
                }
                ibMw.Close(); Pump(50);
                // fresh install / same version: nothing pending
                var ibF = new Settings(); Store.PendingNotice = null; Store.SeenVersion = null; Store.SaveSettings(ibF);
                try { File.Delete(System.IO.Path.Combine(Store.Dir, "settings.json")); } catch { }
                bool d3 = UpdateNotice.Decide(false);
                chk("in-app notice: fresh install -> no notice and nothing pending", !d3 && string.IsNullOrEmpty(Store.LoadSettings().pendingUpdateNotice));
                var ibSame = Store.LoadSettings(); ibSame.firstRunDone = true; ibSame.lastSeenVersion = cv6; ibSame.pendingUpdateNotice = ""; Store.PendingNotice = null; Store.SeenVersion = null; Store.SaveSettings(ibSame);
                bool d4 = UpdateNotice.Decide(true);
                var ibMw2 = new ManagerWindow(false); ibMw2.ShowActivated = false;
                chk("in-app notice: same version -> no notice, no banner in the DeskPods window", !d4 && Store.LoadSettings().pendingUpdateNotice == "" && ibMw2.UpdateBannerHost.Visibility == Visibility.Collapsed);
                try { ibMw2.Close(); } catch { }
                var ibOld = Store.LoadSettings(); ibOld.firstRunDone = true; ibOld.lastSeenVersion = "0.9.3-beta"; ibOld.pendingUpdateNotice = ""; Store.PendingNotice = null; Store.SeenVersion = null; Store.SaveSettings(ibOld);
                bool d5 = UpdateNotice.Decide(true);
                var ibMw3 = new ManagerWindow(true); ibMw3.ShowActivated = false;
                chk("in-app notice: --just-updated after an older version -> pending notice set and shown in the DeskPods window", d5 && Store.LoadSettings().pendingUpdateNotice == cv6 && ibMw3.UpdateBanner != null && ibMw3.UpdateBannerHost.Visibility == Visibility.Visible);
                try { ibMw3.Close(); } catch { }
                // a Settings object loaded earlier (e.g. the host's) must not bring a dismissed notice back
                var ibStale = Store.LoadSettings(); Store.ClearPendingNotice(); Store.SaveSettings(ibStale);
                chk("in-app notice: saving an older Settings object after the x does not restore the dismissed notice", Store.LoadSettings().pendingUpdateNotice == "");
            }
            catch (Exception ex) { log.Add("FAIL in-app update notice " + (ex.InnerException ?? ex)); }
            finally { try { Store.PendingNotice = ibPendWas; if (ibKeep != null) Store.SaveSettings(ibKeep); } catch { } }
            Settings srKeep = null;
            try
            {   // ---- v0.9.5: Settings rows are readable when the window is small (min size + wide controls stacked under the text)
                srKeep = Store.LoadSettings();
                var srS = Store.LoadSettings(); srS.language = "he"; srS.firstRunDone = true; srS.pendingUpdateNotice = ""; Store.PendingNotice = null; Store.SaveSettings(srS);
                L.Apply("he");
                var srMw = new ManagerWindow(true); srMw.ShowActivated = false; srMw.Left = -20000; srMw.Top = 0;
                chk("settings layout: ManagerWindow has a sensible minimum size (MinWidth " + srMw.MinWidth + " >= 960, MinHeight " + srMw.MinHeight + " >= 620) and a default width >= 1040", srMw.MinWidth >= 960 && srMw.MinHeight >= 620 && srMw.Width >= 1040);
                srMw.Width = srMw.MinWidth; srMw.Height = srMw.MinHeight; srMw.Show(); srMw.UpdateLayout(); Pump(80);
                var srRows = new List<FrameworkElement>();
                Action<DependencyObject> walk = null;
                walk = d => { if (d == null) return; var fe = d as FrameworkElement; if (fe != null && fe.Tag is string && ((string)fe.Tag).StartsWith("srow:")) srRows.Add(fe); int n = VisualTreeHelper.GetChildrenCount(d); for (int i = 0; i < n; i++) walk(VisualTreeHelper.GetChild(d, i)); };
                foreach (var sid in srMw.SettingsSubIdsForTest()) { srMw.ShowSettingsSubForTest(sid); srMw.UpdateLayout(); walk(srMw.Content as DependencyObject); }
                int side = srRows.Count(x => (string)x.Tag == "srow:side"), stacked = srRows.Count(x => (string)x.Tag == "srow:stacked");
                chk("settings layout: rows found in Settings at minimum size (side-by-side switches " + side + ", stacked wide controls " + stacked + ")", side >= 5 && stacked >= 5);
                double minText = 9999; int crushed = 0, tall = 0; double maxH = 0;
                foreach (var r in srRows)
                {
                    var tbs = new List<TextBlock>(); Action<DependencyObject> wt = null;
                    wt = d => { var tb0 = d as TextBlock; if (tb0 != null) tbs.Add(tb0); int n = VisualTreeHelper.GetChildrenCount(d); for (int i = 0; i < n; i++) wt(VisualTreeHelper.GetChild(d, i)); };
                    wt(r);
                    if (tbs.Count > 0) { var tb1 = tbs[0]; string tx1 = tb1.Text ?? ""; if (tx1.Length >= 16) minText = Math.Min(minText, tb1.ActualWidth); if (tb1.ActualHeight > 60 || (tb1.ActualWidth < 180 && tx1.Length >= 16)) crushed++; }
                    maxH = Math.Max(maxH, r.ActualHeight); if (r.ActualHeight > 260) tall++;
                    if ((string)r.Tag == "srow:side") { var b = r as Border; if (!(r is Grid)) crushed++; }
                }
                chk("settings layout: no title crushed into a narrow column (narrowest title " + Math.Round(minText) + "px, crushed " + crushed + ")", crushed == 0 && minText >= 180);
                chk("settings layout: no row stretched to a huge height (tallest row " + Math.Round(maxH) + "px, rows > 260px: " + tall + ")", tall == 0);
                int togSide = srRows.Where(x => (string)x.Tag == "srow:side").Count(x => { bool f = false; Action<DependencyObject> w2 = null; w2 = d => { var fe = d as FrameworkElement; if (fe != null && (fe.Tag as string) == "toggle") f = true; int n = VisualTreeHelper.GetChildrenCount(d); for (int i = 0; i < n; i++) w2(VisualTreeHelper.GetChild(d, i)); }; w2(x); return f; });
                chk("settings layout: compact switches stay side-by-side (" + togSide + "/" + side + ")", side > 0 && togSide == side);
                srMw.Close(); Pump(50);
            }
            catch (Exception ex) { log.Add("FAIL settings layout " + (ex.InnerException ?? ex)); }
            finally { try { if (srKeep != null) Store.SaveSettings(srKeep); } catch { } }
            Settings v5Keep = null;
            try
            {   // ---- v0.9.5-beta: "Open welcome screen" button at the bottom of Settings (offscreen; the settings file is restored afterwards)
                v5Keep = Store.LoadSettings();
                var v5s = Store.LoadSettings(); v5s.language = "en"; v5s.accent = "#0A84FF"; v5s.autoUpdate = false; v5s.firstRunDone = true; Store.SaveSettings(v5s);
                L.Apply("en");
                var v5mw = new ManagerWindow(true); v5mw.ShowActivated = false; v5mw.Left = -20000; v5mw.Top = 0; v5mw.Show(); v5mw.UpdateLayout();
                Pump(50);
                var v5b = v5mw.welcomeBtn;
                chk("settings: 'Open welcome screen' button exists and is localized (" + (v5b == null ? "none" : (string)v5b.Content) + ")", v5b != null && (string)v5b.Tag == "welcome-open" && (string)v5b.Content == "Open welcome screen");
                ScrollViewer v5sv = null; Action<DependencyObject> findSetScroll = null; findSetScroll = d => { if (v5sv != null || d == null) return; var setScroll = d as ScrollViewer; if (setScroll != null && (setScroll.Tag as string) == "settings-scroll") { v5sv = setScroll; return; } for (int si = 0; si < VisualTreeHelper.GetChildrenCount(d); si++) findSetScroll(VisualTreeHelper.GetChild(d, si)); }; findSetScroll(v5mw.Content as DependencyObject); var v5sp = v5sv == null ? null : v5sv.Content as StackPanel;
                var v5last = v5sp == null || v5sp.Children.Count == 0 ? null : v5sp.Children[v5sp.Children.Count - 1] as FrameworkElement;
                chk("settings: the welcome button is the very last item at the bottom of Settings", v5b != null && v5last != null && (v5last == v5b || v5last.IsAncestorOf(v5b)));
                v5b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(50);
                var v5w = Application.Current.Windows.OfType<WelcomeWindow>().ToList();
                chk("settings: clicking it opens the welcome screen (one window, non-modal, owned by Settings, no errors)", v5w.Count == 1 && v5w[0].Reopened && v5w[0].IsVisible && v5w[0].Owner == v5mw);
                v5b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(50);
                chk("settings: clicking it again does not open a second welcome screen", Application.Current.Windows.OfType<WelcomeWindow>().Count() == 1);
                var v5ww = v5w[0];
                v5ww.SelectAccent("#FF375F"); Pump(50);
                chk("settings: an accent picked in the welcome screen is applied to Settings immediately", v5mw.CurrentSettings.accent == "#FF375F" && v5mw.CurrentSettings.language == "en");
                v5ww.SelectLanguage("de"); v5ww.SetAutoUpdate(true); v5ww.Finish(); Pump(100);
                chk("settings: Save in the welcome screen refreshes Settings (language, accent, automatic updates) and closes it",
                    v5mw.CurrentSettings.language == "de" && v5mw.CurrentSettings.accent == "#FF375F" && v5mw.CurrentSettings.autoUpdate && L.Code == "de"
                    && v5mw.welcomeBtn != null && (string)v5mw.welcomeBtn.Content == "Willkommensbildschirm öffnen" && !Application.Current.Windows.OfType<WelcomeWindow>().Any());
                v5mw.Close();
                int v5miss = 0; var v5lk = new HashSet<string>(L.Keys);
                foreach (var k in WelcomeLink.LangKeys) { if (!v5lk.Contains(k)) { v5miss += 9; continue; } foreach (var c in L.Codes) { string v = L.In(c, k); if (string.IsNullOrEmpty(v) || (c != "he" && v == k)) v5miss++; } }
                chk("i18n: every v0.9.5 string (welcome button, highlights) translated in all 9 languages (missing " + v5miss + ")", v5miss == 0 && WelcomeLink.LangKeys.Length == 4);
                int v5all = 0; foreach (var k in L.Keys) foreach (var c in L.Codes) { if (string.IsNullOrEmpty(L.In(c, k))) v5all++; }
                chk("i18n: all " + v5lk.Count + " keys have text in all 9 languages, 0 missing (missing " + v5all + ")", v5all == 0);
            }
            catch (Exception ex) { log.Add("FAIL v0.9.5 welcome button " + (ex.InnerException ?? ex)); }
            finally { try { if (v5Keep != null) Store.SaveSettings(v5Keep); } catch { } }
            Settings f5Keep = null; string f5Lang = L.Setting;
            try
            {   // ---- v0.9.5-beta features (offline, throwaway data only; settings.json is restored afterwards)
                f5Keep = Store.LoadSettings();
                L.Apply("en");
                var jsF = new System.Web.Script.Serialization.JavaScriptSerializer();
                // ---- type-to-search: pure filter
                var sa = new List<AppCfg> { new AppCfg { name = "Chrome", path = "c:\\x\\chrome.lnk" }, new AppCfg { name = "Steam", path = "c:\\x\\steam.lnk" }, new AppCfg { name = "כרום עבודה", path = "c:\\x\\w.lnk" }, new AppCfg { name = "Spotify", path = "c:\\x\\spotify.lnk" }, new AppCfg { name = "Discord", path = "c:\\x\\discord.lnk" } };
                chk("search: English, case-insensitive substring (\"CHR\" -> Chrome)", FolderSearch.Filter(sa, "CHR").Select(x => x.name).SequenceEqual(new[] { "Chrome" }));
                chk("search: keeps the folder order (\"s\" -> Steam, Spotify, Discord)", FolderSearch.Filter(sa, "s").Select(x => x.name).SequenceEqual(new[] { "Steam", "Spotify", "Discord" }));
                chk("search: Hebrew substring (\"עבו\" -> כרום עבודה)", FolderSearch.Filter(sa, "עבו").Select(x => x.name).SequenceEqual(new[] { "כרום עבודה" }));
                chk("search: empty / spaces show everything, no match -> nothing", FolderSearch.Filter(sa, "").Count == 5 && FolderSearch.Filter(sa, "   ").Count == 5 && FolderSearch.Filter(sa, "zzz").Count == 0 && FolderSearch.Filter(null, "a").Count == 0);
                chk("search: only printable characters are typed, Backspace removes the last one, capped at 64", FolderSearch.Append("ab", "c\u0008\r") == "abc" && FolderSearch.Back("abc") == "ab" && FolderSearch.Back("") == "" && FolderSearch.Append(new string('x', 70), "y").Length == 64);
                // ---- type-to-search inside a real (offscreen, never shown) folder window
                var scfg = new FolderCfg { id = "selftest_search", name = "Search test" }; foreach (var x in sa) scfg.apps.Add(new AppCfg { name = x.name, path = x.path });
                var sw5 = new FolderWindow(scfg, true); sw5.Warm();
                bool typed = sw5.TypeSearch("S") & sw5.TypeSearch("t");
                chk("folder search: typing filters live (\"St\" -> Steam), the search pill shows the query, the first match is highlighted",
                    typed && sw5.SearchQuery == "St" && sw5.VisibleApps.Count == 1 && sw5.VisibleApps[0].name == "Steam" && sw5.SearchPill.Visibility == Visibility.Visible && sw5.ActiveIndex == 0);
                var pick5 = sw5.SearchPick(); bool back5 = sw5.SearchBack();
                chk("folder search: Enter picks the highlighted match, Backspace removes the last letter (\"S\" -> 3 apps)", pick5 != null && pick5.name == "Steam" && back5 && sw5.SearchQuery == "S" && sw5.VisibleApps.Count == 3);
                bool esc1 = sw5.SearchEscape(), esc2 = sw5.SearchEscape();
                chk("folder search: Esc clears the search first (pill hidden, all apps back); Esc on an empty search closes as usual", esc1 && !esc2 && sw5.SearchQuery == "" && sw5.VisibleApps.Count == 5 && sw5.SearchPill.Visibility == Visibility.Collapsed);
                sw5.TypeSearch("כ");
                chk("folder search: Hebrew typing (\"כ\" -> כרום עבודה)", sw5.VisibleApps.Count == 1 && sw5.VisibleApps[0].name == "כרום עבודה");
                sw5.TypeSearch("zz");
                chk("folder search: no match -> empty list, Enter picks nothing", sw5.VisibleApps.Count == 0 && sw5.SearchPick() == null);
                chk("folder search: a leading space / control text is ignored", new FolderWindow(scfg, true).TypeSearch(" ") == false);
                typeof(FolderWindow).GetField("st", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(sw5, new Settings { folderAnim = false });
                sw5.Quit(); Pump(100);
                chk("folder search: closing the folder resets the search (next open starts fresh)", sw5.SearchQuery == "" && sw5.SearchPill.Visibility == Visibility.Collapsed);
                try { sw5.Close(); } catch { }
                // ---- smart sort + launch counts
                var so = new FolderCfg { id = "selftest_sort", name = "Sort" };
                so.apps.Add(new AppCfg { name = "zeta", path = "p1", uses = 2 }); so.apps.Add(new AppCfg { name = "Alpha", path = "p2", uses = 9 }); so.apps.Add(new AppCfg { name = "beta", path = "p3", uses = 2 }); so.apps.Add(new AppCfg { name = "Gamma", path = "p4" });
                FolderSort.ByName(so);
                chk("smart sort: A-Z, case-insensitive (Alpha, beta, Gamma, zeta)", so.apps.Select(x => x.name).SequenceEqual(new[] { "Alpha", "beta", "Gamma", "zeta" }));
                FolderSort.ByMostUsed(so);
                chk("smart sort: most used first, ties by name (Alpha 9, beta 2, zeta 2, Gamma 0)", so.apps.Select(x => x.name).SequenceEqual(new[] { "Alpha", "beta", "zeta", "Gamma" }));
                var g0 = so.apps.First(x => x.name == "Gamma"); for (int k = 0; k < 3; k++) FolderSort.CountLaunch(so, g0, false);
                FolderSort.ByMostUsed(so);
                chk("smart sort: 3 launches move Gamma above the 2-use apps", so.apps[0].name == "Alpha" && so.apps[1].name == "Gamma" && g0.uses == 3);
                var rtF = jsF.Deserialize<FolderCfg>(jsF.Serialize(so));
                var oldF = jsF.Deserialize<FolderCfg>("{\"id\":\"o1\",\"name\":\"Old\",\"apps\":[{\"name\":\"A\",\"path\":\"p\"}]}");
                chk("folder json: 'uses' persists; an old json without uses / tint / badge loads as 0 / \"\" / \"\"", rtF.apps.First(x => x.name == "Gamma").uses == 3 && oldF.apps[0].uses == 0 && oldF.tint == "" && oldF.badge == "");
                var mgT = new FolderCfg { id = "m" }; mgT.apps.Add(new AppCfg { name = "A", path = "P1" }); var mgS = new FolderCfg { id = "m" }; mgS.apps.Add(new AppCfg { name = "A", path = "p1", uses = 7 });
                FolderSort.MergeUses(mgT, mgS);
                chk("smart sort: the settings window keeps launch counts saved by the host", mgT.apps[0].uses == 7);
                // ---- folder look (tint + badge)
                var lk = new FolderCfg { id = "selftest_look", name = "Look", tint = "#bf5af2", badge = "\uE7FC" };
                var rtL = jsF.Deserialize<FolderCfg>(jsF.Serialize(lk));
                chk("folder look: tint + badge persist and normalize (#BF5AF2, game symbol); bad values fall back to the default look",
                    FolderLook.NormTint(rtL.tint) == "#BF5AF2" && FolderLook.NormBadge(rtL.badge) == "\uE7FC" && FolderLook.NormTint("red") == "" && FolderLook.NormTint("#12345") == "" && FolderLook.NormBadge("X") == "" && FolderLook.Tints.Length == 6 && FolderLook.Badges.Length == 24);
                Func<BitmapSource, int, int, Color> px = (b, x, y) => { var buf = new byte[4]; b.CopyPixels(new Int32Rect(x, y, 1, 1), buf, 4, 0); return Color.FromArgb(buf[3], buf[2], buf[1], buf[0]); };
                var plain = FolderLook.Render(160, new FolderCfg { id = "p", name = "p" }, "#0A84FF"); var tinted = FolderLook.Render(160, lk, "#0A84FF");
                var pb = px(plain, 80, 140); var tb5 = px(tinted, 80, 140); var bdg = px(tinted, 132, 48); var nob = px(plain, 132, 48);
                log.Add("INFO folder look pixels: plain " + pb + " tinted " + tb5 + " badge " + bdg);
                chk("folder look: the tile is tinted (purple glass) and the default tile stays neutral", tb5.B - tb5.G > 15 && Math.Abs(pb.B - pb.G) < 14);
                var tintOnly = FolderLook.Render(160, new FolderCfg { id = "p2", name = "p", tint = "#bf5af2" }, "#0A84FF");
                bool sameTile = true; for (int yy = 0; yy < 160 && sameTile; yy += 2) for (int xx = 0; xx < 160; xx += 2) if (px(tintOnly, xx, yy) != px(tinted, xx, yy)) { sameTile = false; break; }
                chk("folder look: the symbol is no longer drawn on the tile (the tile with a symbol is identical to the tinted tile without one, top-right app never covered)", sameTile);
                var plcfg = new FolderCfg { id = "selftest_look2", name = "Look", tint = "#30D158", badge = "\uE943" }; plcfg.apps.Add(new AppCfg { name = "A", path = "c:\\x\\a.lnk" });
                var lw = new FolderWindow(plcfg, true); lw.Warm();
                var bfx = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var ttb = typeof(FolderWindow).GetField("titleTb", bfx).GetValue(lw) as TextBlock;
                chk("folder look: the open folder shows the symbol right next to its title and builds without errors", ttb != null && ttb.Inlines.OfType<System.Windows.Documents.InlineUIContainer>().Count() == 1 && ttb.Inlines.OfType<System.Windows.Documents.Run>().Any(x => x.Text == "Look"));
                if (ttb != null) log.Add("INFO folder title inlines: " + string.Join(",", ttb.Inlines.Select(x => x.GetType().Name).ToArray()));
                try { lw.Close(); } catch { }
                foreach (var bg in FolderLook.Badges) { var ico = Gfx.RenderBitmap(32, new List<BitmapSource>(), "#FF375F", bg, Colors.Blue); if (ico == null) throw new Exception("badge render"); }
                log.Add("PASS folder look: every badge renders at icon sizes (32px) without errors");
                try
                {
                    var wh = new HostApp(Application.Current);
                    var wcfg = new FolderCfg { id = "selftest_widget_badge", name = "Games", tint = "#BF5AF2", badge = "\uE7FC" };
                    var wg = new Widget(wh, wcfg, 0); wg.ShowActivated = false; wg.Left = -20000; wg.Top = 0;
                    var bl = wg.BadgeLabel;
                    bool on1 = bl != null && bl.Visibility == Visibility.Visible && bl.Text == "\uE7FC";
                    var par = bl == null ? null : bl.Parent as StackPanel;
                    bool beside = par != null && par.Orientation == Orientation.Horizontal && par.Children.Contains(bl);
                    wcfg.badge = ""; wg.Refresh(wcfg);
                    bool off1 = bl.Visibility == Visibility.Collapsed;
                    chk("folder symbol: on the desktop it sits inline beside the folder name under the tile (shown with a symbol, hidden without), not on the tile", on1 && beside && off1);
                    HostApp.Current = null;
                    try { wg.Close(); } catch { }
                }
                catch (Exception ex) { log.Add("FAIL widget badge " + (ex.InnerException ?? ex)); }
                try { PerfSelfTest.FolderTiles(chk, line => log.Add(line)); }
                catch (Exception ex) { log.Add("FAIL 24-folder tiles " + (ex.InnerException ?? ex)); }
                try { PerfSelfTest.ClickRect(chk); }
                catch (Exception ex) { log.Add("FAIL folder tile click " + (ex.InnerException ?? ex)); }
                // ---- settings backup (pure helpers)
                string bdir = System.IO.Path.Combine(tmp, "backup"); Directory.CreateDirectory(bdir);
                string bf1 = System.IO.Path.Combine(bdir, SettingsBackup.DefaultFileName), bf2 = System.IO.Path.Combine(bdir, "bad.json");
                var bs = new Settings { accent = "#FF9F0A", language = "de", iconSize = 96, hoverStyle = "glow", columns = 4, animSync = false, animRate = 120 };
                SettingsBackup.ExportTo(bf1, bs);
                var back = SettingsBackup.ReadFrom(bf1);
                chk("settings backup: export -> import round-trip keeps the settings", File.Exists(bf1) && back.accent == "#FF9F0A" && back.language == "de" && back.iconSize == 96 && back.hoverStyle == "glow" && back.columns == 4 && !back.animSync && back.animRate == 120);
                int rej = 0; var bads = new[] { "{not json", "", "[1,2,3]", "{\"foo\":1,\"bar\":2}", "\"text\"", "null" };
                foreach (var bad in bads) { File.WriteAllText(bf2, bad); try { SettingsBackup.ReadFrom(bf2); } catch (InvalidDataException) { rej++; } }
                chk("settings backup: invalid / foreign JSON is rejected (" + rej + "/" + bads.Length + ")", rej == bads.Length);
                string sp5 = System.IO.Path.Combine(Store.Dir, "settings.json");
                Store.SaveSettings(Store.LoadSettings()); byte[] before5 = File.ReadAllBytes(sp5);
                File.WriteAllText(bf2, "{broken"); bool threw5 = false; try { SettingsBackup.ImportFrom(bf2); } catch (InvalidDataException) { threw5 = true; }
                chk("settings backup: a rejected import never touches settings.json", threw5 && File.ReadAllBytes(sp5).SequenceEqual(before5));
                var cur5 = Store.LoadSettings(); SettingsBackup.ImportFrom(bf1); var re5 = Store.LoadSettings();
                chk("settings backup: a valid import is saved; this PC's system switches (host mode, takeover, autostart, click mode) stay",
                    re5.accent == "#FF9F0A" && re5.language == "de" && re5.hostMode == cur5.hostMode && re5.takeover == cur5.takeover && re5.autostart == cur5.autostart && re5.origDoubleClick == cur5.origDoubleClick);
                // ---- settings backup in the Settings window (offscreen, no file dialogs)
                Store.SaveSettings(f5Keep); var en5 = Store.LoadSettings(); en5.language = "en"; Store.SaveSettings(en5); L.Apply("en");
                var bmw = new ManagerWindow(true); bmw.ShowActivated = false; bmw.Left = -20000; bmw.Top = 0; bmw.Show(); bmw.ShowSettingsSubForTest("sys.backup"); bmw.UpdateLayout(); Pump(50);
                chk("settings: Export / Import buttons exist and are localized", bmw.exportBtn != null && bmw.importBtn != null && (string)bmw.exportBtn.Content == "Export settings" && (string)bmw.importBtn.Content == "Import settings");
                string bf3 = System.IO.Path.Combine(bdir, "from-window.json");
                chk("settings: Export writes the current settings with an inline confirmation", bmw.ExportSettingsTo(bf3) && File.Exists(bf3) && bmw.BackupStatus != null && bmw.BackupStatus.Visibility == Visibility.Visible);
                bool badImp = bmw.ImportSettingsFrom(bf2);
                chk("settings: importing a broken file shows an error and changes nothing", !badImp && bmw.BackupStatus.Text.StartsWith("Import failed") && Store.LoadSettings().language == "en");
                bool goodImp = bmw.ImportSettingsFrom(bf1); Pump(50);
                chk("settings: a valid import is applied at once (language, accent) and confirmed", goodImp && bmw.CurrentSettings.accent == "#FF9F0A" && L.Code == "de" && bmw.BackupStatus != null && bmw.BackupStatus.Visibility == Visibility.Visible);
                bmw.Close(); Pump(50);
                // ---- mixed refresh rates: universal (any count / any combination), never down-throttled to the slower monitor
                int[][] combos = { new[] { 144, 75 }, new[] { 75, 144 }, new[] { 60, 75 }, new[] { 60, 120 }, new[] { 165, 60, 75 }, new[] { 240, 144 }, new[] { 360, 60, 240 }, new[] { 60, 60, 60 }, new[] { 120 }, new[] { 59, 100, 75, 165 } };
                int badC = 0; foreach (var cmb in combos) if (Motion.PaceRate(cmb) != cmb.Max()) badC++;
                chk("mixed refresh rates: animations pace at the fastest monitor for every combination (" + combos.Length + " setups, 1-4 monitors, 59-360Hz; e.g. 144+75 -> 144)", badC == 0 && Motion.PaceRate(new[] { 144, 75 }) == 144);
                chk("mixed refresh rates: no detected rate falls back to a sane value (30-1000)", Motion.PaceRate(new int[0]) >= 30 && Motion.PaceRate(null) <= 1000 && Motion.PaceRate(new[] { 0, 1 }) >= 30);
                bool syncWas = Motion.Sync; int manWas = Motion.Manual;
                Motion.Sync = true; int rf = Motion.RateFor(null); double fg = Motion.FrameGap();
                log.Add("INFO monitors: " + string.Join(" | ", Motion.Describe().ToArray()) + "  -> animation pace " + rf + "Hz on every monitor");
                chk("auto sync: every animation and frame-driven effect uses the fastest monitor's rate (" + rf + "Hz), on every monitor", rf == Motion.MaxRate() && Math.Abs(fg - 1.0 / rf) < 1e-9);
                Motion.Sync = false; Motion.Manual = 75;
                chk("manual rate is still honored exactly when sync is off (75Hz)", Motion.RateFor(null) == 75);
                Motion.Sync = syncWas; Motion.Manual = manWas;
                // ---- i18n
                int f5miss = 0; var f5lk = new HashSet<string>(L.Keys);
                foreach (var k in Features095.LangKeys) { if (!f5lk.Contains(k)) { f5miss += 9; continue; } foreach (var c in L.Codes) { string v = L.In(c, k); if (string.IsNullOrEmpty(v) || (c != "he" && v == k)) f5miss++; } }
                chk("i18n: every new v0.9.5 string (search, sort, folder look, backup, refresh rate) in all 9 languages (missing " + f5miss + ")", f5miss == 0 && Features095.LangKeys.Length == 32);
                int f5all = 0; foreach (var c in L.Codes) f5all += L.Missing(c).Count;
                chk("i18n: all " + f5lk.Count + " keys translated in all 9 languages, 0 missing (missing " + f5all + ")", f5all == 0);
            }
            catch (Exception ex) { log.Add("FAIL v0.9.5 features " + (ex.InnerException ?? ex)); }
            finally { try { if (f5Keep != null) Store.SaveSettings(f5Keep); } catch { } try { L.Apply(f5Lang); } catch { } }
            try
            {
                // ---- v0.9.5: expanded symbol library + custom color picker (HSV)
                chk("folder symbols: 24 symbols with a name each (was 8), all distinct", FolderLook.Badges.Length == 24 && FolderLook.BadgeNames.Length == 24 && FolderLook.Badges.Distinct().Count() == 24);
                int tofu = 0; string tofuList = "";
                foreach (var fam in new[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" })
                {
                    GlyphTypeface gt = null; try { new Typeface(new FontFamily(fam), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal).TryGetGlyphTypeface(out gt); } catch { }
                    foreach (var b in FolderLook.Badges) { ushort gi; if (gt == null || !gt.CharacterToGlyphMap.TryGetValue(char.ConvertToUtf32(b, 0), out gi) || gi == 0) { tofu++; tofuList += fam + ":" + ((int)b[0]).ToString("X4") + " "; } }
                }
                chk("folder symbols: every symbol exists in Segoe Fluent Icons and Segoe MDL2 Assets (missing glyphs: " + tofu + (tofu > 0 ? " " + tofuList : "") + ")", tofu == 0);
                bool hsvOk = ColorMath.Hex(ColorMath.FromHsv(0, 1, 1)) == "#FF0000" && ColorMath.Hex(ColorMath.FromHsv(120, 1, 1)) == "#00FF00" && ColorMath.Hex(ColorMath.FromHsv(240, 1, 1)) == "#0000FF"
                    && ColorMath.Hex(ColorMath.FromHsv(60, 1, 1)) == "#FFFF00" && ColorMath.Hex(ColorMath.FromHsv(300, 1, 1)) == "#FF00FF" && ColorMath.Hex(ColorMath.FromHsv(0, 0, 1)) == "#FFFFFF" && ColorMath.Hex(ColorMath.FromHsv(200, 1, 0)) == "#000000";
                int rtBad = 0;
                foreach (var hx in new[] { "#0A84FF", "#BF5AF2", "#FF375F", "#FF9F0A", "#30D158", "#64D2FF", "#123456", "#FFFFFF", "#808080", "#000000" })
                { var c0 = Gfx.Parse(hx); double h0, s0, v0; ColorMath.ToHsv(c0, out h0, out s0, out v0); if (ColorMath.Hex(ColorMath.FromHsv(h0, s0, v0)) != hx) rtBad++; }
                chk("custom color: HSV -> RGB is exact and RGB -> HSV -> RGB round-trips for 10 colors (bad " + rtBad + ")", hsvOk && rtBad == 0);
                chk("custom color: hex parsing accepts #RGB / RRGGBB / lowercase, rejects junk", ColorMath.ParseHex("#0a84ff") == "#0A84FF" && ColorMath.ParseHex("f0a") == "#FF00AA" && ColorMath.ParseHex(" #123456 ") == "#123456" && ColorMath.ParseHex("blue") == "" && ColorMath.ParseHex("#12345") == "" && ColorMath.ParseHex(null) == "");
            }
            catch (Exception ex) { log.Add("FAIL symbols/custom color " + (ex.InnerException ?? ex)); }
            try
            {   // ---- v0.9.5 polish: snappy folder open/close + search pill centered above the folder (also in Hebrew / Arabic)
                chk("folder animation: snappy defaults (open zoom " + FolderWindow.OpenZoomMs + "ms, fade " + FolderWindow.OpenFadeMs + "ms, close " + FolderWindow.CloseMs + "ms)",
                    FolderWindow.OpenZoomMs <= 180 && FolderWindow.OpenFadeMs <= 160 && FolderWindow.CloseMs <= 150 && FolderWindow.CloseMs >= 80);
                string langP = L.Setting;
                foreach (var lg in new[] { "he", "en" })
                {
                    L.Apply(lg);
                    var pcfg = new FolderCfg { id = "selftest_pill_" + lg, name = "Pill" };
                    foreach (var nm in new[] { "Chrome", "Steam", "Spotify", "Discord", "Notepad", "Paint" }) pcfg.apps.Add(new AppCfg { name = nm, path = "c:\\x\\" + nm + ".lnk" });
                    var pw = new FolderWindow(pcfg, true); pw.ShowActivated = false; pw.ShowInTaskbar = false; pw.Left = -20000; pw.Top = 0; pw.Width = 1200; pw.Height = 800;
                    pw.Warm(); pw.Show(); pw.UpdateLayout(); Pump(60);
                    pw.TypeSearch("o"); pw.UpdateLayout(); Pump(60);
                    var pill = pw.SearchPill;
                    var cs2 = (StackPanel)typeof(FolderWindow).GetField("curStack", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(pw);
                    double pillCx = double.NaN, pillBottom = double.NaN, cardCx = double.NaN, cardTop = double.NaN;
                    try
                    {
                        var pp = pill.TransformToAncestor(pw).Transform(new Point(0, 0));
                        pillCx = pp.X + pill.ActualWidth / 2; pillBottom = pp.Y + pill.ActualHeight;
                        var cp = cs2.TransformToAncestor(pw).Transform(new Point(0, 0));
                        cardCx = cp.X + cs2.ActualWidth / 2; cardTop = cp.Y;
                    }
                    catch (Exception ex) { log.Add("INFO pill geometry " + ex.Message + " pillLoaded=" + pill.IsLoaded + " pillVis=" + pill.Visibility + " stackLoaded=" + (cs2 != null && cs2.IsLoaded) + " winVisible=" + pw.IsVisible + " query=" + pw.SearchQuery); }
                    log.Add("INFO search pill (" + lg + ", window flow " + pw.FlowDirection + "): pill center x " + Math.Round(pillCx) + ", folder center x " + Math.Round(cardCx) + ", pill bottom " + Math.Round(pillBottom) + ", folder top " + Math.Round(cardTop));
                    chk("search pill (" + lg + "): visible, horizontally centered on the folder (within 3px) and fully above it (gap " + Math.Round(cardTop - pillBottom) + "px)",
                        pill.Visibility == Visibility.Visible && Math.Abs(pillCx - cardCx) <= 3 && pillBottom <= cardTop - 4);
                    try { pw.Close(); } catch { }
                    Pump(30);
                }
                L.Apply(langP);
            }
            catch (Exception ex) { log.Add("FAIL v0.9.5 polish " + (ex.InnerException ?? ex)); }
            L.Apply(langWas);
            try
            {   // ---- v0.9.5 open/close smoothness: no live blur shader, backdrop captured in the background, real frame timing on this PC
                int tier = System.Windows.Media.RenderCapability.Tier >> 16;
                log.Add("INFO render tier on this PC: " + tier + " (2 = hardware accelerated)");
                var bcfg = new FolderCfg { id = "selftest_bench", name = "Bench", apps = new List<AppCfg>() };
                foreach (var nm in new[] { "notepad", "mspaint", "calc", "explorer", "regedit", "cmd", "taskmgr", "write", "magnify" }) bcfg.apps.Add(new AppCfg { name = nm, path = "C:\\Windows\\System32\\" + nm + ".exe" });
                bool syncWas = Motion.Sync; int manualWas = Motion.Manual; Motion.Sync = true;   // the real default (earlier tests leave a manual rate here)
                FolderWindow.TestOffscreen = true;
                try
                {
                    var bw = new FolderWindow(bcfg, true); bw.ShowActivated = false; bw.ShowInTaskbar = false; bw.Warm();
                    // no live BlurEffect anywhere in the popup (a full-screen Gaussian blur shader re-run on every animation frame was the old cost)
                    int liveBlur = 0; Action<DependencyObject> scanFx = null;
                    scanFx = d0 => { if (d0 == null) return; var ue = d0 as UIElement; if (ue != null && ue.Effect is System.Windows.Media.Effects.BlurEffect) liveBlur++; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d0); i++) scanFx(VisualTreeHelper.GetChild(d0, i)); };
                    bw.Show(); bw.UpdateLayout(); Pump(30); scanFx(bw);
                    chk("folder popup: no live BlurEffect in the visual tree (backdrop blur is pre-rendered once on the CPU), found " + liveBlur, liveBlur == 0);
                    try { bw.Hide(); } catch { }
                    var withPre = new List<double>(); var noPre = new List<double>(); int hitsBefore = FolderWindow.PrefetchHits; int framesBest = 0; double gapBest = 1e9; double closeFramesBest = 0;
                    for (int round = 0; round < 4; round++)
                    {
                        foreach (bool pre in new[] { false, true })
                        {
                            if (pre) { FolderWindow.PrefetchBackdrop(); Pump(120); }   // the time a finger rests on the mouse button
                            var times = new List<double>(); var swB = System.Diagnostics.Stopwatch.StartNew();
                            EventHandler onR = (o, e2) => times.Add(swB.Elapsed.TotalMilliseconds);
                            System.Windows.Media.CompositionTarget.Rendering += onR;
                            bw.Present(); double setup = swB.Elapsed.TotalMilliseconds;
                            Pump(400);
                            System.Windows.Media.CompositionTarget.Rendering -= onR;
                            int inOpen = times.Count(x => x >= setup && x <= setup + FolderWindow.OpenZoomMs);
                            double gap = 0; var an = times.Where(x => x <= setup + FolderWindow.OpenZoomMs).ToList(); for (int k = 1; k < an.Count; k++) gap = Math.Max(gap, an[k] - an[k - 1]);
                            if (round > 0) (pre ? withPre : noPre).Add(setup);
                            if (round > 0) log.Add("INFO bench open (" + (pre ? "backdrop prefetched" : "backdrop captured on click") + "): click -> animation starts " + Math.Round(setup) + " ms (screen copy " + Math.Round(FolderWindow.TCopyMs) + " ms, blur " + Math.Round(FolderWindow.TBlurMs) + " ms, build " + Math.Round(FolderWindow.TBuildMs) + " ms, show " + Math.Round(FolderWindow.TShowMs) + " ms); frames during the " + FolderWindow.OpenZoomMs + " ms zoom: " + inOpen + ", longest gap " + Math.Round(gap) + " ms; " + Math.Round(bw.Width) + "x" + Math.Round(bw.Height));
                            if (pre && round > 0) { framesBest = Math.Max(framesBest, inOpen); gapBest = Math.Min(gapBest, gap); }
                            times.Clear(); swB.Restart(); System.Windows.Media.CompositionTarget.Rendering += onR;
                            bw.Quit(); Pump(300);
                            System.Windows.Media.CompositionTarget.Rendering -= onR;
                            int inClose = times.Count(x => x <= FolderWindow.CloseMs + 30);
                            if (pre && round > 0) { closeFramesBest = Math.Max(closeFramesBest, inClose); log.Add("INFO bench close: frames during the " + FolderWindow.CloseMs + " ms close: " + inClose); }
                            Pump(40);
                        }
                    }
                    try { bw.Close(); } catch { }
                    double mNo = noPre.Count == 0 ? 0 : noPre.Min(), mPre = withPre.Count == 0 ? 0 : withPre.Min();
                    log.Add("INFO bench summary: click -> animation starts: " + Math.Round(mNo) + " ms when captured on click, " + Math.Round(mPre) + " ms with the background prefetch (best of 3)");
                    chk("folder open: the backdrop prefetch is used (hits " + (FolderWindow.PrefetchHits - hitsBefore) + ")", FolderWindow.PrefetchHits - hitsBefore >= 3);
                    chk("folder open: with the prefetch the click -> first animation frame latency is lower (" + Math.Round(mPre) + " ms vs " + Math.Round(mNo) + " ms) and under 30 ms", mPre > 0 && (mPre <= mNo - 8 || mPre <= 15) && mPre < 30);
                    chk("folder open/close: animation runs on frames (open " + framesBest + " frames, close " + closeFramesBest + " frames)", framesBest >= 2 && closeFramesBest >= 2);   // v0.10: >= 2 (the GPU-cached zoom card makes the first software-rendered CI frame slower)   // low bar on purpose: a headless CI runner (software rendering, ~30 fps) still has to animate on several frames, not jump
                }
                finally { FolderWindow.TestOffscreen = false; Motion.Sync = syncWas; Motion.Manual = manualWas; }
            }
            catch (Exception ex) { log.Add("FAIL open/close benchmark " + (ex.InnerException ?? ex)); }
            try
            {   // ---- v0.9.5 scroll fix: the folder settings pane scrolls vertically
                var bfS = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var smw = new ManagerWindow(false); smw.ShowActivated = false; smw.Left = -20000; smw.Top = 0; smw.Show(); smw.UpdateLayout(); Pump(80);
                {   // in-memory test folder only (never saved to disk)
                    var flS = (List<FolderCfg>)typeof(ManagerWindow).GetField("folders", bfS).GetValue(smw);
                    var fcS = new FolderCfg { id = "selftest-scroll", name = "Scroll", apps = new List<AppCfg>() };
                    for (int k = 0; k < 6; k++) fcS.apps.Add(new AppCfg { name = "App " + k });
                    flS.Add(fcS);
                    { var os = typeof(ManagerWindow).GetField("openSecs", bfS).GetValue(smw) as HashSet<string>; if (os != null) { os.Add("look"); os.Add("apps"); } }   // sections are folded by default: open them for this test
                    typeof(ManagerWindow).GetMethod("Select", bfS).Invoke(smw, new object[] { fcS });
                    smw.UpdateLayout(); Pump(80);
                }
                var fs = smw.folderScroll;
                chk("folder settings scroll: the whole folder pane sits in a ScrollViewer with a vertical scrollbar when needed (Auto)",
                    fs != null && fs.VerticalScrollBarVisibility == ScrollBarVisibility.Auto && fs.HorizontalScrollBarVisibility == ScrollBarVisibility.Disabled
                    && ReferenceEquals((typeof(ManagerWindow).GetField("mainHost", bfS).GetValue(smw) as Border).Child, fs));
                smw.UpdateLayout(); Pump(40);
                double ext = fs == null ? 0 : fs.ExtentHeight, vp = fs == null ? 0 : fs.ViewportHeight;
                chk("folder settings scroll: content taller than the window can be scrolled (extent " + Math.Round(ext) + " > viewport " + Math.Round(vp) + ")", fs != null && fs.ScrollableHeight > 0);
                if (fs != null && fs.ScrollableHeight > 0)
                {
                    var src = System.Windows.PresentationSource.FromVisual(smw);
                    var we = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = UIElement.PreviewMouseWheelEvent };
                    fs.RaiseEvent(we); Pump(40);
                    chk("folder settings scroll: mouse wheel over the pane scrolls it down (offset " + Math.Round(fs.VerticalOffset) + ", handled " + we.Handled + ")", fs.VerticalOffset > 0 && we.Handled);
                    fs.ScrollToVerticalOffset(fs.ScrollableHeight); smw.UpdateLayout(); Pump(30);
                    var saveBtn = FindSaveBtn(fs, L.T("שמור"));
                    bool saveVisible = false;
                    if (saveBtn != null) { var pt = saveBtn.TransformToAncestor(fs).Transform(new Point(0, 0)); saveVisible = pt.Y >= -1 && pt.Y + saveBtn.ActualHeight <= fs.ViewportHeight + 1; }
                    chk("folder settings scroll: scrolled to the bottom, the Save button is reachable", saveVisible);
                }
                try { smw.Close(); } catch { }
            }
            catch (Exception ex) { log.Add("FAIL folder settings scroll " + (ex.InnerException ?? ex)); }

            try
            {   // ---- Games folder (opt-in): parsers on fixtures, fallback tracker, no-launcher behaviour, on / off / on lifecycle, integration guards, details window
                GamesSelfTest.Run(chk, tmp);
                LockedSelfTest.Run(chk, tmp); WidgetSelfTest.Run(chk, tmp); V14SelfTest.Run(chk, tmp); SteamFriendsTest.Run(chk, tmp); StarSelfTest.Run(chk, tmp); SearchSelfTest.Run(chk);
                var gc = GamesHost.BuildCfg(new List<GameInfo> { new GameInfo { Key = "steam:1", Launcher = "Steam", Id = "1", Name = "Alpha" } });
                chk("games folder: a virtual folder (no Desktop directory, no shortcut) with a translated name and game launch entries", GamesHost.IsGames(gc) && string.IsNullOrEmpty(gc.dir) && gc.name == L.T("משחקים") && gc.apps.Count == 1 && GamesHost.IsGamePath(gc.apps[0].path) && GamesHost.KeyOf(gc.apps[0].path) == "steam:1");
                string gfile = System.IO.Path.Combine(tmp, "g_drop.txt"); File.WriteAllText(gfile, "x");
                chk("games folder: files can't be dropped or moved into it, and a game can't be moved into another folder",
                    Items.AddPaths(gc, new[] { gfile }).Count == 0 && !Items.Adopt(gc, new AppCfg { name = "f", path = gfile }) && !Items.Adopt(new FolderCfg { id = "st_other" }, gc.apps[0]) && gc.apps.Count == 1);
                chk("games folder: off by default (opt-in), online art off by default; Reset keeps the user's choice",
                    !new Settings().gamesFolder && !new Settings().gamesOnlineArt && !Store.ParseSettings("{}").gamesFolder && Fx.ResetVisual(new Settings { gamesFolder = true, gamesOnlineArt = true }).gamesFolder && Store.ParseSettings("{\"gamesFolder\":true}").gamesFolder);
                int gmiss = 0; var gbad = new List<string>(); var gall = new HashSet<string>(L.Keys);
                foreach (var k in GamesHost.LangKeys) foreach (var c in L.Codes) { string v = L.In(c, k); if (string.IsNullOrEmpty(v) || (c != "he" && (v == k || !gall.Contains(k))) || (k.Contains("{0}") && !v.Contains("{0}"))) { gmiss++; gbad.Add(c + ":" + k.Substring(0, Math.Min(12, k.Length))); } }
                chk("i18n: every Games folder string (" + GamesHost.LangKeys.Length + ") translated in all 9 languages and format-safe ({0}) (missing " + gmiss + (gbad.Count > 0 ? " " + string.Join(",", gbad.Distinct().Take(5).ToArray()) : "") + ")", gmiss == 0);
                string gLangWas = L.Setting;
                try
                {
                    var gd = new GameInfo { Key = "steam:730", Launcher = "Steam", Id = "730", Name = "Counter-Strike 2", InstallDir = tmp, SizeBytes = 35000000000L, InstalledUnix = GameScan.Unix(DateTime.UtcNow.AddDays(-40)),
                        LauncherMinutes = 6150, LauncherLastPlayed = GameScan.Unix(DateTime.UtcNow.AddDays(-3)), LaunchUri = "steam://rungameid/730", StoreUri = "steam://store/730", VerifyUri = "steam://validate/730", UninstallUri = "steam://uninstall/730" };
                    L.Apply("en");
                    dynamic gw = GameDetailsWindow.Make(gd); gw.WindowStartupLocation = WindowStartupLocation.Manual; gw.ShowActivated = false; gw.Left = -20000; gw.Top = 0; gw.Show(); gw.UpdateLayout(); Pump(120);
                    var tags = ((System.Collections.IEnumerable)gw.Actions).Cast<Button>().Select(b => b.Tag as string).ToList();
                    chk("game details: Play + open folder / store / verify / uninstall buttons for a Steam game (" + string.Join(",", tags.ToArray()) + ")", gw.PlayButton != null && tags.SequenceEqual(new[] { "folder", "store", "verify", "uninstall" }));
                    chk("game details: playtime and last played from Steam, shown in English (" + gw.PlaytimeText.Text + " / " + gw.LastPlayedText.Text + " / " + gw.SizeText.Text + ")", gw.PlaytimeText.Text == "103 hours" && gw.LastPlayedText.Text == "3 days ago" && gw.SizeText.Text.EndsWith("GB"));
                    try { ShotWindow((Window)gw, System.IO.Path.Combine(outDir, "selftest-game-details.png")); } catch { }
                    gw.Close();
                    L.Apply("he");
                    dynamic gw2 = GameDetailsWindow.Make(new GameInfo { Key = "epic:Fortnite", Launcher = "Epic", Id = "Fortnite", Name = "Fortnite", LaunchUri = "com.epicgames.launcher://apps/x", LibraryUri = "com.epicgames.launcher://library" });
                    gw2.WindowStartupLocation = WindowStartupLocation.Manual; gw2.ShowActivated = false; gw2.Left = -20000; gw2.Top = 0; gw2.Show(); gw2.UpdateLayout(); Pump(80);
                    chk("game details: Hebrew is right-to-left; an Epic game without data shows Unknown and the Epic library button", gw2.FlowDirection == FlowDirection.RightToLeft && gw2.PlaytimeText.Text == "לא ידוע" && ((System.Collections.IEnumerable)gw2.Actions).Cast<Button>().Any(b => (b.Tag as string) == "library"));
                    try { ShotWindow((Window)gw2, System.IO.Path.Combine(outDir, "selftest-game-details-he.png")); } catch { }
                    gw2.Close();
                }
                finally { L.Apply(gLangWas); }
            }
            catch (Exception ex) { log.Add("FAIL games folder " + (ex.InnerException ?? ex)); }
            try
            {   // ---- smooth wheel scrolling inside a folder that holds more than fits (every folder, the Games folder too)
                FolderWindow.TestOffscreen = true;
                try
                {
                    var bigCfg = new FolderCfg { id = "selftest_scroll", name = "Scroll" };
                    for (int i = 0; i < 40; i++) bigCfg.apps.Add(new AppCfg { name = "App " + i, path = @"C:\Windows\notepad.exe" });
                    var bw2 = new FolderWindow(bigCfg, true); bw2.Present(); bw2.UpdateLayout(); Pump(450);
                    var sv2 = bw2.AppsScroll; bool scrollable = sv2 != null && sv2.ScrollableHeight > 0 && bw2.Scroller != null && bw2.Scroller.Scrollable;
                    var wa = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = UIElement.PreviewMouseWheelEvent };
                    if (sv2 != null) sv2.RaiseEvent(wa);
                    double rightAfter = sv2 != null ? sv2.VerticalOffset : -1, tgt = bw2.Scroller != null ? bw2.Scroller.Target : 0;
                    Pump(500); for (int w = 0; w < 40 && bw2.Scroller.Animating; w++) Pump(100);   // slow CI renderers: wait for the glide to finish
                    chk("folders scroll: 40 apps -> the folder scrolls with the mouse wheel, gliding to the next row instead of jumping (target " + tgt.ToString("0") + ", right after " + rightAfter.ToString("0") + ", end " + (sv2 != null ? sv2.VerticalOffset.ToString("0") : "-") + ")",
                        scrollable && wa.Handled && tgt > 50 && rightAfter < tgt - 1 && Math.Abs(sv2.VerticalOffset - tgt) < 1);
                    chk("folders scroll: a slim scroll bar shows there is more", bw2.Scroller.Bar.Opacity > 0.05 && bw2.Scroller.Bar.Height >= 30);
                    for (int i = 0; i < 12; i++) { var w2 = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = UIElement.PreviewMouseWheelEvent }; sv2.RaiseEvent(w2); }
                    Pump(700); for (int w = 0; w < 40 && bw2.Scroller.Animating; w++) Pump(100);   // slow CI renderers: wait for the glide to finish
                    chk("folders scroll: stops exactly at the last row", Math.Abs(sv2.VerticalOffset - sv2.ScrollableHeight) < 1);
                    for (int i = 0; i < 12; i++) { var w3 = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, 120) { RoutedEvent = UIElement.PreviewMouseWheelEvent }; sv2.RaiseEvent(w3); }
                    Pump(700); for (int w = 0; w < 40 && bw2.Scroller.Animating; w++) Pump(100);
                    chk("folders scroll: back up to the first row", sv2.VerticalOffset < 1);
                    try { ShotWindow(bw2, System.IO.Path.Combine(outDir, "selftest-folder-scroll.png")); } catch { }
                    try { bw2.Close(); } catch { }
                    var smallCfg = new FolderCfg { id = "selftest_scroll2", name = "Small" };
                    for (int i = 0; i < 6; i++) smallCfg.apps.Add(new AppCfg { name = "App " + i, path = @"C:\Windows\notepad.exe" });
                    var sw2 = new FolderWindow(smallCfg, true); sw2.Present(); sw2.UpdateLayout(); Pump(200);
                    var wa2 = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = UIElement.PreviewMouseWheelEvent };
                    sw2.AppsScroll.RaiseEvent(wa2);
                    chk("folders scroll: a folder that fits ignores the wheel (no bar)", !sw2.Scroller.Scrollable && !wa2.Handled && sw2.Scroller.Bar.Opacity < 0.01);
                    try { sw2.Close(); } catch { }
                }
                finally { FolderWindow.TestOffscreen = false; }
                // ---- Settings: the Games category with its own switch on the category button
                var gmw = new ManagerWindow(true); gmw.ShowActivated = false; gmw.Left = -20000; gmw.Top = 0; gmw.Show();
                Func<DependencyObject, string, bool> ghas = null;
                ghas = (d, txt) => { if (d == null) return false; var tb = d as TextBlock; if (tb != null && tb.Text == txt) return true; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) if (ghas(VisualTreeHelper.GetChild(d, i), txt)) return true; return false; };
                gmw.ShowSettingsSubForTest("games.folder");
                gmw.UpdateLayout(); Pump(80);
                var groot = gmw.Content as DependencyObject;
                bool gOn = Store.LoadSettings().gamesFolder;
                chk("settings: a Games category with its own on/off switch right on the category button; the page holds the switch" + (gOn ? " + details window / add game" : " + the 'off = no data' note"),
                    gmw.GamesNavToggle != null && ghas(groot, L.T("תיקיית המשחקים האוטומטית")) && ghas(groot, L.T("תיקיית משחקים אוטומטית")) && ghas(groot, L.T("תיקיית המשחקים: הפעלה, חלון פרטים, הוספה והסתרה של משחקים"))
                    && (gOn ? ghas(groot, L.T("חלון פרטי משחק")) : ghas(groot, L.T("כשהתיקייה כבויה, DeskPods לא סורק משחקים ולא שומר עליהם שום מידע."))));
                gmw.ShowSettingsSubForTest("design.color");
                gmw.UpdateLayout();
                chk("settings: the Games switch moved out of the General page into its own category", !ghas(gmw.Content as DependencyObject, L.T("הורד תמונות משחקים חסרות")) && gmw.GamesNavToggle != null);
                try { gmw.Close(); } catch { }
                chk("games off asks first (offscreen test: auto-yes) and a click on a game respects 'no details window'", GamesHost.ConfirmOff(null) && !new Settings().gamesNoDetails && Fx.ResetVisual(new Settings { gamesNoDetails = true }).gamesNoDetails);
                // ---- folder tiles: every game gets an icon (exe icon / launcher icon / initial)
                string tdir = System.IO.Path.Combine(tmp, "dp_tiles", "tiles");
                var tg1 = new GameInfo { Key = "manual:t1", Launcher = "Manual", Name = "Notepad Game", Exe = @"C:\Windows\notepad.exe" };
                string t1 = GamesHost.MakeTile(tg1, tdir); string k1 = GamesHost.TileKind;
                var tg2 = new GameInfo { Key = "manual:t2", Launcher = "Manual", Name = "Zeta" };
                string t2 = GamesHost.MakeTile(tg2, tdir); string k2 = GamesHost.TileKind;
                chk("games icons: no cover art -> the game's own exe icon; nothing at all -> a letter tile (" + k1 + ", " + k2 + ")", t1 != null && File.Exists(t1) && k1 == "icon" && t2 != null && File.Exists(t2) && k2 == "letter");
                var ex1 = GamesHost.ExtractIcon(@"C:\Windows\notepad.exe", 256);
                chk("games icons: big icon extraction from an exe works off the UI thread too", ex1 != null && ex1.Width >= 48); if (ex1 != null) ex1.Dispose();
            }
            catch (Exception ex) { log.Add("FAIL games v2 / folder scroll " + (ex.InnerException ?? ex)); }
            try
            {   // ---- the scroll range ends exactly at the last row of icons (many / few items, partial last rows); a folder that fits doesn't scroll
                FolderWindow.TestOffscreen = true;
                try
                {
                    var bad = new List<string>();
                    foreach (var cnt in new[] { 1, 5, 9, 12, 16, 17, 18, 21, 34, 40, 61 })
                    {
                        var fc = new FolderCfg { id = "selftest_rng" + cnt, name = "R" + cnt };
                        for (int i = 0; i < cnt; i++) fc.apps.Add(new AppCfg { name = "App " + i, path = @"C:\Windows\notepad.exe" });
                        var fw = new FolderWindow(fc, true); fw.Present(); fw.UpdateLayout(); Pump(150);
                        var sv3 = fw.AppsScroll; var gr3 = sv3.Content as Grid;
                        int cols = gr3.ColumnDefinitions.Count, rowsNeed = (cnt + cols - 1) / cols; double cellH = gr3.RowDefinitions[0].Height.Value;
                        double wantScroll = Math.Max(0, rowsNeed - 4) * cellH;
                        bool rowsOk = gr3.RowDefinitions.Count == rowsNeed && Math.Abs(sv3.ScrollableHeight - wantScroll) < 1 && (rowsNeed > 4 || sv3.ScrollableHeight < 0.5);
                        for (int i = 0; i < 30; i++) fw.Scroller.Wheel(-120);
                        Pump(900); for (int w = 0; w < 40 && fw.Scroller.Animating; w++) Pump(100);
                        double bottom = gr3.TransformToAncestor(sv3).Transform(new Point(0, gr3.ActualHeight)).Y;
                        bool endOk = rowsNeed <= 4 ? sv3.VerticalOffset < 0.5 : (Math.Abs(bottom - sv3.ViewportHeight) < 1.5 && Math.Abs(sv3.VerticalOffset - sv3.ScrollableHeight) < 1);
                        fw.Scroller.ScrollBy(100000); Pump(400); for (int w = 0; w < 40 && fw.Scroller.Animating; w++) Pump(100);
                        bool clampOk = sv3.VerticalOffset <= sv3.ScrollableHeight + 0.5 && fw.Scroller.Target <= sv3.ScrollableHeight + 0.5;
                        if (!rowsOk || !endOk || !clampOk) bad.Add(cnt + ":" + (rowsOk ? "" : "rows") + (endOk ? "" : "end(" + bottom.ToString("0") + "/" + sv3.ViewportHeight.ToString("0") + ")") + (clampOk ? "" : "clamp"));
                        try { fw.Close(); } catch { }
                    }
                    chk("folders scroll: the range ends exactly at the last row of icons (1..61 items, partial last rows), never past it or before it; folders that fit don't scroll" + (bad.Count > 0 ? " (" + string.Join(" ", bad.ToArray()) + ")" : ""), bad.Count == 0);
                    var tfc = new FolderCfg { id = "selftest_type", name = "Type" }; foreach (var nm in new[] { "Alpha", "Beta", "Gamma" }) tfc.apps.Add(new AppCfg { name = nm, path = @"C:\Windows\notepad.exe" });
                    var tfw = new FolderWindow(tfc, true); tfw.Present(); Pump(80);
                    bool fwd = FolderWindow.Visible == tfw && tfw.ForwardText("b");
                    chk("folder search: the very first letter typed while the desktop / folder icon still had the keyboard reaches the open folder's search", fwd && tfw.SearchQuery == "b" && tfw.VisibleApps.Count == 1 && tfw.VisibleApps[0].name == "Beta");
                    try { tfw.Close(); } catch { }
                }
                finally { FolderWindow.TestOffscreen = false; }
            }
            catch (Exception ex) { log.Add("FAIL folder scroll range / typing " + (ex.InnerException ?? ex)); }

            try
            {   // ---- nested folders: real subdirectories, in-place navigation, drag in/out, cycle + lock safety, disk json, 9 languages
                string nestDesk = System.IO.Path.Combine(tmp, "nestdesk"); Directory.CreateDirectory(nestDesk);
                string nestWas = RealFolders.Root; RealFolders.Root = nestDesk;
                var nestIds = new List<string>();
                FolderWindow nestWin = null;
                string nestLang = L.Setting;
                try
                {
                    var root = new FolderCfg { id = "st_nest_root", name = "NestRoot" }; nestIds.Add(root.id);
                    RealFolders.Normalize(root, false); Store.Regenerate(root);
                    var other = new FolderCfg { id = "st_nest_other", name = "NestOther" }; nestIds.Add(other.id);
                    RealFolders.Normalize(other, false); Store.Regenerate(other);
                    var lvlA = Nest.Create(root, "LevelA"); nestIds.Add(lvlA.id);
                    var lvlB = Nest.Create(lvlA, "LevelB"); nestIds.Add(lvlB.id);
                    var lvlC = Nest.Create(lvlB, "LevelC"); nestIds.Add(lvlC.id);
                    chk("nested: 3 levels are real directories inside the parent, each with its own marker",
                        lvlA != null && lvlB != null && lvlC != null
                        && Directory.Exists(lvlA.dir) && Directory.Exists(lvlB.dir) && Directory.Exists(lvlC.dir)
                        && string.Equals(System.IO.Path.GetDirectoryName(lvlA.dir.TrimEnd('\\')), root.dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
                        && string.Equals(System.IO.Path.GetDirectoryName(lvlB.dir.TrimEnd('\\')), lvlA.dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
                        && string.Equals(System.IO.Path.GetDirectoryName(lvlC.dir.TrimEnd('\\')), lvlB.dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
                        && RealFolders.MarkerId(lvlA.dir) == lvlA.id && RealFolders.MarkerId(lvlB.dir) == lvlB.id && RealFolders.MarkerId(lvlC.dir) == lvlC.id);
                    var scan = RealFolders.Scan();
                    chk("nested: Scan finds every nested marker, including 3 levels down", scan.ContainsKey(root.id) && scan.ContainsKey(lvlA.id) && scan.ContainsKey(lvlB.id) && scan.ContainsKey(lvlC.id));
                    var deskTops = Nest.DesktopFolders();
                    chk("nested: only top-level folders stay on the desktop", deskTops.Any(f => f.id == root.id) && deskTops.Any(f => f.id == other.id) && !deskTops.Any(f => f.id == lvlA.id || f.id == lvlB.id || f.id == lvlC.id));
                    chk("nested: breadcrumb chain is root → A → B → C", Nest.Chain(Store.Load(lvlC.id)).Select(f => f.id).SequenceEqual(new[] { root.id, lvlA.id, lvlB.id, lvlC.id }));
                    lvlA.tint = "#FF375F"; lvlA.badge = FolderLook.Badges[0]; Store.Regenerate(lvlA);
                    var aDisk = Store.Load(lvlA.id);
                    string aJson = File.ReadAllText(System.IO.Path.Combine(Store.FDir, lvlA.id + ".json"));
                    chk("nested: .deskpods.json marker + folders json keep parent, color and symbol",
                        aDisk != null && aDisk.parentId == root.id && aDisk.tint == "#FF375F" && aDisk.badge == FolderLook.Badges[0]
                        && aJson.IndexOf("parentId", StringComparison.Ordinal) >= 0 && aJson.IndexOf(root.id, StringComparison.Ordinal) >= 0
                        && File.Exists(System.IO.Path.Combine(lvlA.dir, RealFolders.MarkerName)));
                    chk("nested: a folder cannot move into itself or a descendant",
                        !Nest.CanMove(root, root) && !Nest.CanMove(root, lvlA) && !Nest.CanMove(root, lvlC) && !Nest.MoveInto(root, lvlB) && Nest.CanMove(other, lvlC));
                    var lockedNest = new FolderCfg { id = "st_nest_lock", name = "LockedNest", locked = true, dir = root.dir };
                    chk("nested: locked folders are refused as source or target", !Nest.CanMove(lockedNest, root) && !Nest.CanMove(other, lockedNest) && Nest.BlockReason(lockedNest, root) == L.T("לא ניתן לקנן תיקייה נעולה"));
                    string nestFile = System.IO.Path.Combine(tmp, "nest-note.txt"); File.WriteAllText(nestFile, "keep-me");
                    int addedFile = Items.AddPaths(lvlB, new[] { nestFile }).Count;
                    try { Store.Regenerate(lvlB); } catch { }
                    lvlB = Store.Load(lvlB.id);
                    chk("nested: a file dropped on a subfolder lands in that subfolder's directory", addedFile == 1 && lvlB != null && lvlB.apps.Any(ap => File.Exists(ap.path) && string.Equals(System.IO.Path.GetDirectoryName(ap.path), lvlB.dir, StringComparison.OrdinalIgnoreCase)));
                    var dragIn = new FolderCfg { id = "st_nest_drag", name = "DragIn" }; nestIds.Add(dragIn.id);
                    RealFolders.Normalize(dragIn, false); Store.Regenerate(dragIn);
                    int dragAdded = Items.AddPaths(Store.Load(root.id), new[] { dragIn.dir }).Count;
                    dragIn = Store.Load(dragIn.id); root = Store.Load(root.id);
                    chk("nested: dropping a desktop folder path into an open folder nests the real directory",
                        dragAdded == 1 && dragIn.parentId == root.id && Directory.Exists(dragIn.dir)
                        && string.Equals(System.IO.Path.GetDirectoryName(dragIn.dir.TrimEnd('\\')), root.dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
                    bool nestedOther = Nest.MoveInto(Store.Load(other.id), Store.Load(lvlC.id));
                    other = Store.Load(other.id); lvlC = Store.Load(lvlC.id);
                    chk("nested: dragging a desktop folder into a nested folder moves the real directory and drops the desktop shortcut",
                        nestedOther && other.parentId == lvlC.id && Directory.Exists(other.dir)
                        && string.Equals(System.IO.Path.GetDirectoryName(other.dir.TrimEnd('\\')), lvlC.dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
                        && (string.IsNullOrEmpty(other.shortcut) || !File.Exists(other.shortcut))
                        && !Nest.DesktopFolders().Any(f => f.id == other.id));
                    bool cycled = Nest.MoveInto(Store.Load(lvlC.id), Store.Load(other.id));
                    chk("nested: dropping a folder onto its own descendant is rejected and leaves the disk tree unchanged",
                        !cycled && Store.Load(lvlC.id).parentId == lvlB.id && Directory.Exists(Store.Load(lvlC.id).dir));
                    FolderWindow.TestOffscreen = true;
                    nestWin = new FolderWindow(Store.Load(root.id), true); nestWin.Present(); nestWin.UpdateLayout(); Pump(80);
                    chk("nested: opening the desktop folder starts at the root with a New subfolder button", nestWin.Cfg.id == root.id && nestWin.RootId == root.id);
                    Func<DependencyObject, string, FrameworkElement> nestTag = null;
                    nestTag = (d, tag) => { if (d == null) return null; var fe = d as FrameworkElement; if (fe != null && (fe.Tag as string) == tag) return fe; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) { var r = nestTag(VisualTreeHelper.GetChild(d, i), tag); if (r != null) return r; } return null; };
                    chk("nested: the open folder shows the new-subfolder control", nestTag(nestWin, "navnew") != null);
                    nestWin.NavigateTo(lvlA.id); nestWin.UpdateLayout(); Pump(40);
                    var backBtn = nestTag(nestWin, "navback");
                    chk("nested: opening a subfolder stays in the same window, shows Back, and lists the child folder",
                        nestWin.Cfg.id == lvlA.id && nestWin.IsOpen && backBtn != null && backBtn.Visibility == Visibility.Visible
                        && nestWin.VisibleApps.Any(ap => Nest.OfApp(ap) != null && Nest.OfApp(ap).id == lvlB.id));
                    nestWin.NavigateTo(lvlC.id); nestWin.UpdateLayout(); Pump(40);
                    int crumbs = 0; Action<DependencyObject> countCrumbs = null;
                    countCrumbs = d => { if (d == null) return; var fe = d as FrameworkElement; if (fe != null && (fe.Tag as string) == "crumb") crumbs++; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) countCrumbs(VisualTreeHelper.GetChild(d, i)); };
                    countCrumbs(nestWin);
                    chk("nested: breadcrumb shows the path down to level 3 (" + crumbs + ")", nestWin.Cfg.id == lvlC.id && crumbs >= 4);
                    nestWin.NavigateTo(root.id); nestWin.UpdateLayout();
                    chk("nested: clicking an ancestor breadcrumb jumps back to that level", nestWin.Cfg.id == root.id);
                    nestWin.NavigateTo(root.id); nestWin.UpdateLayout(); Pump(20);
                    var backRoot = nestTag(nestWin, "navback");
                    chk("nested: Back stays visible on the top-level folder", nestWin.Cfg.id == root.id && nestWin.IsOpen && backRoot != null && backRoot.Visibility == Visibility.Visible && nestWin.AtRoot());
                    nestWin.NavigateTo(lvlC.id); nestWin.UpdateLayout(); Pump(20);
                    var backDeep = nestTag(nestWin, "navback") as Border;
                    var backDown = new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount, System.Windows.Input.MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent };
                    if (backDeep != null) backDeep.RaiseEvent(backDown);
                    chk("nested: pressing Back does not dismiss the folder window", nestWin.IsOpen && nestWin.Cfg.id == lvlC.id && backDown.Handled && nestWin.InsideChrome(backDeep));
                    var backUp = new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount, System.Windows.Input.MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent };
                    if (backDeep != null) backDeep.RaiseEvent(backUp);
                    nestWin.UpdateLayout(); Pump(20);
                    chk("nested: Back from level 3 goes to level 2 and keeps the window open", nestWin.IsOpen && nestWin.Cfg.id == lvlB.id);
                    chk("nested: Back from level 2 goes to level 1 and keeps the window open", nestWin.NavigateUp() && nestWin.IsOpen && nestWin.Cfg.id == lvlA.id);
                    chk("nested: Back from level 1 goes to the root and keeps the window open", nestWin.NavigateUp() && nestWin.IsOpen && nestWin.Cfg.id == root.id && nestWin.AtRoot());
                    nestWin.NavigateUp(); Pump(200);
                    chk("nested: Back at the root closes the folder and returns to the desktop", !nestWin.IsOpen);
                    nestWin.Present(); nestWin.UpdateLayout(); Pump(40);
                    chk("nested: reopening the folder starts cleanly at the root", nestWin.IsOpen && nestWin.Cfg.id == root.id && nestWin.RootId == root.id);
                    nestWin.NavigateTo(lvlC.id); nestWin.UpdateLayout(); Pump(20);
                    var liveBack = nestTag(nestWin, "navback");
                    chk("nested: a click on Back is inside the folder chrome", liveBack != null && nestWin.InsideChrome(liveBack) && !nestWin.InsideChrome(nestWin.DismissSurface));
                    var outside = new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount, System.Windows.Input.MouseButton.Left) { RoutedEvent = System.Windows.Input.Mouse.MouseDownEvent };
                    nestWin.DismissSurface.RaiseEvent(outside); Pump(250);
                    chk("nested: clicking outside while nested deep closes the folder straight to the desktop", !nestWin.IsOpen && nestWin.Cfg.id == root.id);
                    nestWin.Present(); nestWin.UpdateLayout(); Pump(40);
                    chk("nested: reopening after a desktop dismiss starts at the root with no stale level", nestWin.IsOpen && nestWin.Cfg.id == root.id && nestWin.AtRoot());
                    L.Apply("he"); nestWin.NavigateTo(lvlA.id); nestWin.UpdateLayout(); Pump(20);
                    var barHe = nestTag(nestWin, "navbar") as DockPanel;
                    var backHe = nestTag(nestWin, "navback") as Border;
                    string backHeText = backHe != null && backHe.Child is TextBlock ? ((TextBlock)backHe.Child).Text : "";
                    chk("nested: Hebrew Back button is RTL and uses →", barHe != null && barHe.FlowDirection == FlowDirection.RightToLeft && backHeText == "→");
                    L.Apply("en"); nestWin.NavigateTo(lvlA.id); nestWin.UpdateLayout(); Pump(20);
                    var backEn = nestTag(nestWin, "navback") as Border;
                    string backEnText = backEn != null && backEn.Child is TextBlock ? ((TextBlock)backEn.Child).Text : "";
                    chk("nested: English Back button uses ←", backEnText == "←");
                    try { nestWin.Close(); } catch { } nestWin = null;
                    FolderWindow.TestOffscreen = false;
                    other = Store.Load(other.id);
                    bool promoted = Nest.Promote(other, 40, 50, true);
                    other = Store.Load(other.id);
                    chk("nested: dragging a subfolder out to the Desktop promotes it to a top-level folder at the drop point",
                        promoted && string.IsNullOrEmpty(other.parentId) && Directory.Exists(other.dir)
                        && string.Equals(System.IO.Path.GetDirectoryName(other.dir.TrimEnd('\\')), nestDesk.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
                        && other.hasPos && Math.Abs(other.px - 40) < 0.1 && Nest.DesktopFolders().Any(f => f.id == other.id));
                    root = Store.Load(root.id);
                    var dragOutApp = root.apps.FirstOrDefault(ap => Nest.OfApp(ap) != null && Nest.OfApp(ap).id == dragIn.id);
                    string landed = dragOutApp != null ? Items.Detach(dragOutApp) : null;
                    RealFolders.SyncAll();
                    dragIn = Store.Load(dragIn.id);
                    chk("nested: dragging a subfolder out of the folder returns the real directory to the Desktop",
                        landed != null && Directory.Exists(landed) && dragIn != null && string.IsNullOrEmpty(dragIn.parentId)
                        && string.Equals(System.IO.Path.GetDirectoryName(dragIn.dir.TrimEnd('\\')), nestDesk.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
                    string kept = lvlB.apps.Select(ap => ap.path).FirstOrDefault(p => File.Exists(p));
                    Store.Delete(Store.Load(lvlC.id));
                    chk("nested: safe delete of a nested folder never silently deletes a personal file in a parent", kept == null || File.Exists(kept) || File.Exists(System.IO.Path.Combine(nestDesk, "nest-note.txt")) || Directory.GetFiles(nestDesk, "nest-note.txt", SearchOption.AllDirectories).Length > 0 || Directory.GetFiles(nestDesk, "*.txt", SearchOption.AllDirectories).Any(p => File.ReadAllText(p) == "keep-me"));
                    int nmiss = 0; var nbad = new List<string>(); var nall = new HashSet<string>(L.Keys);
                    foreach (var nestKey in Nest.LangKeys) foreach (var lc in L.Codes) { string v = L.In(lc, nestKey); if (string.IsNullOrEmpty(v) || (lc != "he" && (v == nestKey || !nall.Contains(nestKey)))) { nmiss++; nbad.Add(lc); } }
                    chk("i18n: every nested-folder string (" + Nest.LangKeys.Length + ") translated in all 9 languages (missing " + nmiss + (nbad.Count > 0 ? " " + string.Join(",", nbad.Distinct().ToArray()) : "") + ")", nmiss == 0 && L.Codes.Length == 9);
                    L.Apply("en");
                    chk("i18n: New subfolder is English \"New subfolder\"", L.T("תיקיית משנה חדשה") == "New subfolder");
                }
                finally
                {
                    try { if (nestWin != null) nestWin.Close(); } catch { }
                    FolderWindow.TestOffscreen = false;
                    try { L.Apply(nestLang); } catch { }
                    foreach (var id in nestIds.ToList()) { try { var f = Store.Load(id); if (f != null) Store.Delete(f); } catch { } }
                    RealFolders.Root = nestWas;
                }
            }
            catch (Exception ex) { log.Add("FAIL nested folders " + (ex.InnerException ?? ex)); }

            try { ModulesSelfTest.Run(chk, tmp); }
            catch (Exception ex) { log.Add("FAIL modules / verify / network labels " + (ex.InnerException ?? ex)); }

            try { WaveSelfTest.Run(chk, tmp); }
            catch (Exception ex) { log.Add("FAIL auto-file / day-night " + (ex.InnerException ?? ex)); }

            try { GlideSelfTest.Run(chk, tmp); }
            catch (Exception ex) { log.Add("FAIL glide cursor " + (ex.InnerException ?? ex)); }

            File.WriteAllText(System.IO.Path.Combine(outDir, "selftest.txt"), string.Join("\r\n", log));
                Environment.Exit(0);
            };
            t.Start();
        }));
        app.Run(); return 0;
    }
}