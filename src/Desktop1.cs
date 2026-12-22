using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;
using ComIDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

// ---------------------------------------------------------------- desktop metrics (icon size / label font / spacing)
class DeskMetrics
{
    public double Icon = 48, CellW = 76, CellH = 124, FontSize = 12, Scale = 1, InsetY = 5, IconTop = 6;
    public string Face = "Segoe UI"; public bool Bold, Shadow = true, Rtl;
    public bool Same(DeskMetrics o)
    {
        return o != null && Math.Abs(Icon - o.Icon) < 0.01 && Math.Abs(CellW - o.CellW) < 0.01 && Math.Abs(CellH - o.CellH) < 0.01 && Math.Abs(FontSize - o.FontSize) < 0.01
            && Face == o.Face && Bold == o.Bold && Shadow == o.Shadow && Rtl == o.Rtl && Math.Abs(Scale - o.Scale) < 0.001;
    }
}
class LvItem { public string Name; public Rect Cell; }

static class Metrics
{
    public static DeskMetrics M = new DeskMetrics();
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct LOGFONT
    {
        public int lfHeight, lfWidth, lfEscapement, lfOrientation, lfWeight;
        public byte lfItalic, lfUnderline, lfStrikeOut, lfCharSet, lfOutPrecision, lfClipPrecision, lfQuality, lfPitchAndFamily;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string lfFaceName;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(uint a, uint p, ref LOGFONT lf, uint ini);

    public static double SysScale()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop\WindowMetrics")) { var v = k == null ? null : k.GetValue("AppliedDPI"); if (v is int) return Math.Max(1, (int)v / 96.0); } } catch { }
        return 1;
    }
    public static int DesktopIconSize()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\Shell\Bags\1\Desktop")) { var v = k == null ? null : k.GetValue("IconSize"); if (v is int && (int)v >= 16) return (int)v; } } catch { }
        return 48;
    }
    public static bool LabelShadow()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced")) { var v = k == null ? null : k.GetValue("ListviewShadow"); if (v is int) return (int)v != 0; } } catch { }
        return true;
    }
    public static DeskMetrics Compute(Settings st)
    {
        var m = new DeskMetrics(); m.Scale = SysScale();
        string mode = string.IsNullOrEmpty(st.widgetSize) ? "match" : st.widgetSize;
        int ic = DesktopIconSize(); int liveIc, lsx, lsy; bool live = ExplorerView.Query(out liveIc, out lsx, out lsy);
        if (live) ic = (int)Math.Round(liveIc / m.Scale);
        int dIc = ic;
        if (mode == "small") ic = 32; else if (mode == "medium") ic = 48; else if (mode == "large") ic = 96;
        else if (mode == "custom") ic = Math.Max(24, Math.Min(160, st.widgetCustom <= 0 ? 56 : st.widgetCustom));
        m.Icon = ic;
        double cw = 0, ch = 0, cx, cy; bool rtl = false;
        LvReader.Spacing(out cx, out cy, out rtl);
        if (live && lsx > 0) { cx = lsx; cy = lsy; }
        if (cx > 0 && cy > 0) { cw = cx / m.Scale; ch = cy / m.Scale; if (mode != "match") { double k = ic / (double)Math.Max(16, dIc); cw = Math.Max(ic + 24, Math.Round(cw * k)); ch = Math.Max(ic + 60, Math.Round(ch * k)); } }
        if (cw <= 0) { cw = Math.Max(60, ic + 28); ch = ic + 76; }
        m.CellW = cw; m.CellH = ch; m.Rtl = rtl;
        var lf = new LOGFONT();
        try
        {
            if (SystemParametersInfo(0x1F, (uint)Marshal.SizeOf(typeof(LOGFONT)), ref lf, 0))
            {
                m.FontSize = Math.Max(9, Math.Abs(lf.lfHeight)); m.Face = string.IsNullOrEmpty(lf.lfFaceName) ? "Segoe UI" : lf.lfFaceName; m.Bold = lf.lfWeight >= 600;
            }
        }
        catch { }
        m.Shadow = LabelShadow();
        m.IconTop = Math.Max(4, Math.Round(ic * 0.12));
        return m;
    }
    public static bool Refresh(Settings st)
    {
        var n = Compute(st); bool changed = !n.Same(M); M = n; return changed;
    }
}

