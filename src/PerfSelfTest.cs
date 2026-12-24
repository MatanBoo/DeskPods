using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Interop;

// Focused checks for lazy module load, idle cache trim, covered-desktop throttling, and the thin --guard path.
static class PerfSelfTest
{
    public static void Run(Action<string, bool> chk, string tmp)
    {
        chk("guard args: --guard <pid> is the thin watchdog path", ThinGuard.IsGuardArgs(new[] { "--guard", "16452" }) && !ThinGuard.IsGuardArgs(new[] { "--host" }) && !ThinGuard.IsGuardArgs(new[] { "--guard" }));
        chk("covered desktop: a maximized or fullscreen foreign window covers the desktop",
            IdlePower.WindowCoversDesktop(true, false, false, "Notepad", false, true)
            && IdlePower.WindowCoversDesktop(true, false, false, "Chrome_WidgetWin_1", true, false));
        chk("covered desktop: the desktop, taskbar, minimized windows and DeskPods itself do not count as covering",
            !IdlePower.WindowCoversDesktop(true, false, false, "Progman", true, true)
            && !IdlePower.WindowCoversDesktop(true, false, false, "Shell_TrayWnd", true, true)
            && !IdlePower.WindowCoversDesktop(true, true, false, "Notepad", false, true)
            && !IdlePower.WindowCoversDesktop(true, false, true, "HwndWrapper", true, true)
            && !IdlePower.WindowCoversDesktop(true, false, false, "Notepad", false, false));

        string oldDir = Modules.DirOverride, oldState = Modules.StateOverride;
        bool oldSkip = Modules.SkipLoadForTest;
        try
        {
            Modules.SkipLoadForTest = false;
            Modules.ResetForTest();
            Modules.Boot();
            chk("lazy modules: Boot seeds files and leaves every DLL unloaded", Modules.LoadedCount == 0 && Modules.Present(Modules.Folders) && Modules.Active(Modules.Search) && Modules.Active(Modules.Community));
            chk("lazy modules: Search stays unloaded until it is asked for", !Modules.IsLoaded(Modules.Search));
            bool search = Modules.Ensure(Modules.Search);
            chk("lazy modules: Ensure loads only the requested DLL", search && Modules.IsLoaded(Modules.Search) && !Modules.IsLoaded(Modules.Community) && !Modules.IsLoaded(Modules.Games));
            chk("lazy modules: a disabled module stays unloaded even after Ensure", DisableKeepsUnloaded());
            Modules.EnsureAll();
            chk("lazy modules: EnsureAll still loads every enabled module (disable / delete semantics unchanged)", Modules.IsLoaded(Modules.Folders) && Modules.IsLoaded(Modules.Widgets) && Modules.Active(Modules.Folders));
        }
        finally
        {
            Modules.DirOverride = oldDir; Modules.StateOverride = oldState; Modules.SkipLoadForTest = oldSkip;
            Modules.ResetForTest();
            Modules.Boot();
            Modules.EnsureAll();
        }

        try
        {
            int before = IconCache.Count;
            var ic = IconCache.Get(@"C:\Windows\notepad.exe", 48);
            chk("idle cache: an icon is stored and reused", ic != null && IconCache.Count >= Math.Max(1, before));
            IconCache.TrimIdle();
            chk("idle cache: trim keeps the cache bounded and does not throw", IconCache.Count <= IconCacheOpt.Cap);
        }
        catch (Exception ex) { chk("idle cache: " + ex.Message, false); }

        chk("idle trim: Native.TrimIdle is safe to call while the process is idle", TrimSafe());

        LeakCycles(chk);

        GuardRam(chk);
    }

    static bool DisableKeepsUnloaded()
    {
        try
        {
            Modules.SetEnabled(Modules.Community, false);
            bool unloaded = !Modules.Active(Modules.Community) && !Modules.Ensure(Modules.Community) && !Modules.IsLoaded(Modules.Community);
            Modules.SetEnabled(Modules.Community, true);
            return unloaded && Modules.Active(Modules.Community);
        }
        catch { try { Modules.SetEnabled(Modules.Community, true); } catch { } return false; }
    }

