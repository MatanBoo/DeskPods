using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

// ---------------------------------------------------------------- drag-out placement: an item dragged out of a folder lands where the mouse was released
// (any monitor, negative virtual-screen coordinates, mixed per-monitor DPI). Uses Explorer's own desktop view through the official
// IShellWindows -> IShellBrowser -> IFolderView::SelectAndPositionItems COM path (no memory writes into explorer.exe).
[ComImport, Guid("cde725b0-ccc9-4519-917e-325d72fab4ce"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IFolderViewP
{
    [PreserveSig] int GetCurrentViewMode(out uint m);
    [PreserveSig] int SetCurrentViewMode(uint m);
    [PreserveSig] int GetFolder(ref Guid riid, out IntPtr ppv);
    [PreserveSig] int Item(int i, out IntPtr pidl);
    [PreserveSig] int ItemCount(uint flags, out int n);
    [PreserveSig] int Items(uint flags, ref Guid riid, out IntPtr ppv);
    [PreserveSig] int GetSelectionMarkedItem(out int i);
    [PreserveSig] int GetFocusedItem(out int i);
    [PreserveSig] int GetItemPosition(IntPtr pidl, out Native.POINT pt);
    [PreserveSig] int GetSpacing(ref Native.POINT pt);
    [PreserveSig] int GetDefaultSpacing(out Native.POINT pt);
    [PreserveSig] int GetAutoArrange();
    [PreserveSig] int SelectItem(int i, uint flags);
    [PreserveSig] int SelectAndPositionItems(uint cidl, [MarshalAs(UnmanagedType.LPArray)] IntPtr[] apidl, [MarshalAs(UnmanagedType.LPArray)] Native.POINT[] apt, uint flags);
}
[ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellFolderP { [PreserveSig] int ParseDisplayName(IntPtr hwnd, IntPtr pbc, [MarshalAs(UnmanagedType.LPWStr)] string name, ref uint eaten, out IntPtr pidl, ref uint attrs); }
[ComImport, Guid("00000114-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IOleWindowP { [PreserveSig] int GetWindow(out IntPtr h); [PreserveSig] int ContextSensitiveHelp(bool b); }

static class DropPlace
{
    [DllImport("user32.dll")] static extern bool GetPhysicalCursorPos(out Native.POINT p);
    [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h, ref Native.POINT p);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHParseDisplayName(string name, IntPtr bc, out IntPtr pidl, uint sfgaoIn, out uint sfgaoOut);
    [DllImport("shell32.dll")] static extern IntPtr ILFindLastID(IntPtr pidl);
    [DllImport("shell32.dll")] static extern void ILFree(IntPtr pidl);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int l, t, r, b; }
    const uint SVSI_SELECT = 0x1, SVSI_DESELECTOTHERS = 0x4, SVSI_POSITIONITEM = 0x80;

    // physical (per-monitor) cursor position at drop time, independent of this process' DPI awareness
    public static Native.POINT DropPoint()
    {
        Native.POINT p;
        try { if (GetPhysicalCursorPos(out p)) return p; } catch { }
        Native.GetCursorPos(out p); return p;
    }

    // pure: physical screen point (may be negative on a monitor left of / above the primary) -> desktop list-view client point
    // for the item's top-left, so the icon is centred under the mouse; clamped inside the view (which spans the whole virtual screen)
    public static Native.POINT ToViewPoint(int screenX, int screenY, int clientOriginX, int clientOriginY, int spacingX, int spacingY, int viewW, int viewH)
    {
        int sx = Math.Max(1, spacingX), sy = Math.Max(1, spacingY);
        int x = screenX - clientOriginX - sx / 2, y = screenY - clientOriginY - sy / 4;
        if (viewW > 0) x = Math.Max(0, Math.Min(viewW - sx, x)); else x = Math.Max(0, x);
        if (viewH > 0) y = Math.Max(0, Math.Min(viewH - sy, y)); else y = Math.Max(0, y);
        return new Native.POINT { x = x, y = y };
    }

    // ---- folder-to-folder: which other app folder widget is under the mouse (pure)
    public struct Box { public string Id; public int L, T, R, B; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    public static bool WindowBox(System.Windows.Window w, string id, out Box b)
    {
        b = new Box { Id = id };
        try { var h = new System.Windows.Interop.WindowInteropHelper(w).Handle; return HwndBox(h, id, out b); }
        catch { b = new Box { Id = id }; return false; }
    }
    public static bool HwndBox(IntPtr h, string id, out Box b)
    {
        b = new Box { Id = id };
        try { RECT r; if (h == IntPtr.Zero || !GetWindowRect(h, out r)) return false; b.L = r.l; b.T = r.t; b.R = r.r; b.B = r.b; return r.r > r.l && r.b > r.t; }
        catch { return false; }
    }
    public static string HitFolder(int x, int y, System.Collections.Generic.IList<Box> boxes, string excludeId)
    {
        if (boxes == null) return null;
        foreach (var b in boxes)
        {
            if (b.Id == null || b.Id == excludeId) continue;
            if (x >= b.L && x < b.R && y >= b.T && y < b.B) return b.Id;
        }
        return null;
    }
    // the item is back on the desktop: DeskPods' own desktop (takeover) places it at the mouse; otherwise Explorer's view is told where it goes
    public static void Landed(string path, Native.POINT screen)
    {
        if (string.IsNullOrEmpty(path)) return;
        var dh = DeskHost.Instance;
        if (dh != null && dh.Active) { try { dh.NoteDropPos(); } catch { } return; }
        At(path, screen);
    }
    // take the drop point now (UI thread) and position the restored desktop item there in the background (polls up to ~1.5 s for Explorer to show it)
    public static void At(string path, Native.POINT screen)
    {
        if (string.IsNullOrEmpty(path) || Glass.Offscreen) return;
        var t = new Thread(() => { try { Place(path, screen, 1500); } catch (Exception ex) { try { Crash.Note("[dropplace] " + ex.Message); } catch { } } });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
    }
    static bool Place(string path, Native.POINT screen, int waitMs)
    {
        try { SetThreadDpiAwarenessContext(new IntPtr(-4)); } catch { }   // PER_MONITOR_AWARE_V2 on this thread: physical pixels on every monitor
        Type swt = Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"));
        dynamic sw = Activator.CreateInstance(swt);
        object loc = 0, root = null; int hwnd;
        object disp = sw.FindWindowSW(ref loc, ref root, 8, out hwnd, 1);      // CSIDL_DESKTOP, SWC_DESKTOP, SWFO_NEEDDISPATCH
        var sp = (IServiceProviderX)disp;
        Guid sid = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"), rid = new Guid("000214E2-0000-0000-C000-000000000046"); object sb;
        if (sp.QueryService(ref sid, ref rid, out sb) != 0) return false;
        object sv; if (((IShellBrowserX)sb).QueryActiveShellView(out sv) != 0 || sv == null) return false;
        var fv = sv as IFolderViewP; if (fv == null) return false;
        IntPtr defView; if (((IOleWindowP)sv).GetWindow(out defView) != 0) defView = IntPtr.Zero;
        IntPtr lv = defView != IntPtr.Zero ? FindWindowEx(defView, IntPtr.Zero, "SysListView32", null) : IntPtr.Zero;
        IntPtr target = lv != IntPtr.Zero ? lv : defView; if (target == IntPtr.Zero) return false;
        if (fv.GetAutoArrange() == 0) return false;   // S_OK = auto-arrange on: Windows decides the order, nothing to position

        IShellFolderP folder = null;
        try { Guid isf = new Guid("000214E6-0000-0000-C000-000000000046"); IntPtr pf; if (fv.GetFolder(ref isf, out pf) == 0 && pf != IntPtr.Zero) { folder = (IShellFolderP)Marshal.GetObjectForIUnknown(pf); Marshal.Release(pf); } } catch { }
        string name = Path.GetFileName(path.TrimEnd('\\'));
        IntPtr pidl = IntPtr.Zero, child = IntPtr.Zero;
        int waited = 0;
        while (true)
        {
            if (pidl == IntPtr.Zero && (File.Exists(path) || Directory.Exists(path)))
            {   // a child id of the desktop view's own folder; fall back to the last id of the absolute PIDL
                uint eaten = 0, attrs = 0; IntPtr rel;
                if (folder != null && folder.ParseDisplayName(IntPtr.Zero, IntPtr.Zero, name, ref eaten, out rel, ref attrs) == 0 && rel != IntPtr.Zero) { pidl = rel; child = rel; }
                else { uint a2; IntPtr abs; if (SHParseDisplayName(path, IntPtr.Zero, out abs, 0, out a2) == 0 && abs != IntPtr.Zero) { pidl = abs; child = ILFindLastID(abs); } }
            }
            if (child != IntPtr.Zero) { Native.POINT cur; if (fv.GetItemPosition(child, out cur) == 0) break; }
            if (waited >= waitMs) { if (pidl != IntPtr.Zero) ILFree(pidl); return false; }
            Thread.Sleep(100); waited += 100;
            if (child != IntPtr.Zero && waited % 500 == 0) { ILFree(pidl); pidl = IntPtr.Zero; child = IntPtr.Zero; }   // re-parse: the view may have refreshed
        }
        try
        {
            var origin = new Native.POINT { x = 0, y = 0 }; ScreenToClient(target, ref origin);   // client (0,0) in screen coords is -origin
            RECT rc; GetClientRect(target, out rc);
            var spc = new Native.POINT(); if (fv.GetSpacing(ref spc) != 0 || spc.x <= 0) { spc.x = 96; spc.y = 96; }
            var pt = ToViewPoint(screen.x, screen.y, -origin.x, -origin.y, spc.x, spc.y, rc.r - rc.l, rc.b - rc.t);
            int hr = fv.SelectAndPositionItems(1, new[] { child }, new[] { pt }, SVSI_POSITIONITEM | SVSI_SELECT | SVSI_DESELECTOTHERS);
            return hr == 0;
        }
        finally { ILFree(pidl); }
    }
}