// ---------------------------------------------------------------- reading Explorer's desktop ListView (cross-process)
static class LvReader
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Native.POINT p);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern IntPtr VirtualAllocEx(IntPtr p, IntPtr a, UIntPtr s, uint t, uint pr);
    [DllImport("kernel32.dll")] static extern bool VirtualFreeEx(IntPtr p, IntPtr a, UIntPtr s, uint t);
    [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr p, IntPtr a, byte[] b, int n, out IntPtr r);
    [DllImport("kernel32.dll")] static extern bool WriteProcessMemory(IntPtr p, IntPtr a, byte[] b, int n, out IntPtr r);

    public static IntPtr DefView()
    {
        IntPtr dl = Native.DesktopLayer();
        IntPtr dv = FindWindowEx(dl, IntPtr.Zero, "SHELLDLL_DefView", null);
        return dv;
    }
    static IntPtr ListView()
    {
        IntPtr dv = DefView(); if (dv == IntPtr.Zero) return IntPtr.Zero;
        return FindWindowEx(dv, IntPtr.Zero, "SysListView32", null);
    }
    public static bool Spacing(out double cx, out double cy, out bool rtl)
    {
        cx = cy = 0; rtl = false;
        IntPtr lv = ListView(); if (lv == IntPtr.Zero) return false;
        rtl = (Native.GetWindowLong(lv, -20) & 0x400000) != 0;
        long sp = SendMessage(lv, 0x1033, IntPtr.Zero, IntPtr.Zero).ToInt64();
        cx = sp & 0xFFFF; cy = (sp >> 16) & 0xFFFF;
        return cx > 0 && cy > 0;
    }
    // positions in DIP (physical px / system scale); names are the display names Explorer shows
    public static bool Read(out double cxPx, out double cyPx, out bool rtl, out List<LvItem> items)
    {
        items = new List<LvItem>(); cxPx = cyPx = 0; rtl = false;
        if (Take.HideIcons() == 1) return false;   // while Explorer hides its icons the ListView reports bogus (0,0) positions
        IntPtr lv = ListView(); if (lv == IntPtr.Zero) return false;
        if (!Spacing(out cxPx, out cyPx, out rtl)) return false;
        double scale = Metrics.SysScale();
        int n = (int)SendMessage(lv, 0x1004, IntPtr.Zero, IntPtr.Zero).ToInt64();
        uint pid; GetWindowThreadProcessId(lv, out pid);
        IntPtr hp = OpenProcess(0x8 | 0x10 | 0x20, false, pid); if (hp == IntPtr.Zero) return true;
        IntPtr rm = VirtualAllocEx(hp, IntPtr.Zero, (UIntPtr)4096, 0x3000, 4); IntPtr rd;
        if (rm == IntPtr.Zero) { CloseHandle(hp); return true; }
        try
        {
            for (int i = 0; i < n && i < 2000; i++)
            {
                SendMessage(lv, 0x1010, (IntPtr)i, (IntPtr)((long)rm + 0x400));
                var pb = new byte[8]; ReadProcessMemory(hp, (IntPtr)((long)rm + 0x400), pb, 8, out rd);
                var p = new Native.POINT { x = BitConverter.ToInt32(pb, 0), y = BitConverter.ToInt32(pb, 4) };
                ClientToScreen(lv, ref p);
                // LVITEMW (x64): mask,iItem,iSubItem,state,stateMask,pad,pszText,cchTextMax,...
                var it = new byte[88];
                Array.Copy(BitConverter.GetBytes(1u), 0, it, 0, 4);
                Array.Copy(BitConverter.GetBytes(i), 0, it, 4, 4);
                Array.Copy(BitConverter.GetBytes((long)rm + 0x100), 0, it, 24, 8);
                Array.Copy(BitConverter.GetBytes(260), 0, it, 32, 4);
                WriteProcessMemory(hp, rm, it, 88, out rd);
                int len = (int)SendMessage(lv, 0x1073, (IntPtr)i, rm).ToInt64();
                string name = "";
                if (len > 0) { var tb = new byte[Math.Min(520, len * 2 + 2)]; ReadProcessMemory(hp, (IntPtr)((long)rm + 0x100), tb, tb.Length, out rd); name = Encoding.Unicode.GetString(tb, 0, Math.Min(tb.Length, len * 2)); }
                double left = rtl ? p.x - cxPx : p.x;
                items.Add(new LvItem { Name = name, Cell = new Rect(left / scale, p.y / scale, cxPx / scale, cyPx / scale) });
            }
        }
        finally { VirtualFreeEx(hp, rm, UIntPtr.Zero, 0x8000); CloseHandle(hp); }
        return true;
    }
}