    static bool TrimSafe()
    {
        try { Native.TrimIdle(false); return true; } catch { return false; }
    }

    // Repeated icon extract + folder-tile render + idle trim. A leak shows up as GDI / USER / handles
    // / private bytes that keep climbing after the second batch, even after a full collect.
    static void LeakCycles(Action<string, bool> chk)
    {
        try
        {
            var cfg = new FolderCfg { id = "leak", name = "leak", apps = new List<AppCfg> { new AppCfg { name = "notepad", path = @"C:\Windows\notepad.exe" } } };
            Action cycle = () =>
            {
                Native.GetIcon(@"C:\Windows\notepad.exe", 48);
                IconCache.Get(@"C:\Windows\notepad.exe", 48);
                FolderLook.Render(160, cfg, "#0A84FF");
                IconCache.TrimIdle();
            };
            for (int i = 0; i < 6; i++) cycle();
            Native.TrimIdle(false);
            uint gdiA = Native.GdiCount(), userA = Native.UserCount();
            int hA = Process.GetCurrentProcess().HandleCount;
            double privA = Process.GetCurrentProcess().PrivateMemorySize64 / 1048576.0;
            for (int i = 0; i < 24; i++) cycle();
            Native.TrimIdle(false);
            uint gdiB = Native.GdiCount(), userB = Native.UserCount();
            int hB = Process.GetCurrentProcess().HandleCount;
            double privB = Process.GetCurrentProcess().PrivateMemorySize64 / 1048576.0;
            for (int i = 0; i < 24; i++) cycle();
            Native.TrimIdle(false);
            uint gdiC = Native.GdiCount(), userC = Native.UserCount();
            int hC = Process.GetCurrentProcess().HandleCount;
            double privC = Process.GetCurrentProcess().PrivateMemorySize64 / 1048576.0;
            chk("leak: GDI handles stay bounded across refresh/idle cycles (A " + gdiA + ", B " + gdiB + ", C " + gdiC + ")",
                gdiC <= gdiA + 16 && gdiC <= gdiB + 8);
            chk("leak: USER handles stay bounded across refresh/idle cycles (A " + userA + ", B " + userB + ", C " + userC + ")",
                userC <= userA + 10 && userC <= userB + 6);
            chk("leak: process handles stay bounded across refresh/idle cycles (A " + hA + ", B " + hB + ", C " + hC + ")",
                hC <= hA + 40 && hC <= hB + 20);
            chk("leak: private memory does not steadily grow across refresh/idle cycles (A " + privA.ToString("0.00") + " MB, B " + privB.ToString("0.00") + " MB, C " + privC.ToString("0.00") + " MB)",
                privC <= privA + 8 && privC <= privB + 3);
        }
        catch (Exception ex) { chk("leak: refresh/idle cycles " + ex.Message, false); }
    }

