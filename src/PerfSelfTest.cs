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

    static void Snap(out uint gdi, out uint user, out double priv, out double ws)
    {
        Native.TrimIdle(false);
        Pump(40);
        gdi = Native.GdiCount();
        user = Native.UserCount();
        priv = Native.PrivateBytesMb();
        ws = Native.PrivateWorkingSetMb();
    }

    // 24 closed folder tiles: compare the old full WPF AllowsTransparency windows with the layered HWNDs.
    // Each leg uses a fresh baseline taken immediately before that leg. Closing 24 WPF windows on this
    // runner leaves leftover GDI, and headless WPF does not allocate hardware D3D surfaces, so layered
    // tiles must not be scored against the pre-WPF snapshot or against WPF private-bytes deltas.
    public static void FolderTiles(Action<string, bool> chk, Action<string> info)
    {
        var wpf = new List<Window>();
        var tiles = new List<Widget>();
        HostApp host = null;
        Widget warm = null;
        try
        {
            uint gdiW0, userW0; double privW0, wsW0;
            Snap(out gdiW0, out userW0, out privW0, out wsW0);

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
            uint gdiW, userW; double privW, wsW;
            Snap(out gdiW, out userW, out privW, out wsW);
            foreach (var w in wpf) { try { w.Close(); } catch { } }
            wpf.Clear();
            uint gdiAfterWpf, userAfterWpf; double privAfterWpf, wsAfterWpf;
            Snap(out gdiAfterWpf, out userAfterWpf, out privAfterWpf, out wsAfterWpf);
            if (info != null) info("INFO 24 WPF windows after close: GDI " + gdiAfterWpf + " (+" + ((int)gdiAfterWpf - (int)gdiW0) + ") USER " + userAfterWpf + " private " + privAfterWpf.ToString("0.00") + " MB privateWS " + wsAfterWpf.ToString("0.00") + " MB");

            host = new HostApp(Application.Current);
            warm = new Widget(host, new FolderCfg { id = "bench_tile_warm", name = "Warm", hasPos = true, px = -20000, py = 0 }, 0);
            warm.ShowActivated = false; warm.Left = -20000; warm.Top = 0;
            warm.Show();
            try { warm.Close(); } catch { }
            warm = null;
            TilePainter.ReleaseScratch();

            uint gdiL0, userL0; double privL0, wsL0;
            Snap(out gdiL0, out userL0, out privL0, out wsL0);

            for (int i = 0; i < 24; i++)
            {
                var cfg = new FolderCfg { id = "bench_tile_" + i, name = "Folder " + i, hasPos = true, px = -20000, py = i * 4 };
                var tile = new Widget(host, cfg, i);
                tile.ShowActivated = false; tile.Left = -20000; tile.Top = i * 4;
                tile.Show();
                tiles.Add(tile);
            }
            Pump(80);
            uint gdiL, userL; double privL, wsL;
            Snap(out gdiL, out userL, out privL, out wsL);

            int layered = 0, hwnds = 0;
            foreach (var tile in tiles)
            {
                if (tile.Hwnd == IntPtr.Zero) continue;
                hwnds++;
                if ((Native.GetWindowLong(tile.Hwnd, -20) & 0x80000) != 0) layered++;
            }

            int gdiWDelta = (int)gdiW - (int)gdiW0, userWDelta = (int)userW - (int)userW0;
            int gdiLDelta = (int)gdiL - (int)gdiL0, userLDelta = (int)userL - (int)userL0;
            double privLDelta = privL - privL0, wsLDelta = wsL - wsL0;

            if (info != null)
            {
                info("INFO 24 WPF baseline: GDI " + gdiW0 + " USER " + userW0 + " private " + privW0.ToString("0.00") + " MB privateWS " + wsW0.ToString("0.00") + " MB");
                info("INFO 24 WPF AllowsTransparency windows: GDI " + gdiW + " (+" + gdiWDelta + ") USER " + userW + " (+" + userWDelta + ") private " + privW.ToString("0.00") + " MB (+" + (privW - privW0).ToString("0.00") + ") privateWS " + wsW.ToString("0.00") + " MB (+" + (wsW - wsW0).ToString("0.00") + ")");
                info("INFO 24 layered baseline: GDI " + gdiL0 + " USER " + userL0 + " private " + privL0.ToString("0.00") + " MB privateWS " + wsL0.ToString("0.00") + " MB");
                info("INFO 24 layered folder tiles: GDI " + gdiL + " (+" + gdiLDelta + ") USER " + userL + " (+" + userLDelta + ") private " + privL.ToString("0.00") + " MB (+" + privLDelta.ToString("0.00") + ") privateWS " + wsL.ToString("0.00") + " MB (+" + wsLDelta.ToString("0.00") + ")");
            }

            chk("24-folder tiles: every closed folder is a WS_EX_LAYERED HWND (" + layered + "/" + hwnds + ")", hwnds == 24 && layered == 24);
            chk("24-folder tiles: layered HWNDs use far fewer GDI objects than 24 WPF windows (layered +" + gdiLDelta + ", WPF +" + gdiWDelta + ")",
                gdiLDelta < gdiWDelta && gdiLDelta <= 32);
            chk("24-folder tiles: layered HWNDs use far fewer USER objects than 24 WPF windows (layered +" + userLDelta + ", WPF +" + userWDelta + ")",
                userLDelta < userWDelta && userLDelta <= 32);
            chk("24-folder tiles: 24 closed layered tiles stay bounded (private +" + privLDelta.ToString("0.00") + " MB, privateWS +" + wsLDelta.ToString("0.00") + " MB, GDI +" + gdiLDelta + ")",
                privLDelta < 8 && wsLDelta < 8 && gdiLDelta <= 32);

            foreach (var tile in tiles) { try { tile.Close(); } catch { } }
            tiles.Clear();
            TilePainter.ReleaseScratch();
            uint gdiZ, userZ; double privZ, wsZ;
            Snap(out gdiZ, out userZ, out privZ, out wsZ);
            int gdiCloseDelta = (int)gdiZ - (int)gdiL0;
            if (info != null) info("INFO 24-folder after close: GDI " + gdiZ + " (+" + gdiCloseDelta + " vs layered baseline " + gdiL0 + ") USER " + userZ + " private " + privZ.ToString("0.00") + " MB privateWS " + wsZ.ToString("0.00") + " MB");
            chk("24-folder tiles: closing 24 layered tiles releases GDI / private memory (GDI " + gdiZ + " vs layered baseline " + gdiL0 + ", private " + privZ.ToString("0.00") + " vs " + privL0.ToString("0.00") + " MB)",
                gdiZ <= gdiL0 + 8 && privZ <= privL0 + 8);

            host = null;
            HostApp.Current = null;
        }
        catch (Exception ex) { chk("24-folder tiles: benchmark " + (ex.InnerException ?? ex), false); }
        finally
        {
            foreach (var w in wpf) { try { w.Close(); } catch { } }
            try { if (warm != null) warm.Close(); } catch { }
            foreach (var tile in tiles) { try { tile.Close(); } catch { } }
            try { TilePainter.ReleaseScratch(); } catch { }
            try { HostApp.Current = null; } catch { }
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr wp, IntPtr lp);
    static IntPtr ClientLp(int x, int y) { return (IntPtr)((y << 16) | (x & 0xFFFF)); }
    static bool SameRect(Native.RECT a, Native.RECT b) { return a.l == b.l && a.t == b.t && a.r == b.r && a.b == b.b; }
    static string RectText(Native.RECT r) { return r.l + "," + r.t + " " + (r.r - r.l) + "x" + (r.b - r.t); }

    // Clicking a closed layered tile must not move or resize the HWND, including a 1-2 px pointer jitter.
    public static void ClickRect(Action<string, bool> chk)
    {
        HostApp host = null;
        Widget tile = null;
        try
        {
            host = new HostApp(Application.Current);
            var cfg = new FolderCfg { id = "bench_click_rect", name = "Click", hasPos = true, px = -20000, py = 40 };
            tile = new Widget(host, cfg, 0);
            tile.ShowActivated = false; tile.Left = -20000; tile.Top = 40;
            tile.Show();
            Pump(40);
            chk("folder tile paint: first UpdateLayeredWindow returns true and the DIB has visible alpha (" + TilePainter.LastVisiblePixels + " px)", TilePainter.LastBlitOk && TilePainter.LastVisiblePixels > 0);
            Native.RECT before, afterHover, afterDown, afterJitter, afterUp;
            if (tile.Hwnd == IntPtr.Zero || !Native.GetWindowRect(tile.Hwnd, out before))
            {
                chk("folder tile click: layered HWND stays put (no HWND)", false);
                return;
            }
            SendMessage(tile.Hwnd, 0x200, IntPtr.Zero, ClientLp(20, 20));   // WM_MOUSEMOVE
            Pump(80);
            chk("folder tile paint: hover UpdateLayeredWindow returns true and the DIB has visible alpha (" + TilePainter.LastVisiblePixels + " px, blit " + TilePainter.LastBlitOk + ", hovered " + tile.IsHovered + ")", TilePainter.LastBlitOk && TilePainter.LastVisiblePixels > 0 && tile.IsHovered);
            Native.GetWindowRect(tile.Hwnd, out afterHover);
            SendMessage(tile.Hwnd, 0x201, (IntPtr)1, ClientLp(20, 20));   // WM_LBUTTONDOWN
            Pump(80);
            Native.GetWindowRect(tile.Hwnd, out afterDown);
            SendMessage(tile.Hwnd, 0x200, (IntPtr)1, ClientLp(22, 21));   // 2 px jitter, below the drag threshold
            Pump(40);
            Native.GetWindowRect(tile.Hwnd, out afterJitter);
            SendMessage(tile.Hwnd, 0x202, IntPtr.Zero, ClientLp(22, 21));   // WM_LBUTTONUP
            Pump(160);
            Native.GetWindowRect(tile.Hwnd, out afterUp);
            bool same = SameRect(before, afterHover) && SameRect(before, afterDown) && SameRect(before, afterJitter) && SameRect(before, afterUp);
            chk("folder tile click: HWND RECT stays identical on hover / down / 2px jitter / up (" + RectText(before) + " -> " + RectText(afterUp) + ")", same);
            tile.Paint();
            chk("folder tile paint: click repaint UpdateLayeredWindow returns true and the DIB has visible alpha (" + TilePainter.LastVisiblePixels + " px)", TilePainter.LastBlitOk && TilePainter.LastVisiblePixels > 0);

            var cfgB = new FolderCfg { id = "bench_hover_b", name = "HoverB", hasPos = true, px = -19800, py = 40 };
            var tileB = new Widget(host, cfgB, 1);
            tileB.ShowActivated = false; tileB.Left = -19800; tileB.Top = 40;
            tileB.Show();
            Pump(20);
            SendMessage(tile.Hwnd, 0x200, IntPtr.Zero, ClientLp(20, 20));
            Pump(20);
            SendMessage(tileB.Hwnd, 0x200, IntPtr.Zero, ClientLp(20, 20));
            Pump(20);
            chk("folder tile hover: moving to tile B clears tile A (" + tile.IsHovered + " / " + tileB.IsHovered + ")", !tile.IsHovered && tileB.IsHovered);
            SendMessage(tileB.Hwnd, 0x2A3, IntPtr.Zero, IntPtr.Zero);   // WM_MOUSELEAVE
            Pump(20);
            chk("folder tile hover: WM_MOUSELEAVE clears tile B", !tileB.IsHovered);

            tileB.SetDropTarget(true);
            Pump(220);
            chk("folder tile drop target: valid nest hover sets IsDropTarget, UpdateLayeredWindow returns true, and the DIB has visible alpha (" + TilePainter.LastVisiblePixels + " px, blit " + TilePainter.LastBlitOk + ", drop " + tileB.IsDropTarget + ")",
                tileB.IsDropTarget && TilePainter.LastBlitOk && TilePainter.LastVisiblePixels > 0);
            tileB.SetDropTarget(false);
            Pump(220);
            chk("folder tile drop target: clearing the nest hover turns IsDropTarget off (" + tileB.IsDropTarget + ")", !tileB.IsDropTarget);

            var locked = new FolderCfg { id = "bench_hover_lock", name = "Locked", locked = true };
            chk("folder tile drop target: a locked folder, the dragged folder, and a cycle are not valid nest targets",
                HostApp.ValidNestTarget(tile.Cfg, tileB.Cfg) && !HostApp.ValidNestTarget(tile.Cfg, tile.Cfg) && !HostApp.ValidNestTarget(tile.Cfg, locked));

            DeskDropPreview.AllowInactiveForTest = true;
            Native.POINT snapAt = new Native.POINT { x = 80, y = 80 };
            DeskDropPreview.Begin(null, null, "nest snap", true, () => snapAt, false);
            Pump(160);
            Native.RECT snapShown = new Native.RECT();
            bool snapUp = DeskDropPreview.Hwnd != IntPtr.Zero && Native.GetWindowRect(DeskDropPreview.Hwnd, out snapShown) && snapShown.l > -10000;
            DeskDropPreview.SetNestHold(true);
            Pump(40);
            Native.RECT snapHeld = new Native.RECT();
            bool snapHidden = DeskDropPreview.NestHold && DeskDropPreview.Hwnd != IntPtr.Zero && Native.GetWindowRect(DeskDropPreview.Hwnd, out snapHeld) && snapHeld.l < -10000;
            DeskDropPreview.SetNestHold(false);
            Pump(120);
            Native.RECT snapBack = new Native.RECT();
            bool snapResumed = !DeskDropPreview.NestHold && DeskDropPreview.Hwnd != IntPtr.Zero && Native.GetWindowRect(DeskDropPreview.Hwnd, out snapBack) && snapBack.l > -10000;
            chk("folder tile drop target: desktop snap preview is suppressed while hovering a valid nest target and resumes on empty desktop (" + snapUp + " / " + snapHidden + " / " + snapResumed + ")",
                snapUp && snapHidden && snapResumed);
            DeskDropPreview.End(false);
            DeskDropPreview.AllowInactiveForTest = false;
            try { tileB.Close(); } catch { }
        }
        catch (Exception ex) { chk("folder tile click: RECT " + (ex.InnerException ?? ex), false); }
        finally
        {
            try { DeskDropPreview.End(false); DeskDropPreview.AllowInactiveForTest = false; } catch { }
            try { if (tile != null) tile.Close(); } catch { }
            try { HostApp.Current = null; } catch { }
            host = null;
        }
    }
}