// ---------------------------------------------------------------- per-monitor icon grid (matches Explorer's desktop grid)
class DGrid
{
    public double Cw, Ch, InsetY; public bool Rtl;
    public List<Rect> Mon = new List<Rect>(), Work = new List<Rect>();
    public static DGrid Build(DeskMetrics m, List<LvItem> items)
    {
        var g = new DGrid { Cw = m.CellW, Ch = m.CellH, Rtl = m.Rtl, InsetY = m.InsetY };
        var scr = System.Windows.Forms.Screen.AllScreens.OrderByDescending(s => s.Primary).ThenBy(s => s.Bounds.Left).ToList();
        foreach (var s in scr)
        {
            g.Mon.Add(new Rect(s.Bounds.Left, s.Bounds.Top, s.Bounds.Width, s.Bounds.Height));
            g.Work.Add(new Rect(s.WorkingArea.Left, s.WorkingArea.Top, s.WorkingArea.Width, s.WorkingArea.Height));
        }
        if (items != null && items.Count > 0 && g.Ch > 0)
        {
            var c = items[0].Cell; int mi = g.MonitorOf(c);
            if (mi >= 0) { double d = (c.Top - g.Mon[mi].Top) % g.Ch; if (d < 0) d += g.Ch; g.InsetY = d; }
        }
        return g;
    }
    public int MonitorStrict(Rect r)
    {
        double cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2;
        for (int i = 0; i < Mon.Count; i++) if (Mon[i].Contains(new Point(cx, cy))) return i;
        return -1;
    }
    public int MonitorOf(Rect r)
    {
        double cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2;
        for (int i = 0; i < Mon.Count; i++) if (Mon[i].Contains(new Point(cx, cy))) return i;
        return Mon.Count > 0 ? 0 : -1;
    }
    public List<Rect> AllCells()
    {
        var res = new List<Rect>();
        for (int mi = 0; mi < Mon.Count; mi++)
        {
            var mon = Mon[mi]; var wa = Work[mi];
            for (int i = 0; i < 200; i++)
            {
                double left = Rtl ? mon.Right - (i + 1) * Cw : mon.Left + i * Cw;
                if (Rtl ? left < wa.Left - 0.5 : left + Cw > wa.Right + 0.5) break;
                if (Rtl ? left + Cw > wa.Right + 0.5 : left < wa.Left - 0.5) continue;
                for (int j = 0; j < 100; j++)
                {
                    double top = mon.Top + InsetY + j * Ch;
                    if (top + Ch > wa.Bottom + 0.5) break;
                    if (top < wa.Top - 0.5) continue;
                    res.Add(new Rect(left, top, Cw, Ch));
                }
            }
        }
        return res;
    }
    static bool Hits(Rect a, Rect b)
    {
        var i = Rect.Intersect(a, b); if (i.IsEmpty) return false;
        return i.Width * i.Height >= 0.22 * a.Width * a.Height;
    }
    // nearest free cell to the wanted rect (its center); returns the wanted top-left when the grid has no room
    public Point Pick(Rect want, List<Rect> occ)
    {
        var cells = AllCells(); double wx = want.Left + want.Width / 2, wy = want.Top + want.Height / 2;
        double best = double.MaxValue; Point bp = new Point(want.Left, want.Top); bool found = false;
        foreach (var c in cells)
        {
            bool busy = false; foreach (var o in occ) if (Hits(c, o)) { busy = true; break; }
            if (busy) continue;
            double dx = c.Left + c.Width / 2 - wx, dy = c.Top + c.Height / 2 - wy, d = dx * dx + dy * dy;
            if (d < best) { best = d; bp = new Point(c.Left, c.Top); found = true; }
        }
        return found ? bp : new Point(want.Left, want.Top);
    }
    public Point FirstFree(List<Rect> occ)
    {
        foreach (var c in AllCells())
        {
            bool busy = false; foreach (var o in occ) if (Hits(c, o)) { busy = true; break; }
            if (!busy) return new Point(c.Left, c.Top);
        }
        return new Point(24, 24);
    }
}