    static void GuardRam(Action<string, bool> chk)
    {
        Process dummy = null, guard = null;
        try
        {
            dummy = Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 30 127.0.0.1 >nul") { UseShellExecute = false, CreateNoWindow = true });
            if (dummy == null) { chk("guard: dummy process started", false); return; }
            string exe = Store.Exe;
            guard = Process.Start(new ProcessStartInfo(exe, "--guard " + dummy.Id) { UseShellExecute = false, CreateNoWindow = true });
            if (guard == null) { chk("guard: --guard process started", false); return; }
            Thread.Sleep(1800);
            if (guard.HasExited) { chk("guard: --guard stayed alive while the watched process was running", false); return; }
            guard.Refresh();
            bool wpf = false, drawing = false, forms = false, module = false;
            try
            {
                foreach (ProcessModule m in guard.Modules)
                {
                    string n = (m.ModuleName ?? "").ToLowerInvariant();
                    if (n.IndexOf("presentationframework") >= 0 || n.IndexOf("presentationcore") >= 0 || n.IndexOf("windowsbase") >= 0) wpf = true;
                    if (n.IndexOf("system.drawing") >= 0) drawing = true;
                    if (n.IndexOf("system.windows.forms") >= 0) forms = true;
                    if (n.StartsWith("deskpods.") && n.EndsWith(".dll")) module = true;
                }
            }
            catch (Exception ex) { chk("guard: module list readable (" + ex.Message + ")", false); }
            chk("guard: --guard does not load WPF, WinForms, GDI+ or module DLLs", !wpf && !drawing && !forms && !module);
            double priv = guard.PrivateMemorySize64 / 1048576.0;
            double ws = guard.WorkingSet64 / 1048576.0;
            // PrivateMemorySize64 is committed private bytes (CLR floor is ~12 MB on .NET Framework 4).
            // The old --guard Total WS was ~38 MB because WPF was loaded; a thin guard stays well below that.
            chk("guard: --guard stays slim without WPF (private " + priv.ToString("0.00") + " MB, working set " + ws.ToString("0.00") + " MB)", priv > 0.5 && priv < 18 && ws < 28);
        }
        catch (Exception ex) { chk("guard: thin path " + ex.Message, false); }
        finally
        {
            try { if (guard != null && !guard.HasExited) guard.Kill(); } catch { }
            try { if (dummy != null && !dummy.HasExited) dummy.Kill(); } catch { }
            try { if (dummy != null) dummy.Dispose(); } catch { }
            try { if (guard != null) guard.Dispose(); } catch { }
        }
    }