// ---------------------------------------------------------------- takeover: hide / restore Explorer's desktop icons (reversible)
static class Take
{
    const string Adv = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    static string StateFile { get { return System.IO.Path.Combine(Store.Dir, "takeover.state"); } }
    public static string LastError = "";
    public static int HideIcons()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(Adv)) { var v = k == null ? null : k.GetValue("HideIcons"); if (v is int) return (int)v; } } catch { }
        return 0;
    }
    public static bool Applied { get { return File.Exists(StateFile); } }
    static int Orig() { try { var t = File.ReadAllText(StateFile).Trim(); return t == "1" ? 1 : 0; } catch { return 0; } }
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    static bool Toggle()
    {
        IntPtr dv = LvReader.DefView(); if (dv == IntPtr.Zero) return false;
        PostMessage(dv, 0x111, (IntPtr)0x7402, IntPtr.Zero);
        return true;
    }
    static bool WaitFor(int want)
    {
        for (int i = 0; i < 25; i++) { if (HideIcons() == want) return true; Thread.Sleep(100); }
        return HideIcons() == want;
    }
    public static bool Hide()
    {
        try
        {
            int cur = HideIcons();
            if (!Applied) File.WriteAllText(StateFile, cur.ToString());
            if (cur == 0)
            {
                if (!Toggle()) { LastError = "DefView not found"; return false; }
                if (!WaitFor(1)) { LastError = "HideIcons did not change after 0x7402"; return false; }
            }
            return true;
        }
        catch (Exception ex) { LastError = ex.Message; return false; }
    }
    static bool SetReg0() { try { Registry.SetValue(@"HKEY_CURRENT_USER\" + Adv, "HideIcons", 0, RegistryValueKind.DWord); return true; } catch { return false; } }
    // icons visible again, whatever it takes: toggle + verify (x3), then fix the registry value and refresh the view with a toggle pair
    static bool ForceShow()
    {
        for (int a = 0; a < 3; a++)
        {
            if (HideIcons() == 0) return true;
            Toggle(); if (WaitFor(0)) return true;
        }
        SetReg0(); Toggle(); WaitFor(1); Toggle(); WaitFor(0);
        if (HideIcons() != 0) SetReg0();
        return HideIcons() == 0;
    }
    // always safe to call: puts Explorer's desktop icons back exactly as they were before the takeover; the state file stays if it failed so the watchdog retries
    public static void Restore()
    {
        try
        {
            if (!Applied) return;
            if (Orig() == 0 && !ForceShow()) return;
            try { File.Delete(StateFile); } catch { }
        }
        catch (Exception ex) { LastError = ex.Message; }
    }    public static void Force()
    {
        try
        {
            ForceShow();
            try { File.Delete(StateFile); } catch { }
        }
        catch { }
    }
    public static void EnsureBat()
    {
        try
        {
            string p = System.IO.Path.Combine(Store.Dir, "DeskPods RESTORE desktop.bat");
            File.WriteAllText(p, "@echo off\r\n\"%~dp0DeskPods.exe\" --restore-desktop\r\n");
        }
        catch { }
    }
    // ---- guard: a tiny separate process that outlives a crashed host. It restarts the host (max 3 times in 2 minutes) and, when it gives up or the host quit cleanly, puts the desktop icons back.
    static string ExitMarker { get { return System.IO.Path.Combine(Store.Dir, "host.exit"); } }
    public static void MarkCleanExit() { try { File.WriteAllText(ExitMarker, DateTime.Now.Ticks.ToString()); } catch { } }
    public static void ClearExitMarker() { try { File.Delete(ExitMarker); } catch { } }
    public const string GuardMutexName = "Local\\DeskPodsGuard";
    static Mutex guardHeld;   // process-lifetime root; a local is collected and a second guard can start
    public static bool GuardAlive() { try { return HostGate.Exists(GuardMutexName); } catch { return false; } }
    public static void StartGuard()
    {
        try
        {
            if (GuardAlive()) return;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Store.Exe, "--guard " + System.Diagnostics.Process.GetCurrentProcess().Id) { UseShellExecute = false, CreateNoWindow = true });
        }
        catch { }
    }
    static int HostPid() { try { return int.Parse(File.ReadAllText(System.IO.Path.Combine(Store.Dir, "host.pid")).Trim()); } catch { return 0; } }
    public static void Guard(string pidS)
    {
        Mutex gm = null;
        try
        {
            gm = HostGate.Acquire(GuardMutexName);
            if (gm == null) return;   // another guard is already watching; do not start a second one
            guardHeld = gm;
            int pid = int.Parse(pidS); var restarts = new List<DateTime>();
            while (true)
            {
                System.Diagnostics.Process p = null;
                try { p = System.Diagnostics.Process.GetProcessById(pid); } catch { }
                if (p != null) { try { p.WaitForExit(); } catch { } }
                Thread.Sleep(700);
                if (Store.HostRunning()) { int np = HostPid(); if (np > 0 && np != pid) { pid = np; continue; } Thread.Sleep(1500); continue; }
                if (File.Exists(ExitMarker)) { if (Applied) Restore(); return; }          // the host quit on purpose
                // unexpected death
                restarts.RemoveAll(t => (DateTime.Now - t).TotalSeconds > 120);
                Crash.Note("[guard] host " + pid + " died unexpectedly (restart " + (restarts.Count + 1) + "/3 in 2 min)");
                bool hostMode = true; try { hostMode = Store.LoadSettings().hostMode; } catch { }
                if (!hostMode || restarts.Count >= 3)
                {
                    Crash.Note("[guard] giving up: restoring the desktop" + (restarts.Count >= 3 ? " (crash loop)" : ""));
                    Force(); return;
                }
                restarts.Add(DateTime.Now);
                string exe = File.Exists(Store.Exe) ? Store.Exe : System.IO.Path.Combine(Store.Dir, "DeskPods.exe");
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, "--host --guarded") { UseShellExecute = false }); }
                catch (Exception ex) { Crash.Log("guard restart", ex); Force(); return; }
                int found = 0;
                for (int i = 0; i < 100 && found == 0; i++) { Thread.Sleep(100); if (Store.HostRunning()) found = HostPid(); }
                if (found == 0) { Crash.Note("[guard] restart did not come up: restoring the desktop"); Force(); return; }
                pid = found;
            }
        }
        catch { }
        finally { GC.KeepAlive(gm); GC.KeepAlive(guardHeld); }
    }    // runs at the start of every mode: icons hidden by us but no host alive => restore them
    public static void Watchdog()
    {
        try { if (Applied && !Store.HostRunning() && !GuardAlive()) Restore(); } catch { }
    }
}

// ---------------------------------------------------------------- desktop items
class DeskItem
{
    public string Key, Path, Parse, Name; public bool Dir, Special;
    public bool IsLnk { get { string e = System.IO.Path.GetExtension(Path ?? "").ToLowerInvariant(); return !Special && (e == ".lnk" || e == ".url"); } }
}

[StructLayout(LayoutKind.Sequential)] struct POINTL { public int x, y; }
[ComImport, Guid("00000122-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDropTargetCom
{
    [PreserveSig] int DragEnter([MarshalAs(UnmanagedType.Interface)] ComIDataObject d, int keyState, POINTL pt, ref int effect);
    [PreserveSig] int DragOver(int keyState, POINTL pt, ref int effect);
    [PreserveSig] int DragLeave();
    [PreserveSig] int Drop([MarshalAs(UnmanagedType.Interface)] ComIDataObject d, int keyState, POINTL pt, ref int effect);
}
[ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellItemCom
{
    [PreserveSig] int BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
    [PreserveSig] int GetParent(out IntPtr ppsi);
    [PreserveSig] int GetDisplayName(uint sigdn, out IntPtr name);
    [PreserveSig] int GetAttributes(uint mask, out uint attr);
    [PreserveSig] int Compare(IntPtr psi, uint hint, out int order);
}
[ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellFolderCom
{
    [PreserveSig] int ParseDisplayName(IntPtr hwnd, IntPtr pbc, [MarshalAs(UnmanagedType.LPWStr)] string name, out uint eaten, out IntPtr pidl, ref uint attr);
    [PreserveSig] int EnumObjects(IntPtr hwnd, uint flags, out IntPtr e);
    [PreserveSig] int BindToObject(IntPtr pidl, IntPtr pbc, ref Guid riid, out IntPtr ppv);
    [PreserveSig] int BindToStorage(IntPtr pidl, IntPtr pbc, ref Guid riid, out IntPtr ppv);
    [PreserveSig] int CompareIDs(IntPtr lp, IntPtr p1, IntPtr p2);
    [PreserveSig] int CreateViewObject(IntPtr hwnd, ref Guid riid, out IntPtr ppv);
    [PreserveSig] int GetAttributesOf(uint c, IntPtr apidl, ref uint attr);
    [PreserveSig] int GetUIObjectOf(IntPtr hwnd, uint c, [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] IntPtr[] apidl, ref Guid riid, IntPtr reserved, out IntPtr ppv);
    [PreserveSig] int GetDisplayNameOf(IntPtr pidl, uint flags, IntPtr name);
    [PreserveSig] int SetNameOf(IntPtr hwnd, IntPtr pidl, [MarshalAs(UnmanagedType.LPWStr)] string name, uint flags, out IntPtr pidlOut);
}
[ComImport, Guid("000214e4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IContextMenuCom
{
    [PreserveSig] int QueryContextMenu(IntPtr hmenu, uint index, uint idFirst, uint idLast, uint flags);
    [PreserveSig] int InvokeCommand(ref CMINVOKE ici);
    [PreserveSig] int GetCommandString(UIntPtr id, uint type, IntPtr reserved, IntPtr name, uint cch);
}
[ComImport, Guid("000214f4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IContextMenu2Com
{
    [PreserveSig] int QueryContextMenu(IntPtr hmenu, uint index, uint idFirst, uint idLast, uint flags);
    [PreserveSig] int InvokeCommand(ref CMINVOKE ici);
    [PreserveSig] int GetCommandString(UIntPtr id, uint type, IntPtr reserved, IntPtr name, uint cch);
    [PreserveSig] int HandleMenuMsg(uint msg, IntPtr w, IntPtr l);
}
[ComImport, Guid("BCFCE0A0-EC17-11D0-8D10-00A0C90F2719"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IContextMenu3Com
{
    [PreserveSig] int QueryContextMenu(IntPtr hmenu, uint index, uint idFirst, uint idLast, uint flags);
    [PreserveSig] int InvokeCommand(ref CMINVOKE ici);
    [PreserveSig] int GetCommandString(UIntPtr id, uint type, IntPtr reserved, IntPtr name, uint cch);
    [PreserveSig] int HandleMenuMsg(uint msg, IntPtr w, IntPtr l);
    [PreserveSig] int HandleMenuMsg2(uint msg, IntPtr w, IntPtr l, out IntPtr result);
}
[StructLayout(LayoutKind.Sequential)]
struct CMINVOKE { public uint cbSize, fMask; public IntPtr hwnd, verb, parameters, directory; public int show; public uint hotkey; public IntPtr hIcon; }

static class ShellOps
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SHFILEINFO { public IntPtr hIcon; public int iIcon; public uint attrs; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string display; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string type; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string path, uint attr, ref SHFILEINFO fi, uint cb, uint flags);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHGetFileInfo")] static extern IntPtr SHGetFileInfoPidl(IntPtr pidl, uint attr, ref SHFILEINFO fi, uint cb, uint flags);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHParseDisplayName(string name, IntPtr bc, out IntPtr pidl, uint sfgaoIn, out uint sfgaoOut);
    [DllImport("shell32.dll")] static extern int SHBindToParent(IntPtr pidl, ref Guid riid, out IntPtr ppv, out IntPtr pidlLast);
    [DllImport("shell32.dll")] static extern int SHGetDesktopFolder(out IntPtr ppf);
    [DllImport("shell32.dll")] static extern void ILFree(IntPtr pidl);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHCreateItemFromParsingName", PreserveSig = false)]
    static extern void SHCreateItem(string path, IntPtr pbc, [In, MarshalAs(UnmanagedType.LPStruct)] Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItemCom ppv);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SHFILEOPSTRUCT { public IntPtr hwnd; public uint func; [MarshalAs(UnmanagedType.LPWStr)] public string from; [MarshalAs(UnmanagedType.LPWStr)] public string to; public ushort flags; public bool aborted; public IntPtr maps; [MarshalAs(UnmanagedType.LPWStr)] public string title; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref SHFILEOPSTRUCT op);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SHELLEXECUTEINFO
    {
        public int cbSize; public uint mask; public IntPtr hwnd; [MarshalAs(UnmanagedType.LPWStr)] public string verb, file, parameters, dir; public int show; public IntPtr inst, idList;
        [MarshalAs(UnmanagedType.LPWStr)] public string cls; public IntPtr hkeyClass; public uint hotKey; public IntPtr icon, process;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool ShellExecuteEx(ref SHELLEXECUTEINFO i);
    [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr h);
    [DllImport("user32.dll")] static extern uint TrackPopupMenuEx(IntPtr m, uint flags, int x, int y, IntPtr hwnd, IntPtr tpm);

    static readonly Guid IID_IShellItem = new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe");
    static readonly Guid IID_IShellFolder = new Guid("000214E6-0000-0000-C000-000000000046");
    static readonly Guid IID_IContextMenu = new Guid("000214e4-0000-0000-c000-000000000046");
    static readonly Guid IID_IDropTarget = new Guid("00000122-0000-0000-C000-000000000046");
    static readonly Guid BHID_SFUIObject = new Guid("3981e225-f559-11d3-8e3a-00c04f6837d5");

    public static string DisplayName(string pathOrParse, bool special)
    {
        var fi = new SHFILEINFO();
        try
        {
            if (special)
            {
                IntPtr pidl; uint a; if (SHParseDisplayName(pathOrParse, IntPtr.Zero, out pidl, 0, out a) == 0)
                { try { SHGetFileInfoPidl(pidl, 0, ref fi, (uint)Marshal.SizeOf(typeof(SHFILEINFO)), 0x200 | 0x8); } finally { ILFree(pidl); } }
            }
            else SHGetFileInfo(pathOrParse, 0, ref fi, (uint)Marshal.SizeOf(typeof(SHFILEINFO)), 0x200);
        }
        catch { }
        return string.IsNullOrEmpty(fi.display) ? System.IO.Path.GetFileNameWithoutExtension(pathOrParse) : fi.display;
    }

    // GetObjectForIUnknown adds a reference on top of the one the shell call already returned. Release that extra one
    // so the RCW's own final Release is the last (DropPlace does the same). Without it every drag and every native menu leaks a shell object.
    static object Own(IntPtr p)
    {
        if (p == IntPtr.Zero) return null;
        try { return Marshal.GetObjectForIUnknown(p); }
        finally { Marshal.Release(p); }
    }
    public static IDropTargetCom DropTargetFor(string pathOrParse)
    {
        try
        {
            IShellItemCom si; SHCreateItem(pathOrParse, IntPtr.Zero, IID_IShellItem, out si);
            Guid bh = BHID_SFUIObject, rid = IID_IDropTarget; IntPtr ppv;
            if (si.BindToHandler(IntPtr.Zero, ref bh, ref rid, out ppv) != 0 || ppv == IntPtr.Zero) { if (ppv != IntPtr.Zero) Marshal.Release(ppv); return null; }
            return (IDropTargetCom)Own(ppv);
        }
        catch { return null; }
    }
    public static IDropTargetCom DesktopDropTarget()
    {
        try
        {
            IntPtr pf; if (SHGetDesktopFolder(out pf) != 0 || pf == IntPtr.Zero) return null;
            var f = (IShellFolderCom)Own(pf);
            Guid rid = IID_IDropTarget; IntPtr ppv;
            if (f.CreateViewObject(IntPtr.Zero, ref rid, out ppv) != 0 || ppv == IntPtr.Zero) { if (ppv != IntPtr.Zero) Marshal.Release(ppv); return null; }
            return (IDropTargetCom)Own(ppv);
        }
        catch { return null; }
    }

    static object cmObj; static IContextMenu2Com cm2; static IContextMenu3Com cm3; static HwndSource owner;
    static IntPtr OwnerHandle()
    {
        if (owner == null)
        {
            var p = new HwndSourceParameters("MFMenuOwner") { WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80, Width = 0, Height = 0, PositionX = -32000, PositionY = -32000 };
            owner = new HwndSource(p);
            owner.AddHook(OwnerHook);
        }
        return owner.Handle;
    }
    static IntPtr OwnerHook(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        try
        {
            if (cm3 != null && (msg == 0x117 || msg == 0x2B || msg == 0x2C || msg == 0x120)) { IntPtr res; if (cm3.HandleMenuMsg2((uint)msg, w, l, out res) == 0) { handled = true; return res; } }
            else if (cm2 != null && (msg == 0x117 || msg == 0x2B || msg == 0x2C)) { if (cm2.HandleMenuMsg((uint)msg, w, l) == 0) { handled = true; return IntPtr.Zero; } }
        }
        catch { }
        return IntPtr.Zero;
    }
    static object ContextMenuObject(string pathOrParse, bool desktopBackground)
    {
        IntPtr ppv = IntPtr.Zero;
        if (desktopBackground)
        {
            IntPtr pf; if (SHGetDesktopFolder(out pf) != 0 || pf == IntPtr.Zero) return null;
            var f = (IShellFolderCom)Own(pf); Guid rid = IID_IContextMenu;
            if (f.CreateViewObject(IntPtr.Zero, ref rid, out ppv) != 0 || ppv == IntPtr.Zero) { if (ppv != IntPtr.Zero) Marshal.Release(ppv); return null; }
            return Own(ppv);
        }
        IntPtr pidl; uint a; if (SHParseDisplayName(pathOrParse, IntPtr.Zero, out pidl, 0, out a) != 0) return null;
        try
        {
            Guid fid = IID_IShellFolder; IntPtr pfolder, last;
            if (SHBindToParent(pidl, ref fid, out pfolder, out last) != 0 || pfolder == IntPtr.Zero) { if (pfolder != IntPtr.Zero) Marshal.Release(pfolder); return null; }
            var folder = (IShellFolderCom)Own(pfolder); Guid rid = IID_IContextMenu;
            if (folder.GetUIObjectOf(IntPtr.Zero, 1, new[] { last }, ref rid, IntPtr.Zero, out ppv) != 0 || ppv == IntPtr.Zero) { if (ppv != IntPtr.Zero) Marshal.Release(ppv); return null; }
            return Own(ppv);
        }
        finally { ILFree(pidl); }
    }
    // native Windows context menu (IContextMenu) at the cursor
    public static void ShowNative(string pathOrParse, bool desktopBackground)
    {
        IntPtr hm = IntPtr.Zero;
        try
        {
            object o = ContextMenuObject(pathOrParse, desktopBackground); if (o == null) return;
            var cm = (IContextMenuCom)o; cmObj = o; cm2 = o as IContextMenu2Com; cm3 = o as IContextMenu3Com;
            hm = CreatePopupMenu();
            if (cm.QueryContextMenu(hm, 0, 1, 0x7FFF, 0x0) < 0) return;
            IntPtr ow = OwnerHandle(); Native.SetForegroundWindow(ow);
            Native.POINT pt; Native.GetCursorPos(out pt);
            uint cmd = TrackPopupMenuEx(hm, 0x100 | 0x2, pt.x, pt.y, ow, IntPtr.Zero);
            cm3 = null; cm2 = null;
            if (cmd > 0)
            {
                var ici = new CMINVOKE { fMask = 0, hwnd = ow, verb = (IntPtr)(cmd - 1), show = 1 };
                ici.cbSize = (uint)Marshal.SizeOf(typeof(CMINVOKE));
                cm.InvokeCommand(ref ici);
            }
        }
        catch { }
        finally { cm2 = null; cm3 = null; cmObj = null; if (hm != IntPtr.Zero) DestroyMenu(hm); }
    }
    public static void Properties(string path)
    {
        try
        {
            var i = new SHELLEXECUTEINFO { mask = 0xC, verb = "properties", file = path, show = 1 };
            i.cbSize = Marshal.SizeOf(typeof(SHELLEXECUTEINFO));
            ShellExecuteEx(ref i);
        }
        catch { }
    }
    // Recycle Bin only (FOF_ALLOWUNDO); the shell itself warns if something cannot be recycled. Returns error text or null
    public static string Recycle(string path)
    {
        var op = new SHFILEOPSTRUCT { func = 3, from = path + "\0", flags = 0x40 | 0x4000 };
        int r = SHFileOperation(ref op);
        if (r != 0) return "0x" + r.ToString("X");
        if (op.aborted) return "";
        return null;
    }
    // several items in ONE undoable Recycle Bin operation (FOF_ALLOWUNDO: never a permanent delete); null = done, "" = cancelled, else the error code
    public static string RecycleMany(IEnumerable<string> paths)
    {
        var l = paths.Where(x => !string.IsNullOrEmpty(x)).ToList(); if (l.Count == 0) return null;
        return Recycle(string.Join("\0", l.ToArray()));
    }
    public static void OpenPath(string path, bool special)
    {
        if (special) Process.Start(new ProcessStartInfo("explorer.exe", "shell:" + path) { UseShellExecute = true });
        else Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}

static class DeskItems
{
    public static bool ForceRecycle;   // Settings: the Recycle Bin tile on DeskPods' desktop even when Windows' own desktop-icon setting hides it
    static readonly string[] SpecialIds = { "{645FF040-5081-101B-9F08-00AA002F954E}", "{20D04FE0-3AEA-1069-A2D8-08002B30309D}", "{59031a47-3f72-44a7-89c5-5595fe6b30ee}", "{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}", "{5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0}" };
    public static List<DeskItem> Enumerate()
    {
        var res = new List<DeskItem>();
        foreach (var dir in new[] { RealFolders.DeskDir, RealFolders.Root != null ? null : Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) })
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
            try
            {
                foreach (var p in Directory.GetFileSystemEntries(dir))
                {
                    try
                    {
                        var at = File.GetAttributes(p);
                        if ((at & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                        bool isDir = (at & FileAttributes.Directory) != 0;
                        if (isDir && RealFolders.IsAppDir(p)) continue;   // app folders are shown once, as their folder widget
                        if (!isDir && System.IO.Path.GetExtension(p).ToLowerInvariant() == ".lnk")
                        { var t = Store.LnkTarget(p); if (t != null && string.Equals(t, Store.Exe, StringComparison.OrdinalIgnoreCase)) continue; }
                        res.Add(new DeskItem { Key = p.ToLowerInvariant(), Path = p, Dir = isDir, Name = ShellOps.DisplayName(p, false) });
                    }
                    catch { }
                }
            }
            catch { }
        }
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel"))
            {
                if (k != null)
                    foreach (var id in SpecialIds)
                    {
                        var v = k.GetValue(id);
                        if (v is int && (int)v == 0)
                        {
                            string parse = "::" + id;
                            res.Add(new DeskItem { Key = parse.ToLowerInvariant(), Path = id, Parse = parse, Special = true, Dir = true, Name = ShellOps.DisplayName(parse, true) });
                        }
                    }
            }
        }
        catch { }
        // v0.13.2: the bin is on the desktop unless the user dragged it into a folder (DeskPods' view only; Windows settings are untouched)
        if (!Modules.Active(Modules.Recycle) || !RecycleBin.OnDesktop(RecycleBin.InAnyFolder())) res.RemoveAll(x => x.Special && string.Equals(x.Path, RecycleBin.Clsid, StringComparison.OrdinalIgnoreCase));
        else if (!res.Any(x => x.Special && string.Equals(x.Path, RecycleBin.Clsid, StringComparison.OrdinalIgnoreCase)))
        {
            string parse = RecycleBin.Parse;
            res.Add(new DeskItem { Key = parse.ToLowerInvariant(), Path = RecycleBin.Clsid, Parse = parse, Special = true, Dir = true, Name = ShellOps.DisplayName(parse, true) });
        }
        return res;
    }
}
// ---------------------------------------------------------------- live icon size / spacing straight from Explorer's desktop view (IFolderView2, works for Ctrl+wheel too)
[ComImport, Guid("6d5140c1-7436-11ce-8034-00aa006009fa"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IServiceProviderX { [PreserveSig] int QueryService(ref Guid g, ref Guid r, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellBrowserX
{
    void GetWindow(out IntPtr h); void ContextSensitiveHelp(bool b);
    void InsertMenusSB(); void SetMenuSB(); void RemoveMenusSB(); void SetStatusTextSB(); void EnableModelessSB(); void TranslateAcceleratorSB(); void BrowseObject(); void GetViewStateStream(); void GetControlWindow(); void SendControlMsg();
    [PreserveSig] int QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object v);
}
[ComImport, Guid("1AF3A467-214F-4298-908E-06B03E0B39F9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IFolderView2X
{
    [PreserveSig] int GetCurrentViewMode(out int m); [PreserveSig] int SetCurrentViewMode(int m); void GetFolder(); void Item(); void ItemCount(); void Items(); void GetSelectionMarkedItem(); void GetFocusedItem(); void GetItemPosition();
    [PreserveSig] int GetSpacing(out Native.POINT p);
    void GetDefaultSpacing(); void GetAutoArrange(); void SelectItem(); void SelectAndPositionItems();
    void SetGroupBy(); void GetGroupBy(); void SetViewProperty(); void GetViewProperty(); void SetTileViewProperties(); void SetExtendedTileViewProperties(); void SetText(); void SetCurrentFolderFlags(); void GetCurrentFolderFlags(); void GetSortColumnCount(); void SetSortColumns(); void GetSortColumns(); void GetItem(); void GetVisibleItem(); void GetSelectedItem(); void GetSelection(); void GetSelectionState(); void InvokeVerbOnSelection();
    [PreserveSig] int SetViewModeAndIconSize(int mode, int size);
    [PreserveSig] int GetViewModeAndIconSize(out int mode, out int size);
}
static class ExplorerView
{
    static IFolderView2X cached;
    static IFolderView2X Get()
    {
        if (cached != null) return cached;
        cached = Fetch(); return cached;
    }
    static IFolderView2X Fetch()
    {
        Type t = Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"));
        dynamic sw = Activator.CreateInstance(t);
        object loc = 0, root = null; int hwnd;
        object disp = sw.FindWindowSW(ref loc, ref root, 8, out hwnd, 1);
        var sp = (IServiceProviderX)disp;
        Guid sid = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"), rid = new Guid("000214E2-0000-0000-C000-000000000046"); object sb;
        if (sp.QueryService(ref sid, ref rid, out sb) != 0) return null;
        object sv; if (((IShellBrowserX)sb).QueryActiveShellView(out sv) != 0) return null;
        return sv as IFolderView2X;
    }
    // icon size in px (physical) and Explorer's item spacing (px)
    public static bool Query(out int icon, out int spx, out int spy)
    {
        icon = spx = spy = 0;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                var f = Get(); if (f == null) return false;
                int m, s; if (f.GetViewModeAndIconSize(out m, out s) == 0) icon = s;
                Native.POINT p; if (f.GetSpacing(out p) == 0) { spx = p.x; spy = p.y; }
                return icon > 0;
            }
            catch { cached = null; }
        }
        return false;
    }
    public static bool SetIconSize(int size)
    {
        try { var f = Get(); if (f == null) return false; int m, s; if (f.GetViewModeAndIconSize(out m, out s) != 0) return false; return f.SetViewModeAndIconSize(m, size) == 0; }
        catch { return false; }
    }
}