    static void Pump(int ms)
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        var t = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(ms) };
        t.Tick += (s, e) => { t.Stop(); frame.Continue = false; };
        t.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }

    // 24 closed folder tiles: compare the old full WPF AllowsTransparency windows with the layered HWNDs.
    public static void FolderTiles(Action<string, bool> chk, Action<string> info)
    {
        var wpf = new List<Window>();
        var tiles = new List<Widget>();
        HostApp host = null;
        try
        {
            Native.TrimIdle(false);
            Pump(40);
            uint gdi0 = Native.GdiCount();
            uint user0 = Native.UserCount();
            double priv0 = Native.PrivateBytesMb();
            double ws0 = Native.PrivateWorkingSetMb();

            for (int i = 0; i < 24; i++)
            {
                var w = new Window
                {
                    WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
                    ShowInTaskbar = false, ShowActivated = false, ResizeMode = ResizeMode.NoResize,
                    Width = 108, Height = 124, Left = -20000, Top = i * 4, Title = "wpf-tile-" + i
                };
                var img = new Image { Width = 72, Height = 72, Effect = new DropShadowEffect { BlurRadius = 10, ShadowDepth = 3, Opacity = 0.45 } };
                w.Content = img;
                w.Show();
                wpf.Add(w);
            }
            Pump(80);
            Native.TrimIdle(false);
            uint gdiW = Native.GdiCount();
            uint userW = Native.UserCount();
            double privW = Native.PrivateBytesMb();
            double wsW = Native.PrivateWorkingSetMb();
            foreach (var w in wpf) { try { w.Close(); } catch { } }
            wpf.Clear();
            Pump(40);
            Native.TrimIdle(false);
            uint gdiAfterWpf = Native.GdiCount();
            double privAfterWpf = Native.PrivateBytesMb();
            if (info != null) info("INFO 24 WPF windows after close: GDI " + gdiAfterWpf + " private " + privAfterWpf.ToString("0.00") + " MB");

            host = new HostApp(Application.Current);
            for (int i = 0; i < 24; i++)
            {
                var cfg = new FolderCfg { id = "bench_tile_" + i, name = "Folder " + i, hasPos = true, px = -20000, py = i * 4 };
                var tile = new Widget(host, cfg, i);
                tile.ShowActivated = false; tile.Left = -20000; tile.Top = i * 4;
                tile.Show();
                tiles.Add(tile);
            }
            Pump(80);
            Native.TrimIdle(false);
            uint gdiL = Native.GdiCount();
            uint userL = Native.UserCount();
            double privL = Native.PrivateBytesMb();
            double wsL = Native.PrivateWorkingSetMb();

            int layered = 0, hwnds = 0;
            foreach (var tile in tiles)
            {
                if (tile.Hwnd == IntPtr.Zero) continue;
                hwnds++;
                if ((Native.GetWindowLong(tile.Hwnd, -20) & 0x80000) != 0) layered++;
            }

            if (info != null)
            {
                info("INFO 24-folder baseline: GDI " + gdi0 + " USER " + user0 + " private " + priv0.ToString("0.00") + " MB privateWS " + ws0.ToString("0.00") + " MB");
                info("INFO 24 WPF AllowsTransparency windows: GDI " + gdiW + " (+" + ((int)gdiW - (int)gdi0) + ") USER " + userW + " (+" + ((int)userW - (int)user0) + ") private " + privW.ToString("0.00") + " MB (+" + (privW - priv0).ToString("0.00") + ") privateWS " + wsW.ToString("0.00") + " MB (+" + (wsW - ws0).ToString("0.00") + ")");
                info("INFO 24 layered folder tiles: GDI " + gdiL + " (+" + ((int)gdiL - (int)gdi0) + ") USER " + userL + " (+" + ((int)userL - (int)user0) + ") private " + privL.ToString("0.00") + " MB (+" + (privL - priv0).ToString("0.00") + ") privateWS " + wsL.ToString("0.00") + " MB (+" + (wsL - ws0).ToString("0.00") + ")");
            }

            chk("24-folder tiles: every closed folder is a WS_EX_LAYERED HWND (" + layered + "/" + hwnds + ")", hwnds == 24 && layered == 24);
            chk("24-folder tiles: layered HWNDs use fewer GDI objects than 24 WPF windows (layered +" + ((int)gdiL - (int)gdi0) + ", WPF +" + ((int)gdiW - (int)gdi0) + ")",
                ((int)gdiL - (int)gdi0) < ((int)gdiW - (int)gdi0) || ((int)gdiL - (int)gdi0) <= 8);
            chk("24-folder tiles: layered HWNDs commit less private memory than 24 WPF windows (layered +" + (privL - priv0).ToString("0.00") + " MB, WPF +" + (privW - priv0).ToString("0.00") + " MB)",
                (privL - priv0) < (privW - priv0) + 1.0);
            chk("24-folder tiles: 24 closed layered tiles stay bounded (private +" + (privL - priv0).ToString("0.00") + " MB, privateWS +" + (wsL - ws0).ToString("0.00") + " MB, GDI +" + ((int)gdiL - (int)gdi0) + ")",
                (privL - priv0) < 48 && (wsL - ws0) < 40 && ((int)gdiL - (int)gdi0) <= 32);

            foreach (var tile in tiles) { try { tile.Close(); } catch { } }
            tiles.Clear();
            host = null;
            HostApp.Current = null;
            TilePainter.ReleaseScratch();
            Pump(40);
            Native.TrimIdle(false);
            uint gdiZ = Native.GdiCount();
            double privZ = Native.PrivateBytesMb();
            if (info != null) info("INFO 24-folder after close: GDI " + gdiZ + " private " + privZ.ToString("0.00") + " MB");
            chk("24-folder tiles: closing 24 layered tiles releases GDI / private memory (GDI " + gdiZ + " vs baseline " + gdi0 + ", private " + privZ.ToString("0.00") + " vs " + priv0.ToString("0.00") + " MB)",
                gdiZ <= gdi0 + 16 && privZ <= priv0 + 12);
        }
        catch (Exception ex) { chk("24-folder tiles: benchmark " + (ex.InnerException ?? ex), false); }
        finally
        {
            foreach (var w in wpf) { try { w.Close(); } catch { } }
            foreach (var tile in tiles) { try { tile.Close(); } catch { } }
            try { HostApp.Current = null; } catch { }
        }
    }
}
