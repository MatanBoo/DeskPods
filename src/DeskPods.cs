using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("DeskPods.Folders")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("DeskPods.Widgets")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("DeskPods.Games")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("DeskPods.Search")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("DeskPods.Locked")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("DeskPods.Community")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("DeskPods.Recycle")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("DeskPods.GameMode")]
[assembly: AssemblyTitle("DeskPods")]
[assembly: AssemblyProduct("DeskPods")]
[assembly: AssemblyVersion("0.14.6.0")]
[assembly: AssemblyFileVersion("0.14.6.0")]
[assembly: AssemblyInformationalVersion("0.14.6-beta")]
[assembly: AssemblyDescription("Modern frosted glass desktop folders for Windows 11")]
[assembly: AssemblyCopyright("Copyright \u00A9 2026 Matan Agai")]

// ---------------------------------------------------------------- model
public class AppCfg { public string name { get; set; } public string path { get; set; } public bool moved { get; set; } public string origName { get; set; } public string icon { get; set; } public int uses { get; set; } public string folderId { get; set; } }   // v0.9.5: uses = launches from a DeskPods folder (smart sort); folderId = nested DeskPods folder
public class FolderCfg
{
    public string id { get; set; }
    public string name { get; set; }
    public string shortcut { get; set; }
    public string ico { get; set; }
    public bool hasPos { get; set; }
    public double px { get; set; }
    public double py { get; set; }
    public List<AppCfg> apps { get; set; }
    public string dir { get; set; }           // the real directory in the Desktop (see RealFolders)
    public string tint { get; set; }          // v0.9.5: "#RRGGBB" color tint of the folder tile, "" = default glass
    public string badge { get; set; }
    public bool locked { get; set; }          // v0.11: locked folder: items + files live encrypted in LockedVault, never in this json         // v0.9.5: one Segoe Fluent / MDL2 glyph shown as a small badge, "" = none
    public string parentId { get; set; }      // nested folder: id of the parent DeskPods folder; empty = desktop top-level
    public string coverMode { get; set; }     // grid (default) | emoji | image
    public string coverEmoji { get; set; }    // large emoji drawn on the folder tile
    public string coverImage { get; set; }    // cached thumbnail path inside DeskPods data
    public FolderCfg() { apps = new List<AppCfg>(); tint = ""; badge = ""; parentId = ""; coverMode = "grid"; coverEmoji = ""; coverImage = ""; }
}
public class Settings
{
    public int columns { get; set; }          // 0 = auto
    public int iconSize { get; set; }
    public double panelOpacity { get; set; }
    public bool backdropBlur { get; set; }
    public bool animations { get; set; }
    public bool showNames { get; set; }
    public string accent { get; set; }
    public string position { get; set; }      // center | mouse
    public string hoverStyle { get; set; }    // bounce | glow | off
    public bool hostMode { get; set; }
    public string widgetSize { get; set; }   // match | small | medium | large | custom
    public int widgetCustom { get; set; }
    public bool takeover { get; set; }
    public bool animSync { get; set; }        // true = animations follow each monitor's own refresh rate
    public int animRate { get; set; }         // manual animation rate (Hz) when animSync is false
    public int origDoubleClick { get; set; }  // -1 = not changed by us; else original fDoubleClickInWebView
    // hover
    public bool hoverOn { get; set; }
    public bool hoverInFolders { get; set; }
    public bool hoverDesktop { get; set; }
    public double hoverScale { get; set; }    // 1.02 - 1.25
    public int hoverSpeed { get; set; }       // % (100 = normal, higher = faster)
    public int glowIntensity { get; set; }    // 0 - 100 %
    // folder open / close
    public bool folderAnim { get; set; }
    public int folderAnimSpeed { get; set; }  // %
    public bool folderZoom { get; set; }
    public bool folderFade { get; set; }
    // drag
    public bool dragGhost { get; set; }
    public bool dragTilt { get; set; }
    public bool snapPreview { get; set; }
    public bool dragSettle { get; set; }
    public int dragSmooth { get; set; }       // 0 (instant) - 100 (very soft)
    public bool autostart { get; set; }
    public string language { get; set; }      // auto | he | en | ru | ar | es | fr | de | pt | zh
    // updates (v0.9.2): strictly opt-in, so DeskPods stays offline by default
    public bool autoUpdate { get; set; }          // false = never any network call (unless "Check for updates" is clicked)
    public bool firstRunDone { get; set; }        // the welcome dialog was shown (an existing settings.json without it counts as done)
    public string lastUpdateCheckUtc { get; set; } // ISO-8601 UTC of the last update check, "" = never
    public string lastSeenVersion { get; set; }    // v0.9.3: the DeskPods version that already showed its "update succeeded" banner, "" = none yet
    public string pendingUpdateNotice { get; set; } // v0.9.5: version whose "update succeeded" notice waits as an in-app banner in the DeskPods window, "" = none
    public string installedVersion { get; set; }     // the DeskPods version this PC last started; "" until that start is recorded
    public string lastUpdatedUtc { get; set; }       // ISO-8601 UTC of that start (install, or the first launch of a new version)
    public bool gamesFolder { get; set; }         // Games folder (opt-in): off = no scanning, no watchers, no monitor and no games data on disk
    public bool gamesNoDetails { get; set; }      // Games folder: a click launches the game right away (no details window)
    public bool gamesOnlineArt { get; set; }
    public bool gameModeOff { get; set; }
    public bool gameHideIcons { get; set; }       // optional: hide desktop icons and folders while a full-screen window (a game) is in front (old behaviour; off = they stay)
    public bool recycleTile { get; set; }         // show the Recycle Bin as a tile on DeskPods' desktop (takeover), without changing Windows' own setting
    public string folderOrder { get; set; }       // "My folders" list order: "name" (default) | "color" | "custom"
    public bool lockWarnSkip { get; set; }        // v0.11: "Don't show this again" on the locked-folder warning
    public int usageSec { get; set; }             // cumulative seconds DeskPods has actually been running (the star prompt waits for a few hours of this)
    public int starDueSec { get; set; }           // show the star prompt once usageSec reaches this; 0 = the first threshold (3 hours). "Later" pushes it forward
    public bool starDone { get; set; }            // GitHub star, Microsoft Store rating, or the X: the prompt never comes back
    public List<string> folderCustom { get; set; } // custom order (folder ids)         // Game Mode is ON by default (false = on): DeskPods goes quiet while a game runs      // Games folder: download missing Steam art once (off = the Games folder never goes online)
    public string themePreset { get; set; }       // "" = custom / legacy dark glass | dark-glass | light-glass | neon | minimalist | mica
    public string backdropStyle { get; set; }     // dark | light | neon | minimal | mica
    public int borderGlow { get; set; }           // 0 - 100, folder panel / tile rim
    public string textContrast { get; set; }      // light = white labels | dark = dark labels (light glass)
    public bool matchWallpaper { get; set; }      // adaptive accent from the desktop wallpaper
    public string manualAccent { get; set; }      // the user's chosen accent, restored when wallpaper matching is turned off
    public string wallpaperAccent { get; set; }   // last extracted wallpaper accent
    public Settings()
    {
        autoUpdate = false; firstRunDone = false; lastUpdateCheckUtc = ""; lastSeenVersion = ""; pendingUpdateNotice = ""; installedVersion = ""; lastUpdatedUtc = "";
        hoverOn = true; hoverInFolders = true; hoverDesktop = true; hoverScale = 1.12; hoverSpeed = 100; glowIntensity = 100;
        folderAnim = true; folderAnimSpeed = 100; folderZoom = true; folderFade = true;
        dragGhost = true; dragTilt = true; snapPreview = true; dragSettle = true; dragSmooth = 15; autostart = true; language = "auto";
        columns = 0; iconSize = 80; panelOpacity = 0.75; backdropBlur = true; animations = true; showNames = true;
        accent = "#0A84FF"; position = "center"; hoverStyle = "bounce"; origDoubleClick = -1; widgetSize = "match"; widgetCustom = 56; takeover = false; animSync = true; animRate = 144;
        themePreset = ""; backdropStyle = "dark"; borderGlow = 40; textContrast = "light"; matchWallpaper = false; manualAccent = ""; wallpaperAccent = "";
    }
}
class Entry { public string Name, Path; public BitmapSource Icon; }
// one place that turns the settings into animation numbers (folders, desktop icons, folder widgets, drag)
static class Fx
{
    public static string Hover(Settings s, bool inFolder)
    {
        if (!s.hoverOn) return "off";
        if (inFolder ? !s.hoverInFolders : !s.hoverDesktop) return "off";
        var h = string.IsNullOrEmpty(s.hoverStyle) ? "bounce" : s.hoverStyle;
        return (h == "bounce" || h == "glow" || h == "subtle" || h == "off") ? h : "bounce";
    }
    public static double Scale(Settings s) { double v = s.hoverScale; if (v < 1.02 || double.IsNaN(v)) v = v <= 0 ? 1.12 : 1.02; return Math.Min(1.25, v); }
    // style-specific grow: bounce = full, subtle = half, glow = a hint
    public static double Grow(Settings s, string style) { double d = Scale(s) - 1; return 1 + (style == "bounce" ? d : style == "subtle" ? d * 0.5 : d * 0.4); }
    public static int HMs(Settings s, int ms) { int p = s.hoverSpeed <= 0 ? 100 : Math.Max(25, Math.Min(300, s.hoverSpeed)); return Math.Max(1, ms * 100 / p); }
    public static double Glow(Settings s) { return Math.Max(0, Math.Min(100, s.glowIntensity)) / 100.0; }
    public static int FMs(Settings s, int ms) { int p = s.folderAnimSpeed <= 0 ? 100 : Math.Max(25, Math.Min(300, s.folderAnimSpeed)); return Math.Max(1, ms * 100 / p); }
    public static double Tau(Settings s) { int v = Math.Max(0, Math.Min(100, s.dragSmooth)); return 0.004 + v * 0.0008; }   // 15 -> 16ms (the original feel)
    // "איפוס הגדרות לברירת מחדל": visual + animation only; folders, host mode, takeover, autostart and the Windows click setting stay
    public static Settings ResetVisual(Settings cur)
    {
        var d = new Settings();
        d.hostMode = cur.hostMode; d.takeover = cur.takeover; d.origDoubleClick = cur.origDoubleClick; d.autostart = cur.autostart; d.language = string.IsNullOrEmpty(cur.language) ? "auto" : cur.language;
        d.autoUpdate = cur.autoUpdate; d.firstRunDone = cur.firstRunDone; d.lastUpdateCheckUtc = cur.lastUpdateCheckUtc ?? ""; d.lastSeenVersion = cur.lastSeenVersion ?? ""; d.pendingUpdateNotice = cur.pendingUpdateNotice ?? "";
        d.installedVersion = cur.installedVersion ?? ""; d.lastUpdatedUtc = cur.lastUpdatedUtc ?? "";
        d.lockWarnSkip = cur.lockWarnSkip;
        d.usageSec = cur.usageSec; d.starDueSec = cur.starDueSec; d.starDone = cur.starDone;
        d.gamesFolder = cur.gamesFolder; d.gamesOnlineArt = cur.gamesOnlineArt; d.gamesNoDetails = cur.gamesNoDetails;
        return d;
    }
    public static void SetAutostart(bool on)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
        {
            if (on) k.SetValue("DeskPods", "\"" + Store.Exe + "\" --host"); else k.DeleteValue("DeskPods", false);
        }
    }
    public static bool AutostartOn()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) { return k != null && k.GetValue("DeskPods") != null; } } catch { return false; }
    }
}

// ---------------------------------------------------------------- native
static class Native
{
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr phbm); }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)]
    public struct SHELLSTATE { public int f1; public int a; public int b; public int lParamSort; public int iSortDirection; public uint version; public uint uNotUsed; public int f2; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    public static extern void SHCreateItemFromParsingName(string path, IntPtr pbc, [In, MarshalAs(UnmanagedType.LPStruct)] Guid riid,
        [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory ppv);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, int flags, int extra);
    [DllImport("shell32.dll")] public static extern void SHChangeNotify(int e, uint flags, IntPtr a, IntPtr b);
    [DllImport("shell32.dll")] public static extern void SHGetSetSettings(ref SHELLSTATE s, uint mask, bool set);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, string l, uint flags, uint timeout, out IntPtr res);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

    public delegate void WinEventDelegate(IntPtr hook, uint ev, IntPtr hwnd, int idObj, int idChild, uint thread, uint time);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int cb; public RECT mon; public RECT work; public int flags; }
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventDelegate cb, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO mi);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("kernel32.dll")] public static extern bool SetProcessWorkingSetSize(IntPtr h, IntPtr min, IntPtr max);
    public static IntPtr DesktopLayer()
    {
        IntPtr prog = FindWindow("Progman", null);
        if (FindWindowEx(prog, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) return prog;
        IntPtr w = IntPtr.Zero;
        while ((w = FindWindowEx(IntPtr.Zero, w, "WorkerW", null)) != IntPtr.Zero)
            if (FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) return w;
        return prog;
    }
    // set WPF position AND force the real window there (Windows may have moved it when a monitor slept/unplugged; WPF skips same-value sets)
    public static void MoveTo(Window w, double l, double t)
    {
        w.Left = l; w.Top = t;
        var h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
        if (h == IntPtr.Zero) return;
        double s = Glass.Dpi();
        SetWindowPos(h, IntPtr.Zero, (int)Math.Round(l * s), (int)Math.Round(t * s), 0, 0, 0x1 | 0x4 | 0x10 | 0x200);
    }
    public static void Trim() { TrimIdle(true); }
    // Idle compaction: full collect + finalizers so COM / GDI icon factories are actually released.
    // Optimized GC skipped those finalizers, which is why idle RAM kept climbing after the first trim.
    // Never called from a hot path (folder open / reload) so it cannot page-fault the next click.
    public static void TrimIdle(bool workingSet)
    {
        try
        {
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true);
            if (workingSet) SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));
        }
        catch { }
    }
    [DllImport("user32.dll")] public static extern uint GetGuiResources(IntPtr hProcess, uint uiFlags);
    public static uint GdiCount() { try { return GetGuiResources(Process.GetCurrentProcess().Handle, 0); } catch { return 0; } }
    public static uint UserCount() { try { return GetGuiResources(Process.GetCurrentProcess().Handle, 1); } catch { return 0; } }
    public static void SoftRender(System.Windows.Window w)
    {
        try
        {
            var h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
            var src = System.Windows.Interop.HwndSource.FromHwnd(h);
            if (src != null && src.CompositionTarget != null) src.CompositionTarget.RenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        }
        catch { }
    }
    [StructLayout(LayoutKind.Sequential)]
    struct MEMEX2
    {
        public uint cb, PageFaultCount;
        public UIntPtr PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage, QuotaPeakNonPagedPoolUsage, QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage, PrivateUsage, PrivateWorkingSetSize;
        public ulong SharedCommitUsage;
    }
    [DllImport("psapi.dll", SetLastError = true)] static extern bool GetProcessMemoryInfo(IntPtr h, out MEMEX2 c, int cb);
    public static double PrivateWorkingSetMb()
    {
        try
        {
            var c = new MEMEX2(); c.cb = (uint)Marshal.SizeOf(typeof(MEMEX2));
            if (GetProcessMemoryInfo(Process.GetCurrentProcess().Handle, out c, (int)c.cb) && c.PrivateWorkingSetSize.ToUInt64() > 0)
                return c.PrivateWorkingSetSize.ToUInt64() / 1048576.0;
        }
        catch { }
        try { return Process.GetCurrentProcess().WorkingSet64 / 1048576.0; } catch { return 0; }
    }
    public static double PrivateBytesMb()
    {
        try { return Process.GetCurrentProcess().PrivateMemorySize64 / 1048576.0; } catch { return 0; }
    }

    public static bool IsDoubleClick()
    {
        var s = new SHELLSTATE(); SHGetSetSettings(ref s, 0x80, false); return (s.f1 & 0x20) != 0;
    }
    public static void SetDoubleClick(bool dbl)
    {
        var s = new SHELLSTATE(); SHGetSetSettings(ref s, 0x80, false);
        if (dbl) s.f1 |= 0x20; else s.f1 &= ~0x20;
        SHGetSetSettings(ref s, 0x80, true);
        SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        IntPtr r; SendMessageTimeout((IntPtr)0xFFFF, 0x1A, IntPtr.Zero, "ShellState", 0x2, 1500, out r);
        SendMessageTimeout((IntPtr)0xFFFF, 0x1A, IntPtr.Zero, "Policy", 0x2, 1500, out r);
    }
    public static void Notify(int ev, string path)
    {
        IntPtr p = Marshal.StringToHGlobalUni(path);
        try { SHChangeNotify(ev, 0x5 | 0x1000, p, IntPtr.Zero); } finally { Marshal.FreeHGlobal(p); }
    }

    public static BitmapSource GetIcon(string path, int size)
    {
        IShellItemImageFactory f = null;
        IntPtr h = IntPtr.Zero;
        try
        {
            SHCreateItemFromParsingName(path, IntPtr.Zero, typeof(IShellItemImageFactory).GUID, out f);
            int hr = f.GetImage(new SIZE { cx = size, cy = size }, 0x4 | 0x1, out h);
            if (hr == 0 && h != IntPtr.Zero)
            {
                var bs = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                DeleteObject(h); h = IntPtr.Zero;
                var conv = new FormatConvertedBitmap(bs, PixelFormats.Bgra32, null, 0);
                conv.Freeze();
                return conv;
            }
        }
        catch { }
        finally
        {
            if (h != IntPtr.Zero) try { DeleteObject(h); } catch { }
            if (f != null) try { Marshal.ReleaseComObject(f); } catch { }
        }
        try
        {
            using (var ic = System.Drawing.Icon.ExtractAssociatedIcon(path))
            {
                if (ic == null) return null;
                var bs = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(ic.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                bs.Freeze(); return bs;
            }
        }
        catch { }
        return null;
    }
}

static class IconCache
{
    static Dictionary<string, BitmapSource> d = new Dictionary<string, BitmapSource>(StringComparer.OrdinalIgnoreCase);
    static Dictionary<string, int> used = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    static void Touch(string key) { used[key] = Environment.TickCount; }
    static void Cap()
    {
        if (d.Count <= IconCacheOpt.Cap) return;
        var keys = new List<string>(d.Keys);
        keys.Sort((a, b) => { int ua, ub; used.TryGetValue(a, out ua); used.TryGetValue(b, out ub); return ua.CompareTo(ub); });
        int drop = d.Count - IconCacheOpt.IdleKeep;
        for (int i = 0; i < drop && i < keys.Count; i++) { d.Remove(keys[i]); used.Remove(keys[i]); }
    }
    static string CacheFile(string path, int size)
    {
        using (var sha = System.Security.Cryptography.SHA1.Create())
        {
            var h = sha.ComputeHash(Encoding.UTF8.GetBytes(path.ToLowerInvariant() + "|" + size));
            var sb = new StringBuilder(); foreach (var b in h) sb.Append(b.ToString("x2"));
            var dir = System.IO.Path.Combine(Store.Dir, "icons"); Directory.CreateDirectory(dir);
            return System.IO.Path.Combine(dir, sb.ToString() + ".png");
        }
    }
    public static BitmapSource Get(string path, int size = 256)
    {
        if (string.IsNullOrEmpty(path)) return null;
        lock (d)
        {
            BitmapSource b; string key = size + "|" + path;
            if (RecycleBin.IsShortcut(path))   // v0.13.2 the bin inside a folder shows its live empty / full icon (read-only check)
            {
                key = size + "|rb|" + (RecycleBin.Count() > 0 ? "full" : "empty");
                if (!d.TryGetValue(key, out b)) { b = Shrink(Native.GetIcon(RecycleBin.Parse, size)); if (b != null) { d[key] = b; Touch(key); } }
                if (b != null) { Touch(key); return b; } key = size + "|" + path;
            }
            if (d.TryGetValue(key, out b)) { Touch(key); return b; }
            string cf = CacheFile(path, size);
            if (File.Exists(cf))
            {
                try
                {
                    using (var fs = new FileStream(cf, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        var dec = BitmapDecoder.Create(fs, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                        b = dec.Frames[0]; b.Freeze();
                    }
                }
                catch { b = null; }
            }
            if (b == null)
            {
                b = Native.GetIcon(path, size);
                if (b != null) { try { var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(b)); using (var fs = new FileStream(cf, FileMode.Create)) enc.Save(fs); } catch { } }
            }
            b = Shrink(b); d[key] = b; Touch(key); Cap(); return b;
        }
    }
    public static BitmapSource ForApp(AppCfg a)
    {
        if (a == null) return null;
        if (!string.IsNullOrEmpty(a.icon) && File.Exists(a.icon)) { var c = Custom(a.icon); if (c != null) return c; }
        if (LockedVault.IsVaultPath(a.path)) return LockedVault.IconFor(a);
        return Get(a.path);
    }
    public static BitmapSource Custom(string f)
    {
        lock (d)
        {
            BitmapSource b; string key = "c|" + f;
            if (d.TryGetValue(key, out b)) { Touch(key); return b; }
            string ext = System.IO.Path.GetExtension(f).ToLowerInvariant();
            if (ext == ".ico" || ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp")
            {
                try
                {
                    using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        var dec = BitmapDecoder.Create(fs, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                        var best = dec.Frames.OrderByDescending(x => x.PixelWidth).First();
                        var conv = new FormatConvertedBitmap(best, PixelFormats.Bgra32, null, 0); conv.Freeze(); b = Shrink(conv);
                    }
                }
                catch { b = null; }
            }
            else b = Get(f);
            d[key] = b; Touch(key); Cap(); return b;
        }
    }
    // RAM: icons are never shown bigger than 128 px (x the screen scale); keep only that many pixels in memory, not the 256 px source
    public static int MaxPx { get { try { return (int)Math.Ceiling(128 * Math.Max(1, Glass.Dpi())); } catch { return 128; } } }
    public static BitmapSource Shrink(BitmapSource b)
    {
        try
        {
            int cap = MaxPx; if (b == null || b.PixelWidth <= cap) return b;
            double k = cap / (double)Math.Max(b.PixelWidth, b.PixelHeight);
            var tb = new TransformedBitmap(b, new ScaleTransform(k, k));
            var wb = new WriteableBitmap(tb); wb.Freeze(); return wb;   // a concrete copy: the big source is not kept
        }
        catch { return b; }
    }
    public static int Count { get { lock (d) return d.Count; } }
    public static void Trim() { TrimIdle(); }
    // Drop bitmaps that have not been shown recently. Keep a small warm set so the next folder open does not flicker.
    public static void TrimIdle()
    {
        lock (d)
        {
            if (d.Count <= IconCacheOpt.IdleKeep) { Cap(); return; }
            int now = Environment.TickCount;
            var drop = new List<string>();
            foreach (var kv in used)
            {
                int age = now - kv.Value; if (age < 0) age = int.MaxValue;
                if (age > 20000) drop.Add(kv.Key);
            }
            drop.Sort((a, b) => { int ua, ub; used.TryGetValue(a, out ua); used.TryGetValue(b, out ub); return ua.CompareTo(ub); });
            int keep = IconCacheOpt.IdleKeep;
            int canDrop = Math.Max(0, d.Count - keep);
            for (int i = 0; i < drop.Count && i < canDrop; i++) { d.Remove(drop[i]); used.Remove(drop[i]); }
            Cap();
        }
    }
    public static void Forget(string path)
    {
        lock (d) { d.Remove("256|" + path); used.Remove("256|" + path); }
        try { var cf = CacheFile(path, 256); if (File.Exists(cf)) File.Delete(cf); } catch { }
    }
}
// ---------------------------------------------------------------- storage
// ---------------------------------------------------------------- Unicode shortcut (.lnk) support: IShellLinkW + IPersistFile
// Method order below MUST match the native IShellLinkW vtable exactly (shobjidl_core.h):
//  GetPath, GetIDList, SetIDList, GetDescription, SetDescription, GetWorkingDirectory, SetWorkingDirectory, GetArguments,
//  SetArguments, GetHotkey, SetHotkey, GetShowCmd, SetShowCmd, GetIconLocation, SetIconLocation, SetRelativePath, Resolve, SetPath
[ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellLinkW
{
    void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
    void GetIDList(out IntPtr ppidl);
    void SetIDList(IntPtr pidl);
    void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cch);
    void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
    void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cch);
    void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
    void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cch);
    void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
    void GetHotkey(out ushort pwHotkey);
    void SetHotkey(ushort wHotkey);
    void GetShowCmd(out int piShowCmd);
    void SetShowCmd(int iShowCmd);
    void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cch, out int piIcon);
    void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
    void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
    void Resolve(IntPtr hwnd, uint fFlags);
    void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
}

[ComImport, Guid("00021401-0000-0000-C000-000000000046")]
class CShellLink { }

static class ShellLinkW
{
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHParseDisplayName(string name, IntPtr bc, out IntPtr pidl, uint sfgaoIn, out uint sfgaoOut);
    [DllImport("shell32.dll")] static extern void ILFree(IntPtr pidl);
    // a shortcut that points at the real Recycle Bin shell item (its live empty / full icon, dropping files on it recycles them)
    public static bool CreateForItem(string lnkPath, string parse, string description)
    {
        object o = null; IntPtr pidl = IntPtr.Zero;
        try
        {
            uint a; if (SHParseDisplayName(parse, IntPtr.Zero, out pidl, 0, out a) != 0 || pidl == IntPtr.Zero) return false;
            o = new CShellLink(); var link = (IShellLinkW)o;
            link.SetIDList(pidl); link.SetDescription(description ?? "");
            ((System.Runtime.InteropServices.ComTypes.IPersistFile)o).Save(lnkPath, true);
            return File.Exists(lnkPath);
        }
        catch { return false; }
        finally { if (pidl != IntPtr.Zero) ILFree(pidl); if (o != null) Marshal.FinalReleaseComObject(o); }
    }
    public static void Create(string lnkPath, string target, string args, string workDir, string iconPath, string description)
    {
        object o = null;
        try
        {
            o = new CShellLink();
            var link = (IShellLinkW)o;
            link.SetPath(target);
            link.SetArguments(args ?? "");
            link.SetWorkingDirectory(workDir ?? "");
            if (!string.IsNullOrEmpty(iconPath)) link.SetIconLocation(iconPath, 0);
            link.SetDescription(description ?? "");
            link.SetShowCmd(1);   // SW_SHOWNORMAL
            ((System.Runtime.InteropServices.ComTypes.IPersistFile)o).Save(lnkPath, true);
        }
        finally { if (o != null) Marshal.FinalReleaseComObject(o); }
    }

    /// <summary>Target path of a .lnk ("" when the shortcut points to a non-file shell item). Throws if the file cannot be read.</summary>
    public static string ReadTarget(string lnkPath)
    {
        object o = null;
        try
        {
            o = new CShellLink();
            ((System.Runtime.InteropServices.ComTypes.IPersistFile)o).Load(lnkPath, 0);   // STGM_READ
            var sb = new StringBuilder(1024);
            ((IShellLinkW)o).GetPath(sb, sb.Capacity, IntPtr.Zero, 0);
            return sb.ToString();
        }
        finally { if (o != null) Marshal.FinalReleaseComObject(o); }
    }
}

static class Store
{
    // data folder: next to the exe (portable) when that folder is writable, otherwise %LOCALAPPDATA%\DeskPods (e.g. when installed under Program Files)
    public static string Dir = PickDir(AppDomain.CurrentDomain.BaseDirectory);
    public static bool DirWritable(string d)
    {
        try
        {
            if (string.IsNullOrEmpty(d) || !Directory.Exists(d)) return false;
            string p = System.IO.Path.Combine(d, ".wprobe_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp");
            File.WriteAllText(p, "x"); File.Delete(p); return true;
        }
        catch { return false; }
    }
    public static string FallbackDir { get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeskPods"); } }
    public static string PickDir(string baseDir)
    {
        if (DirWritable(baseDir)) return baseDir;
        string fb = FallbackDir;
        try { Directory.CreateDirectory(fb); } catch { }
        return fb + "\\";
    }
    public static string Exe = Assembly.GetEntryAssembly().Location;
    static JavaScriptSerializer js = new JavaScriptSerializer();
    public static string FDir { get { var d = System.IO.Path.Combine(Dir, "folders"); Directory.CreateDirectory(d); return d; } }
    public static string Desktop { get { return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); } }
    static UTF8Encoding U8 = new UTF8Encoding(false);

    public static List<FolderCfg> LoadAll()
    {
        var l = new List<FolderCfg>();
        foreach (var f in Directory.GetFiles(FDir, "*.json"))
        {
            try { var c = js.Deserialize<FolderCfg>(File.ReadAllText(f, Encoding.UTF8)); if (c != null && !string.IsNullOrEmpty(c.id) && c.id != GamesHost.Id) { LockedVault.Attach(c); l.Add(c); } } catch { }   // the virtual Games folder is not an app folder
        }
        return l.OrderBy(x => x.name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
    public static FolderCfg Load(string id)
    {
        var f = System.IO.Path.Combine(FDir, id + ".json");
        if (!File.Exists(f)) return null;
        try { var c = js.Deserialize<FolderCfg>(File.ReadAllText(f, Encoding.UTF8)); if (c != null) { if (c.coverMode == null) c.coverMode = "grid"; if (c.coverEmoji == null) c.coverEmoji = ""; if (c.coverImage == null) c.coverImage = ""; } LockedVault.Attach(c); return c; } catch { return null; }
    }
    public static void SaveJson(FolderCfg c)
    {
        if (c.locked) LockedVault.SaveIfOwned(c);   // v0.11: the decrypted list goes only into the encrypted index
        lastSelf = Environment.TickCount; WriteAtomic(System.IO.Path.Combine(FDir, c.id + ".json"), JsonFor(c)); lastSelf = Environment.TickCount;
    }
    // a locked folder's json never holds its items (names, paths, icons)
    public static string JsonFor(FolderCfg c)
    {
        if (c == null || !c.locked) return js.Serialize(c);
        var keep = c.apps; c.apps = new List<AppCfg>();
        try { return js.Serialize(c); } finally { c.apps = keep; }
    }
    public static Settings LoadSettings()
    {
        try { var f = System.IO.Path.Combine(Dir, "settings.json"); if (File.Exists(f)) return ParseSettings(File.ReadAllText(f, Encoding.UTF8)); } catch { }
        return new Settings();
    }
    // an existing settings.json (v0.9.0 / v0.9.1) has no "firstRunDone": that user already set DeskPods up, so no welcome dialog
    public static Settings ParseSettings(string json)
    {
        var s = js.Deserialize<Settings>(json) ?? new Settings();
        if (json != null && json.IndexOf("\"firstRunDone\"", StringComparison.Ordinal) < 0) s.firstRunDone = true;
        if (s.lastUpdateCheckUtc == null) s.lastUpdateCheckUtc = "";
        if (s.lastSeenVersion == null) s.lastSeenVersion = "";
        if (s.pendingUpdateNotice == null) s.pendingUpdateNotice = "";
        if (s.installedVersion == null) s.installedVersion = "";
        if (s.lastUpdatedUtc == null) s.lastUpdatedUtc = "";
        if (json != null && json.IndexOf("\"borderGlow\"", StringComparison.Ordinal) < 0) s.borderGlow = 40;
        ThemePack.Defaults(s);
        if (s.matchWallpaper && FolderLook.NormTint(s.wallpaperAccent).Length > 0) s.accent = FolderLook.NormTint(s.wallpaperAccent);
        return s;
    }
    // set once at startup (UpdateNotice.Decide): every save keeps the current lastSeenVersion, even from a Settings object loaded earlier
    public static string SeenVersion;
    // v0.9.5: the in-app update notice is shared by the host and the settings window; a Settings object loaded before it was set / dismissed must not undo it
    public static string PendingNotice;
    public static void SaveSettings(Settings s) { if (SeenVersion != null && s != null) s.lastSeenVersion = SeenVersion; if (PendingNotice != null && s != null) s.pendingUpdateNotice = PendingNotice; AboutInfo.ApplyPin(s); WriteAtomic(System.IO.Path.Combine(Dir, "settings.json"), js.Serialize(s)); }
    // v0.13.5 a save never leaves a half-written file (a crash / power cut mid-write used to make a folder or the settings vanish):
    // the full text goes to a temp file first, then replaces the old one in one step; if that fails it falls back to the old direct write
    public static void WriteAtomic(string path, string text)
    {
        string tmp = path.Substring(0, path.Length - 5) + ".tmp~";   // not *.json, so the folder watcher ignores it
        for (int i = 0; i < 4; i++)
        {
            try
            {
                File.WriteAllText(tmp, text, U8);
                if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
                return;
            }
            catch (IOException) { System.Threading.Thread.Sleep(25); }
            catch (UnauthorizedAccessException) { System.Threading.Thread.Sleep(25); }
        }
        try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
        File.WriteAllText(path, text, U8);
    }
    // the x on the in-app update banner: the notice is gone for good
    public static void ClearPendingNotice() { PendingNotice = ""; try { SaveSettings(LoadSettings()); } catch { } }

    public static string SafeName(string n)
    {
        foreach (var ch in System.IO.Path.GetInvalidFileNameChars()) n = n.Replace(ch.ToString(), "");
        n = n.Trim().TrimEnd('.');
        return n.Length == 0 ? "Folder" : n;
    }
    static int lastSelf;
    public static bool RecentSelfWrite { get { return Environment.TickCount - lastSelf < 700; } }
    public static string HostLnkDir { get { var d = System.IO.Path.Combine(Dir, "hostlnk"); Directory.CreateDirectory(d); return d; } }
    public static string ShortcutDir() { return LoadSettings().hostMode ? HostLnkDir : Desktop; }
    public static string UniquePath(string dir, string file)
    {
        var n = System.IO.Path.GetFileNameWithoutExtension(file); var e = System.IO.Path.GetExtension(file);
        var p = System.IO.Path.Combine(dir, file); int i = 2;
        while (File.Exists(p) || Directory.Exists(p)) p = System.IO.Path.Combine(dir, n + " (" + (i++) + ")" + e);
        return p;
    }
    public static void MakeLnk(string lnk, string target, string args, string icon, string desc, string work = null)
    {
        // Pure Unicode COM (IShellLinkW + IPersistFile): works for any path / name on any Windows locale (no ANSI code page round-trip).
        ShellLinkW.Create(lnk, target, args ?? "", work ?? Dir, icon, desc ?? "");
    }
    public static string LnkTarget(string lnk)
    {
        try { return ShellLinkW.ReadTarget(lnk); } catch { return null; }
    }

    public static void Regenerate(FolderCfg f) { Regenerate(f, false); }
    public static void Regenerate(FolderCfg f, bool normalized)
    {
        if (GamesHost.IsGames(f)) { SaveJson(f); return; }   // the Games folder has no Desktop directory and no shortcut: only its look is saved
        if (f.locked) { try { LockedDesk.Ensure(f, false); } catch (Exception ex) { Crash.Log("LockedDesk.Ensure", ex); } }
        if (!normalized && !f.locked) { try { RealFolders.Normalize(f, false); } catch (Exception ex) { Crash.Log("RealFolders.Normalize", ex); } }
        Nest.SyncParent(f);
        if (!string.IsNullOrEmpty(f.parentId))
        {   // nested folders stay inside the parent directory: no desktop shortcut
            try { if (!string.IsNullOrEmpty(f.shortcut) && File.Exists(f.shortcut)) { File.Delete(f.shortcut); Native.Notify(0x4, f.shortcut); } } catch { }
            f.shortcut = null;
            SaveJson(f);
            try { RealFolders.WriteIcon(f); } catch { }
            return;
        }
        var icons = f.locked ? new List<BitmapSource>() : f.apps.Take(9).Select(a => IconCache.ForApp(a)).ToList();   // a locked tile never shows what is inside
        string ico = System.IO.Path.Combine(FDir, f.id + "_" + DateTime.UtcNow.Ticks + ".ico");
        string lookAcc = "#0A84FF"; try { lookAcc = LoadSettings().accent; } catch { }
        Gfx.WriteIco(ico, s => FolderLook.Render(s, icons, f, lookAcc));
        string sdir = ShortcutDir();
        string lnk = System.IO.Path.Combine(sdir, SafeName(f.name) + ".lnk");
        int i = 2;
        while (File.Exists(lnk) && !string.Equals(lnk, f.shortcut, StringComparison.OrdinalIgnoreCase))
            lnk = System.IO.Path.Combine(sdir, SafeName(f.name) + " (" + (i++) + ").lnk");
        if (!string.IsNullOrEmpty(f.shortcut) && !string.Equals(f.shortcut, lnk, StringComparison.OrdinalIgnoreCase) && File.Exists(f.shortcut))
        { File.Delete(f.shortcut); Native.Notify(0x4, f.shortcut); }
        MakeLnk(lnk, Exe, "--folder " + f.id, ico, f.name);
        string oldIco = f.ico;
        f.shortcut = lnk; f.ico = ico;
        if (!string.IsNullOrEmpty(oldIco) && File.Exists(oldIco) && oldIco != ico) { try { File.Delete(oldIco); } catch { } }
        SaveJson(f);
        Native.Notify(0x2, lnk); Native.Notify(0x2000, lnk);
        RealFolders.WriteIcon(f); RealFolders.WriteLog();
        Native.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
    }
    public static void Delete(FolderCfg f) { Delete(f, true); }
    public static void Delete(FolderCfg f, bool release)
    {
        if (GamesHost.IsGames(f)) { GamesHost.Apply(false); return; }
        if (f.locked) { release = false; LockedVault.DeleteVault(f.id); LockedDesk.RemoveDir(f.id); }   // keeps the vault if it still holds encrypted files (the UI asks to remove the lock first)
        if (release)
        {   // whatever is still inside goes the safe way: shortcuts to the Recycle Bin, real files back to the desktop as one tidy block at the folder's spot
            var back = RealFolders.Release(f, false);
            if (back.Count > 0) { try { var dh = DeskHost.Instance; if (dh != null) dh.PlaceRestored(f, back); } catch { } }
        }
        try { if (!string.IsNullOrEmpty(f.shortcut) && File.Exists(f.shortcut)) { File.Delete(f.shortcut); Native.Notify(0x4, f.shortcut); } } catch { }
        try { if (!string.IsNullOrEmpty(f.ico) && File.Exists(f.ico)) File.Delete(f.ico); } catch { }
        try { File.Delete(System.IO.Path.Combine(FDir, f.id + ".json")); } catch { }
        Native.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
    }

    // ---- resident host mode
    public static bool HostRunning() { return HostGate.Exists(HostGate.MutexName); }
    // Two callers can both observe "not running" and both start a process. The child claims HostGate
    // itself, so only one of them stays up; the other signals the winner and exits.
    public static void StartHost() { if (!HostRunning()) Process.Start(new ProcessStartInfo(Exe, "--host") { UseShellExecute = false }); }
    public static void StopHost()
    {
        try { var ev = EventWaitHandle.OpenExisting("Local\\DeskPodsHostQuit"); ev.Set(); } catch { }
        for (int i = 0; i < 30 && HostRunning(); i++) System.Threading.Thread.Sleep(100);
        if (HostRunning())
        {
            try { int pid = int.Parse(File.ReadAllText(System.IO.Path.Combine(Dir, "host.pid")).Trim()); var hp = Process.GetProcessById(pid); if (IsDeskPods(hp)) hp.Kill(); } catch { }   /* v0.13.6 never another app that reused an old id */
        }
    }
    // v0.13.6 the forced stop only ever ends a DeskPods process (a stale host.pid can point at another app that got the same id)
    public static bool IsDeskPods(Process p)
    {
        try { return p != null && string.Equals(p.ProcessName, Process.GetCurrentProcess().ProcessName, StringComparison.OrdinalIgnoreCase); } catch { return false; }
    }
    public static void SetHostMode(bool on)
    {
        var s = LoadSettings(); s.hostMode = on; if (!on) s.takeover = false; SaveSettings(s);
        string target = on ? HostLnkDir : Desktop;
        foreach (var f in LoadAll())
        {
            if (string.IsNullOrEmpty(f.shortcut) || !File.Exists(f.shortcut)) continue;
            if (string.Equals(System.IO.Path.GetDirectoryName(f.shortcut), target, StringComparison.OrdinalIgnoreCase)) continue;
            var dest = UniquePath(target, System.IO.Path.GetFileName(f.shortcut));
            File.Move(f.shortcut, dest); Native.Notify(0x4, f.shortcut);
            f.shortcut = dest; SaveJson(f); Native.Notify(0x2, dest);
        }
        Native.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
        {
            if (on && s.autostart) k.SetValue("DeskPods", "\"" + Exe + "\" --host"); else k.DeleteValue("DeskPods", false);
        }
        if (on) StartHost(); else StopHost();
    }
}

// ---------------------------------------------------------------- drag & drop items
enum DragOutcome { None, Remove, Keep }
static class Items
{
    public const string FMT = "DeskPodsItem";
    public static string ItemsDir { get { var d = System.IO.Path.Combine(Store.Dir, "items"); Directory.CreateDirectory(d); return d; } }
    public static string Marker { get { return System.IO.Path.Combine(Store.Dir, "drag.marker"); } }
    public static void Mark(string s) { try { File.WriteAllText(Marker, s); } catch { } }
    static bool UnderDesktop(string p)
    {
        try { return string.Equals(System.IO.Path.GetDirectoryName(p), Store.Desktop, StringComparison.OrdinalIgnoreCase); } catch { return false; }
    }
    static bool SamePath(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

    public static string[] Paths(IDataObject d)
    {
        try { if (d.GetDataPresent(DataFormats.FileDrop)) return (string[])d.GetData(DataFormats.FileDrop); } catch { }
        return new string[0];
    }
    public static AppCfg ParseItem(IDataObject d, out string srcId)
    {
        srcId = null; var s = d.GetData(FMT) as string; if (s == null) return null;
        var p = s.Split('\t'); if (p.Length < 5) return null;
        srcId = p[0];
        return new AppCfg { moved = p[1] == "1", origName = p[2].Length > 0 ? p[2] : null, name = p[3], path = string.Join("\t", p.Skip(4)) };
    }

    // add external paths; desktop shortcuts are moved into the folder (hidden from the desktop), everything else keeps its path
    public static List<AppCfg> AddPaths(FolderCfg f, IEnumerable<string> paths)
    {
        var added = new List<AppCfg>();
        if (GamesHost.IsGames(f)) return added;   // the Games folder only lists installed games
        if (f.locked)
        {   // v0.12.3: from a window (UI thread) the files are encrypted in the background, never on the UI thread
            var pl = paths.ToArray();
            if (System.Windows.Threading.Dispatcher.FromThread(System.Threading.Thread.CurrentThread) != null && !LockedVault.SyncForTest)
            { string fid = f.id; System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() => LockedDesk.EncryptInto(null, fid, pl, null, null))); return new List<AppCfg>(); }
            int sk, kp; return LockedVault.AddPaths(f, pl, out sk, out kp);
        }
        foreach (var p in paths)
        {
            if (!(File.Exists(p) || Directory.Exists(p))) continue;
            if (f.apps.Any(x => SamePath(x.path, p))) continue;
            if (Directory.Exists(p) && SamePath(p, f.dir)) continue;
            if (Directory.Exists(p) && RealFolders.IsAppDir(p))
            {   // nest a DeskPods folder, unless that would cycle or touch a locked folder
                string nid = RealFolders.MarkerId(p);
                if (Nest.MovePathInto(p, f)) { try { RealFolders.Normalize(f, false); } catch { } var hit = f.apps.FirstOrDefault(x => string.Equals(x.folderId, nid, StringComparison.OrdinalIgnoreCase)); if (hit != null) added.Add(hit); }
                continue;
            }
            string ext = System.IO.Path.GetExtension(p).ToLowerInvariant();
            bool isFile = File.Exists(p);
            if (isFile && ext == ".lnk") { var tg = Store.LnkTarget(p); if (tg != null && SamePath(tg, Store.Exe)) continue; }
            var a = new AppCfg { name = isFile ? System.IO.Path.GetFileNameWithoutExtension(p) : System.IO.Path.GetFileName(p.TrimEnd('\\')), path = p };
            if (a.name.Length == 0) a.name = p;
            if (!string.IsNullOrEmpty(f.dir))
            {   // real folder: the file moves into the directory (or a real shortcut is created there)
                try { RealFolders.EnsureDir(f); } catch { }
                RealFolders.Place(f, a, false);
            }
            else if (isFile && (ext == ".lnk" || ext == ".url") && UnderDesktop(p))
            {
                try
                {
                    var sub = System.IO.Path.Combine(ItemsDir, Guid.NewGuid().ToString("N").Substring(0, 8)); Directory.CreateDirectory(sub);
                    var dest = System.IO.Path.Combine(sub, System.IO.Path.GetFileName(p));
                    File.Move(p, dest); Native.Notify(0x4, p);
                    a.path = dest; a.moved = true; a.origName = System.IO.Path.GetFileName(p);
                }
                catch { }
            }
            f.apps.Add(a); added.Add(a);
        }
        return added;
    }

    // an item dragged in from another folder: add it and move its real file in right away (so the source folder sees it gone)
    // folder-to-folder move: the target gets the item (de-duplicated; a real file moves into its directory); the caller removes it from the source
    public static bool MoveBetween(FolderCfg target, AppCfg it) { return Adopt(target, it); }
    public static bool Adopt(FolderCfg f, AppCfg it)
    {
        if (GamesHost.IsGames(f) || (it != null && GamesHost.IsGamePath(it.path))) return false;
        if (it == null || LockedVault.IsVaultPath(it.path)) return false;   // an encrypted item never leaves its vault this way
        if (f.locked) return LockedVault.Adopt(f, it);
        if (f.apps.Any(x => SamePath(x.path, it.path))) return false;
        if (!string.IsNullOrEmpty(it.path) && Directory.Exists(it.path) && RealFolders.IsAppDir(it.path))
            return Nest.MovePathInto(it.path, f);
        f.apps.Add(it);
        if (!string.IsNullOrEmpty(f.dir) || RealFolders.InAppDir(it.path)) { try { RealFolders.EnsureDir(f); RealFolders.Place(f, it, false); } catch { } }
        return true;
    }
    // removed from a folder: its real file goes back to the desktop (never deleted)
    public static string Detach(AppCfg a)
    {
        if (a != null && RealFolders.InAppDir(a.path)) { try { return RealFolders.ToDesktop(a.path); } catch { } return null; }
        if (a == null || !a.moved || !File.Exists(a.path)) return null;
        try
        {
            var dest = Store.UniquePath(Store.Desktop, a.origName ?? System.IO.Path.GetFileName(a.path));
            File.Move(a.path, dest);
            try { var d = System.IO.Path.GetDirectoryName(a.path); if (Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); } catch { }
            Native.Notify(0x2, dest);
            return dest;
        }
        catch { }
        return null;
    }
    // drag-out onto the desktop: make sure the item is there as a shortcut, never touch the real target
    public static string RestoreToDesktop(AppCfg a)
    {
        if (a.moved || RealFolders.InAppDir(a.path)) return Detach(a);
        if (UnderDesktop(a.path)) return a.path;
        string ext = System.IO.Path.GetExtension(a.path).ToLowerInvariant();
        if (File.Exists(a.path) && (ext == ".lnk" || ext == ".url"))
        { var dest = Store.UniquePath(Store.Desktop, System.IO.Path.GetFileName(a.path)); File.Copy(a.path, dest); Native.Notify(0x2, dest); return dest; }
        string lnk = Store.UniquePath(Store.Desktop, Store.SafeName(a.name) + ".lnk");
        bool isDir = Directory.Exists(a.path);
        Store.MakeLnk(lnk, a.path, "", isDir ? null : a.path, a.name, isDir ? a.path : System.IO.Path.GetDirectoryName(a.path));
        Native.Notify(0x2, lnk);
        return lnk;
    }
    static string MakeTempLnk(AppCfg a)
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DeskPods_drag");
        Directory.CreateDirectory(dir);
        try { foreach (var f in Directory.GetFiles(dir)) File.Delete(f); } catch { }
        var lnk = System.IO.Path.Combine(dir, Store.SafeName(a.name) + ".lnk");
        bool isDir = Directory.Exists(a.path);
        Store.MakeLnk(lnk, a.path, "", isDir ? null : a.path, a.name, isDir ? a.path : System.IO.Path.GetDirectoryName(a.path));
        return lnk;
    }

    public static string ImportIcon(string file)
    {
        try
        {
            string ext = System.IO.Path.GetExtension(file).ToLowerInvariant();
            if (ext == ".ico" || ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp")
            {
                var dir = System.IO.Path.Combine(Store.Dir, "customicons"); Directory.CreateDirectory(dir);
                var dest = System.IO.Path.Combine(dir, Guid.NewGuid().ToString("N").Substring(0, 10) + ext);
                File.Copy(file, dest, true);
                return IconCache.Custom(dest) != null ? dest : null;
            }
            return IconCache.Custom(file) != null ? file : null;
        }
        catch { return null; }
    }
    public static List<AppCfg> PickAndAdd(FolderCfg f, Window owner)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Title = L.T("הוסף אפליקציה או קובץ"), Multiselect = true, CheckFileExists = true, DereferenceLinks = false,
            Filter = L.T("אפליקציות וקיצורים (*.exe;*.lnk;*.url)|*.exe;*.lnk;*.url|כל הקבצים (*.*)|*.*") };
        bool? ok = owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
        if (ok != true) return new List<AppCfg>();
        return AddPaths(f, dlg.FileNames);
    }

    public static DragOutcome Drag(DependencyObject src, FolderCfg f, AppCfg a)
    {
        try { File.Delete(Marker); } catch { }
        var data = new DataObject();
        data.SetData(FMT, string.Join("\t", new[] { f.id, a.moved ? "1" : "0", a.origName ?? "", a.name ?? "", a.path }));
        string file = a.path, tmp = null; DragDropEffects allowed;
        string ext = System.IO.Path.GetExtension(a.path).ToLowerInvariant();
        bool isFile = File.Exists(a.path); bool real = RealFolders.InAppDir(a.path);
        if (real || a.moved) allowed = DragDropEffects.Copy | DragDropEffects.Move;
        else if (isFile && UnderDesktop(a.path)) allowed = DragDropEffects.Move;
        else if (isFile && (ext == ".lnk" || ext == ".url")) allowed = DragDropEffects.Copy;
        else { try { tmp = MakeTempLnk(a); file = tmp; } catch { } allowed = DragDropEffects.Copy | DragDropEffects.Move; }
        var sc = new System.Collections.Specialized.StringCollection(); sc.Add(file);
        data.SetFileDropList(sc);
        var ghost = new DragGhost(IconCache.ForApp(a), Math.Max(72, Math.Min(112, Store.LoadSettings().iconSize * 1.3)));
        GiveFeedbackEventHandler gf = (s2, e2) => { if (!ghost.Shown) return; ghost.SetEffect(e2.Effects); e2.UseDefaultCursors = false; Mouse.SetCursor(Cursors.None); e2.Handled = true; };
        var uie = src as UIElement; if (uie != null) uie.GiveFeedback += gf;
        ghost.Begin();
        DragDropEffects eff;
        DesktopSurface.Catch(true);
        DeskDropPreview.Begin(null, null, "app drag (out of a folder)", false);
        try { eff = DragDrop.DoDragDrop(src, data, allowed); }
        finally { DeskDropPreview.End(true); DesktopSurface.Catch(false); if (uie != null) uie.GiveFeedback -= gf; ghost.End(); }
        DragOutcome r = DragOutcome.None;
        if (File.Exists(Marker))
        {
            string m = ""; try { m = File.ReadAllText(Marker); File.Delete(Marker); } catch { }
            r = m.StartsWith("keep") ? DragOutcome.Keep : DragOutcome.Remove;
        }
        else if (eff != DragDropEffects.None && real)
            r = (File.Exists(a.path) || Directory.Exists(a.path)) ? DragOutcome.Keep : DragOutcome.Remove;   // Explorer moved it out = removed; copied = stays
        else if (eff != DragDropEffects.None)
        {
            r = DragOutcome.Remove;
            if (a.moved && File.Exists(a.path))
            {   // Explorer copied the shortcut to its new place; the stored copy is now redundant
                try { File.Delete(a.path); var d = System.IO.Path.GetDirectoryName(a.path); if (Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); } catch { }
            }
        }
        if (tmp != null) { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } }
        return r;
    }
    public static bool HasItem(IDataObject d) { return d.GetDataPresent(FMT); }
    public static bool HasFiles(IDataObject d) { return d.GetDataPresent(DataFormats.FileDrop); }
}
// ---------------------------------------------------------------- graphics
static class Gfx
{
    public static Color Parse(string s)
    {
        try { return (Color)ColorConverter.ConvertFromString(s); } catch { return Color.FromRgb(0x0A, 0x84, 0xFF); }
    }
    public static BitmapSource RenderBitmap(int s, List<BitmapSource> icons) { return RenderBitmap(s, icons, "", "", Color.FromRgb(0x0A, 0x84, 0xFF)); }
    // v0.9.5: tint = "#RRGGBB" or "" (default glass); badge = one symbol glyph or "" (none); accent colors the badge when there is no tint
    public static BitmapSource RenderBitmap(int s, List<BitmapSource> icons, string tint, string badge, Color accent)
    {
        return RenderBitmap(s, icons, tint, badge, accent, null);
    }
    public static BitmapSource RenderBitmap(int s, List<BitmapSource> icons, string tint, string badge, Color accent, FolderCfg cover)
    {
        var dv = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.HighQuality);
        bool hasTint = !string.IsNullOrEmpty(tint); Color tc = hasTint ? Parse(tint) : accent;
        var look = ThemeLook.Live();
        using (var dc = dv.RenderOpen())
        {
            double rad = s * 0.225, inset = Math.Max(0.5, s * 0.01);
            var rect = new Rect(inset, inset, s - 2 * inset, s - 2 * inset);
            Color top, bot, border; double borderW;
            ThemeLook.TileColors(look, accent, hasTint, tc, out top, out bot, out border, out borderW);
            dc.DrawRoundedRectangle(new LinearGradientBrush(top, bot, 90),
                new Pen(new SolidColorBrush(border), Math.Max(1, s / (hasTint || ThemeLook.Style(look) == "neon" ? 80.0 : 128.0) * borderW)), rect, rad, rad);
            var gl = new LinearGradientBrush();
            gl.StartPoint = new Point(0, 0); gl.EndPoint = new Point(0, 1);
            byte hi = ThemeLook.Style(look) == "light" ? (byte)0x55 : (byte)0x34;
            gl.GradientStops.Add(new GradientStop(Color.FromArgb(hi, 255, 255, 255), 0));
            gl.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 255, 255, 255), 0.55));
            dc.DrawRoundedRectangle(gl, null, rect, rad, rad);
            if (ThemeLook.Style(look) == "neon")
            {
                Color neon = hasTint ? tc : accent;
                dc.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(0x66, neon.R, neon.G, neon.B)), Math.Max(1.4, s / 48.0)), rect, rad, rad);
            }
            if (FolderCover.IsEmoji(cover))
            {
                var emo = FolderCover.EmojiOf(cover.coverEmoji, Math.Max(16, (int)Math.Round(s * 0.62)));
                if (emo != null)
                {
                    double sz = s * 0.62, x = (s - sz) / 2, y = (s - sz) / 2;
                    dc.DrawImage(emo, new Rect(x, y, sz, sz));
                }
            }
            else if (FolderCover.IsImage(cover))
            {
                var pic = FolderCover.ImageOf(cover);
                if (pic != null)
                {
                    double sz = s * 0.62, x = (s - sz) / 2, y = (s - sz) / 2;
                    dc.PushClip(new RectangleGeometry(new Rect(x, y, sz, sz), s * 0.12, s * 0.12));
                    dc.DrawImage(pic, new Rect(x, y, sz, sz));
                    dc.Pop();
                }
            }
            else
            {
                double pad = s * 0.15, gap = s * 0.05, it = (s - 2 * pad - 2 * gap) / 3;
                if (icons != null) for (int i = 0; i < 9 && i < icons.Count; i++)
                {
                    if (icons[i] == null) continue;
                    double x = pad + (i % 3) * (it + gap), y = pad + (i / 3) * (it + gap);
                    dc.DrawImage(icons[i], new Rect(x, y, it, it));
                }
            }
            // v0.9.5 polish: the folder symbol is NOT drawn on the tile any more (it covered the top-right app icon);
            // it sits inline next to the folder name under the tile (Widget) / in the sidebar, and next to the title in the open folder.
        }
        var rtb = new RenderTargetBitmap(s, s, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv); rtb.Freeze();
        return FolderCover.CopyFrozen(rtb);
    }
    public static BitmapSource RenderManagerIcon(int s)
    {
        var dv = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.HighQuality);
        using (var dc = dv.RenderOpen())
        {
            double rad = s * 0.225, inset = Math.Max(0.5, s * 0.01);
            var rect = new Rect(inset, inset, s - 2 * inset, s - 2 * inset);
            dc.DrawRoundedRectangle(new LinearGradientBrush(Color.FromRgb(0x56, 0x56, 0x66), Color.FromRgb(0x1A, 0x1A, 0x22), 90),
                new Pen(new SolidColorBrush(Color.FromArgb(0x66, 255, 255, 255)), Math.Max(1, s / 128.0)), rect, rad, rad);
            double pad = s * 0.17, gap = s * 0.07, it = (s - 2 * pad - gap) / 2, r = it * 0.26;
            Color[][] cs = { new[] { Color.FromRgb(0x5E, 0xB5, 0xFF), Color.FromRgb(0x0A, 0x6C, 0xE0) }, new[] { Color.FromRgb(0xFF, 0xC0, 0x4D), Color.FromRgb(0xF0, 0x7A, 0x00) },
                             new[] { Color.FromRgb(0x6C, 0xE6, 0x8A), Color.FromRgb(0x1F, 0xA8, 0x4A) }, new[] { Color.FromRgb(0xD7, 0x9B, 0xFF), Color.FromRgb(0x8F, 0x3C, 0xE0) } };
            for (int i = 0; i < 4; i++)
            {
                double x = pad + (i % 2) * (it + gap), y = pad + (i / 2) * (it + gap);
                dc.DrawRoundedRectangle(new LinearGradientBrush(cs[i][0], cs[i][1], 90), null, new Rect(x, y, it, it), r, r);
            }
            // plus sign on the last tile
            double cx = pad + it + gap + it / 2, cy = pad + it + gap + it / 2, len = it * 0.5, th = Math.Max(1.5, it * 0.11);
            var wb = Brushes.White;
            dc.DrawRoundedRectangle(wb, null, new Rect(cx - len / 2, cy - th / 2, len, th), th / 2, th / 2);
            dc.DrawRoundedRectangle(wb, null, new Rect(cx - th / 2, cy - len / 2, th, len), th / 2, th / 2);
        }
        var rtb = new RenderTargetBitmap(s, s, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv); rtb.Freeze();
        return rtb;
    }
    public static void WriteIco(string path, Func<int, BitmapSource> render)
    {
        int[] sizes = { 16, 24, 32, 48, 64, 96, 128, 256 };
        var pngs = new List<byte[]>();
        foreach (var z in sizes)
        {
            var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(render(z)));
            using (var ms = new MemoryStream()) { enc.Save(ms); pngs.Add(ms.ToArray()); }
        }
        using (var fs = new FileStream(path, FileMode.Create))
        using (var w = new BinaryWriter(fs))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int off = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                byte b = (byte)(sizes[i] == 256 ? 0 : sizes[i]);
                w.Write(b); w.Write(b); w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                w.Write(pngs[i].Length); w.Write(off); off += pngs[i].Length;
            }
            foreach (var p in pngs) w.Write(p);
        }
    }
    // v0.9.5 smoothness: opaque screenshot straight from the pixels (no GDI HBITMAP + format-convert round trip)
    public static BitmapSource ToOpaqueSource(System.Drawing.Bitmap bmp)
    {
        var rc = new System.Drawing.Rectangle(0, 0, bmp.Width, bmp.Height);
        var d = bmp.LockBits(rc, System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        try
        {
            var bs = BitmapSource.Create(bmp.Width, bmp.Height, 96, 96, PixelFormats.Bgr32, null, d.Scan0, Math.Abs(d.Stride) * bmp.Height, Math.Abs(d.Stride));
            bs.Freeze(); return bs;
        }
        finally { bmp.UnlockBits(d); }
    }
    // pre-blurred backdrop: 1/4 size + 3 box-blur passes. Done ONCE on the CPU, so the popup never runs a live full-screen BlurEffect shader while it animates
    public static BitmapSource PreBlur(BitmapSource full, int radius)
    {
        var tb = new TransformedBitmap(full, new ScaleTransform(0.25, 0.25)); tb.Freeze();
        var small = new FormatConvertedBitmap(tb, PixelFormats.Bgr32, null, 0); small.Freeze();
        int w = small.PixelWidth, h = small.PixelHeight, stride = w * 4;
        var px = new byte[stride * h]; small.CopyPixels(px, stride, 0);
        var tmp = new byte[px.Length];
        for (int pass = 0; pass < 3; pass++) { BoxBlur(px, tmp, w, h, radius, true); BoxBlur(tmp, px, w, h, radius, false); }
        var res = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, px, stride); res.Freeze(); return res;
    }
    static void BoxBlur(byte[] src, byte[] dst, int w, int h, int r, bool horizontal)
    {
        int n = horizontal ? w : h, lines = horizontal ? h : w, step = horizontal ? 4 : w * 4, lineStep = horizontal ? w * 4 : 4;
        int win = 2 * r + 1;
        for (int ln = 0; ln < lines; ln++)
        {
            int baseI = ln * lineStep;
            for (int ch = 0; ch < 3; ch++)
            {
                int sum = 0;
                for (int k = -r; k <= r; k++) sum += src[baseI + Math.Min(n - 1, Math.Max(0, k)) * step + ch];
                for (int i = 0; i < n; i++)
                {
                    dst[baseI + i * step + ch] = (byte)(sum / win);
                    int add = Math.Min(n - 1, i + r + 1), sub = Math.Max(0, i - r);
                    sum += src[baseI + add * step + ch] - src[baseI + sub * step + ch];
                }
                dst[baseI + 3] = 255;
            }
        }
    }
    public static BitmapSource ToSource(System.Drawing.Bitmap bmp)
    {
        IntPtr hb = bmp.GetHbitmap();
        try
        {
            var bs = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(hb, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            var c = new FormatConvertedBitmap(bs, PixelFormats.Bgr32, null, 0); c.Freeze(); return c;
        }
        finally { Native.DeleteObject(hb); }
    }
}

static class Perf
{
    public static bool On; static StringBuilder sb = new StringBuilder(); static DateTime st;
    public static void Init(string[] a) { On = a.Contains("--bench"); if (On) { try { st = Process.GetCurrentProcess().StartTime; } catch { st = DateTime.Now; } } }
    public static void Mark(string n) { if (On) sb.AppendLine(n + " " + (int)(DateTime.Now - st).TotalMilliseconds + "ms"); }
    public static void Flush() { if (On) try { File.WriteAllText(System.IO.Path.Combine(Store.Dir, "perf.log"), sb.ToString()); } catch { } }
}

// ---------------------------------------------------------------- popup
class FolderWindow : Window
{
    // host mode: (source folder id, item) dropped on the popup backdrop -> true when it landed in another app folder under the mouse
    public static Func<string, AppCfg, bool> DropOnOtherFolder;
    const double Pad = 30, R = 36;
    public FolderCfg Cfg;
    public string RootId;
    Settings st = new Settings();
    readonly bool hosted;
    bool closing, wasActive, dragging, visibleNow, glowOn, editing;
    int menuCount, busy; bool menuOpen { get { return menuCount > 0; } }
    DateTime menuClosedAt = DateTime.MinValue; StackPanel curStack; TextBlock titleTb;
    public bool RenameOnShow;
    public event Action<FolderCfg> OtherChanged; public event Action<string> Deleted;
    readonly Grid root, layers;
    readonly System.Windows.Controls.Image sharpImg, blurImg;
    readonly Border dim;
    readonly Canvas canvas;
    FrameworkElement panelHost; Border dropGlow; ScaleTransform stackScale;
    double ccx = 960, ccy = 540;
    public event Action<FolderCfg> Changed;
    public event Action Hidden;

    readonly List<Action<bool>> hl = new List<Action<bool>>();
    readonly List<Action<bool>> dropHl = new List<Action<bool>>();
    readonly List<Action> pressAnim = new List<Action>();
    readonly List<FrameworkElement> cellEls = new List<FrameworkElement>();
    int dropCell = -1;
    public ScrollViewer AppsScroll; public SmoothScroll Scroller;
    public static FolderWindow Visible;
    public bool IsOpen { get { return visibleNow; } }   // the folder that is open right now (typing that lands on the desktop / a folder icon is passed to it)
    public bool ForwardText(string t) { if (!visibleNow || closing || string.IsNullOrEmpty(t)) return false; bool ok = TypeSearch(t); if (!TestOffscreen) Grab(); return ok; }   // smooth wheel scrolling when a folder holds more than fits
    int active = -1, colsN = 3;
    // v0.9.5: type-to-search (the query filters the tiles; view = the apps shown, in order)
    string query = ""; List<AppCfg> view = new List<AppCfg>();
    readonly TranslateTransform pillShift = new TranslateTransform();
    Border searchPill; TextBlock searchTb; Border searchClear; double stackCx = double.NaN, stackTop = double.NaN;
    public string SearchQuery { get { return query; } }
    public List<AppCfg> VisibleApps { get { return view.ToList(); } }
    public Border SearchPill { get { return searchPill; } }
    public int ActiveIndex { get { return active; } }

    public const int OpenZoomMs = 170, OpenFadeMs = 150, CloseMs = 120;
    // selftest / benchmark hooks: place the popup far off-screen (it is still composed by the GPU at full size) and never grab the mouse
    public static bool TestOffscreen;
    public static double TCaptureMs, TBuildMs, TShowMs, TCopyMs, TBlurMs;   // last Present(): screen capture + blur, content build, Show()
    public FolderWindow(FolderCfg cfg, bool hosted)
    {
        Cfg = cfg; RootId = cfg != null ? cfg.id : null; this.hosted = hosted;
        PreviewMouseMove += (s0, e0) => { if (Cfg != null && Cfg.locked) LockedVault.Touch(Cfg.id); };
        PreviewKeyDown += (s0, e0) => { if (Cfg != null && Cfg.locked) LockedVault.Touch(Cfg.id); };
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual; Background = Brushes.Black; Title = cfg.name;
        UseLayoutRounding = true; AllowDrop = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        Resources.MergedDictionaries.Add(UI.Dict());
        root = new Grid { ClipToBounds = true, Background = new SolidColorBrush(Color.FromRgb(24, 24, 30)), AllowDrop = true };
        sharpImg = new System.Windows.Controls.Image { Stretch = Stretch.Fill };
        root.Children.Add(sharpImg);
        layers = new Grid();
        blurImg = new System.Windows.Controls.Image
        {
            Stretch = Stretch.Fill   // v0.9.5: already blurred once on the CPU (Gfx.PreBlur): no live BlurEffect shader on a full-screen image while the popup animates
        };
        RenderOptions.SetBitmapScalingMode(blurImg, BitmapScalingMode.HighQuality);
        dim = new Border();
        canvas = new Canvas();
        layers.Children.Add(blurImg); layers.Children.Add(dim); layers.Children.Add(canvas);
        root.Children.Add(layers);
        Content = root;

        // MouseLeftButtonDown is a direct event: a click on the backdrop is re-raised on each parent, and a synthetic
        // MouseLeftButtonDown on the backdrop never reaches this grid. MouseDown bubbles, so one handler sees both.
        root.MouseDown += (s, e) =>
        {
            if (e.ChangedButton != MouseButton.Left) return;
            if (e.Handled || menuOpen || busy > 0 || (DateTime.Now - menuClosedAt).TotalMilliseconds < 350) return;
            if (editing) { Focus(); return; }
            // The Back button, breadcrumbs and title sit above the glass panel. A click there is inside the folder, not a desktop dismiss.
            if (!InsideChrome(e.OriginalSource as DependencyObject)) Quit();
        };
        root.MouseRightButtonUp += (s, e) => { if (!e.Handled) { e.Handled = true; ShowFolderMenu(); } };
        PreviewKeyDown += (s, e) => KeyNav(e);
        PreviewMouseDown += (s, e) => { if (e.ChangedButton == MouseButton.XButton1 && NavigateUp()) e.Handled = true; };
        PreviewTextInput += (s, e) => { if (TypeSearch(e.Text)) e.Handled = true; };
        BuildSearchPill();
        Activated += (s, e) => wasActive = true;
        Deactivated += (s, e) => { if (wasActive && !dragging && !menuOpen && busy == 0) Quit(); };
        root.DragEnter += OnDrag; root.DragOver += OnDrag;
        root.DragLeave += (s, e) => { SetGlow(false); SetDropCell(-1); };
        root.Drop += OnDrop;
    }

    // build everything once off-screen so the first real open does not pay for JIT
    public void Warm() { st = Store.LoadSettings(); BuildContent(-1); canvas.Children.Clear(); }

    // ---- v0.9.5 smoothness: the backdrop (screenshot + CPU blur) is captured on a worker thread while the finger is still on the mouse button
    sealed class Backdrop { public System.Drawing.Rectangle Bounds; public bool WithBlur; public BitmapSource Sharp, Blur; public double CopyMs, BlurMs; public long At; }
    static System.Threading.Tasks.Task<Backdrop> prefetch;
    public static int PrefetchHits;
    static Backdrop CaptureBackdrop(System.Drawing.Rectangle b, bool wantBlur)
    {
        var d = new Backdrop { Bounds = b, WithBlur = wantBlur, At = Environment.TickCount };
        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            using (var bmp = new System.Drawing.Bitmap(b.Width, b.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
            {
                using (var g = System.Drawing.Graphics.FromImage(bmp)) g.CopyFromScreen(b.Left, b.Top, 0, 0, b.Size);
                d.Sharp = Gfx.ToOpaqueSource(bmp);
            }
            d.CopyMs = sw.Elapsed.TotalMilliseconds; sw.Restart();
            if (wantBlur && d.Sharp != null) d.Blur = Gfx.PreBlur(d.Sharp, 3);
            d.BlurMs = sw.Elapsed.TotalMilliseconds;
        }
        catch { }
        return d;
    }
    // call when a folder tile is pressed: starts the capture of the monitor under the cursor in the background
    public static void PrefetchBackdrop()
    {
        try
        {
            Native.POINT cp; Native.GetCursorPos(out cp);
            var bb = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(cp.x, cp.y)).Bounds;
            if (GameMode.Lite) { prefetch = null; return; }   // lite mode: no screenshot, no blur
            bool blur = Store.LoadSettings().backdropBlur;
            prefetch = System.Threading.Tasks.Task.Run(() => CaptureBackdrop(bb, blur));
        }
        catch { prefetch = null; }
    }
    public static void DropPrefetch() { prefetch = null; }
    static Backdrop TakePrefetched(System.Drawing.Rectangle b, bool wantBlur)
    {
        var t = prefetch; prefetch = null;
        if (t == null) return null;
        try
        {
            if (!t.Wait(400)) return null;
            var d = t.Result;
            if (d == null || d.Sharp == null || d.Bounds != b || d.WithBlur != wantBlur || Environment.TickCount - d.At > 3000) return null;
            return d;
        }
        catch { return null; }
    }

    public static Func<string, Point?> AnchorOf;   // host: the folder widget's centre in screen pixels ("ליד התיקייה")
    public void Present()
    {
        if (visibleNow) return;
        var swP = System.Diagnostics.Stopwatch.StartNew();
        st = Store.LoadSettings(); closing = false; wasActive = false; visibleNow = true; active = -1; editing = false; busy = 0;
        query = ""; UpdatePill();
        try { var root = Store.Load(RootId ?? (Cfg != null ? Cfg.id : null)); if (root != null) Cfg = root; } catch { }
        double scale;
        using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96.0;
        Native.POINT cp; Native.GetCursorPos(out cp);
        var scr = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(cp.x, cp.y));
        var b = scr.Bounds;
        Left = b.Left / scale; Top = b.Top / scale; Width = b.Width / scale; Height = b.Height / scale;
        BitmapSource sharp = null, blur = null;
        bool lite = GameMode.Lite;
        if (lite) { TCopyMs = TBlurMs = 0; }   // Game Mode lite: a plain dark tint over the desktop instead of a screenshot + frosted blur
        else
        {   // v0.9.5: the screenshot + blur were taken in the background the moment the folder was pressed (PrefetchBackdrop), so the click does not wait for them
            Backdrop bd = TakePrefetched(new System.Drawing.Rectangle(b.Left, b.Top, b.Width, b.Height), st.backdropBlur);
            if (bd == null) bd = CaptureBackdrop(new System.Drawing.Rectangle(b.Left, b.Top, b.Width, b.Height), st.backdropBlur);
            else PrefetchHits++;
            sharp = bd.Sharp; blur = bd.Blur; TCopyMs = bd.CopyMs; TBlurMs = bd.BlurMs;
        }
        TCaptureMs = swP.Elapsed.TotalMilliseconds; swP.Restart();
        sharpImg.Source = sharp; blurImg.Source = blur;
        blurImg.Visibility = blur != null ? Visibility.Visible : Visibility.Collapsed;
        dim.Background = new SolidColorBrush(ThemeLook.DimColor(st, lite));
        Point? anc = st.position == "folder" && AnchorOf != null ? AnchorOf(Cfg.id) : null;
        if (anc.HasValue && !b.Contains((int)anc.Value.X, (int)anc.Value.Y)) anc = null;   // the folder is on another monitor: fall back to the cursor
        if (anc.HasValue) { ccx = (anc.Value.X - b.Left) / scale; ccy = (anc.Value.Y - b.Top) / scale; }
        else if (st.position == "mouse" || st.position == "folder") { ccx = (cp.x - b.Left) / scale; ccy = (cp.y - b.Top) / scale; }
        else { ccx = Width / 2; ccy = Height / 2; }
        BuildContent(-1);
        TBuildMs = swP.Elapsed.TotalMilliseconds; swP.Restart();
        bool fa = st.folderAnim;
        layers.Opacity = fa && st.folderFade ? 0 : 1;
        if (TestOffscreen) Left = -20000;
        Visible = this;
        Show(); if (!TestOffscreen) Grab();
        if (!TestOffscreen)
        {   // the desktop host can take the focus back right after the click: try again a few times while the folder is opening (the user opened it)
            int tries = 0; var ft = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(60) };
            ft.Tick += (s, e) => { tries++; if (!visibleNow || closing || tries > 8) { ft.Stop(); return; } if (!IsActive || !IsKeyboardFocusWithin) Grab(); else if (tries >= 3) ft.Stop(); };
            ft.Start();
        }
        TShowMs = swP.Elapsed.TotalMilliseconds;
        Perf.Mark("shown");
        // the tile under the cursor starts its hover bounce/glow only when the open animation is over (they would compete for the same frames)
        if (!TestOffscreen)
        {
            if (!fa) StartHoverTrack();
            else
            {
                var ht0 = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(Fx.FMs(st, Math.Max(OpenZoomMs, OpenFadeMs)) + 10) };
                ht0.Tick += (s, e) => { ht0.Stop(); if (visibleNow && !closing) StartHoverTrack(); };
                ht0.Start();
            }
        }
        if (RenameOnShow) { RenameOnShow = false; Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => RenameTitle())); }
        if (fa)
        {   // v0.9.5 polish: snappy open (170ms zoom / 150ms fade, started right away instead of a frame later)
            if (st.folderZoom && curStack != null)
            {   // v0.10: the card (title shadow, tiles, glass) is drawn once into a GPU texture for the zoom, so each 144 Hz frame only scales a texture
                var cs = curStack; Motion.Cache(cs);
                var ct = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(Fx.FMs(st, OpenZoomMs) + 40) };
                ct.Tick += (s0, e0) => { ct.Stop(); cs.CacheMode = null; }; ct.Start();
            }
            if (st.folderZoom)
            {
                Motion.From(stackScale, ScaleTransform.ScaleXProperty, 0.94, 1, Fx.FMs(st, OpenZoomMs), Motion.Out);
                Motion.From(stackScale, ScaleTransform.ScaleYProperty, 0.94, 1, Fx.FMs(st, OpenZoomMs), Motion.Out);
            }
            if (st.folderFade) Motion.From(layers, UIElement.OpacityProperty, 0, 1, Fx.FMs(st, OpenFadeMs), Motion.Out);
        }
        if (TestOffscreen) return;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        t.Tick += (s, e) => { t.Stop(); if (visibleNow && !wasActive && !IsActive) Quit(); };
        t.Start();
    }

    void BuildContent(int newIdx)
    {
        hl.Clear(); dropHl.Clear(); pressAnim.Clear(); cellEls.Clear(); active = -1; dropCell = -1; editing = false;
        var accent = Gfx.Parse(st.accent);
        double iconSz = Math.Max(48, Math.Min(128, st.iconSize));
        double cellW = iconSz + 48, cellH = iconSz + (st.showNames ? 54 : 28);
        view = FolderSearch.Filter(Cfg.apps, query);
        int ni = newIdx >= 0 && newIdx < Cfg.apps.Count ? view.IndexOf(Cfg.apps[newIdx]) : -1;
        int cnt = Cfg.apps.Count; int n = Math.Max(1, cnt);   // the panel keeps its full size while searching (no jumping)
        int cols = st.columns > 0 ? st.columns : (n <= 9 ? 3 : 4);
        if (cols > n) cols = n; colsN = cols;
        int rows = (n + cols - 1) / cols; int visRows = Math.Min(rows, 4);
        int viewRows = Math.Max(1, (Math.Max(1, view.Count) + cols - 1) / cols);   // rows that really hold icons: the scroll range ends exactly at the last one
        double pw = Math.Max(cols * cellW + 2 * Pad, 300), ph = visRows * cellH + 2 * Pad - 8;

        var stack = new StackPanel { RenderTransformOrigin = new Point(0.5, 0.5) }; curStack = stack;
        stackScale = new ScaleTransform(1, 1); stack.RenderTransform = stackScale;
        titleTb = new TextBlock
        {
            Foreground = ThemeLook.TextBrush(st), FontFamily = Glass.Face("Segoe UI"), FontWeight = FontWeights.SemiBold, FontSize = 36,
            HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 26),
            TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = Math.Max(pw, 560),
            Effect = new DropShadowEffect { BlurRadius = 16, ShadowDepth = 2, Direction = 270, Opacity = ThemeLook.DarkText(st) ? 0.18 : 0.55, Color = ThemeLook.DarkText(st) ? Colors.White : Colors.Black }
        };
        if (FolderLook.HasBadge(Cfg))
        {   // v0.9.5: the folder's symbol right next to its title
            var chip = FolderLook.Chip(Cfg.badge, FolderLook.TintOr(Cfg, Gfx.Parse(st.accent)), 40); chip.Margin = new Thickness(0, 0, 14, 0);
            titleTb.Inlines.Add(new System.Windows.Documents.InlineUIContainer(chip) { BaselineAlignment = BaselineAlignment.Center });
            titleTb.Inlines.Add(new System.Windows.Documents.Run(Cfg.name));
        }
        else titleTb.Text = Cfg.name;
        stack.Children.Add(NavBar(pw));
        stack.Children.Add(titleTb);
        var host = new Grid { Width = pw, Height = ph, HorizontalAlignment = HorizontalAlignment.Center };
        panelHost = host;
        host.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(R), Background = new SolidColorBrush(Color.FromArgb(0x66, 0, 0, 0)),
            Effect = new DropShadowEffect { BlurRadius = 60, ShadowDepth = 14, Direction = 270, Opacity = 0.55, Color = Colors.Black }
        });
        var panel = new Grid { Clip = new RectangleGeometry(new Rect(0, 0, pw, ph), R, R) };
        host.Children.Add(panel);
        Color pTop, pBot, bHi, bLo; byte a1, a2; double bW;
        ThemeLook.PanelColors(st, accent, out pTop, out pBot, out a1, out a2, out bHi, out bLo, out bW);
        panel.Children.Add(new Border { Background = new LinearGradientBrush(Color.FromArgb(a1, pTop.R, pTop.G, pTop.B), Color.FromArgb(a2, pBot.R, pBot.G, pBot.B), 90) });
        if (FolderLook.HasTint(Cfg))
        {   // v0.9.5: subtle tint of the frosted glass + an accent rim
            var tcol = FolderLook.TintOr(Cfg, accent);
            panel.Children.Add(new Border { IsHitTestVisible = false, Tag = "folder-tint", Background = new LinearGradientBrush(Color.FromArgb(0x30, tcol.R, tcol.G, tcol.B), Color.FromArgb(0x0E, tcol.R, tcol.G, tcol.B), 90) });
            panel.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(R), BorderThickness = new Thickness(Math.Max(1.2, bW)), IsHitTestVisible = false,
                BorderBrush = new LinearGradientBrush(Color.FromArgb(0xC0, tcol.R, tcol.G, tcol.B), Color.FromArgb(0x30, tcol.R, tcol.G, tcol.B), 90)
            });
        }
        else
        panel.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(R), BorderThickness = new Thickness(bW), IsHitTestVisible = false, Tag = "folder-rim",
            BorderBrush = new LinearGradientBrush(bHi, bLo, 90),
            Effect = ThemeLook.Style(st) == "neon" ? new DropShadowEffect { Color = accent, BlurRadius = 18, ShadowDepth = 0, Opacity = 0.85 } : null
        });
        var grid = new Grid { HorizontalAlignment = HorizontalAlignment.Center };
        for (int c = 0; c < cols; c++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(cellW) });
        for (int r = 0; r < viewRows; r++) grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(cellH) });
        grid.Height = viewRows * cellH; grid.VerticalAlignment = VerticalAlignment.Top;
        for (int i = 0; i < view.Count; i++)
        {
            var cell = MakeCell(view[i], i, iconSz, cellW, accent);
            Grid.SetColumn(cell, i % cols); Grid.SetRow(cell, i / cols);
            grid.Children.Add(cell);
            if (i == ni && st.animations)
            {
                var pop = new ScaleTransform(0.2, 0.2); cell.RenderTransformOrigin = new Point(0.5, 0.5); cell.RenderTransform = pop; cell.Opacity = 0;
                var sp = new ElasticEase { Oscillations = 1, Springiness = 4, EasingMode = EasingMode.EaseOut };
                pop.BeginAnimation(ScaleTransform.ScaleXProperty, Motion.P(new DoubleAnimation(0.2, 1, TimeSpan.FromMilliseconds(480)) { EasingFunction = sp }));
                pop.BeginAnimation(ScaleTransform.ScaleYProperty, Motion.P(new DoubleAnimation(0.2, 1, TimeSpan.FromMilliseconds(480)) { EasingFunction = sp }));
                cell.BeginAnimation(OpacityProperty, Motion.P(new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200))));
            }
        }
        if (cnt == 0)
        {
            var hint = new TextBlock { Text = L.T("גרור לכאן קבצים, קיצורים או אפליקציות"), Foreground = ThemeLook.MutedBrush(st), FontFamily = Glass.Face("Segoe UI"), FontSize = 15, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxWidth = pw - 80, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            panel.Children.Add(hint);
        }
        else if (view.Count == 0)
        {   // v0.9.5: nothing matches the typed search
            var nm = new TextBlock { Text = L.T("אין תוצאות"), Foreground = ThemeLook.MutedBrush(st), FontFamily = Glass.Face("Segoe UI"), FontSize = 16, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Tag = "search-empty" };
            panel.Children.Add(nm);
        }
        var sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = grid, Margin = new Thickness(Pad, Pad - 4, Pad, Pad - 4), VerticalAlignment = VerticalAlignment.Top };
        sv.Height = visRows * cellH;   // the visible window is exactly whole rows: scrolling stops with the last row at the bottom edge, never past it
        panel.Children.Add(sv);
        if (Scroller != null) Scroller.Stop();
        AppsScroll = sv; Scroller = SmoothScroll.Attach(host, sv, panel);
        dropGlow = new Border
        {
            CornerRadius = new CornerRadius(R), BorderThickness = new Thickness(3), IsHitTestVisible = false, Opacity = 0,
            BorderBrush = new SolidColorBrush(accent), Background = new SolidColorBrush(Color.FromArgb(0x24, accent.R, accent.G, accent.B)),
            Effect = new DropShadowEffect { Color = accent, BlurRadius = 30, ShadowDepth = 0, Opacity = 0.9 }
        };
        glowOn = false;
        panel.Children.Add(dropGlow);
        stack.Children.Add(host);

        canvas.Children.Clear(); canvas.Children.Add(stack);
        stack.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var ds = stack.DesiredSize; double titleH = titleTb.DesiredSize.Height;
        double W = Width, H = Height;
        double left = ccx - ds.Width / 2, top = ccy - ph / 2 - titleH;
        left = Math.Max(20, Math.Min(left, W - ds.Width - 20)); top = Math.Max(20, Math.Min(top, H - ds.Height - 20));
        Canvas.SetLeft(stack, left); Canvas.SetTop(stack, top);
        stackCx = left + ds.Width / 2; stackTop = top; PlacePill();
        if (query.Length > 0 && view.Count > 0) SetActive(0);   // the first match is highlighted (Enter opens it)
    }

    // ---- v0.9.5: type-to-search
    void BuildSearchPill()
    {
        var sym = FolderLook.Symbols;
        var glyph = new TextBlock { Text = "\uE721", FontFamily = sym, FontSize = 15, Foreground = Brushes.White, Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center };
        searchTb = new TextBlock { Foreground = Brushes.White, FontFamily = Glass.Face("Segoe UI"), FontSize = 17, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 4, 1), MaxWidth = 520, TextTrimming = TextTrimming.CharacterEllipsis };
        searchClear = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = new SolidColorBrush(Color.FromArgb(0x38, 255, 255, 255)), Cursor = Cursors.Hand,
            Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Tag = "search-clear",
            Child = new TextBlock { Text = "\uE711", FontFamily = sym, FontSize = 10.5, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        searchClear.MouseLeftButtonDown += (s, e) => { e.Handled = true; SetSearch(""); };
        searchClear.MouseLeftButtonUp += (s, e) => e.Handled = true;
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(glyph); row.Children.Add(searchTb); row.Children.Add(searchClear);
        searchPill = new Border
        {
            CornerRadius = new CornerRadius(22), Padding = new Thickness(16, 8, 8, 8), Background = new SolidColorBrush(Color.FromArgb(0xC4, 30, 30, 38)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, 255, 255, 255)), BorderThickness = new Thickness(1), Child = row,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed, Tag = "search-pill",
            // Hebrew / Arabic are RTL: "Left" would mean the right edge and the margin would push the pill to the left side of the screen. Keep the pill's own coordinates physical.
            FlowDirection = FlowDirection.LeftToRight,
            Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 4, Direction = 270, Opacity = 0.45 }
        };
        searchPill.RenderTransform = pillShift;
        searchPill.MouseLeftButtonDown += (s, e) => e.Handled = true;
        searchPill.MouseRightButtonUp += (s, e) => e.Handled = true;
        layers.Children.Add(searchPill);
    }
    void UpdatePill()
    {
        if (searchPill == null) return;
        searchTb.Text = query;
        searchPill.Visibility = query.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        PlacePill();
    }
    void PlacePill()
    {
        if (searchPill == null || searchPill.Visibility != Visibility.Visible || double.IsNaN(stackCx)) return;
        searchPill.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var d = searchPill.DesiredSize;
        // v0.9.5 polish: centered on the folder card, right above it (above its title), never overlapping it.
        // Coordinates are physical (left edge = 0) even in Hebrew / Arabic: the pill pins itself to the LEFT edge (see BuildSearchPill).
        double l = stackCx - d.Width / 2, t = stackTop - d.Height - 18;
        if (!double.IsNaN(Width) && Width > 0) l = Math.Max(12, Math.Min(l, Width - d.Width - 12));
        if (t < 8) t = 8;
        searchPill.Margin = new Thickness(0);
        pillShift.X = Math.Max(12, l); pillShift.Y = t;
    }
    bool CanSearch()
    {
        if (editing || closing || menuOpen || busy > 0 || dragging) return false;
        // only a text box inside THIS folder (renaming the title / an app) takes the typing; a text box in another window must not block the search
        var ftb = Keyboard.FocusedElement as TextBox;
        return ftb == null || !IsInside(ftb, this);
    }
    // new search text: rebuild the tiles for the matches (the panel keeps its size)
    public void SetSearch(string q)
    {
        q = q ?? ""; if (q.Length > FolderSearch.MaxLen) q = q.Substring(0, FolderSearch.MaxLen);
        bool changed = q != query; query = q; UpdatePill();
        if (changed && !closing) { try { BuildContent(-1); } catch (Exception ex) { Crash.Log("FolderWindow.SetSearch", ex); } }
    }
    // printable text typed while the folder is open (any language); false = not for the search (rename box, menu, Ctrl / Alt shortcut)
    public bool TypeSearch(string text)
    {
        if (!CanSearch()) return false;
        var m = Keyboard.Modifiers; bool ctrl = (m & ModifierKeys.Control) != 0, alt = (m & ModifierKeys.Alt) != 0;
        if (ctrl != alt) return false;   // Ctrl+x / Alt+x shortcuts; AltGr (Ctrl+Alt) still types
        string t = FolderSearch.Printable(text);
        if (t.Length == 0 || (query.Length == 0 && t.Trim().Length == 0)) return false;
        SetSearch(FolderSearch.Append(query, t));
        return true;
    }
    // Backspace: true when it edited the query
    public bool SearchBack() { if (query.Length == 0) return false; SetSearch(FolderSearch.Back(query)); return true; }
    // Esc: clears an active search first (true); false = no search, the folder closes as usual
    public bool SearchEscape() { if (query.Length == 0) return false; SetSearch(""); return true; }
    // Enter while searching: the highlighted match (the first one by default); null when nothing matches
    public AppCfg SearchPick() { if (view.Count == 0) return null; return view[active >= 0 && active < view.Count ? active : 0]; }
    // Hover inside an open folder must not depend on WPF mouse events: after the folder opens from a click on its (non-activating)
    // desktop icon, WPF can ignore mouse enter/move for this window until it is clicked. So while the folder is open, a light timer
    // reads the cursor position and hit-tests the tiles itself. It runs only while the folder is visible (0% CPU when closed).
    DispatcherTimer hoverT; int hpx = int.MinValue, hpy; bool hoverWasBlocked;
    [DllImport("user32.dll", EntryPoint = "WindowFromPoint")] static extern IntPtr HwndWinFromPoint(Native.POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    void StartHoverTrack()
    {
        if (hoverT == null) { hoverT = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(15) }; hoverT.Tick += (s, e) => HoverTick(false); }
        hpx = int.MinValue; hoverT.Start();
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => HoverTick(true)));
    }
    void StopHoverTrack() { if (hoverT != null) hoverT.Stop(); }
    void HoverTick(bool force)
    {
        try
        {
            if (!visibleNow || closing) { StopHoverTrack(); return; }
            Native.POINT cp; Native.GetCursorPos(out cp);
            bool blocked = editing || menuOpen || busy > 0 || dragging || (GetAsyncKeyState(1) & 0x8000) != 0 || (GetAsyncKeyState(2) & 0x8000) != 0;
            if (blocked) { hoverWasBlocked = true; return; }
            if (!force && !hoverWasBlocked && cp.x == hpx && cp.y == hpy) return;
            hoverWasBlocked = false; hpx = cp.x; hpy = cp.y;
            HoverAtScreen(cp.x, cp.y);
        }
        catch { }
    }
    // returns the tile index under the screen point, or -1 (also when another window is on top of the folder there)
    public int HoverAtScreen(int x, int y)
    {
        int ci = -1;
        var h = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var w = HwndWinFromPoint(new Native.POINT { x = x, y = y });
        if (w != IntPtr.Zero && (w == h || GetAncestor(w, 2) == h))
        {
            var pt = PointFromScreen(new Point(x, y));
            ci = CellIndexOf(InputHitTest(pt) as DependencyObject);
        }
        SetActive(ci);
        return ci;
    }
    static bool IsInside(DependencyObject o, DependencyObject ancestor)
    {
        while (o != null) { if (o == ancestor) return true; o = (o is Visual || o is System.Windows.Media.Media3D.Visual3D) ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o); }
        return false;
    }
    int CellIndexOf(DependencyObject o)
    {
        while (o != null) { int i = cellEls.IndexOf(o as FrameworkElement); if (i >= 0) return i; o = (o is Visual) ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o); }
        return -1;
    }

    void Grab()
    {
        try
        {
            var hw = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            Activate();
            if (!FocusHelp.Take(hw)) { Native.keybd_event(0x12, 0, 0, 0); Native.keybd_event(0x12, 0, 2, 0); Native.SetForegroundWindow(hw); }   // old fallback only when Windows refused
            Focusable = true; Focus(); Keyboard.Focus(this);
        }
        catch { }
    }

    // ---- keyboard
    void SetActive(int i)
    {
        if (i == active) return;
        int old = active; active = i;
        if (old >= 0 && old < hl.Count) hl[old](false);
        if (i >= 0 && i < hl.Count) hl[i](true);
    }
    void KeyNav(KeyEventArgs e)
    {
        if (editing) return;
        Key navKey = e.Key == Key.System ? e.SystemKey : e.Key;
        if (navKey == Key.Left && (Keyboard.Modifiers & ModifierKeys.Alt) != 0) { NavigateUp(); e.Handled = true; return; }
        if (!(Keyboard.FocusedElement is TextBox))
        {   // v0.9.5: type-to-search keys
            if (e.Key == Key.Escape && SearchEscape()) { e.Handled = true; return; }
            if (e.Key == Key.Back) { if (!SearchBack()) NavigateUp(); e.Handled = true; return; }
            if (query.Length > 0)
            {
                if (e.Key == Key.Enter) { var pick = SearchPick(); if (pick != null) { int pi = view.IndexOf(pick); if (pi >= 0 && pi < pressAnim.Count) pressAnim[pi](); Launch(pick); } e.Handled = true; return; }
                if (e.Key == Key.Space) return;   // typed into the search (TextInput)
            }
        }
        int n = hl.Count; int a = active;
        bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        switch (e.Key)
        {
            case Key.Escape: Quit(); e.Handled = true; return;
            case Key.Right: a = a < 0 ? 0 : Math.Min(n - 1, a + 1); break;
            case Key.Left: a = a < 0 ? 0 : Math.Max(0, a - 1); break;
            case Key.Down: a = a < 0 ? 0 : (a + colsN < n ? a + colsN : a); break;
            case Key.Up: a = a < 0 ? 0 : (a - colsN >= 0 ? a - colsN : a); break;
            case Key.Tab: a = a < 0 ? (shift ? n - 1 : 0) : (shift ? (a - 1 + n) % n : (a + 1) % n); break;
            case Key.Home: a = 0; break;
            case Key.End: a = n - 1; break;
            case Key.Enter:
            case Key.Space:
                if (a >= 0 && a < n && a < view.Count) { pressAnim[a](); Launch(view[a]); }
                e.Handled = true; return;
            default: return;
        }
        if (n == 0) return;
        e.Handled = true; SetActive(a);
        if (a >= 0 && a < cellEls.Count) cellEls[a].BringIntoView();
    }

    static void A(IAnimatable t, DependencyProperty p, double dest, int ms, IEasingFunction ease, bool anim)
    {
        Motion.To(t, p, dest, anim ? ms : 1, anim ? ease : Motion.Out);
    }

    // ---- cells
    FrameworkElement MakeCell(AppCfg app, int idx, double iconSz, double cellW, Color accent)
    {
        string style = Fx.Hover(st, true);
        bool bounce = style == "bounce", glow = style != "off", anim = true;
        double grow = Fx.Grow(st, style), gi = Fx.Glow(st) * (style == "subtle" ? 0.45 : 1); var cst = st;
        Func<int, int> hm = ms => Fx.HMs(cst, ms);
        var host = new Grid { Margin = new Thickness(3), Cursor = Cursors.Hand, Background = Brushes.Transparent };
        var haloScale = new ScaleTransform(0.9, 0.9);
        var halo = new Border
        {
            CornerRadius = new CornerRadius(24), Opacity = 0, IsHitTestVisible = false,
            Background = new LinearGradientBrush(Color.FromArgb(0x78, accent.R, accent.G, accent.B), Color.FromArgb(0x30, accent.R, accent.G, accent.B), 90),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x70, 255, 255, 255)), BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect { Color = accent, BlurRadius = 32, ShadowDepth = 0, Opacity = 0.8 },
            RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = haloScale
        };
        host.Children.Add(halo);
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        var scale = new ScaleTransform(1, 1); var lift = new TranslateTransform(0, 0);
        var tg = new TransformGroup(); tg.Children.Add(scale); tg.Children.Add(lift);
        var shadow = new DropShadowEffect { BlurRadius = 16, ShadowDepth = 5, Direction = 270, Opacity = 0.38 };
        var nestedLook = Nest.OfApp(app);
        BitmapSource nestBmp = null;
        if (nestedLook != null)
        {
            try { nestBmp = FolderLook.Render((int)Math.Max(48, iconSz), nestedLook, st.accent); } catch { }
        }
        var img = new System.Windows.Controls.Image
        {
            Source = nestBmp ?? IconCache.ForApp(app), Width = iconSz, Height = iconSz, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center,
            RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = tg, Effect = shadow
        };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        sp.Children.Add(img);
        var lblBrush = new SolidColorBrush(ThemeLook.Text(st)) { Opacity = 0.8 };
        var nameTb = new TextBlock {
                Text = app.name, Foreground = lblBrush, FontFamily = Glass.Face("Segoe UI"), FontSize = 13.5,
                Margin = new Thickness(4, 10, 4, 0), TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = cellW - 16
            };
        if (st.showNames) sp.Children.Add(nameTb);
        var dropRing = new Border
        {
            CornerRadius = new CornerRadius(16), Margin = new Thickness(2), Opacity = 0, IsHitTestVisible = false,
            BorderBrush = new SolidColorBrush(accent), BorderThickness = new Thickness(2),
            Background = new SolidColorBrush(Color.FromArgb(0x33, accent.R, accent.G, accent.B)),
            Effect = new DropShadowEffect { Color = accent, BlurRadius = 18, ShadowDepth = 0, Opacity = 0.9 }
        };
        var plusScale = new ScaleTransform(0.6, 0.6);
        var dropPlus = new Border
        {
            Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Opacity = 0, IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 4, 0),
            Background = new SolidColorBrush(accent), BorderBrush = new SolidColorBrush(Color.FromArgb(0xE0, 255, 255, 255)), BorderThickness = new Thickness(1.2),
            RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = plusScale,
            Child = new TextBlock { Text = "+", Foreground = Brushes.White, FontSize = 15, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        host.Children.Add(dropRing); host.Children.Add(dropPlus);
        host.Children.Add(sp); host.Tag = new object[] { sp, nameTb };

        IEasingFunction spring = Motion.Spring;
        IEasingFunction smooth = Motion.Out;
        Motion.Cache(img);
        Action<bool> set = on =>
        {
            if (glow)
            {
                A(halo, UIElement.OpacityProperty, on ? gi : 0, hm(on ? 170 : 240), smooth, anim);
                A(haloScale, ScaleTransform.ScaleXProperty, on ? 1 : 0.9, hm(on ? 260 : 200), bounce ? spring : smooth, anim);
                A(haloScale, ScaleTransform.ScaleYProperty, on ? 1 : 0.9, hm(on ? 260 : 200), bounce ? spring : smooth, anim);
            }
            if (bounce)
            {
                double to = on ? grow : 1.0;
                A(scale, ScaleTransform.ScaleXProperty, to, hm(on ? 420 : 220), on ? spring : smooth, anim);
                A(scale, ScaleTransform.ScaleYProperty, to, hm(on ? 420 : 220), on ? spring : smooth, anim);
                A(lift, TranslateTransform.YProperty, on ? -5 * (grow - 1) / 0.12 : 0, hm(on ? 280 : 200), smooth, anim);
                A(shadow, DropShadowEffect.OpacityProperty, on ? 0.62 : 0.38, hm(240), smooth, anim);
            }
            else if (glow)
            {   // glow / subtle: a gentle grow without the spring
                A(scale, ScaleTransform.ScaleXProperty, on ? grow : 1.0, hm(on ? 240 : 200), smooth, anim);
                A(scale, ScaleTransform.ScaleYProperty, on ? grow : 1.0, hm(on ? 240 : 200), smooth, anim);
            }
            A(lblBrush, Brush.OpacityProperty, on ? 1.0 : 0.8, hm(200), smooth, anim);
        };
        Action press = () =>
        {
            A(scale, ScaleTransform.ScaleXProperty, 0.9, 60, smooth, anim);
            A(scale, ScaleTransform.ScaleYProperty, 0.9, 60, smooth, anim);
            A(haloScale, ScaleTransform.ScaleXProperty, 0.96, 60, smooth, anim);
            A(haloScale, ScaleTransform.ScaleYProperty, 0.96, 60, smooth, anim);
        };
        hl.Add(set); pressAnim.Add(press); cellEls.Add(host);
        dropHl.Add(on =>
        {
            A(dropRing, UIElement.OpacityProperty, on ? 1 : 0, on ? 150 : 180, smooth, anim);
            A(dropPlus, UIElement.OpacityProperty, on ? 1 : 0, on ? 140 : 160, smooth, anim);
            A(plusScale, ScaleTransform.ScaleXProperty, on ? 1 : 0.6, on ? 220 : 160, on ? spring : smooth, anim);
            A(plusScale, ScaleTransform.ScaleYProperty, on ? 1 : 0.6, on ? 220 : 160, on ? spring : smooth, anim);
            A(scale, ScaleTransform.ScaleXProperty, on ? 1.08 : 1, on ? 220 : 180, on ? spring : smooth, anim);
            A(scale, ScaleTransform.ScaleYProperty, on ? 1.08 : 1, on ? 220 : 180, on ? spring : smooth, anim);
            if (!on && active >= 0 && active < hl.Count && cellEls.IndexOf(host) == active) hl[active](true);
        });
        bool pressed = false; Point origin = new Point();
        host.MouseEnter += (s, a) => SetActive(idx);
        host.MouseLeave += (s, a) => { if (!dragging) pressed = false; if (active == idx) SetActive(-1); };
        host.MouseLeftButtonDown += (s, a) => { if (editing) return; pressed = true; origin = a.GetPosition(this); press(); a.Handled = true; DesktopSurface.Warm(); };
        host.MouseMove += (s, a) =>
        {
            if (active != idx && !editing && !dragging && !menuOpen && busy == 0) SetActive(idx);   // a missed MouseEnter (window shown / rebuilt under a still cursor) still hovers
            if (!pressed || a.LeftButton != MouseButtonState.Pressed) return;
            var pos = a.GetPosition(this);
            if (Math.Abs(pos.X - origin.X) > 6 || Math.Abs(pos.Y - origin.Y) > 6) { pressed = false; StartDrag(app, host); }
        };
        host.MouseLeftButtonUp += (s, a) => { if (editing) return; if (pressed) { pressed = false; Launch(app); } a.Handled = true; };
        host.MouseRightButtonUp += (s, a) => { pressed = false; if (!editing) ShowMenu(app, host); a.Handled = true; };
        return host;
    }

    // ---- custom context menus (MenuWindow / DialogWindow in Glass.cs)
    void OpenMenu(List<MItem> list)
    {
        menuCount++;
        MenuWindow.Open(list, () =>
        {
            menuClosedAt = DateTime.Now;
            var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(280) };
            tm.Tick += (s, e) =>
            {
                tm.Stop(); menuCount--;
                if (visibleNow && !closing && !menuOpen && busy == 0 && !editing && !IsActive) Quit();
            };
            tm.Start();
        });
    }
    void ShowMenu(AppCfg app, FrameworkElement cell)
    {
        if (editing || closing) return;
        var nestedMenu = Nest.OfApp(app);
        if (nestedMenu != null) { ShowNestedMenu(nestedMenu); return; }
        var list = new List<MItem>();
        if (GamesHost.IsGamePath(app.path))
        {
            var gi = GamesHost.Find(app.path);
            list.Add(new MItem(L.T("שחק"), "\uE768", () => { if (gi != null) GamesHost.Play(gi); Quit(); }));
            list.Add(new MItem(L.T("פרטי המשחק"), "\uE946", () => Launch(app)));
            if (gi != null && Directory.Exists(gi.InstallDir ?? "")) list.Add(new MItem(L.T("פתח את תיקיית המשחק"), "\uE838", () => { GamesHost.OpenFolder(gi.InstallDir); Quit(); }));
            OpenMenu(list); return;
        }
        if (Cfg.locked)
        {   // v0.11 locked folder: no file location / moving out; a file leaves the vault only decrypted, on purpose
            bool vf = LockedVault.IsVaultPath(app.path);
            list.Add(new MItem(L.T("פתח"), "\uE8A7", () => Launch(app)));
            if (!vf) list.Add(new MItem(L.T("הפעל כמנהל"), "\uE7EF", () => Launch(app, true)));
            list.Add(MItem.Separator());
            list.Add(new MItem(L.T("שנה שם"), "\uE8AC", () => RenameApp(app)));
            list.Add(new MItem(L.T("שנה סמל"), "\uE91B", () => ChangeIcon(app)));
            if (!string.IsNullOrEmpty(app.icon)) list.Add(new MItem(L.T("אפס סמל"), "\uE777", () => { app.icon = null; Commit(-1); }));
            list.Add(MItem.Separator());
            if (vf)
            {
                list.Add(new MItem(L.T("הוצא לשולחן העבודה (מפוענח)"), "\uE785", () => LockedExtract(app)));
                list.Add(new MItem(L.T("מחק לצמיתות"), "\uE74D", () => LockedDelete(app)) { Danger = true });
            }
            else list.Add(new MItem(L.T("הסר מהתיקייה"), "\uE74D", () => RemoveItem(app, null, false)) { Danger = true });
            OpenMenu(list); return;
        }
        list.Add(new MItem(L.T("פתח"), "\uE8A7", () => Launch(app)));
        list.Add(new MItem(L.T("הפעל כמנהל"), "\uE7EF", () => Launch(app, true)));
        list.Add(MItem.Separator());
        list.Add(new MItem(L.T("שנה שם"), "\uE8AC", () => RenameApp(app)));
        list.Add(new MItem(L.T("שנה סמל"), "\uE91B", () => ChangeIcon(app)));
        if (!string.IsNullOrEmpty(app.icon)) list.Add(new MItem(L.T("אפס סמל"), "\uE777", () => { app.icon = null; Commit(-1); }));
        list.Add(new MItem(L.T("פתח מיקום קובץ"), "\uE838", () => OpenLocation(app)));
        var others = Store.LoadAll().Where(f => f.id != Cfg.id).ToList();
        var mv = new MItem(L.T("העבר לתיקייה"), "\uE8DE", null) { Sub = new List<MItem>() };
        foreach (var f in others) { var tf = f; mv.Sub.Add(new MItem(tf.name, "\uE8B7", () => MoveTo(app, tf))); }
        if (others.Count == 0) mv.Sub.Add(new MItem(L.T("אין תיקיות אחרות"), "\uE8B7", null) { Disabled = true });
        list.Add(mv);
        list.Add(new MItem(L.T("הוצא לשולחן העבודה"), "\uE7F4", () => ToDesktop(app)));
        list.Add(MItem.Separator());
        list.Add(new MItem(L.T("הסר מהתיקייה (חזרה לשולחן העבודה)"), "\uE74D", () => RemoveItem(app)) { Danger = true });
        if (RealFolders.InAppDir(app.path)) list.Add(new MItem(L.T("מחק (לסל המיחזור)"), "\uE74D", () => RecycleItem(app)) { Danger = true });
        OpenMenu(list);
    }
    void ShowFolderMenu()
    {
        if (editing || closing) return;
        var list = new List<MItem>();
        if (GamesHost.IsGames(Cfg))
        {
            list.Add(new MItem(L.T("סרוק משחקים מחדש"), "\uE72C", () => GamesHost.Rescan()));
            list.AddRange(GamesHost.SortItems());
            list.Add(MItem.Separator());
            list.Add(new MItem(L.T("כבה את תיקיית המשחקים"), "\uE7E8", () => { Quit(); Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => GamesHost.TurnOff(null))); }) { Danger = true });
            OpenMenu(list); return;
        }
        if (Cfg.locked)
        {
            list.Add(new MItem(L.T("נעל עכשיו"), LockedVault.LockGlyph, () => Quit()));
            list.Add(new MItem(L.T("שנה שם לתיקייה"), "\uE8AC", () => RenameTitle()));
            list.Add(new MItem(L.T("הוסף קבצים"), "\uE710", () => AddApps()));
            if (Cfg.apps.Count > 1) { list.Add(new MItem(L.T("מיין לפי א'-ב'"), "\uE8CB", () => SortBy(false))); list.Add(new MItem(L.T("מיין לפי שימוש"), "\uE81C", () => SortBy(true))); }
            list.Add(MItem.Separator());
            LockedUi.AddSettingsItems(list, Cfg, this, () => busy++, removed => { busy--; if (removed) { if (Deleted != null) Deleted(Cfg.id); Quit(); } else if (visibleNow && !closing) Grab(); });
            list.Add(Ipc.CreatorItem(() => Quit()));
            list.Add(MItem.Separator());
            list.Add(new MItem(L.T("מחק תיקייה"), "\uE74D", () => DeleteFolder()) { Danger = true });
            OpenMenu(list); return;
        }
        list.Add(new MItem(L.T("תיקיית משנה חדשה"), "\uE8B7", () => NewSubfolder()));
        list.Add(new MItem(L.T("שנה שם לתיקייה"), "\uE8AC", () => RenameTitle()));
        list.Add(FolderCover.Menu(Cfg, () => { try { var fresh = Store.Load(Cfg.id); if (fresh != null) Cfg = fresh; } catch { } BuildContent(-1); }));
        list.Add(new MItem(L.T("הוסף אפליקציה"), "\uE710", () => AddApps()));
        if (Cfg.apps.Count > 1)
        {   // v0.9.5: smart sort
            list.Add(new MItem(L.T("מיין לפי א'-ב'"), "\uE8CB", () => SortBy(false)));
            list.Add(new MItem(L.T("מיין לפי שימוש"), "\uE81C", () => SortBy(true)));
        }
        if (!string.IsNullOrEmpty(Cfg.dir) && Directory.Exists(Cfg.dir))
            list.Add(new MItem(L.T("פתח בסייר הקבצים"), "\uE838", () => { try { Process.Start("explorer.exe", "\"" + Cfg.dir + "\""); } catch { } Quit(); }));
        list.Add(Ipc.CreatorItem(() => Quit()));
        list.Add(MItem.Separator());
        if (string.IsNullOrEmpty(Cfg.parentId) && !string.IsNullOrEmpty(Cfg.dir) && Directory.Exists(Cfg.dir))
            list.Add(new MItem(L.T("נעל את התיקייה"), LockedVault.LockGlyph, () => { busy++; bool lk = false; try { lk = LockedUi.LockExisting(this, Cfg); } catch (Exception ex) { Crash.Log("lock existing", ex); } busy--; if (lk) Quit(); }));   // v0.11.2
        if (!string.IsNullOrEmpty(Cfg.dir) && Directory.Exists(Cfg.dir))
            list.Add(new MItem(L.T("הפוך לתיקיית Windows רגילה"), "\uE8B7", () => ToWindowsFolder()));
        list.Add(new MItem(L.T("מחק תיקייה"), "\uE74D", () => DeleteFolder()) { Danger = true });
        OpenMenu(list);
    }

    // the folder json changed (color / symbol / order / name) while this popup may be open: redraw it in place
    public void RefreshLook()
    {
        if (!visibleNow || closing || editing || dragging) return;
        try { st = Store.LoadSettings(); BuildContent(-1); } catch (Exception ex) { Crash.Log("FolderWindow.RefreshLook", ex); }
    }
    public void SortBy(bool byUse)
    {
        if (byUse) FolderSort.ByMostUsed(Cfg); else FolderSort.ByName(Cfg);
        Commit(-1);
    }
    TextBox InlineBox(string text, double size, Color accent)
    {
        return new TextBox
        {
            Text = text, FontFamily = Glass.Ui, FontSize = size, Foreground = Brushes.White, CaretBrush = Brushes.White, TextAlignment = TextAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center, Background = new SolidColorBrush(Color.FromArgb(0xD0, 0x1C, 0x1C, 0x22)),
            BorderBrush = new SolidColorBrush(accent), BorderThickness = new Thickness(1.6), SelectionBrush = new SolidColorBrush(accent)
        };
    }
    void RenameApp(AppCfg app)
    {
        if (GamesHost.IsGames(Cfg)) return;
        int idx = view.IndexOf(app); if (idx < 0 || idx >= cellEls.Count || editing) return;
        var cell = cellEls[idx] as Grid; var parts = cell != null ? cell.Tag as object[] : null; if (parts == null) return;
        var nameTb = (TextBlock)parts[1];
        editing = true; SetActive(-1); nameTb.Opacity = 0;
        var tb = InlineBox(app.name, 13.5, Gfx.Parse(st.accent));
        tb.VerticalAlignment = VerticalAlignment.Bottom; tb.Margin = new Thickness(6, 0, 6, 4); tb.Padding = new Thickness(4, 4, 4, 4);
        bool done = false;
        Action<bool> finish = ok =>
        {
            if (done) return; done = true; editing = false;
            string v = tb.Text.Trim();
            if (ok && v.Length > 0 && v != app.name)
            {
                var nested = Nest.OfApp(app);
                if (nested != null) { nested.name = v; try { Store.Regenerate(nested); Store.Regenerate(Cfg); } catch { } BuildContent(-1); }
                else { app.name = v; Commit(-1); }
            }
            else { try { cell.Children.Remove(tb); } catch { } nameTb.Opacity = 1; }
            if (visibleNow) Focus();
        };
        tb.KeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; finish(true); } else if (e.Key == Key.Escape) { e.Handled = true; finish(false); } };
        tb.LostKeyboardFocus += (s, e) => finish(true);
        cell.Children.Add(tb);
        tb.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => { tb.Focus(); Keyboard.Focus(tb); tb.SelectAll(); }));
    }
    TextBox RenameBox;
    void RenameTitle()
    {
        if (GamesHost.IsGames(Cfg)) return;
        if (editing || curStack == null || titleTb == null) return;
        int idx = curStack.Children.IndexOf(titleTb); if (idx < 0) return;
        editing = true; SetActive(-1);
        var tb = InlineBox(Cfg.name, 34, Gfx.Parse(st.accent));
        tb.FontWeight = FontWeights.SemiBold; tb.HorizontalAlignment = HorizontalAlignment.Center; tb.MinWidth = 360; tb.MaxWidth = 720;
        tb.Padding = new Thickness(18, 2, 18, 6); tb.Margin = titleTb.Margin; tb.BorderThickness = new Thickness(2.2);
        bool done = false;
        Action<bool> finish = ok =>
        {
            if (done) return; done = true; editing = false;
            string v = tb.Text.Trim();
            try { var pp = tb.Parent as Panel; if (pp != null) pp.Children.Remove(tb); if (titleTb != null) titleTb.Visibility = Visibility.Visible; } catch { }
            if (ok && v.Length > 0 && v != Cfg.name) { Cfg.name = v; Commit(-1); }
            else if (visibleNow && !closing) BuildContent(-1);
            if (visibleNow) Focus();
        };
        tb.KeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; finish(true); } else if (e.Key == Key.Escape) { e.Handled = true; finish(false); } };
        tb.LostKeyboardFocus += (s, e) => finish(true);
        // never replace by index (UIElementCollection.set_Item throws ArgumentException when the slot/child state is stale and crashed the host): hide the title, insert the box next to it
        try
        {
            if (tb.Parent != null) { var op = tb.Parent as Panel; if (op != null) op.Children.Remove(tb); }
            idx = curStack.Children.IndexOf(titleTb); if (idx < 0) { editing = false; return; }
            titleTb.Visibility = Visibility.Collapsed;
            curStack.Children.Insert(idx + 1, tb);
            RenameBox = tb;
        }
        catch (Exception ex) { editing = false; done = true; try { titleTb.Visibility = Visibility.Visible; } catch { } Crash.Log("RenameTitle", ex); return; }
        tb.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => { try { tb.Focus(); Keyboard.Focus(tb); tb.SelectAll(); } catch { } }));
    }
    void ChangeIcon(AppCfg app)
    {
        busy++;
        try
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Title = L.T("בחר סמל"), CheckFileExists = true, DereferenceLinks = false,
                Filter = L.T("סמלים ותמונות (*.ico;*.png;*.jpg;*.bmp;*.exe;*.dll;*.lnk)|*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.exe;*.dll;*.lnk|כל הקבצים (*.*)|*.*") };
            if (dlg.ShowDialog(this) == true)
            {
                string p = Items.ImportIcon(dlg.FileName);
                if (p != null) { app.icon = p; Commit(-1); }
                else Dlg.Info(this, L.T("שנה סמל"), L.T("לא ניתן להשתמש בקובץ הזה כסמל."));
            }
        }
        finally { busy--; }
        if (visibleNow && !closing) Grab();
    }
    void OpenLocation(AppCfg app)
    {
        try
        {
            string p = app.path;
            if (p.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) { var t = Store.LnkTarget(p); if (!string.IsNullOrEmpty(t) && (File.Exists(t) || Directory.Exists(t))) p = t; }
            if (File.Exists(p) || Directory.Exists(p)) Process.Start("explorer.exe", "/select,\"" + p + "\"");
        }
        catch { }
        Quit();
    }
    void MoveTo(AppCfg app, FolderCfg target)
    {
        var t = Store.Load(target.id) ?? target; string tname = t.name;
        RemoveItem(app, () =>
        {
            Items.Adopt(t, app);
            try { Store.Regenerate(t); } catch { }
            if (OtherChanged != null) OtherChanged(t);
        }, false);
        Flash(L.T("הועבר אל \"") + tname + "\"");
    }
    void ToDesktop(AppCfg app)
    {
        try { Items.RestoreToDesktop(app); } catch { }
        RemoveItem(app, null, false);
        Flash(L.T("הוצא לשולחן העבודה"));
    }
    void AddApps()
    {
        if (GamesHost.IsGames(Cfg)) return;
        busy++; List<AppCfg> added = null;
        try { added = Items.PickAndAdd(Cfg, this); } finally { busy--; }
        if (added != null && added.Count > 0) { Commit(Cfg.apps.IndexOf(added[0])); Flash(L.T("＋ נוספו ") + added.Count); }
        if (visibleNow && !closing) Grab();
    }
    public static string DeleteText(string name) { return DeleteText(new FolderCfg { name = name }); }
    // v0.10: the folder's shortcuts are deleted WITH it (to the Recycle Bin, recoverable); real files are kept and go back to the desktop
    public static string DeleteText(FolderCfg f)
    {
        int sc, fl; HostApp.CountDeletable(f, out sc, out fl);
        string t = L.T("למחוק את התיקייה \"") + f.name + "\"?";
        t += "\n" + string.Format(L.T("קיצורי הדרך שבתוכה ({0}) יימחקו יחד איתה ויעברו לסל המיחזור, כך שאפשר לשחזר אותם. התוכנות עצמן לא נמחקות."), sc);
        if (fl > 0) t += "\n" + string.Format(L.T("קבצים אמיתיים שבתיקייה ({0}) לא יימחקו: הם יחזרו לשולחן העבודה, מסודרים במקום של התיקייה."), fl);
        return t;
    }
    void RecycleItem(AppCfg app)
    {
        busy++; int r;
        try { r = Dlg.Show(this, L.T("העברה לסל המיחזור"), L.T("להעביר את \"") + app.name + L.T("\" לסל המיחזור?\nאפשר לשחזר אותו משם."), new[] { L.T("העבר לסל המיחזור"), L.T("ביטול") }, -1, 0); }
        finally { busy--; }
        if (r != 0) { if (visibleNow && !closing) Grab(); return; }
        string err = ShellOps.Recycle(app.path);
        if (err != null && (File.Exists(app.path) || Directory.Exists(app.path))) { Dlg.Info(this, L.T("המחיקה נכשלה"), L.T("לא ניתן להעביר את הפריט לסל המיחזור (") + err + ")."); return; }
        RemoveItem(app, null, false);
    }
    void ToWindowsFolder()
    {
        string dir = Cfg.dir; double x = Cfg.px, y = Cfg.py; bool hp = Cfg.hasPos;
        RealFolders.Release(Cfg, true); Store.Delete(Cfg, false);
        if (hp && DeskHost.RememberPos != null) DeskHost.RememberPos(dir, x, y);
        if (Deleted != null) Deleted(Cfg.id);
        Quit();
    }
    void LockedExtract(AppCfg app)
    {
        busy++;
        try { var p = LockedVault.Extract(Cfg.id, app, Store.Desktop); if (p != null) { Commit(-1); Flash(L.T("הוצא לשולחן העבודה")); } }
        catch (Exception ex) { Dlg.Info(this, L.T("לא ניתן להוציא"), ex.Message); }
        finally { busy--; }
        if (visibleNow && !closing) Grab();
    }
    void LockedDelete(AppCfg app)
    {
        busy++; int r;
        try { r = Dlg.Show(this, L.T("מחק לצמיתות"), string.Format(L.T("למחוק לצמיתות את \"{0}\"?\nהקובץ המוצפן יימחק מהמחשב ואי אפשר יהיה לשחזר אותו."), app.name), new[] { L.T("מחק"), L.T("ביטול") }, -1, 0); }
        finally { busy--; }
        if (r == 0) { LockedVault.DeleteItem(Cfg.id, app); Commit(-1); }
        if (visibleNow && !closing) Grab();
    }
    // v0.11: files dropped into an open locked folder are encrypted on a background thread (the folder stays smooth), then committed here
    void LockedDrop(string[] paths)
    {
        Crash.Note("[locked] drop into the open folder: " + paths.Length + " path(s), unlocked=" + LockedVault.IsUnlocked(Cfg.id));
        if (!LockedVault.IsUnlocked(Cfg.id)) { LockedDesk.EncryptInto(this, Cfg.id, paths, L.T("גררת קבצים לתיקייה נעולה. הקלד את הסיסמה כדי להצפין אותם."), null); return; }
        busy++; string fid = Cfg.id;
        Flash(L.T("מצפין…"));
        System.Threading.Tasks.Task.Factory.StartNew(() => LockedVault.Prepare(fid, paths, (i, n) => Dispatcher.BeginInvoke(new Action(() => { if (n > 1) Flash(string.Format(L.T("מצפין {0} מתוך {1}…"), i, n)); }))))
            .ContinueWith(t => Dispatcher.BeginInvoke(new Action(() =>
            {
                busy--;
                var preps = t.Exception == null ? t.Result : new List<VaultPrep>();
                if (t.Exception != null) Crash.Log("locked drop", t.Exception);
                int sk; var added = LockedVault.Commit(Cfg, preps, out sk);
                if (added.Count > 0) { Commit(Cfg.apps.IndexOf(added[0])); Flash(L.T("＋ הוצפנו ") + added.Count); }
                if (sk > 0) Flash(L.T("חלק מהפריטים לא נוספו (תיקיות לא נתמכות)"));
            })));
    }
    void DeleteFolder()
    {
        if (Cfg.locked) { busy++; bool can; try { can = LockedUi.CanDelete(this, Cfg); } finally { busy--; } if (!can) return; }
        busy++; int r;
        try { r = Dlg.Show(this, L.T("מחיקת תיקייה"), DeleteText(Cfg), new[] { L.T("מחק"), L.T("ביטול") }, -1, 0); }
        finally { busy--; }
        if (r != 0) { if (visibleNow && !closing) Grab(); return; }
        string parent = Cfg.parentId;
        HostApp.DeleteFolderItems(Cfg);
        Store.Delete(Cfg);
        if (!string.IsNullOrEmpty(parent)) { NavigateTo(parent); return; }
        if (Deleted != null) Deleted(Cfg.id);
        Quit();
    }

    void RemoveItem(AppCfg app) { RemoveItem(app, null, true); }
    void RemoveItem(AppCfg app, Action extra, bool detach)
    {
        if (Cfg.apps.IndexOf(app) < 0) return;
        int idx = view.IndexOf(app);
        var cell = idx >= 0 && idx < cellEls.Count ? cellEls[idx] : null;
        Action fin = () => { if (detach) Items.Detach(app); Cfg.apps.Remove(app); if (extra != null) extra(); Commit(-1); };
        if (cell != null && st.animations)
        {
            var sc = new ScaleTransform(1, 1); cell.RenderTransformOrigin = new Point(0.5, 0.5); cell.RenderTransform = sc;
            var d = TimeSpan.FromMilliseconds(170); var ease = new BackEase { Amplitude = 0.6, EasingMode = EasingMode.EaseIn };
            sc.BeginAnimation(ScaleTransform.ScaleXProperty, Motion.P(new DoubleAnimation(1, 0.1, d) { EasingFunction = ease }));
            sc.BeginAnimation(ScaleTransform.ScaleYProperty, Motion.P(new DoubleAnimation(1, 0.1, d) { EasingFunction = ease }));
            var fade = Motion.P(new DoubleAnimation(1, 0, d)); fade.Completed += (s, e) => fin();
            cell.BeginAnimation(OpacityProperty, fade);
        }
        else fin();
    }

    void Commit(int newIdx)
    {
        try { Store.Regenerate(Cfg); } catch { }
        if (Changed != null) Changed(Cfg);
        if (visibleNow && !closing) BuildContent(newIdx);
    }

    // ---- drag out / reorder
    void StartDrag(AppCfg app, FrameworkElement cell)
    {
        if (GamesHost.IsGames(Cfg) || (app != null && GamesHost.IsGamePath(app.path))) return;   // games are launch entries, not files
        if (Cfg.locked) return;   // v0.11: nothing is dragged out of a locked folder (use "take out to the desktop")
        dragging = true;
        var oldT = cell.RenderTransform; var oldO = cell.RenderTransformOrigin;
        var phs = new ScaleTransform(1, 1); cell.RenderTransformOrigin = new Point(0.5, 0.5); cell.RenderTransform = phs;
        A(phs, ScaleTransform.ScaleXProperty, 0.86, 140, new CubicEase { EasingMode = EasingMode.EaseOut }, true); A(phs, ScaleTransform.ScaleYProperty, 0.86, 140, new CubicEase { EasingMode = EasingMode.EaseOut }, true);
        cell.Opacity = 0.28;
        DragOutcome r = Items.Drag(cell, Cfg, app);
        dragging = false; cell.Opacity = 1; cell.BeginAnimation(OpacityProperty, null); cell.RenderTransform = oldT; cell.RenderTransformOrigin = oldO;
        if (r == DragOutcome.Remove)
        {
            var nestGone = Nest.OfApp(app);
            string nestId = nestGone != null ? nestGone.id : (app != null ? app.folderId : null);
            Cfg.apps.Remove(app);
            if (!string.IsNullOrEmpty(nestId))
            {
                try
                {
                    RealFolders.SyncAll();
                    var host = HostApp.Current;
                    if (host != null) host.ReloadNow();
                }
                catch { }
            }
            if (hosted) { Quit(); Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { try { Store.Regenerate(Cfg); } catch { } if (Changed != null) Changed(Cfg); })); }
            else { try { Store.Regenerate(Cfg); } catch { } Quit(); }
        }
        else if (r == DragOutcome.Keep) Commit(-1);
        else SetActive(-1);
    }

    void SetGlow(bool on)
    {
        if (glowOn == on || dropGlow == null) return;
        glowOn = on;
        dropGlow.BeginAnimation(OpacityProperty, Motion.P(new DoubleAnimation(on ? 1 : 0, TimeSpan.FromMilliseconds(st.animations ? 160 : 1))));
    }
    void OnDrag(object sender, DragEventArgs e)
    {
        bool inPanel = IsInside(e.OriginalSource as DependencyObject, panelHost);
        bool item = Items.HasItem(e.Data), files = Items.HasFiles(e.Data);
        if (item) e.Effects = DragDropEffects.Move;
        else if (files && (inPanel || Cfg.locked)) e.Effects = DragDropEffects.Copy;   // v0.11.1: a locked folder takes files dropped anywhere on it
        else e.Effects = DragDropEffects.None;
        int dropIdx = -1;
        if (inPanel && e.Effects != DragDropEffects.None)
        {
            int ci = CellIndexOf(e.OriginalSource as DependencyObject);
            if (ci >= 0 && ci < view.Count && CanDropIntoChild(Nest.OfApp(view[ci]), e.Data)) dropIdx = ci;
        }
        SetDropCell(dropIdx);
        SetGlow(dropIdx < 0 && inPanel && e.Effects != DragDropEffects.None && !(item && IsSelfItem(e.Data)));
        e.Handled = true;
    }
    bool CanDropIntoChild(FolderCfg child, IDataObject data)
    {
        if (child == null || child.locked || Cfg == null || Cfg.locked || data == null) return false;
        if (Items.HasItem(data))
        {
            string sid; var item = Items.ParseItem(data, out sid);
            if (item == null || string.Equals(item.path, child.dir, StringComparison.OrdinalIgnoreCase)) return false;
            var moving = Nest.OfApp(item);
            if (moving != null) return Nest.CanMove(moving, child);
            return true;
        }
        return Items.HasFiles(data);
    }
    void SetDropCell(int i)
    {
        if (dropCell == i) return;
        if (dropCell >= 0 && dropCell < dropHl.Count) dropHl[dropCell](false);
        dropCell = i;
        if (dropCell >= 0 && dropCell < dropHl.Count) dropHl[dropCell](true);
    }
    public bool NestScreenTarget(FolderCfg moving, out int cell)
    {
        cell = -1;
        if (moving == null || Cfg == null || !visibleNow || !Nest.CanMove(moving, Cfg)) { ClearExternalNestDrop(); return false; }
        try
        {
            Native.POINT cp; Native.GetCursorPos(out cp);
            var pt = PointFromScreen(new Point(cp.x, cp.y));
            var hit = InputHitTest(pt) as DependencyObject;
            if (panelHost == null || !IsInside(hit, panelHost)) { ClearExternalNestDrop(); return false; }
            // A desktop folder dropped on the open window nests into this folder, so the window itself is the target.
            SetExternalNestDrop(true, -1);
            return true;
        }
        catch { return false; }
    }
    public void SetExternalNestDrop(bool on, int cell)
    {
        if (!on) { ClearExternalNestDrop(); return; }
        SetDropCell(cell);
        SetGlow(cell < 0);
    }
    public void ClearExternalNestDrop()
    {
        SetDropCell(-1);
        SetGlow(false);
    }
    bool IsSelfItem(IDataObject d) { string sid; Items.ParseItem(d, out sid); return sid == Cfg.id; }

    void OnDrop(object sender, DragEventArgs e)
    {
        SetGlow(false);
        SetDropCell(-1);
        if (GamesHost.IsGames(Cfg)) { e.Effects = DragDropEffects.None; e.Handled = true; return; }
        bool inPanel = IsInside(e.OriginalSource as DependencyObject, panelHost);
        int ci = CellIndexOf(e.OriginalSource as DependencyObject);
        e.Handled = true;
        FolderCfg dropChild = null;
        if (inPanel && ci >= 0 && ci < view.Count) dropChild = Nest.OfApp(view[ci]);
        if (dropChild != null && !Cfg.locked)
        {
            if (Items.HasItem(e.Data))
            {
                string sid0; var item0 = Items.ParseItem(e.Data, out sid0);
                if (item0 != null && !string.Equals(item0.path, dropChild.dir, StringComparison.OrdinalIgnoreCase))
                {
                    bool ok = Directory.Exists(item0.path) && RealFolders.IsAppDir(item0.path) ? Nest.MovePathInto(item0.path, dropChild) : Items.Adopt(dropChild, item0);
                    Items.Mark(ok ? "move" : "keep");
                    if (ok) Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { Commit(-1); Flash(L.T("＋ נוסף")); }));
                    return;
                }
            }
            else if (Items.HasFiles(e.Data))
            {
                var paths = Items.Paths(e.Data);
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
                {
                    int n = 0;
                    foreach (var pth in paths)
                    {
                        if (Directory.Exists(pth) && RealFolders.IsAppDir(pth)) { if (Nest.MovePathInto(pth, dropChild)) n++; }
                        else n += Items.AddPaths(dropChild, new[] { pth }).Count;
                    }
                    if (n > 0) { Commit(-1); Flash(L.T("＋ נוספו ") + n); }
                }));
                return;
            }
        }
        if (Items.HasItem(e.Data))
        {
            string sid; var item = Items.ParseItem(e.Data, out sid); if (item == null) return;
            e.Effects = DragDropEffects.Move;
            if (!inPanel)
            {   // dropped outside the panel (on the popup backdrop): onto another app folder -> it moves into that folder;
                // on the bare desktop -> it goes back to the desktop, right where the mouse was released (any monitor)
                var f2fPt = DropPlace.DropPoint();
                var f2fHook = DropOnOtherFolder;
                if (f2fHook != null) { bool f2fMoved = false; try { f2fMoved = f2fHook(sid, item); } catch (Exception f2fEx) { Crash.Log("folder-to-folder drop", f2fEx); } if (f2fMoved) { Items.Mark("move"); return; } }
                string f2fLanded = null;
                try { f2fLanded = Items.RestoreToDesktop(item); } catch { }
                DropPlace.Landed(f2fLanded, f2fPt);
                Items.Mark("move"); return;
            }
            if (item != null && !string.IsNullOrEmpty(item.path) && Directory.Exists(item.path) && RealFolders.IsAppDir(item.path) && sid != Cfg.id)
            {
                bool nestedOk = Nest.MovePathInto(item.path, Cfg);
                Items.Mark(nestedOk ? "move" : "keep");
                if (nestedOk) Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { Commit(-1); Flash(L.T("＋ נוסף")); }));
                return;
            }
            if (sid == Cfg.id)
            {
                int from = Cfg.apps.FindIndex(x => string.Equals(x.path, item.path, StringComparison.OrdinalIgnoreCase));
                int to = ci >= 0 && ci < view.Count ? Cfg.apps.IndexOf(view[ci]) : Cfg.apps.Count - 1;
                if (to < 0) to = Cfg.apps.Count - 1;
                if (from >= 0 && from != to) { var a = Cfg.apps[from]; Cfg.apps.RemoveAt(from); Cfg.apps.Insert(to, a); }
                Items.Mark("keep"); return;
            }
            if (Cfg.locked) { bool okL = Items.Adopt(Cfg, item); Items.Mark(okL ? "move" : "keep"); if (okL) Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { Commit(Cfg.apps.Count - 1); Flash(L.T("＋ נוסף")); })); return; }
            Items.Adopt(Cfg, item);
            Items.Mark("move");
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { Commit(Cfg.apps.Count - 1); Flash(L.T("＋ נוסף")); }));
        }
        else if ((inPanel || Cfg.locked) && Items.HasFiles(e.Data))
        {
            e.Effects = DragDropEffects.Copy;
            var paths = Items.Paths(e.Data);
            if (Cfg.locked) { Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => LockedDrop(paths))); return; }
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                var added = Items.AddPaths(Cfg, paths);
                if (added.Count > 0) { Commit(Cfg.apps.IndexOf(added[0])); Flash(L.T("＋ נוספו ") + added.Count); }
            }));
        }
    }

    void Flash(string text)
    {
        var pill = new Border
        {
            CornerRadius = new CornerRadius(20), Padding = new Thickness(20, 9, 20, 9), Background = new SolidColorBrush(Color.FromArgb(0xE6, 30, 30, 36)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, 255, 255, 255)), BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 90),
            RenderTransformOrigin = new Point(0.5, 0.5), IsHitTestVisible = false,
            Child = new TextBlock { Text = text, Foreground = Brushes.White, FontFamily = Glass.Face("Segoe UI"), FontSize = 16, FontWeight = FontWeights.SemiBold }
        };
        var sc = new ScaleTransform(0.5, 0.5); pill.RenderTransform = sc;
        layers.Children.Add(pill);
        var sp = new ElasticEase { Oscillations = 1, Springiness = 4, EasingMode = EasingMode.EaseOut };
        sc.BeginAnimation(ScaleTransform.ScaleXProperty, Motion.P(new DoubleAnimation(0.5, 1, TimeSpan.FromMilliseconds(420)) { EasingFunction = sp }));
        sc.BeginAnimation(ScaleTransform.ScaleYProperty, Motion.P(new DoubleAnimation(0.5, 1, TimeSpan.FromMilliseconds(420)) { EasingFunction = sp }));
        var fade = Motion.P(new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(350)) { BeginTime = TimeSpan.FromMilliseconds(1100) });
        fade.Completed += (s, e) => layers.Children.Remove(pill);
        pill.BeginAnimation(OpacityProperty, fade);
    }

    // ---- launch / close
    void Launch(AppCfg app, bool admin = false)
    {
        if (closing) return;
        var nested = Nest.OfApp(app);
        if (nested != null) { NavigateTo(nested.id); return; }
        if (app != null && GamesHost.IsGamePath(app.path)) { var gp = app.path; Quit(); Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => GamesHost.Open(gp))); return; }   // a game opens its details window
        if (st.animations) { var dt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) }; dt.Tick += (s, a) => { dt.Stop(); DoLaunch(app, admin); }; dt.Start(); }
        else DoLaunch(app, admin);
    }
    void DoLaunch(AppCfg app, bool admin = false)
    {
        if (Cfg.locked && LockedVault.IsVaultPath(app.path))
        {   // v0.11: decrypt to a temporary copy on a background thread, then open it
            busy++; string fid = Cfg.id;
            System.Threading.Tasks.Task.Factory.StartNew(() => LockedVault.Materialize(fid, app)).ContinueWith(t => Dispatcher.BeginInvoke(new Action(() =>
            {
                busy--;
                try { if (t.Exception != null || t.Result == null) throw (Exception)t.Exception ?? new FileNotFoundException(app.name); Process.Start(new ProcessStartInfo(t.Result) { UseShellExecute = true }); FolderSort.CountLaunch(Cfg, app); }
                catch (Exception ex) { busy++; Dlg.Info(this, L.T("לא ניתן לפתוח"), app.name + "\n" + (ex.InnerException ?? ex).Message); busy--; }
                Quit();
            })));
            return;
        }
        try
        {
            ProcessStartInfo psi;
            if (app.path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) psi = new ProcessStartInfo("explorer.exe", app.path) { UseShellExecute = true };
            else
            {
                psi = new ProcessStartInfo(app.path) { UseShellExecute = true };
                try { var d = System.IO.Path.GetDirectoryName(app.path); if (!string.IsNullOrEmpty(d) && Directory.Exists(d) && app.path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) psi.WorkingDirectory = d; } catch { }
            }
            if (admin) psi.Verb = "runas";
            Process.Start(psi);
            FolderSort.CountLaunch(Cfg, app);   // v0.9.5: smart sort "most used"
        }
        catch (Exception ex)
        {
            var w32 = ex as Win32Exception;
            if (!(admin && w32 != null && w32.NativeErrorCode == 1223)) { busy++; Dlg.Info(this, L.T("לא ניתן לפתוח"), app.name + "\n" + ex.Message); busy--; }
        }
        Quit();
    }

    FrameworkElement NavBar(double pw)
    {
        var row = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 8), FlowDirection = L.Flow, MaxWidth = Math.Max(pw, 560), HorizontalAlignment = HorizontalAlignment.Center, Tag = "navbar" };
        bool nested = Cfg != null && !string.IsNullOrEmpty(Cfg.parentId) && (string.IsNullOrEmpty(RootId) || Cfg.id != RootId);
        var back = NavBtn(L.IsRtl ? "→" : "←", nested ? L.T("חזרה") : L.T("סגור"), () => NavigateUp());
        back.Tag = "navback";
        back.Visibility = Visibility.Visible;
        DockPanel.SetDock(back, Dock.Left);
        row.Children.Add(back);
        if (Cfg != null && !Cfg.locked && !GamesHost.IsGames(Cfg))
        {
            var add = NavBtn("+", L.T("תיקיית משנה חדשה"), () => NewSubfolder());
            add.Tag = "navnew";
            DockPanel.SetDock(add, Dock.Right);
            row.Children.Add(add);
        }
        var crumbs = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };
        var chain = Nest.Chain(Cfg);
        var show = new List<FolderCfg>();
        if (chain.Count <= 4) show.AddRange(chain);
        else { show.Add(chain[0]); show.Add(null); show.Add(chain[chain.Count - 2]); show.Add(chain[chain.Count - 1]); }
        for (int i = 0; i < show.Count; i++)
        {
            var ink = ThemeLook.Text(st);
            if (i > 0) crumbs.Children.Add(new TextBlock { Text = L.IsRtl ? "‹" : "›", Foreground = new SolidColorBrush(Color.FromArgb(0x99, ink.R, ink.G, ink.B)), Margin = new Thickness(6, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, FontSize = 16 });
            var f = show[i];
            if (f == null) { crumbs.Children.Add(new TextBlock { Text = "…", Foreground = new SolidColorBrush(ink), VerticalAlignment = VerticalAlignment.Center, FontSize = 16 }); continue; }
            bool last = i == show.Count - 1;
            var tb = new TextBlock { Text = f.name, Foreground = new SolidColorBrush(ink), FontSize = 15, FontWeight = last ? FontWeights.SemiBold : FontWeights.Normal, Opacity = last ? 1 : 0.75, VerticalAlignment = VerticalAlignment.Center, Cursor = last ? Cursors.Arrow : Cursors.Hand, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 160, Tag = "crumb" };
            if (!last) { string id = f.id; tb.MouseLeftButtonUp += (s, e) => { NavigateTo(id); e.Handled = true; }; }
            crumbs.Children.Add(tb);
        }
        row.Children.Add(crumbs);
        return row;
    }
    Border NavBtn(string text, string tip, Action click)
    {
        bool darkInk = ThemeLook.DarkText(st);
        var b = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(17), Background = new SolidColorBrush(darkInk ? Color.FromArgb(0x33, 0, 0, 0) : Color.FromArgb(0x55, 255, 255, 255)), Cursor = Cursors.Hand, ToolTip = tip, Margin = new Thickness(4, 0, 4, 0),
            Child = new TextBlock { Text = text, Foreground = ThemeLook.TextBrush(st), FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        b.MouseLeftButtonDown += (s, e) => { e.Handled = true; };
        b.MouseLeftButtonUp += (s, e) => { click(); e.Handled = true; };
        return b;
    }
    public UIElement DismissSurface { get { return dim; } }
    public bool InsideChrome(DependencyObject o)
    {
        if (o == null) return false;
        if (curStack != null && IsInside(o, curStack)) return true;
        if (searchPill != null && searchPill.Visibility == Visibility.Visible && IsInside(o, searchPill)) return true;
        return panelHost != null && IsInside(o, panelHost);
    }
    public bool AtRoot()
    {
        if (Cfg == null) return true;
        if (!string.IsNullOrEmpty(RootId) && string.Equals(Cfg.id, RootId, StringComparison.OrdinalIgnoreCase)) return true;
        return string.IsNullOrEmpty(Cfg.parentId);
    }
    public bool NavigateUp()
    {
        if (editing || closing || Cfg == null) return false;
        if (AtRoot()) { Quit(); return true; }
        if (string.IsNullOrEmpty(Cfg.parentId)) { Quit(); return true; }
        NavigateTo(Cfg.parentId);
        return true;
    }
    public void DismissToDesktop() { Quit(); }
    public void NavigateTo(string id)
    {
        var c = Store.Load(id); if (c == null) return;
        Cfg = c; query = ""; UpdatePill();
        if (!closing) BuildContent(-1);
    }
    public void ReloadCurrent()
    {
        try { var c = Store.Load(Cfg != null ? Cfg.id : null); if (c != null) Cfg = c; } catch { }
        if (visibleNow && !closing) BuildContent(-1);
    }
    public bool ContainsScreenDrop()
    {
        try
        {
            Native.POINT cp; Native.GetCursorPos(out cp);
            var pt = PointFromScreen(new Point(cp.x, cp.y));
            return panelHost != null && IsInside(InputHitTest(pt) as DependencyObject, panelHost);
        }
        catch { return false; }
    }
    void NewSubfolder()
    {
        if (Cfg == null || Cfg.locked || GamesHost.IsGames(Cfg)) return;
        var made = Nest.Create(Cfg, L.T("תיקיית משנה חדשה"));
        if (made == null) return;
        try { Store.Regenerate(Cfg); } catch { }
        if (Changed != null) Changed(Cfg);
        BuildContent(Cfg.apps.Count - 1);
    }
    void ShowNestedMenu(FolderCfg child)
    {
        var list = new List<MItem>();
        list.Add(new MItem(L.T("פתח"), "\uE8A7", () => NavigateTo(child.id)));
        list.Add(new MItem(L.T("שנה שם"), "\uE8AC", () => { var app = Cfg.apps.FirstOrDefault(a => Nest.OfApp(a) != null && Nest.OfApp(a).id == child.id); if (app != null) RenameApp(app); }));
        var look = new MItem(L.T("התאם צבע וסמל"), "\uE790", null) { Sub = new List<MItem>() };
        look.Sub.Add(new MItem(L.T("בלי צבע"), "\uE790", () => { child.tint = ""; Store.Regenerate(child); BuildContent(-1); }));
        foreach (var t in FolderLook.Tints) { string tint = t; look.Sub.Add(new MItem(tint, "\uE790", () => { child.tint = tint; Store.Regenerate(child); BuildContent(-1); })); }
        foreach (var b in FolderLook.Badges.Take(8)) { string badge = b; look.Sub.Add(new MItem(badge, badge, () => { child.badge = badge; Store.Regenerate(child); BuildContent(-1); })); }
        list.Add(look);
        list.Add(FolderCover.Menu(child, () => { try { Store.Regenerate(Cfg); } catch { } BuildContent(-1); }));
        list.Add(new MItem(L.T("הוצא לשולחן העבודה"), "\uE7F4", () =>
        {
            Native.POINT cp; Native.GetCursorPos(out cp);
            if (Nest.Promote(child, cp.x, cp.y, true))
            {
                try { Store.Regenerate(Cfg); } catch { }
                if (HostApp.Current != null) HostApp.Current.ReloadNow();
                BuildContent(-1);
            }
        }));
        list.Add(MItem.Separator());
        list.Add(new MItem(L.T("מחק תיקייה"), "\uE74D", () =>
        {
            busy++; int r;
            try { r = Dlg.Show(this, L.T("מחיקת תיקייה"), DeleteText(child), new[] { L.T("מחק"), L.T("ביטול") }, -1, 0); }
            finally { busy--; }
            if (r != 0) { if (visibleNow && !closing) Grab(); return; }
            HostApp.DeleteFolderItems(child);
            Store.Delete(child);
            try { Store.Regenerate(Cfg); } catch { }
            BuildContent(-1);
        }) { Danger = true });
        OpenMenu(list);
    }

    public void Quit()
    {
        if (closing) return;
        closing = true;
        Action fin = () =>
        {
            if (!hosted) { Application.Current.Shutdown(); return; }
            visibleNow = false; StopHoverTrack(); Hide(); sharpImg.Source = null; blurImg.Source = null; canvas.Children.Clear();
            query = ""; view = new List<AppCfg>(); UpdatePill();
            try { var home = Store.Load(RootId); if (home != null) Cfg = home; } catch { }
            if (Hidden != null) Hidden();
        };
        if (!st.folderAnim) { fin(); return; }
        int qms = Fx.FMs(st, CloseMs);
        if (st.folderZoom)
        {
            Motion.To(stackScale, ScaleTransform.ScaleXProperty, 0.96, qms, Motion.Out);
            Motion.To(stackScale, ScaleTransform.ScaleYProperty, 0.96, qms, Motion.Out);
        }
        var a = Motion.P(new DoubleAnimation((double)layers.GetValue(UIElement.OpacityProperty), st.folderFade ? 0 : (double)layers.GetValue(UIElement.OpacityProperty), TimeSpan.FromMilliseconds(qms)) { EasingFunction = Motion.Out });
        Timeline.SetDesiredFrameRate(a, Motion.RateFor(layers));
        a.Completed += (s, e) => fin();
        layers.BeginAnimation(UIElement.OpacityProperty, a, HandoffBehavior.SnapshotAndReplace);
        if (!hosted) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; t.Tick += (s, e) => Environment.Exit(0); t.Start(); }
    }
}

// ---------------------------------------------------------------- toast (non-host drops onto the .lnk)
class ToastWindow : Window
{
    public static int ShutdownRequests;   // selftest
    public static bool TestOffscreen;
    readonly bool hostedToast;
    public ToastWindow(string text) : this(text, false) { }
    public ToastWindow(string text, bool hosted)
    {
        hostedToast = hosted;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; Topmost = true;
        ResizeMode = ResizeMode.NoResize; ShowActivated = false; SizeToContent = SizeToContent.WidthAndHeight; FlowDirection = L.Flow;
        var acc = Gfx.Parse(Store.LoadSettings().accent);
        var tb = new TextBlock { Text = text, Foreground = Brushes.White, FontFamily = Glass.Face("Segoe UI"), FontSize = 17, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        var chk = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(acc), Margin = new Thickness(0, 0, 12, 0),
            Child = new TextBlock { Text = "✓", Foreground = Brushes.White, FontSize = 15, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        var sp = new StackPanel { Orientation = Orientation.Horizontal }; sp.Children.Add(chk); sp.Children.Add(tb);
        var pill = new Border
        {
            CornerRadius = new CornerRadius(26), Padding = new Thickness(22, 14, 26, 14), Margin = new Thickness(40), Child = sp,
            Background = new LinearGradientBrush(Color.FromArgb(0xF0, 0x34, 0x34, 0x3E), Color.FromArgb(0xF2, 0x1A, 0x1A, 0x20), 90),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, 255, 255, 255)), BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect { BlurRadius = 36, ShadowDepth = 10, Direction = 270, Opacity = 0.55 },
            RenderTransformOrigin = new Point(0.5, 1)
        };
        var sc = new ScaleTransform(0.6, 0.6); pill.RenderTransform = sc;
        Content = pill;
        Loaded += (s, e) =>
        {
            var wa = SystemParameters.WorkArea;
            Left = wa.Left + (wa.Width - ActualWidth) / 2; Top = wa.Bottom - ActualHeight - 30;
            if (TestOffscreen) Left = -20000;
            var sp2 = new ElasticEase { Oscillations = 1, Springiness = 4, EasingMode = EasingMode.EaseOut };
            sc.BeginAnimation(ScaleTransform.ScaleXProperty, Motion.P(new DoubleAnimation(0.6, 1, TimeSpan.FromMilliseconds(450)) { EasingFunction = sp2 }));
            sc.BeginAnimation(ScaleTransform.ScaleYProperty, Motion.P(new DoubleAnimation(0.6, 1, TimeSpan.FromMilliseconds(450)) { EasingFunction = sp2 }));
            BeginAnimation(OpacityProperty, Motion.P(new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160))));
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            t.Tick += (a, b) =>
            {
                t.Stop();
                var f = Motion.P(new DoubleAnimation(0, TimeSpan.FromMilliseconds(260))); f.Completed += (x, y) => { if (hostedToast) { try { Close(); } catch { } return; } ShutdownRequests++; Application.Current.Shutdown(); };
                BeginAnimation(OpacityProperty, f);
            };
            t.Start();
        };
    }
}

// ---------------------------------------------------------------- resident host: desktop widgets
// Closed folder tiles live in FolderTile.cs (layered HWND, not a WPF Window).


// ---------------------------------------------------------------- v0.9.4-beta: faster cold start
// (1) multi-core JIT: .NET records which methods the start needed and compiles them in parallel on the next start
// (2) one lazy map: a folder's popup window is built the first time it is needed (idle warm-up or first click), never twice
static class StartupBoost
{
    public const string HostProfile = "deskpods-startup.profile";
    public const string UiProfile = "deskpods-ui.profile";
    // never throws: a missing / read-only / invalid folder simply means "no multi-core JIT this time"
    public static bool EnableJit(string root, string name)
    {
        try
        {
            if (string.IsNullOrEmpty(root) || string.IsNullOrEmpty(name)) return false;
            if (name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0) return false;
            if (!Directory.Exists(root)) return false;
            System.Runtime.ProfileOptimization.SetProfileRoot(root);
            System.Runtime.ProfileOptimization.StartProfile(name);
            return true;
        }
        catch { return false; }
    }
    public static readonly string[] LangKeys = {
        "הפעלה מהירה יותר: התיקיות מופיעות על שולחן העבודה מיד, והחלונות הפנימיים נטענים בשקט ברקע.",
        "טעינה מקבילית על כמה ליבות (Multi-core JIT) מקצרת את זמן העלייה בכל הפעלה של Windows.",
        "סריקת שולחן העבודה והסנכרון רצים ברקע, אחרי שהתיקיות כבר מוצגות.",
    };
}
// creates a value on first request only; later requests return the same object (idempotent); a factory that returns null caches nothing
class LazyMap<T> where T : class
{
    readonly Dictionary<string, T> d = new Dictionary<string, T>();
    readonly Func<string, T> make;
    public int Builds;
    public LazyMap(Func<string, T> make) { this.make = make; }
    public bool TryGetValue(string id, out T v) { return d.TryGetValue(id, out v); }
    public bool Contains(string id) { return id != null && d.ContainsKey(id); }
    public int Count { get { return d.Count; } }
    public T Ensure(string id)
    {
        if (id == null) return null;
        T v; if (d.TryGetValue(id, out v)) return v;
        v = make(id); if (v == null) return null;
        d[id] = v; Builds++; return v;
    }
    public bool Remove(string id) { return id != null && d.Remove(id); }
    public List<T> Values { get { return d.Values.ToList(); } }
}

class HostApp
{
    public readonly Application App;
    public Settings Settings = Store.LoadSettings();
    readonly Dictionary<string, Widget> widgets = new Dictionary<string, Widget>();
    readonly LazyMap<FolderWindow> popups;   // v0.9.4: built on demand (EnsurePopup), not for every folder before the desktop shows
    readonly HashSet<string> warmed = new HashSet<string>();
    FileSystemWatcher fsw, dfw; DispatcherTimer deb, trimT, rdeb, idleKeep;
    uint lastGdi; int lastHandles;
    IntPtr hook; Native.WinEventDelegate hookProc; bool fsHidden;

    public readonly DeskHost Desk;
    public HostApp(Application app) { Current = this; App = app; Desk = new DeskHost(this); popups = new LazyMap<FolderWindow>(MakePopup); }
    public IEnumerable<Widget> Widgets { get { return widgets.Values.ToList(); } }
    public void ReloadNow() { Reload(); }
    public void RefreshLooks()
    {
        try { Settings = Store.LoadSettings(); } catch { }
        foreach (var w in widgets.Values.ToList()) { try { w.Refresh(w.Cfg); } catch { } }
        foreach (var p in popups.Values) { try { if (p != null) p.RefreshLook(); } catch { } }
    }
    public bool TryNestDraggedFolder(Widget dragged, Rect want)
    {
        if (dragged == null || dragged.Cfg == null) return false;
        try
        {
            var fw = FolderWindow.Visible;
            if (fw != null && fw.IsOpen && fw.ContainsScreenDrop())
            {
                var target = fw.Cfg;
                if (target != null && Nest.MoveInto(dragged.Cfg, target)) { Reload(); fw.ReloadCurrent(); return true; }
                return false;
            }
            Native.POINT cp; Native.GetCursorPos(out cp);
            foreach (var o in widgets.Values)
            {
                if (o == null || o == dragged || o.Cfg == null || !o.IsVisible) continue;
                DropPlace.Box b; if (!DropPlace.HwndBox(o.Hwnd, o.Cfg.id, out b)) continue;
                if (cp.x < b.L || cp.x > b.R || cp.y < b.T || cp.y > b.B) continue;
                if (!Nest.MoveInto(dragged.Cfg, o.Cfg)) return false;
                Reload();
                Widget tw; if (widgets.TryGetValue(o.Cfg.id, out tw)) tw.Flash();
                return true;
            }
        }
        catch (Exception ex) { Crash.Log("nest drag", ex); }
        return false;
    }
    public static bool ValidNestTarget(FolderCfg moving, FolderCfg target)
    {
        return moving != null && target != null && Nest.CanMove(moving, target);
    }
    public Widget NestTargetUnderCursor(Widget dragged)
    {
        if (dragged == null || dragged.Cfg == null) return null;
        Native.POINT cp; Native.GetCursorPos(out cp);
        foreach (var o in widgets.Values)
        {
            if (o == null || o == dragged || o.Cfg == null || !o.IsVisible) continue;
            DropPlace.Box b; if (!DropPlace.HwndBox(o.Hwnd, o.Cfg.id, out b)) continue;
            if (cp.x < b.L || cp.x > b.R || cp.y < b.T || cp.y > b.B) continue;
            return ValidNestTarget(dragged.Cfg, o.Cfg) ? o : null;
        }
        return null;
    }
    public bool NestWindowUnderCursor(Widget dragged)
    {
        if (dragged == null || dragged.Cfg == null) return false;
        try
        {
            var fw = FolderWindow.Visible;
            if (fw == null || !fw.IsOpen || !fw.ContainsScreenDrop()) return false;
            int cell;
            return fw.NestScreenTarget(dragged.Cfg, out cell);
        }
        catch { return false; }
    }
    // v0.9.5 polish: the settings window lives in the host process, so its folder-json writes count as "self writes" and the
    // folder watcher ignores them. Refresh the desktop widget + popup directly so color / symbol / sort / rename show up at once.
    public static HostApp Current;
    public static void NotifyFolderChanged(string id)
    {
        var h = Current; if (h == null || string.IsNullOrEmpty(id)) return;
        try
        {
            var f = Store.Load(id); if (f == null) return;
            Widget w;
            if (FolderSync.Decide(h.widgets.ContainsKey(id), true) == FolderSync.Step.Add)
            {   // a folder made in the DeskPods window: its json is a self write (the folder watcher ignores it), so add its desktop icon here.
                // Reload adds the widget and Reflow gives it the first free spot, which is saved right away (a brand-new folder has no saved spot yet).
                h.Reload(); return;
            }
            if (h.widgets.TryGetValue(id, out w))
            {
                if (w.Cfg.hasPos && !f.hasPos) { f.hasPos = true; f.px = w.Cfg.px; f.py = w.Cfg.py; }
                w.Refresh(f);
            }
            FolderWindow p;
            if (h.popups.TryGetValue(id, out p)) { p.Cfg = f; p.RefreshLook(); }
        }
        catch (Exception ex) { Crash.Log("NotifyFolderChanged", ex); }
    }
    public void FolderChanged(FolderCfg f) { Widget w; if (widgets.TryGetValue(f.id, out w)) w.Refresh(f); FolderWindow p; if (popups.TryGetValue(f.id, out p)) p.Cfg = f; }

    public void Start()
    {
        Desk.Init();
        try { WallpaperColors.RefreshIfNeeded(this, false); } catch { }
        FolderWindow.DropOnOtherFolder = DropOnFolderUnderMouse;
        FolderWindow.AnchorOf = id => { Widget aw; return widgets.TryGetValue(id, out aw) ? (Point?)aw.CenterPx() : null; };
        if (!Glass.Offscreen) { DeskMouse.ButtonDown = MenuWindow.CloseOutside; DeskMouse.Start(App.Dispatcher); }
        // v0.9.4: show the cached folders right away (one PlaceAll for all of them); the desktop scan / sync / restore .bat run just after, in the background
        int i = 0;
        if (Modules.Active(Modules.Folders)) foreach (var c in Nest.DesktopFolders()) Add(c, i++, false);
        if (i > 0) Desk.PlaceAll();
        Ipc.ListenHost(this);
        MemProbe.Listen(this); MemProbe.ListenLite(this);
        if (Modules.Active(Modules.Folders) && Settings.hostMode && Settings.takeover) Desk.EnableWhenReady(); else { Take.Restore(); Desk.Reflow(true); }
        fsw = new FileSystemWatcher(Store.FDir, "*.json") { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size, EnableRaisingEvents = true };
        FileSystemEventHandler h = (s, e) => App.Dispatcher.BeginInvoke(new Action(() => { if (Store.RecentSelfWrite) return; deb.Stop(); deb.Start(); }));
        fsw.Changed += h; fsw.Created += h; fsw.Deleted += h; fsw.Renamed += (s, e) => h(s, e);
        deb = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) }; deb.Tick += (s, e) => { deb.Stop(); Reload(); };
        // the app folders are real directories in the Desktop: follow what happens to them in Explorer (add / remove / rename / delete)
        rdeb = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(650) };
        rdeb.Tick += (s, e) =>
        {
            rdeb.Stop(); bool ch = false;
            try { ch = RealFolders.SyncAll(); } catch (Exception ex) { Crash.Log("RealFolders.SyncAll", ex); }
            RealFolders.WriteLog();
            if (ch) Reload();
            try { Desk.Sync(); } catch { }
        };
        try
        {
            dfw = new FileSystemWatcher(RealFolders.DeskDir) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName, EnableRaisingEvents = true };
            FileSystemEventHandler dh = (s, e) =>
            {
                string n = System.IO.Path.GetFileName(e.FullPath);
                if (string.Equals(n, "desktop.ini", StringComparison.OrdinalIgnoreCase)) return;
                App.Dispatcher.BeginInvoke(new Action(() => { rdeb.Stop(); rdeb.Start(); }));
            };
            dfw.Created += dh; dfw.Deleted += dh; dfw.Renamed += (s, e) => dh(s, e);
            dfw.Error += (s, e) => App.Dispatcher.BeginInvoke(new Action(() => { rdeb.Stop(); rdeb.Start(); }));
        }
        catch (Exception ex) { Crash.Log("desktop watcher", ex); }
        trimT = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };   // v0.9.5: not right after closing (GC + working-set trim made the next open page-fault and pause); only after 20 s without a folder open
        trimT.Tick += (s, e) => { trimT.Stop(); ReleaseIdle(); };
        hookProc = OnForeground;
        hook = Native.SetWinEventHook(3, 3, IntPtr.Zero, hookProc, 0, 0, 0);   // EVENT_SYSTEM_FOREGROUND, out of context
        App.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(DeferredSync));
        WarmPopups();
        // Games / Game Mode load only when the Games folder is on. Search and Community stay unloaded until opened.
        App.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(DeferredModules));
        try { StarPrompt.StartClock(App.Dispatcher); } catch (Exception ex) { Crash.Log("star prompt", ex); }
        try { IdlePower.Attach(this); } catch (Exception ex) { Crash.Log("idle power", ex); }
        idleKeep = new DispatcherTimer { Interval = TimeSpan.FromSeconds(45) };
        idleKeep.Tick += (s, e) => KeepIdle();
        idleKeep.Start();
        if (Perf.On)
        {   // --bench only: open + close the first folder twice after warm-up so the open latency lands in hostperf.log
            var bt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2500) }; int n = 0;
            bt.Tick += (s, e) =>
            {
                var firstId = widgets.Keys.FirstOrDefault(); if (firstId == null || n >= 4) { bt.Stop(); return; }
                if (n % 2 == 0) Open(firstId); else { FolderWindow fp; if (popups.TryGetValue(firstId, out fp)) fp.Quit(); }
                n++;
            };
            bt.Start();
        }
    }
    // v0.9.4: runs right after the desktop is visible (Background priority): restore .bat + real Desktop folders scan; a real change made while DeskPods was closed reloads the widgets
    void DeferredSync()
    {
        try { Take.EnsureBat(); } catch (Exception ex) { Crash.Log("Take.EnsureBat", ex); }
        bool ch = false;
        try { ch = RealFolders.SyncAll(); } catch (Exception ex) { Crash.Log("RealFolders.SyncAll(start)", ex); }
        try { RealFolders.WriteLog(); } catch (Exception ex) { Crash.Log("RealFolders.WriteLog", ex); }
        if (ch) { try { Reload(); } catch (Exception ex) { Crash.Log("Reload(after start sync)", ex); } }
    }
    void DeferredModules()
    {
        try
        {
            if (Settings.gamesFolder && Modules.Active(Modules.Games))
            {
                GamesHost.Attach(this);
                if (!Settings.gameModeOff && Modules.Active(Modules.GameMode)) GameMode.Attach(this);
            }
        }
        catch (Exception ex) { Crash.Log("games attach", ex); }
        try
        {
            if (AnyLockedFolder() && Modules.Active(Modules.Locked))
            {
                LockedDesk.MigrateAll();
                LockedDesk.Watch(App.Dispatcher);
                LockedVault.Install(App.Dispatcher);
            }
        }
        catch (Exception ex) { Crash.Log("locked desk", ex); }
    }
    public static bool AnyLockedFolder()
    {
        try
        {
            foreach (var f in Directory.GetFiles(Store.FDir, "*.json"))
            {
                try
                {
                    string t = File.ReadAllText(f);
                    if (t.IndexOf("\"locked\":true", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("\"locked\": true", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                }
                catch { }
            }
        }
        catch { }
        return false;
    }
    public static bool AnyWidgetWanted()
    {
        try
        {
            string p = System.IO.Path.Combine(Store.Dir, "widgets.json");
            if (!File.Exists(p)) return true;   // fresh install turns clock + calendar on
            string t = File.ReadAllText(p);
            if (t.IndexOf("\"on\":true", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("\"on\": true", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (t.IndexOf("\"community\"", StringComparison.OrdinalIgnoreCase) >= 0 && t.IndexOf("\"on\":true", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
        catch { return true; }
    }
    // v0.9.4: popups warm up one by one when the dispatcher is idle; the user can click a folder at any moment (Open -> EnsurePopup builds it then)
    void WarmPopups()
    {
        var ids = widgets.Keys.Take(1).ToList(); int k = 0; Action step = null;   // RAM: one warm-up is enough for the JIT; others are built on first open
        step = () =>
        {
            while (k < ids.Count)
            {
                string id = ids[k++]; if (!widgets.ContainsKey(id)) continue;
                try
                {
                    var p = EnsurePopup(id);
                    if (p != null && !p.IsVisible && warmed.Add(id))
                    {
                        p.Warm();
                        // JIT is done; do not keep the warmed FolderWindow (and its surfaces) resident.
                        try { p.ShowActivated = false; p.Left = -20000; p.Show(); p.Close(); } catch { try { p.Close(); } catch { } }
                        popups.Remove(id); warmed.Remove(id);
                    }
                }
                catch (Exception ex) { Crash.Log("popup warm-up", ex); }
                break;
            }
            if (k < ids.Count) App.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, step);
            else if (trimT != null) trimT.Start();
        };
        App.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, step);
    }
    public bool HasPopup(string id) { return popups.Contains(id); }
    // RAM: a closed folder window keeps its GPU surfaces and tiles alive. After a while with every folder closed (and in Game Mode)
    // they are released; the next open builds the window again (a few ms). The icon cache is emptied too (icons are re-read at display size).
    public int ReleaseIdle()
    {
        int n = 0;
        foreach (var id in widgets.Keys.ToList())
        {
            FolderWindow p; if (!popups.TryGetValue(id, out p) || p == null || p.IsVisible || p.IsOpen) continue;
            try { p.Close(); } catch { } popups.Remove(id); warmed.Remove(id); n++;
        }
        try { IconCache.TrimIdle(); } catch { }
        try { FolderWindow.DropPrefetch(); } catch { }
        Native.TrimIdle(true);
        SampleIdle();
        return n;
    }
    void SampleIdle()
    {
        try { lastGdi = Native.GdiCount(); lastHandles = Process.GetCurrentProcess().HandleCount; } catch { }
    }
    // The 20 s trim used to fire once and then stop. Widget polls, icon extracts and folder refreshes
    // kept allocating after that, so Private WS climbed for the rest of the session. This heartbeat
    // collects while every folder is closed, and never trims the working set on the repeating path
    // (that page-faults the next click).
    void KeepIdle()
    {
        try
        {
            var fw = FolderWindow.Visible; if (fw != null && fw.IsOpen) return;
            if (GameMode.Active) return;
            IconCache.TrimIdle();
            uint gdi = Native.GdiCount(); int handles = Process.GetCurrentProcess().HandleCount;
            // Full collect every 45 s touched live pages and Private WS climbed after the 20 s trim.
            // Collect only when GDI / handles grew; otherwise leave the settled working set alone.
            if (gdi > lastGdi + 8 || handles > lastHandles + 16) Native.TrimIdle(false);
            SampleIdle();
        }
        catch { }
    }
    // Game Mode (DeskPods itself only): close what is open, release caches and GPU surfaces, stop watching files, no animations, lower priority
    public void EnterGameMode()
    {
        try { var fw = FolderWindow.Visible; if (fw != null && fw.IsOpen) fw.Quit(); } catch { }
        try { GameDetailsWindow.CloseAll(); } catch { }
        Motion.Dormant = true;
        try { if (fsw != null) fsw.EnableRaisingEvents = false; if (dfw != null) dfw.EnableRaisingEvents = false; } catch { }
        try { Desk.PauseWatchers(true); } catch { }
        try { if (Modules.IsLoaded(Modules.Games) && GamesHost.HasEngine) GamesHost.Engine.Pause(true); } catch { }
        try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
        if (trimT != null) trimT.Stop();
        App.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => { if (GameMode.Active) ReleaseIdle(); }));
    }
    public void LeaveGameMode()
    {
        try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal; } catch { }
        Motion.Dormant = IdlePower.Covered;
        DeskCard.Quiet = IdlePower.Covered;
        try { if (fsw != null) fsw.EnableRaisingEvents = true; if (dfw != null) dfw.EnableRaisingEvents = true; } catch { }
        try { Desk.PauseWatchers(false); } catch { }
        try { if (Modules.IsLoaded(Modules.Games) && GamesHost.HasEngine) GamesHost.Engine.Pause(false); } catch { }   // one rescan catches up (and re-sorts by last played)
        try { deb.Stop(); deb.Start(); rdeb.Stop(); rdeb.Start(); } catch { }        // folder files / Desktop changes made during the game
        try { IdlePower.Probe(); } catch { }
    }
    public void ScheduleTrim() { if (trimT != null) { trimT.Stop(); trimT.Start(); } }
    // the popup window of a folder, created on first use (idempotent). null when the folder has no widget (anymore)
    public FolderWindow EnsurePopup(string id) { return popups.Ensure(id); }
    FolderWindow MakePopup(string id)
    {
        Widget w; if (!widgets.TryGetValue(id, out w)) return null;
        var c = w.Cfg;
        var p = new FolderWindow(c, true); p.Changed += cc =>
        {
            Widget ww; if (widgets.TryGetValue(cc.id, out ww)) ww.Refresh(cc);
            string rid = p.RootId;
            if (!string.IsNullOrEmpty(rid) && rid != cc.id && widgets.TryGetValue(rid, out ww)) { var root = Store.Load(rid); if (root != null) ww.Refresh(root); }
        };
        p.Hidden += () => { trimT.Stop(); trimT.Start(); if (p.Cfg != null && p.Cfg.locked) LockedVault.Lock(p.Cfg.id); };   // v0.11: closing a locked folder locks it
        p.OtherChanged += c2 => { Widget w2; if (widgets.TryGetValue(c2.id, out w2)) w2.Refresh(c2); FolderWindow p2; if (popups.TryGetValue(c2.id, out p2)) p2.Cfg = c2; };
        p.Deleted += id2 => App.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => Reload()));
        return p;
    }
    // the virtual Games folder: shown while the feature is on and at least one game is installed; null = remove it at once
    public void HideFoldersForModule()
    {
        foreach (var id in widgets.Keys.ToList())
        {
            if (id == GamesHost.Id) continue;
            try { widgets[id].Close(); } catch { }
            widgets.Remove(id); warmed.Remove(id);
            FolderWindow p; if (popups.TryGetValue(id, out p)) { try { p.Close(); } catch { } popups.Remove(id); }
        }
        try { Take.Restore(); } catch { }
        try { Desk.Reflow(true); } catch { }
    }
    public void ShowFoldersForModule()
    {
        try { Reload(); } catch { }
        try { if (Settings.hostMode && Settings.takeover) Desk.EnableWhenReady(); else { Take.Restore(); Desk.Reflow(true); } } catch { }
    }
    public bool HasGamesWidget { get { return widgets.ContainsKey(GamesHost.Id); } }
    public void SetGamesFolder(FolderCfg c)
    {
        Widget w; bool has = widgets.TryGetValue(GamesHost.Id, out w);
        if (c == null || c.apps.Count == 0 || !Settings.gamesFolder)
        {
            if (!has) return;
            FolderWindow gp; if (popups.TryGetValue(GamesHost.Id, out gp)) { try { gp.Close(); } catch { } popups.Remove(GamesHost.Id); }
            try { w.Close(); } catch { } widgets.Remove(GamesHost.Id); warmed.Remove(GamesHost.Id);
            try { Desk.Reflow(false); } catch { }
            return;
        }
        if (has)
        {
            if (w.Cfg.hasPos && !c.hasPos) { c.hasPos = true; c.px = w.Cfg.px; c.py = w.Cfg.py; }
            w.Refresh(c); FolderWindow p; if (popups.TryGetValue(c.id, out p)) p.Cfg = c;
        }
        else Add(c, widgets.Count, true);
    }
    void Add(FolderCfg c, int idx, bool place)
    {
        var w = new Widget(this, c, idx); widgets[c.id] = w; w.Show(); if (place) Desk.PlaceAll();
    }
    void Reload()
    {
        Settings = Store.LoadSettings();
        var all = Nest.DesktopFolders(); var ids = new HashSet<string>(all.Select(c => c.id));
        foreach (var id in widgets.Keys.ToList())
            if (!ids.Contains(id) && id != GamesHost.Id) { widgets[id].Close(); widgets.Remove(id); warmed.Remove(id); FolderWindow gp; if (popups.TryGetValue(id, out gp)) { gp.Close(); popups.Remove(id); } }
        int idx = widgets.Count;
        if (!Modules.Active(Modules.Folders))
        {
            foreach (var id in widgets.Keys.ToList())
            {
                if (id == GamesHost.Id) continue;
                try { widgets[id].Close(); } catch { }
                widgets.Remove(id); warmed.Remove(id);
                FolderWindow gp; if (popups.TryGetValue(id, out gp)) { try { gp.Close(); } catch { } popups.Remove(id); }
            }
            try { Take.Restore(); } catch { }
            Desk.Reflow(false); ScheduleTrim(); return;
        }
        foreach (var c in all)
        {
            Widget w;
            if (widgets.TryGetValue(c.id, out w))
            {
                if (w.Cfg.hasPos && !c.hasPos) { c.hasPos = true; c.px = w.Cfg.px; c.py = w.Cfg.py; }
                w.Refresh(c); FolderWindow rp; if (popups.TryGetValue(c.id, out rp)) rp.Cfg = c;
            }
            else Add(c, idx++, true);
        }
        Desk.Reflow(false);
        ScheduleTrim();
    }
    public bool DeleteFolderQuiet(FolderCfg f)
    {   // same safe removal as the single "delete folder" action: everything inside goes back to the desktop, only the emptied folder is removed
        if (f != null && f.locked && LockedVault.HasFiles(f.id)) return false;   // v0.11: never destroys encrypted files
        try { DeleteFolderItems(f); Store.Delete(f); return true; } catch { return false; }
    }
    static FolderDelete.Act ActOf(AppCfg a)
    {
        bool owned = a != null && (a.moved || RealFolders.InAppDir(a.path));
        bool isDir = a != null && !string.IsNullOrEmpty(a.path) && Directory.Exists(a.path);
        return FolderDelete.Classify(a == null ? null : a.path, owned, isDir);
    }
    public static void CountDeletable(FolderCfg f, out int shortcuts, out int files)
    {
        shortcuts = 0; files = 0; if (f == null || f.apps == null || GamesHost.IsGames(f) || f.locked) return;
        foreach (var a in f.apps) { var k = ActOf(a); if (k == FolderDelete.Act.Recycle) shortcuts++; else if (k == FolderDelete.Act.Restore) files++; }
    }
    // every way of deleting a folder: its shortcuts go to the Recycle Bin in ONE undoable operation (FOF_ALLOWUNDO, never a permanent delete);
    // real files / directories are moved back to the Desktop and land as a tidy block at the folder's spot; shortcut targets are never touched.
    // Anything the Recycle Bin did not take stays and goes back to the desktop too (nothing is ever lost).
    public static void DeleteFolderItems(FolderCfg f)
    {
        if (f == null || GamesHost.IsGames(f) || f.locked) return;   // a locked folder's items are never recycled or moved this way
        var apps = f.apps.ToList();
        var rec = apps.Where(a => ActOf(a) == FolderDelete.Act.Recycle && File.Exists(a.path)).Select(a => a.path).ToList();
        if (rec.Count > 0) { try { var err = ShellOps.RecycleMany(rec); if (!string.IsNullOrEmpty(err)) Crash.Note("[delete folder] recycle: " + err); } catch (Exception ex) { Crash.Log("delete folder recycle", ex); } }
        var paths = new List<string>();
        foreach (var ap in apps)
        {
            try
            {
                var k = ActOf(ap);
                if (k == FolderDelete.Act.Leave) continue;
                if (k == FolderDelete.Act.Recycle && !File.Exists(ap.path)) continue;   // in the Recycle Bin now
                var p = Items.Detach(ap); if (!string.IsNullOrEmpty(p)) paths.Add(p);
            }
            catch { }
        }
        try { var dh = DeskHost.Instance; if (dh != null && paths.Count > 0) dh.PlaceRestored(f, paths); } catch { }
        Crash.Note("[delete folder] \"" + f.name + "\": " + rec.Count + " shortcuts to the Recycle Bin, " + paths.Count + " real items back to the desktop (tidy, at the folder's spot)");
    }
    public void WidgetMenu(Widget w)
    {
        var f = w.Cfg; var list = new List<MItem>();
        list.Add(new MItem(L.T("פתח"), "\uE8A7", () => Open(f.id)));
        if (GamesHost.IsGames(f))
        {
            list.Add(new MItem(L.T("סרוק משחקים מחדש"), "\uE72C", () => GamesHost.Rescan()));
            list.AddRange(GamesHost.SortItems());
            list.Add(MItem.Separator());
            list.Add(new MItem(L.T("כבה את תיקיית המשחקים"), "\uE7E8", () => GamesHost.TurnOff(null)) { Danger = true });
            MenuWindow.Open(list, null); return;
        }
        if (f.locked)
        {
            LockedUi.AddSettingsItems(list, f, null, null, removed => { if (removed) Reload(); });
            list.Add(Ipc.CreatorItem(null));
            list.Add(MItem.Separator());
            list.Add(new MItem(L.T("מחק תיקייה"), "\uE74D", () => DeleteFolder(w)) { Danger = true });
            MenuWindow.Open(list, null); return;
        }
        list.Add(new MItem(L.T("שנה שם לתיקייה"), "\uE8AC", () => Open(f.id, true)));
        list.Add(FolderCover.Menu(f, () => { try { var fresh = Store.Load(f.id); if (fresh != null) { w.Refresh(fresh); FolderChanged(fresh); } } catch { } }));
        list.Add(new MItem(L.T("הוסף אפליקציה"), "\uE710", () => AddApps(w)));
        if (f.apps.Count > 1)
        {   // v0.9.5: smart sort
            list.Add(new MItem(L.T("מיין לפי א'-ב'"), "\uE8CB", () => SortFolder(w, false)));
            list.Add(new MItem(L.T("מיין לפי שימוש"), "\uE81C", () => SortFolder(w, true)));
        }
        if (!string.IsNullOrEmpty(f.dir) && Directory.Exists(f.dir))
            list.Add(new MItem(L.T("פתח בסייר הקבצים"), "\uE838", () => { try { Process.Start("explorer.exe", "\"" + f.dir + "\""); } catch { } }));
        list.Add(Ipc.CreatorItem(null));
        list.Add(MItem.Separator());
        if (!string.IsNullOrEmpty(f.dir) && Directory.Exists(f.dir))
            list.Add(new MItem(L.T("נעל את התיקייה"), LockedVault.LockGlyph, () => { bool lk = false; try { lk = LockedUi.LockExisting(null, f); } catch (Exception ex) { Crash.Log("lock existing", ex); } if (lk) Reload(); }));   // v0.11.2
        list.Add(new MItem(L.T("מחק תיקייה"), "\uE74D", () => DeleteFolder(w)) { Danger = true });
        MenuWindow.Open(list, null);
    }
    public void SortFolder(Widget w, bool byUse)
    {
        var f = w.Cfg;
        if (byUse) FolderSort.ByMostUsed(f); else FolderSort.ByName(f);
        try { Store.Regenerate(f); } catch (Exception ex) { Crash.Log("SortFolder", ex); }
        w.Refresh(f);
        FolderWindow p; if (popups.TryGetValue(f.id, out p)) p.Cfg = f;
    }
    void AddApps(Widget w)
    {
        var f = w.Cfg; var added = Items.PickAndAdd(f, null);
        if (added.Count == 0) return;
        try { Store.Regenerate(f); } catch { }
        w.Refresh(f); w.Flash();
        FolderWindow p; if (popups.TryGetValue(f.id, out p)) p.Cfg = f;
    }
    void DeleteFolder(Widget w)
    {
        var f = w.Cfg;
        if (!LockedUi.CanDelete(null, f)) return;
        int r = Dlg.Show(null, L.T("מחיקת תיקייה"), FolderWindow.DeleteText(f), new[] { L.T("מחק"), L.T("ביטול") }, -1, 0);
        if (r != 0) return;
        DeleteFolderQuiet(f); Reload();
    }
    public void Open(string id, bool rename = false)
    {
        if (id == GamesHost.Id) GamesHost.OnFolderOpened();   // a quick rescan when the list is older than 20 s
        Widget lw;
        if (widgets.TryGetValue(id, out lw) && lw.Cfg != null && lw.Cfg.locked && !LockedVault.IsUnlocked(id) && !LockedUi.Unlock(null, lw.Cfg)) return;   // v0.11
        var p = EnsurePopup(id);
        if (p == null) return;
        if (p.Cfg != null && p.Cfg.locked) { var fresh = Store.Load(id); if (fresh != null) p.Cfg = fresh; LockedVault.Touch(id); }
        p.RenameOnShow = rename;
        if (trimT != null) trimT.Stop();
        var sw = Stopwatch.StartNew();
        p.Present();
        if (Perf.On) App.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => { try { File.AppendAllText(System.IO.Path.Combine(Store.Dir, "hostperf.log"), "open->idle " + sw.ElapsedMilliseconds + "ms" + Environment.NewLine); } catch { } }));
    }
    // an item dragged out of an open folder and released over another app folder's widget (the popup backdrop got the drop):
    // hit-test the other widgets at the mouse (same coordinate space for cursor and window rects) and move the item into that folder
    public bool DropOnFolderUnderMouse(string srcId, AppCfg it)
    {
        if (it == null) return false;
        Native.POINT cp; Native.GetCursorPos(out cp);
        var boxes = new List<DropPlace.Box>();
        foreach (var w in widgets.Values) { if (!w.IsVisible) continue; DropPlace.Box b; if (DropPlace.HwndBox(w.Hwnd, w.Cfg.id, out b)) boxes.Add(b); }
        string hit = DropPlace.HitFolder(cp.x, cp.y, boxes, srcId);
        Widget tw; if (hit == null || hit == GamesHost.Id || !widgets.TryGetValue(hit, out tw)) return false;
        var f = Store.Load(hit) ?? tw.Cfg;
        if (it != null && !string.IsNullOrEmpty(it.path) && Directory.Exists(it.path) && RealFolders.IsAppDir(it.path))
        {
            if (!Nest.MovePathInto(it.path, f)) return false;
        }
        else Items.MoveBetween(f, it);
        App.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            try { Store.Regenerate(f); } catch { }
            tw.Refresh(f); tw.Flash();
            FolderWindow p; if (popups.TryGetValue(f.id, out p)) p.Cfg = f;
        }));
        return true;
    }
    public void DropOn(Widget w, DragEventArgs e)
    {
        e.Effects = DropOnData(w, e.Data);
    }
    public DragDropEffects DropOnData(Widget w, IDataObject data)
    {
        if (w == null || data == null) return DragDropEffects.None;
        var f = w.Cfg; int added = 0;
        if (GamesHost.IsGames(f)) return DragDropEffects.None;
        if (f.locked)
        {   // v0.11.1: files dropped on a locked folder's icon are encrypted (password / Windows Hello first when it is locked), in the background
            if (Items.HasItem(data)) Items.Mark("keep");
            var lp = Items.Paths(data);
            Crash.Note("[locked] drop on icon: " + lp.Length + " path(s), unlocked=" + LockedVault.IsUnlocked(f.id));
            if (lp.Length == 0) return DragDropEffects.None;
            string lid = f.id;
            App.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => LockedDesk.EncryptInto(null, lid, lp, L.T("גררת קבצים לתיקייה נעולה. הקלד את הסיסמה כדי להצפין אותם."), null)));
            return DragDropEffects.Copy;
        }
        var grp = DeskSel.GroupOf(data);
        if (grp.Count > 1 && data.GetDataPresent("DeskPodsDeskItem"))
        {   // a desktop multi-selection dropped on an app folder: regular items move in, and app folders nest when that cannot cycle
            int n = Desk.DropGroupOnFolder(f, (string)data.GetData("DeskPodsDeskItem"), grp);
            if (n > 0) App.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { try { Store.Regenerate(f); } catch { } w.Refresh(f); w.Flash(); FolderWindow p; if (popups.TryGetValue(f.id, out p)) p.Cfg = f; }));
            return n > 0 ? DragDropEffects.Move : DragDropEffects.None;
        }
        if (Items.HasItem(data))
        {
            string sid; var it = Items.ParseItem(data, out sid);
            if (it == null || sid == f.id) { Items.Mark("keep"); return DragDropEffects.None; }
            if (Items.Adopt(f, it)) added = 1;
            Items.Mark("move");
        }
        else added = Items.AddPaths(f, Items.Paths(data)).Count;
        if (added == 0) return DragDropEffects.None;
        App.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            try { Store.Regenerate(f); } catch { }
            w.Refresh(f); w.Flash();
            FolderWindow p; if (popups.TryGetValue(f.id, out p)) p.Cfg = f;
        }));
        return Items.HasItem(data) ? DragDropEffects.Move : DragDropEffects.Copy;
    }

    void OnForeground(IntPtr hk, uint ev, IntPtr hwnd, int idObj, int idChild, uint thread, uint time)
    {
        try { if (Modules.IsLoaded(Modules.GameMode)) GameMode.OnForeground(hwnd); } catch { }
        try { IdlePower.Probe(); } catch { }
        bool full = false;
        try
        {
            if (hwnd != IntPtr.Zero)
            {
                uint pid; Native.GetWindowThreadProcessId(hwnd, out pid);
                var cls = new StringBuilder(64); Native.GetClassName(hwnd, cls, 64); string c = cls.ToString();
                if (pid != (uint)Process.GetCurrentProcess().Id && c != "Progman" && c != "WorkerW" && c != "Shell_TrayWnd")
                {
                    Native.RECT r; Native.GetWindowRect(hwnd, out r);
                    var mi = new Native.MONITORINFO(); mi.cb = Marshal.SizeOf(typeof(Native.MONITORINFO));
                    if (Native.GetMonitorInfo(Native.MonitorFromWindow(hwnd, 2), ref mi))
                        full = r.l <= mi.mon.l && r.t <= mi.mon.t && r.r >= mi.mon.r && r.b >= mi.mon.b;
                }
            }
        }
        catch { }
        try
        {
            var cls2 = new StringBuilder(64); Native.GetClassName(hwnd, cls2, 64); string c2 = cls2.ToString();
            if (c2 == "Progman" || c2 == "WorkerW")
            {
                Desk.EnsureHook();
                Action pl = () => Desk.PlaceAll();
                pl();
                var dtm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) }; dtm.Tick += (s2, e2) => { dtm.Stop(); pl(); }; dtm.Start();
            }
        }
        catch { }
        try { if (hwnd != IntPtr.Zero && Desk.IsOurs(hwnd)) Desk.PlaceAll(); } catch { }
        lastFull = full;
        ApplyFullscreen();
    }
    bool lastFull;
    // v0.10: icons and folders stay on the desktop while a game / full-screen window is in front (Game Mode makes them light instead);
    // hiding them is only an option (Settings > Games)
    void ApplyFullscreen()
    {
        bool hide = lastFull && Settings.gameHideIcons;
        if (hide == fsHidden) return;
        fsHidden = hide;
        foreach (var w in widgets.Values) w.Visibility = hide ? Visibility.Hidden : Visibility.Visible;
        Desk.SetVisible(!hide);
    }
    public void FullscreenSettingChanged() { try { ApplyFullscreen(); } catch { } }
}
// ---------------------------------------------------------------- picker
class PickItem : INotifyPropertyChanged
{
    public string Name { get; set; }
    public string Path { get; set; }
    BitmapSource icon; bool loaded;
    public BitmapSource Icon { get { if (!loaded) { loaded = true; icon = IconCache.Get(Path, 96); } return icon; } }
    bool picked;
    public bool IsPicked { get { return picked; } set { picked = value; if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs("IsPicked")); } }
    public event PropertyChangedEventHandler PropertyChanged;
}

static class UI
{
    public const string RES = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
 <Style TargetType='TextBox'>
  <Setter Property='Foreground' Value='White'/><Setter Property='CaretBrush' Value='White'/><Setter Property='SelectionBrush' Value='#770A84FF'/>
  <Setter Property='Background' Value='#26FFFFFF'/><Setter Property='BorderBrush' Value='#22FFFFFF'/><Setter Property='BorderThickness' Value='1'/>
  <Setter Property='FontFamily' Value='Segoe UI'/><Setter Property='FontSize' Value='15'/><Setter Property='Padding' Value='12,9'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
   <Border Background='{TemplateBinding Background}' CornerRadius='12' Padding='{TemplateBinding Padding}' BorderThickness='{TemplateBinding BorderThickness}' BorderBrush='{TemplateBinding BorderBrush}'>
    <ScrollViewer x:Name='PART_ContentHost' VerticalScrollBarVisibility='Disabled' HorizontalScrollBarVisibility='Disabled'/></Border>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style x:Key='Btn' TargetType='Button'>
  <Setter Property='Foreground' Value='White'/><Setter Property='Background' Value='#2EFFFFFF'/><Setter Property='FontFamily' Value='Segoe UI'/>
  <Setter Property='FontSize' Value='14'/><Setter Property='Padding' Value='16,9'/><Setter Property='Cursor' Value='Hand'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
   <Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='12' Padding='{TemplateBinding Padding}'>
    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
   <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.82'/></Trigger>
    <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.62'/></Trigger>
    <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.35'/></Trigger>
   </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType='ScrollBar'>
  <Setter Property='Width' Value='9'/><Setter Property='Background' Value='Transparent'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
   <Grid Background='Transparent'><Track x:Name='PART_Track' IsDirectionReversed='True'>
    <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton>
    <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton>
    <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#55FFFFFF' CornerRadius='4' Margin='1,0'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
   </Track></Grid></ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType='ListBoxItem'>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ListBoxItem'>
   <Border x:Name='bd' CornerRadius='12' Background='Transparent' Margin='0,1'><ContentPresenter/></Border>
   <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='Background' Value='#1CFFFFFF'/></Trigger></ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
</ResourceDictionary>";

    public const string PICK_TEMPLATE = @"
<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
 <Grid Height='54' Background='Transparent'>
  <Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
  <Image Source='{Binding Icon}' Width='38' Height='38' Margin='12,0' RenderOptions.BitmapScalingMode='HighQuality'/>
  <TextBlock Grid.Column='1' Text='{Binding Name}' Foreground='White' FontFamily='Segoe UI' FontSize='14.5' VerticalAlignment='Center' TextTrimming='CharacterEllipsis'/>
  <Border x:Name='chk' Grid.Column='2' Width='24' Height='24' CornerRadius='12' Margin='14,0' BorderBrush='#88FFFFFF' BorderThickness='1.5'>
   <TextBlock x:Name='tick' Text='&#xE73E;' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' Foreground='White' FontSize='12' HorizontalAlignment='Center' VerticalAlignment='Center' Visibility='Collapsed'/>
  </Border>
 </Grid>
 <DataTemplate.Triggers><DataTrigger Binding='{Binding IsPicked}' Value='True'>
  <Setter TargetName='chk' Property='Background' Value='#FF0A84FF'/><Setter TargetName='chk' Property='BorderBrush' Value='#FF0A84FF'/>
  <Setter TargetName='tick' Property='Visibility' Value='Visible'/></DataTrigger></DataTemplate.Triggers>
</DataTemplate>";

    public static ResourceDictionary Dict() { return (ResourceDictionary)XamlReader.Parse(RES); }
    public static void DarkTitle(Window w)
    {
        w.SourceInitialized += (s, e) =>
        {
            try
            {
                var h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
                int one = 1; Native.DwmSetWindowAttribute(h, 20, ref one, 4);
                int cap = 0x001B1616; Native.DwmSetWindowAttribute(h, 35, ref cap, 4);
                int txt = 0x00FFFFFF; Native.DwmSetWindowAttribute(h, 36, ref txt, 4);
                int bor = 0x001B1616; Native.DwmSetWindowAttribute(h, 34, ref bor, 4);
            }
            catch { }
        };
    }
    public static TextBlock Lbl(string t, double size, bool bold, double alpha)
    {
        return new TextBlock
        {
            Text = t, FontSize = size, FontFamily = Glass.Face("Segoe UI"), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = new SolidColorBrush(Color.FromArgb((byte)(alpha * 255), 255, 255, 255)), TextWrapping = TextWrapping.Wrap
        };
    }
    public static Button Btn(ResourceDictionary d, string text, Color bg, Color fg)
    {
        var b = new Button { Content = text, Style = (Style)d["Btn"], Background = new SolidColorBrush(bg), Foreground = new SolidColorBrush(fg) };
        return b;
    }
}

class PickerWindow : Window
{
    public List<PickItem> Result = new List<PickItem>();
    readonly List<PickItem> items = new List<PickItem>();
    readonly Button addBtn;
    readonly string addText;

    public PickerWindow(Window owner, Settings st, string title, string search, string add, string cancel)
    {
        Owner = owner; Title = title; Width = 560; Height = 700; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        FlowDirection = L.Flow; FontFamily = Glass.Face("Segoe UI");
        Background = new LinearGradientBrush(Color.FromRgb(0x1E, 0x1E, 0x26), Color.FromRgb(0x14, 0x14, 0x19), 90);
        var rd = UI.Dict(); Resources.MergedDictionaries.Add(rd);
        UI.DarkTitle(this);
        var accent = Gfx.Parse(st.accent);
        addText = add;

        var seen = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        foreach (var dir in new[] {
            Environment.ExpandEnvironmentVariables(@"%ProgramData%\Microsoft\Windows\Start Menu\Programs"),
            Environment.ExpandEnvironmentVariables(@"%AppData%\Microsoft\Windows\Start Menu\Programs") })
        {
            if (!Directory.Exists(dir)) continue;
            string[] files; try { files = Directory.GetFiles(dir, "*.lnk", SearchOption.AllDirectories); } catch { continue; }
            foreach (var f in files)
            {
                var nm = System.IO.Path.GetFileNameWithoutExtension(f);
                var low = nm.ToLowerInvariant();
                if (low.Contains("uninstall") || low.StartsWith("readme") || low.Contains("release notes") || low.Contains("documentation") || low.EndsWith(" help") || low.Contains("website")) continue;
                if (!seen.Add(nm)) continue;
                items.Add(new PickItem { Name = nm, Path = f });
            }
        }
        items.Sort((x, y) => string.Compare(x.Name, y.Name, StringComparison.CurrentCultureIgnoreCase));

        var g = new Grid { Margin = new Thickness(22, 20, 22, 20) };
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var tb = new TextBox { Margin = new Thickness(0, 0, 0, 14), Tag = search };
        tb.FontSize = 15;
        var ph = UI.Lbl(search, 15, false, 0.4); ph.IsHitTestVisible = false; ph.Margin = new Thickness(14, 0, 14, 0); ph.VerticalAlignment = VerticalAlignment.Center;
        var tbHost = new Grid { Margin = new Thickness(0, 0, 0, 14) }; tb.Margin = new Thickness(0);
        tbHost.Children.Add(tb); tbHost.Children.Add(ph);
        g.Children.Add(tbHost);

        var lb = new ListBox { ItemsSource = items, Background = Brushes.Transparent, BorderThickness = new Thickness(0), ItemTemplate = (DataTemplate)XamlReader.Parse(UI.PICK_TEMPLATE) };
        ScrollViewer.SetHorizontalScrollBarVisibility(lb, ScrollBarVisibility.Disabled);
        Grid.SetRow(lb, 1); g.Children.Add(lb);
        var view = CollectionViewSource.GetDefaultView(items);
        tb.TextChanged += (s, e) =>
        {
            ph.Visibility = tb.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
            var q = tb.Text.Trim();
            view.Filter = o => q.Length == 0 || ((PickItem)o).Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0;
        };
        lb.PreviewMouseLeftButtonDown += (s, e) =>
        {
            DependencyObject d = e.OriginalSource as DependencyObject;
            while (d != null && !(d is ListBoxItem)) d = VisualTreeHelper.GetParent(d);
            var li = d as ListBoxItem;
            if (li != null) { var pi = li.DataContext as PickItem; if (pi != null) { pi.IsPicked = !pi.IsPicked; UpdateAdd(); } }
            e.Handled = true;
        };

        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        addBtn = UI.Btn(rd, add, accent, Colors.White); addBtn.Margin = new Thickness(0, 0, 10, 0); addBtn.Padding = new Thickness(26, 10, 26, 10);
        addBtn.Click += (s, e) => { Result = items.Where(i => i.IsPicked).ToList(); DialogResult = true; };
        var cb = UI.Btn(rd, cancel, Color.FromArgb(0x2E, 255, 255, 255), Colors.White); cb.Padding = new Thickness(22, 10, 22, 10);
        cb.Click += (s, e) => { DialogResult = false; };
        bar.Children.Add(addBtn); bar.Children.Add(cb);
        Grid.SetRow(bar, 2); g.Children.Add(bar);
        Content = g;
        UpdateAdd();
        PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) DialogResult = false; };
        Loaded += (s, e) => tb.Focus();
    }
    void UpdateAdd()
    {
        int n = items.Count(i => i.IsPicked);
        addBtn.Content = addText + (n > 0 ? " (" + n + ")" : "");
        addBtn.IsEnabled = n > 0;
    }
}

// ---------------------------------------------------------------- manager
partial class ManagerWindow : Window
{
    readonly List<FolderCfg> folders = Nest.DesktopFolders();
    readonly HashSet<string> newIds = new HashSet<string>();
    FolderCfg cur; bool dirty, showSettings;
    public bool HideOnClose;
    Settings st = Store.LoadSettings();
    readonly ResourceDictionary rd = UI.Dict();
    readonly StackPanel sideList = new StackPanel();
    readonly Border mainHost = new Border();
    string pageStamp = "";
    int bringHold;
    TextBox nameBox; TextBlock statusTxt; StackPanel appsPanel; System.Windows.Controls.Image previewImg; TextBlock appsCount;
    Button settingsBtn, newBtn; TextBlock sideHd;
    string sysNote = "";

    Color Accent { get { return Gfx.Parse(st.accent); } }
    static Color W(byte a) { return Color.FromArgb(a, 255, 255, 255); }

    public ManagerWindow(bool openSettings = false)
    {
        Title = L.T("DeskPods"); try { var ic = AppIcon.Wpf(); if (ic != null) Icon = ic; } catch { } Width = 1060; Height = 700; MinWidth = 980; MinHeight = 620;   // v0.9.5: never squeeze the 3-column Settings layout into unreadable text
        WindowStartupLocation = WindowStartupLocation.Manual;
        { var wa = SystemParameters.WorkArea; Left = wa.Left + Math.Max(0, (wa.Width - Width) / 2); Top = wa.Top + Math.Max(0, (wa.Height - Height) / 2); } FlowDirection = L.Flow;
        FontFamily = Glass.Face("Segoe UI"); UseLayoutRounding = true;
        Background = new LinearGradientBrush(Color.FromRgb(0x1F, 0x1F, 0x28), Color.FromRgb(0x14, 0x14, 0x19), 90);
        Resources.MergedDictionaries.Add(rd);
        UI.DarkTitle(this);
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

        var root = new Grid();
        appSideCol = new ColumnDefinition { Width = new GridLength(290) };
        root.ColumnDefinitions.Add(appSideCol);
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        appSide = new Border { Tag = "app-nav", Background = new SolidColorBrush(Color.FromArgb(0x55, 0, 0, 0)), BorderBrush = new SolidColorBrush(W(0x14)), BorderThickness = new Thickness(0, 0, 1, 0) };
        var side = appSide;
        var sg = new Grid { Margin = new Thickness(18, 22, 18, 18) };
        sg.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        sg.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        sg.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var hd = UI.Lbl(L.T("התיקיות שלי"), 22, true, 1); hd.Margin = new Thickness(6, 0, 0, 16); sg.Children.Add(FoldersHeader(hd)); sideHd = hd;
        var ssv = new ScrollViewer { Tag = "side-scroll", Focusable = false, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = sideList };
        QuietScroll(ssv);
        Grid.SetRow(ssv, 1); sg.Children.Add(ssv);
        var bot = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        newBtn = UI.Btn(rd, L.T("＋  תיקייה חדשה"), Accent, Colors.White); newBtn.Margin = new Thickness(0, 0, 0, 8); newBtn.Click += (s, e) => NewFolder();
        settingsBtn = UI.Btn(rd, L.T("הגדרות"), W(0x24), Colors.White); settingsBtn.Click += (s, e) => OpenSettings();
        lockBtn = UI.Btn(rd, L.T("＋  תיקייה נעולה חדשה"), W(0x24), Colors.White); lockBtn.Margin = new Thickness(0, 0, 0, 8); lockBtn.Click += (s, e) => NewLockedFolder();
        bot.Children.Add(newBtn); bot.Children.Add(lockBtn); bot.Children.Add(settingsBtn);
        Grid.SetRow(bot, 2); sg.Children.Add(bot);
        side.Child = sg; root.Children.Add(side);
        mainHost.Background = Brushes.Transparent; MakeDrop(mainHost, () => showSettings ? null : cur, on => { });
        // v0.9.5: the "update succeeded" notice is an in-app banner pinned above the main area (Folders and Settings alike)
        var mainCol = new Grid();
        mainCol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        mainCol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        mainCol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        mainCol.Children.Add(updateBannerHost);
        Grid.SetRow(starHost, 1); mainCol.Children.Add(starHost);
        Grid.SetRow(mainHost, 2); mainCol.Children.Add(mainHost);
        Grid.SetColumn(mainCol, 1); root.Children.Add(mainCol);
        AttachSearchOverlay(root);
        Content = root;
        PreviewKeyDown += SearchPreviewKey;

        Closing += (s, e) => { if (!ConfirmLeave()) { e.Cancel = true; return; } if (HideOnClose) { e.Cancel = true; Hide(); } };
        if (folders.Count > 0) cur = folders[0];
        if (openSettings) { CaptureBack(); showSettings = true; cur = null; widgetPage = null; }
        BuildSide(); BuildMain(); RefreshUpdateBanner(); RefreshStarPrompt();
        IsVisibleChanged += (s, e) => { if (IsVisible) { RefreshUpdateBanner(); RefreshStarPrompt(); } };
        Action onLang = () => Dispatcher.BeginInvoke(new Action(ApplyLang));
        L.Changed += onLang;
        Action onGm = () => { try { Dispatcher.BeginInvoke(new Action(RefreshStarPrompt)); } catch { } };
        Action<Settings> onUse = OnStarUsage;
        StarPrompt.GameModeChanged += onGm; StarPrompt.UsageSaved += onUse;
        Closed += (s, e) => { L.Changed -= onLang; StarPrompt.GameModeChanged -= onGm; StarPrompt.UsageSaved -= onUse; };
    }
    // ---- v0.9.5: in-app "update succeeded" banner (replaces the floating corner popup)
    readonly Border updateBannerHost = new Border { Visibility = Visibility.Collapsed };
    readonly Border starHost = new Border { Visibility = Visibility.Collapsed };
    public Border StarPromptHost { get { return starHost; } }
    public StarPromptBanner StarBanner { get { return starHost.Child as StarPromptBanner; } }
    public int UsageForTest { get { return st.usageSec; } }
    public int DueForTest { get { return st.starDueSec; } }
    public bool StarDoneForTest { get { return st.starDone; } }
    public void SetStarStateForTest(int usageSec, int dueSec, bool done, bool firstRun)
    {
        st.usageSec = usageSec; st.starDueSec = dueSec; st.starDone = done; st.firstRunDone = firstRun;
        try
        {
            // the next button save merges these three fields from disk and will not clear a dismiss, so the test state has to be the file too
            var disk = Store.LoadSettings();
            disk.usageSec = usageSec; disk.starDueSec = dueSec; disk.starDone = done; disk.firstRunDone = firstRun;
            Store.SaveSettings(disk);
        }
        catch { }
        RefreshStarPrompt();
    }
    public void RefreshStarPrompt()
    {
        bool show = false;
        try { show = StarPrompt.ShouldShow(st, GameMode.Lite); } catch { }
        if (!show) { starHost.Child = null; starHost.Visibility = Visibility.Collapsed; return; }
        bool store = false; try { store = Pkg.IsPackaged; } catch { }
        var b = starHost.Child as StarPromptBanner;
        if (b == null || b.Lang != L.Code || b.Accent != Accent || b.StoreBuild != store)
        {
            b = new StarPromptBanner(Accent, store, () => st, () => { try { SaveSt(); } catch { } RefreshStarPrompt(); });
            starHost.Child = b; b.Opacity = 0;
            b.BeginAnimation(OpacityProperty, Motion.P(new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))));
        }
        starHost.Visibility = Visibility.Visible;
    }
    void OnStarUsage(Settings s)
    {
        if (s == null) return;
        try
        {
            if (!object.ReferenceEquals(s, st))
            {
                if (s.usageSec > st.usageSec) st.usageSec = s.usageSec;
                if (s.starDone) st.starDone = true;
                if (s.starDueSec > st.starDueSec) st.starDueSec = s.starDueSec;
            }
            if (IsLoaded) RefreshStarPrompt();
        }
        catch { }
    }
    public Border UpdateBannerHost { get { return updateBannerHost; } }
    public InAppUpdateBanner UpdateBanner { get { return updateBannerHost.Child as InAppUpdateBanner; } }
    public void RefreshUpdateBanner()
    {
        string v = "";
        try { var fresh = Store.LoadSettings(); v = fresh.pendingUpdateNotice ?? ""; st.pendingUpdateNotice = v; } catch { }
        if (v.Length == 0) { updateBannerHost.Child = null; updateBannerHost.Visibility = Visibility.Collapsed; return; }
        var b = UpdateBanner;
        if (b == null || b.Version != v || b.Accent != Accent || b.Lang != L.Code)
        {
            b = new InAppUpdateBanner(v, Accent);
            b.InfoBtn.Click += (s, e) => { try { var wn = new WhatsNewWindow(b.Version); try { if (IsVisible) { wn.Owner = this; wn.WindowStartupLocation = WindowStartupLocation.CenterOwner; } } catch { } wn.Present(); } catch (Exception ex) { Crash.Log("WhatsNew(in-app)", ex); } };
            b.WelcomeBtn.Click += (s, e) => { try { OpenWelcome(); } catch (Exception ex) { Crash.Log("Welcome(in-app)", ex); } };
            b.CloseBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; DismissUpdateBanner(); };
            b.CloseBtn.MouseLeftButtonUp += (s, e) => { e.Handled = true; };
            updateBannerHost.Child = b;
            b.Opacity = 0; b.BeginAnimation(OpacityProperty, Motion.P(new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260))));
        }
        updateBannerHost.Visibility = Visibility.Visible;
    }
    public void DismissUpdateBanner()
    {
        Store.ClearPendingNotice();
        st.pendingUpdateNotice = "";
        var b = UpdateBanner;
        if (b == null) { updateBannerHost.Visibility = Visibility.Collapsed; return; }
        var f = Motion.P(new System.Windows.Media.Animation.DoubleAnimation(0, TimeSpan.FromMilliseconds(200)));
        f.Completed += (s, e) => { if (string.IsNullOrEmpty(Store.LoadSettings().pendingUpdateNotice)) { updateBannerHost.Child = null; updateBannerHost.Visibility = Visibility.Collapsed; } };
        b.BeginAnimation(OpacityProperty, f);
    }

    // ---- v0.9.5: "Open welcome screen" at the bottom of Settings. What is saved in the welcome screen shows up here right away.
    public Button welcomeBtn;
    public Settings CurrentSettings { get { return st; } }
    public WelcomeWindow OpenWelcome()
    {
        return WelcomeWindow.OpenFrom(this, () => RefreshFromStore(true), () => RefreshFromStore(false));
    }
    // re-read settings.json (written by the welcome screen) and rebuild: st = Store.LoadSettings(); L.Apply(st.language); BuildSide(); BuildMain();
    // applyLang is false while the welcome screen is still open (it previews a language that is not saved yet; that language must stay)
    public void RefreshFromStore(bool applyLang)
    {
        try { st = Store.LoadSettings(); } catch { return; }
        if (applyLang) { L.Apply(st.language); FlowDirection = L.Flow; Title = L.T("DeskPods"); if (sideHd != null) sideHd.Text = L.T("התיקיות שלי"); if (lockBtn != null) lockBtn.Content = L.T("＋  תיקייה נעולה חדשה"); if (newBtn != null) newBtn.Content = L.T("＋  תיקייה חדשה"); if (settingsBtn != null) settingsBtn.Content = L.T("הגדרות"); }
        if (newBtn != null) newBtn.Background = new SolidColorBrush(Accent);
        BuildSide(); BuildMain(); RefreshUpdateBanner(); RefreshStarPrompt();
    }
    // language switched: new texts + reading direction, rebuilt in place (keeps the open page)
    public void ApplyLang()
    {
        Title = L.T("DeskPods"); FlowDirection = L.Flow;
        settingsHits = null;
        settingsTabTitles.Clear();
        if (sideHd != null) sideHd.Text = L.T("התיקיות שלי");
        if (newBtn != null) newBtn.Content = L.T("＋  תיקייה חדשה");
        if (settingsBtn != null) settingsBtn.Content = L.T("הגדרות");
        if (lockBtn != null) lockBtn.Content = L.T("＋  תיקייה נעולה חדשה");   // v0.13.2 was left in the first language
        BuildSide(); BuildMain(); RefreshUpdateBanner(); RefreshStarPrompt();
        SyncSearchChrome();
    }
    Button lockBtn;
    public void OpenSettingsForAudit() { OpenSettings(); }
    // ---- updates: version, opt-in automatic updates, manual check + install (all network work on a background thread)
    // Microsoft Store (MSIX) builds hide the GitHub controls and only show the version plus a Store note.
    TextBlock updStatus; Button updCheck, updInstall; bool updBusy;
    FrameworkElement UpdatesCard()
    {
        if (Pkg.IsPackaged) return StoreUpdatesCard();
        var auto = SRow(L.T("עדכונים אוטומטיים (GitHub Releases)"), L.T("בודק פעם ב-12 שעות אם יצאה גרסה חדשה ומציע להתקין אותה. בלי טלמטריה; כשכבוי, DeskPods לא מתחבר לאינטרנט בכלל."),
            Toggle(st.autoUpdate, v => { st.autoUpdate = v; SaveSt(); if (v && !Pkg.IsPackaged) { try { Updater.StartAuto(Dispatcher); } catch { } } }), false);
        updCheck = UI.Btn(rd, L.T("בדוק עדכונים"), Color.FromArgb(0x2E, 255, 255, 255), Colors.White); updCheck.Padding = new Thickness(18, 8, 18, 8); updCheck.Tag = "update:check";
        updInstall = UI.Btn(rd, L.T("התקן עדכון"), Accent, Colors.White); updInstall.Padding = new Thickness(18, 8, 18, 8); updInstall.Margin = new Thickness(8, 0, 0, 0); updInstall.Tag = "update:install";
        updCheck.Click += (s, e) => CheckUpdates();
        updInstall.Click += (s, e) => { if (Updater.Found != null) PromptInstall(Updater.Found); };
        var btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        btns.Children.Add(updCheck); btns.Children.Add(updInstall);
        string desc = string.Format(L.T("גרסה נוכחית: {0}"), "v" + Updater.Current) + "\n" + L.T("בדיקת עדכונים ידנית מ-GitHub Releases בלבד. DeskPods לא מתחבר לאינטרנט אלא אם לוחצים כאן או מפעילים עדכונים אוטומטיים.");
        if (!string.IsNullOrEmpty(st.lastUpdateCheckUtc))
        {
            DateTime lu; if (DateTime.TryParse(st.lastUpdateCheckUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out lu))
                desc += "\n" + string.Format(L.T("בדיקה אחרונה: {0}"), lu.ToLocalTime().ToString("g"));
        }
        var check = SRow(L.T("בדוק עדכונים"), desc, btns, false);
        var pick = Pkg.IsPackaged ? (FrameworkElement)new Border() : VersionPickerRow();   // v0.14.0 choose any published version (not in the Microsoft Store build: the Store updates it)
        updStatus = UI.Lbl(Updater.Status ?? "", 13, true, 0.9); updStatus.Margin = new Thickness(0, 0, 0, 14); updStatus.Tag = "update:status";
        PaintUpdate();
        return Card(auto, check, pick, updStatus);
    }
    // Microsoft Store build: version stays, GitHub auto-update / check / version picker stay hidden.
    FrameworkElement StoreUpdatesCard()
    {
        var block = new StackPanel { Margin = new Thickness(0, 14, 0, 14), Tag = "update:store" };
        block.Children.Add(UI.Lbl(string.Format(L.T("גרסה נוכחית: {0}"), "v" + Updater.Current), 15.5, true, 1));
        var note = UI.Lbl(L.T("העדכונים מנוהלים אוטומטית על ידי Microsoft Store."), 12.5, false, 0.72);
        note.TextWrapping = TextWrapping.Wrap; note.Margin = new Thickness(0, 6, 0, 0); note.Tag = "update:store-note";
        block.Children.Add(note);
        return Card(block);
    }
    void PaintUpdate()
    {
        if (updStatus != null) { updStatus.Text = Updater.Status ?? ""; updStatus.Visibility = string.IsNullOrEmpty(updStatus.Text) ? Visibility.Collapsed : Visibility.Visible; }
        if (updInstall != null) { updInstall.Visibility = Updater.Found != null ? Visibility.Visible : Visibility.Collapsed; updInstall.IsEnabled = !updBusy; }
        if (updCheck != null) updCheck.IsEnabled = !updBusy;
    }
    void SetUpd(string status) { Updater.Status = status; PaintUpdate(); }
    public void UpdateFound(UpdateInfo u)
    {
        if (Pkg.IsPackaged || u == null) return;
        Updater.Found = u; SetUpd(string.Format(L.T("יש עדכון: {0}"), "v" + u.Version));
    }
    void CheckUpdates()
    {
        if (Pkg.IsPackaged || updBusy) return;
        updBusy = true; SetUpd(L.T("בודק עדכונים…"));
        ThreadPool.QueueUserWorkItem(_ =>
        {
            UpdateInfo u = null; string err = null;
            try { u = Updater.Check(); } catch (Exception ex) { err = Updater.FriendlyError(ex); }
            Dispatcher.BeginInvoke(new Action(() =>
            {
                updBusy = false;
                try { var fresh = Store.LoadSettings(); st.lastUpdateCheckUtc = fresh.lastUpdateCheckUtc; } catch { }
                if (err != null) SetUpd(string.Format(L.T("בדיקת העדכונים נכשלה: {0}"), err));
                else if (u == null) SetUpd(string.Format(L.T("הגרסה שלך עדכנית ({0})"), "v" + Updater.Current));
                else UpdateFound(u);
            }));
        });
    }
    public void PromptInstall(UpdateInfo u)
    {
        if (Pkg.IsPackaged || u == null || updBusy) return;
        int r = Dlg.Show(this, L.T("יש עדכון ל-DeskPods"), string.Format(L.T("להתקין את {0} ולהפעיל מחדש את DeskPods?\nהקובץ הנוכחי יגובה כ-DeskPods.exe.bak, והתיקיות והקבצים שלך לא ישתנו."), "v" + u.Version),
            new[] { L.T("התקן והפעל מחדש"), L.T("אחר כך") }, 0, -1);
        if (r != 0) return;
        updBusy = true; SetUpd(L.T("מוריד את העדכון…"));
        ThreadPool.QueueUserWorkItem(_ =>
        {
            string dir = null, err = null;
            try { dir = Updater.Download(u); } catch (Exception ex) { err = Updater.FriendlyError(ex); }
            Dispatcher.BeginInvoke(new Action(() =>
            {
                updBusy = false;
                if (err != null) { SetUpd(string.Format(L.T("ההתקנה נכשלה: {0}"), err)); return; }
                string aerr;
                if (Updater.Apply(u, dir, out aerr)) { SetUpd(L.T("העדכון מוכן. DeskPods ייסגר ויעלה מחדש עם הגרסה החדשה…")); return; }
                SetUpd(aerr ?? "");
            }));
        });
    }
    FrameworkElement LangRow()
    {
        var host = new StackPanel();
        host.Tag = "set:lang";
        var g = new StackPanel { Margin = new Thickness(0, 14, 0, 14) };
        g.Children.Add(UI.Lbl(L.T("שפה"), 15.5, true, 1));
        var d = UI.Lbl(L.T("שפת התוכנה. אוטומטי בוחר לפי שפת התצוגה של Windows."), 12.5, false, 0.55); d.Margin = new Thickness(0, 3, 24, 10); g.Children.Add(d);
        var wrap = new WrapPanel();
        var codes = new List<string> { "auto", "en" }; foreach (var lc in L.Codes) if (lc != "en") codes.Add(lc);   // picker order: Auto, English, Hebrew, then the rest (L.Codes stays the translation index)
        string curSet = L.Norm(st.language);
        foreach (var code in codes)
        {
            string cd = code;
            string text = cd == "auto" ? L.T("אוטומטי (לפי Windows)") : L.Native[Array.IndexOf(L.Codes, cd)];
            bool on = cd == curSet;
            var lbl = UI.Lbl(text, 13.5, on, 1); lbl.TextWrapping = TextWrapping.NoWrap;
            if (cd != "auto") lbl.FlowDirection = L.IsRtlCode(cd) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            var c = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(13, 7, 13, 7), Margin = new Thickness(0, 0, 6, 6), Cursor = Cursors.Hand, Child = lbl,
                Background = on ? new SolidColorBrush(Accent) : new SolidColorBrush(W(0x1C)) };
            c.Tag = "lang:" + cd;
            c.MouseLeftButtonUp += (s, e) =>
            {
                if (L.Norm(st.language) == cd) return;
                st.language = cd; SaveSt();
                if (!L.Apply(cd)) ApplyLang();   // same effective language: just repaint the selection
            };
            wrap.Children.Add(c);
        }
        g.Children.Add(wrap);
        host.Children.Add(g);
        host.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(W(0x12)) });
        return host;
    }

    // ---- state
    bool ConfirmLeave()
    {
        if (!dirty || cur == null) return true;
        var r = Dlg.Show(this, L.T("DeskPods"), L.T("יש שינויים שלא נשמרו. לשמור אותם?"), new[] { L.T("שמור"), L.T("אל תשמור"), L.T("ביטול") }, 0, -1);
        if (r == 2 || r == -1) return false;
        if (r == 0) return Save();
        // discard
        if (newIds.Contains(cur.id)) { folders.Remove(cur); newIds.Remove(cur.id); }
        else { var fresh = Store.Load(cur.id); int ix = folders.IndexOf(cur); if (fresh != null && ix >= 0) folders[ix] = fresh; }
        cur = null; dirty = false; return true;
    }
    void MarkDirty() { dirty = true; if (statusTxt != null) { statusTxt.Text = L.T("יש שינויים שלא נשמרו"); statusTxt.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xC0, 0x4D)); } }
    void Select(FolderCfg f)
    {
        if (f == cur && !showSettings && !showAll) return;
        if (!ConfirmLeave()) return;
        cur = f != null && folders.Contains(f) ? f : null; showSettings = false; showAll = false; BuildSide(); BuildMain();
    }
    void OpenSettings()
    {
        if (!ConfirmLeave()) return;
        CaptureBack();
        showSettings = true; showAll = false; cur = null; widgetPage = null; BuildSide(); BuildMain();
    }
    public void RequestNewFolder() { NewFolder(); }
    void NewLockedFolder()
    {
        if (!ConfirmLeave()) return;
        var c = LockedUi.Create(this, false, 0, 0); if (c == null) return;
        LockedVault.Lock(c.id);
        HostApp.NotifyFolderChanged(c.id);
        var fresh = Store.Load(c.id) ?? c; folders.Add(fresh); cur = fresh; showSettings = false; showAll = false; dirty = false;
        BuildSide(); BuildMain();
    }
    void NewFolder()
    {
        if (!ConfirmLeave()) return;
        string baseName = L.T("תיקייה חדשה"), nm = baseName; int i = 2;
        while (folders.Any(f => f.name == nm)) nm = baseName + " " + (i++);
        var c = new FolderCfg { id = Guid.NewGuid().ToString("N").Substring(0, 8), name = nm };
        folders.Add(c); newIds.Add(c.id); cur = c; showSettings = false; dirty = true;
        BuildSide(); BuildMain();
        if (nameBox != null) { nameBox.Focus(); nameBox.SelectAll(); }
    }
    bool Save()
    {
        if (cur == null) return true;
        var name = (nameBox != null ? nameBox.Text : cur.name).Trim();
        if (name.Length == 0) { Dlg.Info(this, L.T("DeskPods"), L.T("צריך לתת שם לתיקייה.")); return false; }
        cur.name = name;
        try { Store.Regenerate(cur); }
        catch (Exception ex) { Dlg.Info(this, L.T("השמירה נכשלה"), ex.Message); return false; }
        newIds.Remove(cur.id); dirty = false;
        HostApp.NotifyFolderChanged(cur.id);   // v0.9.5 polish: Save updates the desktop widget right away (color, symbol, order, name)
        if (statusTxt != null) { statusTxt.Text = L.T("נשמר. האייקון בשולחן העבודה עודכן ✓"); statusTxt.Foreground = new SolidColorBrush(Color.FromRgb(0x6C, 0xE6, 0x8A)); }
        BuildSide();
        return true;
    }
    void DeleteCur()
    {
        if (cur == null) return;
        if (!LockedUi.CanDelete(this, cur)) return;
        var r = Dlg.Show(this, L.T("מחיקת תיקייה"), FolderWindow.DeleteText(cur), new[] { L.T("מחק"), L.T("ביטול") }, -1, 0);
        if (r != 0) return;
        HostApp.DeleteFolderItems(cur);
        if (!newIds.Contains(cur.id)) Store.Delete(cur);
        newIds.Remove(cur.id); folders.Remove(cur); cur = null; dirty = false;
        BuildSide(); BuildMain();
    }

    // ---- sidebar
    void BuildSide()
    {
        SyncAppNav();
        sideList.Children.Clear();
        if (foldersOpen) sideList.Children.Add(AllRow());
        var sideShown = new List<FolderCfg>();
        if (foldersOpen) foreach (var f0 in Ordered()) if (FolderShownInSide(f0)) sideShown.Add(f0);
        bool sideSplit = false;
        if (foldersOpen && !AppSearch.IsBlank(folderQuery) && !showSettings && !OnWidgetPage)
        {
            var sideNames = new List<FolderCfg>();
            var sideOther = new List<FolderCfg>();
            foreach (var f0 in sideShown)
            {
                if (AppSearch.FolderBand(f0, folderQuery) == 0) sideNames.Add(f0);
                else sideOther.Add(f0);
            }
            sideSplit = sideNames.Count > 0 && sideOther.Count > 0;
            sideNames.AddRange(sideOther);
            sideShown = sideNames;
        }
        bool sideBandPlaced = false;
        if (foldersOpen) foreach (var f in sideShown)
        {
            if (sideSplit && !sideBandPlaced && AppSearch.FolderBand(f, folderQuery) == 1)
            {
                sideBandPlaced = true;
                var band = UI.Lbl(L.T("נמצא בתיאור או בטקסט"), 12, true, 0.55);
                band.Tag = "search-band"; band.Margin = new Thickness(8, 8, 8, 6); band.FlowDirection = L.Flow;
                sideList.Children.Add(band);
            }
            var fc = f; bool sel = f == cur && !showSettings;
            var row = new Border { CornerRadius = new CornerRadius(16), Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 6), Cursor = Cursors.Hand,
                Background = sel ? new SolidColorBrush(W(0x2A)) : Brushes.Transparent };
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var img = new System.Windows.Controls.Image { Width = 52, Height = 52, Source = FolderLook.Render(128, f, st.accent), Margin = new Thickness(0, 0, 0, 0) };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            g.Children.Add(img);
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            FrameworkElement nm;
            var nmT = UI.Lbl(f.name, 15.5, true, 1); nmT.TextTrimming = TextTrimming.CharacterEllipsis; nmT.TextWrapping = TextWrapping.NoWrap;
            if (FolderLook.HasBadge(f))
            {   // v0.9.5 polish: the folder symbol beside its name (never on top of the tile)
                var nr = new StackPanel { Orientation = Orientation.Horizontal };
                var bg = new TextBlock { Text = FolderLook.NormBadge(f.badge), FontFamily = FolderLook.Symbols, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0), Tag = "side-badge",
                    Foreground = new SolidColorBrush(FolderLook.HasTint(f) ? FolderLook.Mix(FolderLook.TintOr(f, Colors.White), Colors.White, 0.25) : Colors.White) };
                nr.Children.Add(bg); nr.Children.Add(nmT); nm = nr;
            }
            else nm = nmT;
            sp.Children.Add(nm); sp.Children.Add(UI.Lbl(f.apps.Count + L.T(" אפליקציות") + (newIds.Contains(f.id) ? L.T(" · חדשה") : ""), 12.5, false, 0.55));
            Grid.SetColumn(sp, 1); g.Children.Add(sp);
            row.Child = g;
            row.MouseEnter += (s, e) => { if (!(fc == cur && !showSettings)) row.Background = new SolidColorBrush(W(0x16)); };
            row.MouseLeave += (s, e) => { row.Background = (fc == cur && !showSettings) ? new SolidColorBrush(W(0x2A)) : Brushes.Transparent; };
            row.MouseLeftButtonUp += (s, e) => Select(fc);
            MakeDrop(row, () => fc, on => row.Background = on ? new SolidColorBrush(Color.FromArgb(0x66, Accent.R, Accent.G, Accent.B)) : ((fc == cur && !showSettings) ? new SolidColorBrush(W(0x2A)) : Brushes.Transparent));
            sideList.Children.Add(row);
        }
        if (foldersOpen && folders.Count == 0) { var t = UI.Lbl(L.T("עדיין אין תיקיות"), 13.5, false, 0.5); t.Margin = new Thickness(8, 10, 8, 0); sideList.Children.Add(t); }
        AddWidgetsSide();   // widgets: a collapsible section under the folders
        if (settingsBtn != null) settingsBtn.Background = new SolidColorBrush(showSettings ? Color.FromArgb(0x55, 255, 255, 255) : W(0x24));
        if (newBtn != null) newBtn.Background = new SolidColorBrush(Accent);
    }

    // ---- main pane
    void BuildMain()
    {
        SyncAppNav();
        nameBox = null; statusTxt = null; appsPanel = null; previewImg = null; appsCount = null;
        if (showSettings) { BuildSettings(); return; }
        if (OnWidgetPage) { BuildWidgetPage(); return; }
        if (showAll && cur == null) { BuildAllFolders(); return; }
        if (cur == null)
        {
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            var t = UI.Lbl(L.T("בחר תיקייה מהרשימה או צור תיקייה חדשה"), 18, false, 0.6); t.TextAlignment = TextAlignment.Center; t.Margin = new Thickness(0, 0, 0, 18);
            var b = UI.Btn(rd, L.T("＋  תיקייה חדשה"), Accent, Colors.White); b.Padding = new Thickness(28, 11, 28, 11); b.Click += (s, e) => NewFolder();
            sp.Children.Add(t); sp.Children.Add(b); SetMainPlain(sp, "empty"); return;
        }
        var g = new Grid { Margin = new Thickness(36, 8, 36, 24) };
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        // v0.9.5 scroll fix: the whole folder pane scrolls, so the apps row takes its natural height (a Star row inside a ScrollViewer would be squeezed to 0)
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var head = new Grid(); head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        previewImg = new System.Windows.Controls.Image { Width = 104, Height = 104, Margin = new Thickness(0, 0, 0, 0) };
        RenderOptions.SetBitmapScalingMode(previewImg, BitmapScalingMode.HighQuality);
        head.Children.Add(previewImg);
        var hs = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(22, 0, 0, 0) };
        hs.Children.Add(UI.Lbl(L.T("שם התיקייה"), 13, false, 0.6));
        nameBox = new TextBox { Text = cur.name, FontSize = 22, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 0), Padding = new Thickness(14, 10, 14, 10), MaxLength = 40 };
        nameBox.TextChanged += (s, e) => { if (cur != null && cur.name != nameBox.Text) { cur.name = nameBox.Text; MarkDirty(); BuildSide(); } };
        hs.Children.Add(nameBox);
        Grid.SetColumn(hs, 1); head.Children.Add(hs);
        g.Children.Add(head);

        // v0.9.5: folder appearance (color tint + symbol), saved immediately
        lookHost = new Border();
        lookHost.Child = LookCard();
        var lookSec = Collapsible(UI.Lbl(L.T("עיצוב התיקייה"), 15.5, true, 1), lookHost, "look"); lookSec.Margin = new Thickness(0, 20, 0, 0);
        Grid.SetRow(lookSec, 1); g.Children.Add(lookSec);

        // v0.9.5: title on its own line, buttons wrap below it (narrow windows stay clean)
        var tools = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        appsCount = UI.Lbl("", 15.5, true, 1); appsCount.VerticalAlignment = VerticalAlignment.Center;
        var tb = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        var b1 = UI.Btn(rd, L.T("＋ מתפריט התחל"), Accent, Colors.White); b1.Margin = new Thickness(0, 6, 8, 0); b1.Click += (s, e) => AddFromStart();
        var b2 = UI.Btn(rd, L.T("＋ מקבצים…"), W(0x2E), Colors.White); b2.Margin = new Thickness(0, 6, 8, 0); b2.Click += (s, e) => AddFromFiles();
        var b3 = UI.Btn(rd, L.T("מיין לפי א'-ב'"), W(0x2E), Colors.White); b3.Margin = new Thickness(0, 6, 8, 0); b3.Tag = "sort-az"; b3.Click += (s, e) => SortCur(false);
        var b4 = UI.Btn(rd, L.T("מיין לפי שימוש"), W(0x2E), Colors.White); b4.Margin = new Thickness(0, 6, 8, 0); b4.Tag = "sort-used"; b4.Click += (s, e) => SortCur(true);
        b3.IsEnabled = b4.IsEnabled = cur.apps.Count > 1;
        tb.Children.Add(b1); tb.Children.Add(b2); tb.Children.Add(b3); tb.Children.Add(b4);
        tools.Children.Add(tb);
        appsPanel = new StackPanel();
        var appsBody = new StackPanel(); appsBody.Children.Add(tools); appsBody.Children.Add(appsPanel);
        if (!AppSearch.IsBlank(folderQuery)) openSecs.Add("apps");
        var appsSec = Collapsible(appsCount, appsBody, "apps"); appsSec.Margin = new Thickness(0, 14, 0, 0);
        FrameworkElement appsEl = appsSec;
        if (cur.locked)
        {   // v0.11: a locked folder shows only its lock settings here (its items are encrypted)
            string lid = cur.id;
            appsEl = LockedUi.ManagerCard(this, cur, rd, Accent, removed =>
            {
                var fresh = Store.Load(lid); int ix = folders.FindIndex(x => x.id == lid);
                if (fresh != null && ix >= 0) { folders[ix] = fresh; cur = fresh; }
                if (removed) HostApp.NotifyFolderChanged(lid);
                BuildSide(); BuildMain();
            });
        }
        Grid.SetRow(appsEl, 2); g.Children.Add(appsEl);

        var foot = new Grid { Margin = new Thickness(0, 16, 0, 0) };
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var del = UI.Btn(rd, L.T("מחק תיקייה"), Color.FromArgb(0x30, 0xFF, 0x45, 0x3A), Color.FromRgb(0xFF, 0x7A, 0x70)); del.Click += (s, e) => DeleteCur();
        statusTxt = UI.Lbl("", 13.5, false, 0.7); statusTxt.VerticalAlignment = VerticalAlignment.Center; statusTxt.Margin = new Thickness(18, 0, 18, 0);
        var save = UI.Btn(rd, L.T("שמור"), Accent, Colors.White); save.Padding = new Thickness(40, 11, 40, 11); save.FontWeight = FontWeights.SemiBold; save.Click += (s, e) => Save();
        FrameworkElement delEl = del;
        if (!cur.locked && !GamesHost.IsGames(cur) && !string.IsNullOrEmpty(cur.dir) && Directory.Exists(cur.dir))
        {   // v0.11.2: lock this folder (its files are encrypted into a vault)
            var lkb = UI.Btn(rd, L.T("נעל את התיקייה"), Color.FromArgb(0x2E, 255, 255, 255), Colors.White); lkb.Margin = new Thickness(8, 0, 0, 0); lkb.Tag = "lock-existing";
            string lid2 = cur.id; var lf = cur;
            lkb.Click += (s, e) =>
            {
                if (!LockedUi.LockExisting(this, lf)) return;
                var fresh = Store.Load(lid2); int ix = folders.FindIndex(x => x.id == lid2);
                if (fresh != null && ix >= 0) { folders[ix] = fresh; cur = fresh; }
                HostApp.NotifyFolderChanged(lid2); BuildSide(); BuildMain();
            };
            var dp = new StackPanel { Orientation = Orientation.Horizontal }; dp.Children.Add(del); dp.Children.Add(lkb); delEl = dp;
        }
        foot.Children.Add(delEl); Grid.SetColumn(statusTxt, 1); foot.Children.Add(statusTxt); Grid.SetColumn(save, 2); foot.Children.Add(save);
        Grid.SetRow(foot, 4); g.Children.Add(foot);

        // v0.9.5 scroll fix: the appearance card (24 symbols + custom color picker) made the fixed rows taller than the window,
        // which squeezed the apps row to nothing and left nothing scrollable. Host the entire pane in one vertical ScrollViewer.
        // The search bar lives inside the scroller so the pane itself stays the ScrollViewer (the rest of the window expects that).
        var folderBar = MakeSearchBar("folders", L.T("חיפוש תיקיות ואפליקציות…"), folderQuery, OnFolderQuery);
        folderBar.Margin = new Thickness(36, 18, 36, 0);
        var folderBody = new StackPanel();
        folderBody.Children.Add(folderBar);
        folderBody.Children.Add(g);
        folderScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = folderBody, Focusable = false };
        folderScroll.PreviewMouseWheel += (s, e) =>
        {   // wheel anywhere over the folder pane (including over the color tracks / hex box) scrolls the pane
            if (folderScroll.ScrollableHeight <= 0) return;
            folderScroll.ScrollToVerticalOffset(folderScroll.VerticalOffset - e.Delta * 0.6);
            e.Handled = true;
        };
        SetMainScroll(folderScroll, "folder:" + (cur == null ? "" : cur.id));
        BuildApps();
        if (dirty) MarkDirty();
    }

    // ---- v0.10: every section of a folder's page is folded by default; its header button opens / closes it smoothly
    readonly HashSet<string> openSecs = new HashSet<string>();
    FrameworkElement Collapsible(FrameworkElement title, FrameworkElement content, string key)
    {
        var box = new Border { Background = new SolidColorBrush(W(0x10)), CornerRadius = new CornerRadius(18), Tag = "section-" + key };
        var sp = new StackPanel();
        var hdr = new Border { Padding = new Thickness(18, 14, 18, 14), Cursor = Cursors.Hand, Background = Brushes.Transparent, CornerRadius = new CornerRadius(18), Tag = "section-head" };
        var hg = new Grid(); hg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); hg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        hg.Children.Add(title);
        var rot = new RotateTransform(0);
        var chev = new TextBlock { Text = "\uE70D", FontFamily = Glass.Face("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 13, Foreground = Brushes.White, Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center,
            RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = rot, Tag = "section-chevron:" + key };
        Grid.SetColumn(chev, 1); hg.Children.Add(chev);
        hdr.Child = hg;
        var body = new Border { ClipToBounds = true, Padding = new Thickness(14, 0, 14, 14), Child = content, Tag = "section-body:" + key };
        bool open = openSecs.Contains(key);
        if (open) rot.Angle = 180; else { body.MaxHeight = 0; body.Opacity = 0; body.Visibility = Visibility.Collapsed; }
        hdr.MouseEnter += (s0, e0) => hdr.Background = new SolidColorBrush(W(0x14));
        hdr.MouseLeave += (s0, e0) => hdr.Background = Brushes.Transparent;
        hdr.MouseLeftButtonUp += (s0, e0) =>
        {
            open = !open; if (open) openSecs.Add(key); else openSecs.Remove(key);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut }; var dur = TimeSpan.FromMilliseconds(Motion.Dormant ? 1 : 240);
            rot.BeginAnimation(RotateTransform.AngleProperty, Motion.P(new DoubleAnimation(open ? 180 : 0, dur) { EasingFunction = ease }));
            if (open)
            {
                body.Visibility = Visibility.Visible;
                body.Measure(new Size(Math.Max(100, box.ActualWidth), double.PositiveInfinity));
                double h = Math.Max(1, body.DesiredSize.Height);
                var a = Motion.P(new DoubleAnimation(0, h, dur) { EasingFunction = ease });
                a.Completed += (s1, e1) => { if (open) { body.BeginAnimation(FrameworkElement.MaxHeightProperty, null); body.MaxHeight = double.PositiveInfinity; } };
                body.BeginAnimation(FrameworkElement.MaxHeightProperty, a);
                body.BeginAnimation(UIElement.OpacityProperty, Motion.P(new DoubleAnimation(0, 1, dur)));
            }
            else
            {
                double h = body.ActualHeight;
                var a = Motion.P(new DoubleAnimation(h, 0, dur) { EasingFunction = ease });
                a.Completed += (s1, e1) => { if (!open) body.Visibility = Visibility.Collapsed; };
                body.BeginAnimation(FrameworkElement.MaxHeightProperty, a);
                body.BeginAnimation(UIElement.OpacityProperty, Motion.P(new DoubleAnimation(body.Opacity, 0, dur)));
            }
        };
        sp.Children.Add(hdr); sp.Children.Add(body); box.Child = sp;
        return box;
    }

    // ---- v0.10: "All folders" — order, arrange on the desktop, check several and edit them together
    bool showAll;
    readonly HashSet<string> bulkSel = new HashSet<string>();
    string bulkNote = "";
    List<FolderCfg> Ordered()
    {
        return FolderOrder.Apply(folders, st.folderOrder, st.folderCustom, f => f.id, f => f.name, f => FolderLook.NormTint(f.tint));
    }
    FrameworkElement AllRow()
    {
        bool sel = showAll && cur == null && !showSettings;
        var row = new Border { CornerRadius = new CornerRadius(16), Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 10), Cursor = Cursors.Hand, Tag = "all-folders",
            Background = sel ? new SolidColorBrush(W(0x2A)) : new SolidColorBrush(W(0x0E)) };
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var ic = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(W(0x22)),
            Child = new TextBlock { Text = "\uF0E2", FontFamily = Glass.Face("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 22, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        g.Children.Add(ic);
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        sp.Children.Add(UI.Lbl(L.T("כל התיקיות"), 15.5, true, 1));
        sp.Children.Add(UI.Lbl(string.Format(L.T("{0} תיקיות · סידור ועריכה יחד"), folders.Count), 12.5, false, 0.55));
        Grid.SetColumn(sp, 1); g.Children.Add(sp); row.Child = g;
        row.MouseEnter += (s, e) => { if (!(showAll && cur == null && !showSettings)) row.Background = new SolidColorBrush(W(0x16)); };
        row.MouseLeave += (s, e) => { row.Background = (showAll && cur == null && !showSettings) ? new SolidColorBrush(W(0x2A)) : new SolidColorBrush(W(0x0E)); };
        row.MouseLeftButtonUp += (s, e) => { if (showAll && cur == null && !showSettings) return; if (!ConfirmLeave()) return; showAll = true; showSettings = false; cur = null; allScroll = null; BuildSide(); BuildMain(); };
        return row;
    }
    Button SmallBtn(string text, bool accent, Action click)
    {
        var b = UI.Btn(rd, text, accent ? Accent : W(0x2E), Colors.White); b.Margin = new Thickness(0, 6, 8, 0); b.Padding = new Thickness(14, 7, 14, 7);
        b.Click += (s, e) => click(); return b;
    }
    void SaveOrder(string mode, List<string> custom)
    {
        st.folderOrder = FolderOrder.Norm(mode); if (custom != null) st.folderCustom = custom; SaveSt();
        var hc = HostApp.Current; if (hc != null) { hc.Settings.folderOrder = st.folderOrder; hc.Settings.folderCustom = st.folderCustom; }
        BuildSide(); BuildMain();
    }
    // v0.10: checking folders updates the page in place (no rebuild, no jump); anything that does rebuild it keeps the scroll position
    ScrollViewer allScroll; TextBlock bulkCount; FrameworkElement bulkEd; bool bulkSync;
    readonly Dictionary<string, KeyValuePair<Border, CheckBox>> bulkRows = new Dictionary<string, KeyValuePair<Border, CheckBox>>();
    List<FolderCfg> Chosen() { return folders.Where(f => bulkSel.Contains(f.id)).ToList(); }
    void SetBulk(string id, bool on) { if (on) bulkSel.Add(id); else bulkSel.Remove(id); RefreshBulk(); }
    void RefreshBulk()
    {
        bulkSync = true;
        try
        {
            foreach (var kv in bulkRows)
            {
                bool on = bulkSel.Contains(kv.Key);
                if (kv.Value.Value.IsChecked != on) kv.Value.Value.IsChecked = on;
                kv.Value.Key.Background = on ? new SolidColorBrush(W(0x22)) : Brushes.Transparent;
            }
            if (bulkCount != null) bulkCount.Text = string.Format(L.T("{0} נבחרו"), bulkSel.Count);
            if (bulkEd != null) { bool any = bulkSel.Count > 0; bulkEd.IsEnabled = any; bulkEd.Opacity = any ? 1 : 0.45; }
        }
        finally { bulkSync = false; }
    }
    void BuildAllFolders()
    {
        bulkRows.Clear(); allFolderApps.Clear();
        var root = new StackPanel { Margin = new Thickness(36, 30, 36, 24), Tag = "all-folders-page" };
        root.Children.Add(UI.Lbl(L.T("כל התיקיות"), 24, true, 1));
        var sub = UI.Lbl(L.T("סדר את כל התיקיות, סדר אותן על שולחן העבודה, וסמן כמה כדי לשנות להן צבע, שם או סמל בבת אחת."), 13, false, 0.6); sub.Margin = new Thickness(0, 4, 0, 16); sub.TextWrapping = TextWrapping.Wrap;
        root.Children.Add(sub);
        var allBar = MakeSearchBar("folders", L.T("חיפוש תיקיות ואפליקציות…"), folderQuery, OnFolderQuery);
        allBar.Margin = new Thickness(0, 0, 0, 8); root.Children.Add(allBar);
        var natural = Ordered(); var order = natural; string mode = FolderOrder.Norm(st.folderOrder);
        bool folderSplit = false;
        if (!AppSearch.IsBlank(folderQuery))
        {
            var byName = new List<FolderCfg>();
            var byOther = new List<FolderCfg>();
            var missed = new List<FolderCfg>();
            foreach (var f0 in order)
            {
                int b = AppSearch.FolderBand(f0, folderQuery);
                if (b == 0) byName.Add(f0);
                else if (b == 1) byOther.Add(f0);
                else missed.Add(f0);
            }
            folderSplit = byName.Count > 0 && byOther.Count > 0;
            byName.AddRange(byOther);
            byName.AddRange(missed);
            order = byName;
        }
        bulkSel.RemoveWhere(id => !folders.Any(f => f.id == id));
        // order + arrange
        var seg = Segmented(new[] { L.T("לפי שם"), L.T("לפי צבע"), L.T("סדר מותאם") }, mode == "color" ? 1 : mode == "custom" ? 2 : 0,
            i => SaveOrder(i == 1 ? "color" : i == 2 ? "custom" : "name", i == 2 && (st.folderCustom == null || st.folderCustom.Count == 0) ? Ordered().Select(f => f.id).ToList() : null)); seg.Tag = "folder-order";
        var arr = new WrapPanel { Orientation = Orientation.Horizontal, Tag = "arrange" };
        arr.Children.Add(SmallBtn(L.T("סדר על שולחן העבודה לפי הסדר הזה"), true, () => { var hc = HostApp.Current; if (hc != null && hc.Desk != null) hc.Desk.ArrangeFolders(Ordered().Select(f => f.id).ToList(), false); bulkNote = L.T("התיקיות סודרו על שולחן העבודה ✓"); BuildMain(); }));
        arr.Children.Add(SmallBtn(L.T("יישר לרשת"), false, () => { var hc = HostApp.Current; if (hc != null && hc.Desk != null) hc.Desk.ArrangeFolders(null, true); bulkNote = L.T("התיקיות יושרו לרשת ✓"); BuildMain(); }));
        root.Children.Add(Card(SRow(L.T("סדר התיקיות"), L.T("הסדר ברשימה כאן. בסדר מותאם מזיזים עם החצים."), seg, false),
            SRow(L.T("סידור על שולחן העבודה"), L.T("מציב את התיקיות בתאי הרשת לפי הסדר ונשמר. קיצורי הדרך בשולחן העבודה לא זזים."), arr, true)));
        // the list with checkboxes
        var lh = new Grid { Margin = new Thickness(6, 18, 0, 8) }; lh.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); lh.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bulkCount = UI.Lbl(string.Format(L.T("{0} נבחרו"), bulkSel.Count), 13, true, 0.7); lh.Children.Add(bulkCount);
        var sa = new StackPanel { Orientation = Orientation.Horizontal };
        sa.Children.Add(SmallBtn(L.T("בחר הכל"), false, () => { foreach (var f in folders) bulkSel.Add(f.id); RefreshBulk(); }));
        sa.Children.Add(SmallBtn(L.T("נקה בחירה"), false, () => { bulkSel.Clear(); RefreshBulk(); }));
        Grid.SetColumn(sa, 1); lh.Children.Add(sa); root.Children.Add(lh);
        var list = new Border { Background = new SolidColorBrush(W(0x10)), CornerRadius = new CornerRadius(18), Padding = new Thickness(8), Tag = "all-list" };
        var lsp = new StackPanel(); list.Child = lsp;
        var ids = natural.Select(f => f.id).ToList();
        bool folderBandPlaced = false;
        foreach (var f in order)
        {
            if (folderSplit && !folderBandPlaced && AppSearch.FolderBand(f, folderQuery) == 1)
            {
                var band = UI.Lbl(L.T("נמצא בתיאור או בטקסט"), 12.5, true, 0.55);
                band.Tag = "search-band"; band.Margin = new Thickness(8, 10, 8, 6); band.FlowDirection = L.Flow;
                lsp.Children.Add(band);
                folderBandPlaced = true;
            }
            var fc = f; bool on = bulkSel.Contains(f.id);
            var r = new Grid { Margin = new Thickness(4) };
            r.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); r.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            r.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); r.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var cb = new CheckBox { IsChecked = on, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 10, 0), Tag = "bulk-check" };
            cb.Checked += (s, e) => { if (!bulkSync) SetBulk(fc.id, true); }; cb.Unchecked += (s, e) => { if (!bulkSync) SetBulk(fc.id, false); };
            r.Children.Add(cb);
            var img = new System.Windows.Controls.Image { Width = 36, Height = 36, Source = FolderLook.Render(72, f, st.accent) }; RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            Grid.SetColumn(img, 1); r.Children.Add(img);
            var nameCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 8, 0) };
            var nm = UI.Lbl(f.name, 14.5, true, 1); nm.VerticalAlignment = VerticalAlignment.Center; nm.TextTrimming = TextTrimming.CharacterEllipsis;
            var appsLine = UI.Lbl("", 12, false, 0.55); appsLine.Tag = "folder-apps:" + f.id; appsLine.Visibility = Visibility.Collapsed; appsLine.TextTrimming = TextTrimming.CharacterEllipsis;
            nameCol.Children.Add(nm); nameCol.Children.Add(appsLine);
            Grid.SetColumn(nameCol, 2); r.Children.Add(nameCol);
            allFolderApps[f.id] = appsLine;
            if (mode == "custom")
            {
                var ud = new StackPanel { Orientation = Orientation.Horizontal };
                var up = SmallBtn("\u25B2", false, () => SaveOrder("custom", FolderOrder.Move(ids, fc.id, -1))); up.Margin = new Thickness(0, 0, 6, 0); up.IsEnabled = ids.IndexOf(f.id) > 0; up.Tag = "move-up";
                var dn = SmallBtn("\u25BC", false, () => SaveOrder("custom", FolderOrder.Move(ids, fc.id, 1))); dn.Margin = new Thickness(0); dn.IsEnabled = ids.IndexOf(f.id) < ids.Count - 1; dn.Tag = "move-down";
                ud.Children.Add(up); ud.Children.Add(dn); Grid.SetColumn(ud, 3); r.Children.Add(ud);
            }
            var rb = new Border { CornerRadius = new CornerRadius(12), Background = on ? new SolidColorBrush(W(0x22)) : Brushes.Transparent, Child = r, Cursor = Cursors.Hand };
            rb.MouseLeftButtonUp += (s, e) => { if (e.OriginalSource is FrameworkElement && IsIn((FrameworkElement)e.OriginalSource, typeof(Button))) return; SetBulk(fc.id, !bulkSel.Contains(fc.id)); };
            bulkRows[f.id] = new KeyValuePair<Border, CheckBox>(rb, cb);
            lsp.Children.Add(rb);
        }
        allFolderEmpty = UI.Lbl(L.T("אין תוצאות לחיפוש"), 14, false, 0.6);
        allFolderEmpty.Tag = "search-empty"; allFolderEmpty.Margin = new Thickness(8, 10, 8, 10); allFolderEmpty.Visibility = Visibility.Collapsed;
        lsp.Children.Add(allFolderEmpty);
        ApplyAllFolderFilter();
        root.Children.Add(list);
        // bulk edit
        var ed = new StackPanel { Tag = "bulk-edit", IsEnabled = bulkSel.Count > 0, Opacity = bulkSel.Count > 0 ? 1 : 0.45 }; bulkEd = ed;
        var sw = new WrapPanel { Orientation = Orientation.Horizontal };
        var tints = new List<string> { "" }; tints.AddRange(FolderLook.Tints);
        foreach (var t0 in tints)
        {
            var tt = t0; var chip = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Margin = new Thickness(0, 6, 10, 0), Cursor = Cursors.Hand,
                Background = new SolidColorBrush(tt.Length == 0 ? W(0x3A) : Gfx.Parse(tt)), BorderBrush = new SolidColorBrush(W(0x55)), BorderThickness = new Thickness(1), ToolTip = tt.Length == 0 ? L.T("בלי צבע") : tt };
            chip.MouseLeftButtonUp += (s, e) => BulkApply(Chosen(), f => f.tint = FolderLook.NormTint(tt), L.T("הצבע עודכן ✓"));
            sw.Children.Add(chip);
        }
        var bw = new WrapPanel { Orientation = Orientation.Horizontal };
        var badges = new List<string> { "" }; badges.AddRange(FolderLook.Badges);
        foreach (var b0 in badges)
        {
            var bb = b0; var chip = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 6, 8, 0), Cursor = Cursors.Hand, Background = new SolidColorBrush(W(0x22)),
                Child = new TextBlock { Text = bb.Length == 0 ? "–" : bb, FontFamily = FolderLook.Symbols, FontSize = 15, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            chip.MouseLeftButtonUp += (s, e) => BulkApply(Chosen(), f => f.badge = FolderLook.NormBadge(bb), L.T("הסמל עודכן ✓"));
            bw.Children.Add(chip);
        }
        var nameRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        var pat = new TextBox { Width = 220, FontSize = 14, Padding = new Thickness(10, 6, 10, 6), MaxLength = 40, Text = L.T("תיקייה {n}"), Tag = "bulk-name" };
        nameRow.Children.Add(pat);
        var nb = SmallBtn(L.T("שנה שם"), true, () =>
        {
            int i = 0; var ord = Ordered().Where(f => bulkSel.Contains(f.id) && !GamesHost.IsGames(f)).ToList(); int total = ord.Count;
            if (BulkRename.Name(pat.Text, 1, total) == null) return;
            BulkApply(ord, f => { i++; f.name = BulkRename.Name(pat.Text, i, total); }, L.T("השמות עודכנו ✓"));
        }); nb.Margin = new Thickness(10, 0, 0, 0); nameRow.Children.Add(nb);
        var nd = UI.Lbl(L.T("{n} הופך למספר (1, 2, 3…). כדי לשנות שם לכל תיקייה בנפרד, פתח אותה ברשימה."), 12, false, 0.55); nd.TextWrapping = TextWrapping.Wrap; nd.Margin = new Thickness(0, 6, 0, 0);
        var nameBlock = new StackPanel(); nameBlock.Children.Add(nameRow); nameBlock.Children.Add(nd);
        var hd = UI.Lbl(L.T("עריכה של התיקיות המסומנות"), 15.5, true, 1);
        var edCard = Card(SRow(L.T("צבע"), "", sw, false), SRow(L.T("סמל"), "", bw, false), SRow(L.T("שם"), "", nameBlock, true));
        ed.Children.Add(edCard);
        var edSec = Collapsible(hd, ed, "bulk"); edSec.Margin = new Thickness(0, 18, 0, 0);
        root.Children.Add(edSec);
        if (bulkNote.Length > 0) { var n = UI.Lbl(bulkNote, 13.5, false, 1); n.Foreground = new SolidColorBrush(Color.FromRgb(0x6C, 0xE6, 0x8A)); n.Margin = new Thickness(6, 14, 0, 0); root.Children.Add(n); bulkNote = ""; }
        var sc = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = root, Focusable = false };
        allScroll = sc;
        SetMainScroll(sc, "all-folders");
    }

    // One place owns the main scroller. Rebuilding the page you are already on keeps the scroll position.
    // Opening a different page starts at the top. Focus and BringIntoView cannot yank a visible page back to the top.
    void SetMainPlain(UIElement content, string stamp)
    {
        pageStamp = stamp ?? "";
        mainHost.Child = content;
    }

    void SetMainScroll(ScrollViewer sv, string stamp)
    {
        double keep = 0;
        if (sv != null && !string.IsNullOrEmpty(stamp) && stamp == pageStamp)
        {
            var old = mainHost.Child as ScrollViewer;
            if (old != null) keep = old.VerticalOffset;
        }
        pageStamp = stamp ?? "";
        if (sv == null) { mainHost.Child = null; return; }
        if (sv.Tag == null) sv.Tag = "page-scroll";
        QuietScroll(sv);
        HoldBring();
        mainHost.Child = sv;
        KeepScroll(sv, keep);
    }

    void NotePage(string stamp) { pageStamp = stamp ?? ""; }

    void HoldBring() { bringHold = Environment.TickCount + 400; }

    bool BringHeld()
    {
        if (bringHold == 0) return false;
        return unchecked(Environment.TickCount - bringHold) < 0;
    }

    void QuietScroll(ScrollViewer sv)
    {
        if (sv == null) return;
        sv.Focusable = false;
        sv.RequestBringIntoView += delegate(object s, RequestBringIntoViewEventArgs e)
        {
            if (SwallowBring(sv, e)) e.Handled = true;
        };
    }

    bool SwallowBring(ScrollViewer sv, RequestBringIntoViewEventArgs e)
    {
        if (BringHeld()) return true;
        if (sv == null || e == null) return false;
        var fe = e.TargetObject as FrameworkElement;
        if (fe == null || fe == sv) return true;
        if (sv.Content != null && ReferenceEquals(fe, sv.Content)) return true;
        try
        {
            if (sv.ViewportHeight < 1) return false;
            var pt = fe.TransformToAncestor(sv).Transform(new Point(0, 0));
            double h = fe.ActualHeight;
            if (h > sv.ViewportHeight - 8) return true;
            if (pt.Y >= -4 && pt.Y + h <= sv.ViewportHeight + 4) return true;
        }
        catch { }
        return false;
    }

    void KeepScroll(ScrollViewer sv, double y)
    {
        if (sv == null || y <= 0.5) return;
        Action go = delegate
        {
            try
            {
                double max = sv.ScrollableHeight;
                sv.ScrollToVerticalOffset(max > 0 ? Math.Min(y, max) : y);
            }
            catch { }
        };
        go();
        sv.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, go);
        sv.Dispatcher.BeginInvoke(DispatcherPriority.Input, go);
        sv.Dispatcher.BeginInvoke(DispatcherPriority.Background, go);
    }
    static bool IsIn(DependencyObject d, Type t)
    {
        while (d != null) { if (t.IsInstanceOfType(d)) return true; d = (d is Visual || d is System.Windows.Media.Media3D.Visual3D) ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d); }
        return false;
    }
    // change several folders at once: each saved like a single edit (its desktop icon updates); nothing on the desktop is moved
    void BulkApply(List<FolderCfg> list, Action<FolderCfg> change, string note)
    {
        int ok = 0;
        foreach (var f in list)
        {
            try
            {
                var fresh = newIds.Contains(f.id) ? f : Store.Load(f.id); if (fresh == null) continue;
                change(fresh);
                if (fresh.name == null || fresh.name.Trim().Length == 0) continue;
                if (!newIds.Contains(f.id)) { Store.Regenerate(fresh); HostApp.NotifyFolderChanged(fresh.id); }
                int i = folders.IndexOf(f); if (i >= 0) folders[i] = fresh; ok++;
            }
            catch (Exception ex) { Crash.Log("BulkApply", ex); }
        }
        bulkNote = ok > 0 ? note : L.T("לא בוצע שינוי");
        BuildSide(); BuildMain();
    }

    // ---- v0.9.5: folder appearance + smart sort in the folder view
    Border lookHost;
    FrameworkElement LookCard()
    {
        var card = new Border { Background = new SolidColorBrush(W(0x12)), CornerRadius = new CornerRadius(18), Padding = new Thickness(20, 14, 20, 16), Tag = "folder-look" };
        var sp = new StackPanel();
        var d = UI.Lbl(L.T("צבע וסמל משלה לתיקייה, על שולחן העבודה ובחלון הפתוח. נשמר מיד."), 12.5, false, 0.55); d.Margin = new Thickness(0, 0, 0, 0); sp.Children.Add(d);
        string curTint = FolderLook.NormTint(cur.tint), curBadge = FolderLook.NormBadge(cur.badge);
        Color chipCol = FolderLook.TintOr(cur, Accent);
        var cl = UI.Lbl(L.T("צבע"), 13, true, 0.7); cl.Margin = new Thickness(0, 12, 0, 6); sp.Children.Add(cl);
        var sw = new WrapPanel { Orientation = Orientation.Horizontal };
        var tints = new List<string> { "" }; tints.AddRange(FolderLook.Tints);
        foreach (var t0 in tints)
        {
            string t = t0; bool sel = string.Equals(t, curTint, StringComparison.OrdinalIgnoreCase);
            FrameworkElement inner;
            if (t.Length == 0)
                inner = new Border { CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(W(0x1A)), BorderBrush = new SolidColorBrush(W(0x40)), BorderThickness = new Thickness(1),
                    Child = new TextBlock { Text = "\uE711", FontFamily = FolderLook.Symbols, FontSize = 10, Foreground = Brushes.White, Opacity = 0.8, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            else inner = new Border { CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Gfx.Parse(t)) };
            var o = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(2.5), Margin = new Thickness(0, 0, 6, 6), Cursor = Cursors.Hand, Padding = new Thickness(2.5),
                BorderBrush = sel ? Brushes.White : Brushes.Transparent, Child = inner, Tag = "tint:" + t, ToolTip = t.Length == 0 ? L.T("ללא") : t };
            o.MouseLeftButtonUp += (s, e) => { e.Handled = true; SetLook(t, null); };
            sw.Children.Add(o);
        }
        sp.Children.Add(sw);
        sp.Children.Add(CustomColorPicker(curTint));
        var bl = UI.Lbl(L.T("סמל"), 13, true, 0.7); bl.Margin = new Thickness(0, 8, 0, 6); sp.Children.Add(bl);
        var bw = new WrapPanel { Orientation = Orientation.Horizontal };
        var badges = new List<string> { "" }; badges.AddRange(FolderLook.Badges);
        for (int i = 0; i < badges.Count; i++)
        {
            string b = badges[i]; bool sel = b == curBadge;
            string tip = b.Length == 0 ? L.T("ללא") : L.T(FolderLook.BadgeNames[i - 1]);
            var gl = new TextBlock { Text = b.Length == 0 ? "\uE711" : b, FontFamily = FolderLook.Symbols, FontSize = b.Length == 0 ? 11 : 17, Foreground = Brushes.White, Opacity = b.Length == 0 ? 0.75 : 1,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var o = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 6, 6), Cursor = Cursors.Hand, Child = gl, Tag = "badge:" + b, ToolTip = tip,
                Background = new SolidColorBrush(sel ? chipCol : W(0x1E)), BorderBrush = new SolidColorBrush(sel ? Colors.White : W(0x26)), BorderThickness = new Thickness(sel ? 2 : 1) };
            o.MouseLeftButtonUp += (s, e) => { e.Handled = true; SetLook(null, b); };
            bw.Children.Add(o);
        }
        sp.Children.Add(bw);
        var cov = UI.Lbl(L.T("כיסוי התיקייה"), 13, true, 0.7); cov.Margin = new Thickness(0, 10, 0, 4); sp.Children.Add(cov);
        var covD = UI.Lbl(L.T("איך התיקייה נראית על שולחן העבודה ובתוך תיקייה פתוחה."), 12, false, 0.55); covD.Margin = new Thickness(0, 0, 0, 8); sp.Children.Add(covD);
        string mode = FolderCover.Mode(cur);
        int covSel = mode == "emoji" ? 1 : mode == "image" ? 2 : 0;
        sp.Children.Add(Segmented(new[] { L.T("רשת אייקונים"), L.T("אמוג'י גדול"), L.T("תמונה או סמל מותאם") }, covSel, i =>
        {
            if (i == 0) { FolderCover.Reset(cur); SetCover(); }
            else if (i == 1)
            {
                string em = ThemePack.NormEmoji(cur.coverEmoji);
                if (em.Length == 0) em = ThemePack.Emojis[0];
                FolderCover.SetEmoji(cur, em); SetCover();
            }
            else PickCoverImage();
        }, "folder-cover"));
        if (mode == "emoji")
        {
            var ew = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0), Tag = "emoji-picker" };
            foreach (var e0 in ThemePack.Emojis)
            {
                string em = e0; bool on = string.Equals(ThemePack.NormEmoji(cur.coverEmoji), em, StringComparison.Ordinal);
                var chip = new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 6, 6), Cursor = Cursors.Hand, Tag = "emoji:" + em,
                    Background = new SolidColorBrush(on ? Accent : W(0x1E)), BorderBrush = new SolidColorBrush(on ? Colors.White : W(0x26)), BorderThickness = new Thickness(on ? 2 : 1),
                    Child = new TextBlock { Text = em, FontFamily = Glass.Face("Segoe UI Emoji, Segoe UI Symbol, Segoe UI"), FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
                chip.MouseLeftButtonUp += (s, e) => { e.Handled = true; FolderCover.SetEmoji(cur, em); SetCover(); };
                ew.Children.Add(chip);
            }
            sp.Children.Add(ew);
            var typeB = UI.Btn(rd, L.T("הקלד אמוג'י"), W(0x2E), Colors.White); typeB.Padding = new Thickness(14, 7, 14, 7); typeB.Margin = new Thickness(0, 4, 8, 0); typeB.Tag = "emoji-type";
            typeB.Click += (s, e) => { string typed = Dlg.Prompt(this, L.T("בחר אמוג'י"), L.T("הקלד אמוג'י"), ThemePack.NormEmoji(cur.coverEmoji)); if (typed != null && FolderCover.SetEmoji(cur, typed)) SetCover(); };
            sp.Children.Add(typeB);
        }
        if (mode == "image")
        {
            var pick = UI.Btn(rd, L.T("בחר קובץ סמל"), W(0x2E), Colors.White); pick.Padding = new Thickness(14, 7, 14, 7); pick.Margin = new Thickness(0, 8, 8, 0); pick.Tag = "cover-pick";
            pick.Click += (s, e) => PickCoverImage();
            sp.Children.Add(pick);
        }
        var resetC = UI.Btn(rd, L.T("חזרה לרשת אייקונים"), W(0x2E), Colors.White); resetC.Padding = new Thickness(14, 7, 14, 7); resetC.Margin = new Thickness(0, 8, 0, 0); resetC.Tag = "cover-reset";
        resetC.Click += (s, e) => { FolderCover.Reset(cur); SetCover(); };
        sp.Children.Add(resetC);
        card.Child = sp; return card;
    }
    void PickCoverImage()
    {
        if (cur == null) return;
        var dlg = new Microsoft.Win32.OpenFileDialog { Title = L.T("בחר קובץ סמל"), CheckFileExists = true, Filter = L.T("סמלים ותמונות (*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.exe)|*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.exe|כל הקבצים (*.*)|*.*") };
        if (dlg.ShowDialog(this) == true)
        {
            if (!FolderCover.ImportImage(cur, dlg.FileName)) Dlg.Info(this, L.T("כיסוי התיקייה"), L.T("לא ניתן להשתמש בקובץ הזה ככיסוי."));
            else SetCover();
        }
    }
    public void SetCover()
    {
        if (cur == null) return;
        cur.coverMode = ThemePack.NormCover(cur.coverMode);
        cur.coverEmoji = ThemePack.NormEmoji(cur.coverEmoji);
        bool saved = false;
        if (!newIds.Contains(cur.id))
        {
            var fresh = Store.Load(cur.id);
            if (fresh != null)
            {
                fresh.coverMode = cur.coverMode; fresh.coverEmoji = cur.coverEmoji; fresh.coverImage = cur.coverImage ?? "";
                try { Store.Regenerate(fresh); cur.ico = fresh.ico; cur.shortcut = fresh.shortcut; cur.coverImage = fresh.coverImage; saved = true; } catch (Exception ex) { Crash.Log("SetCover", ex); }
            }
        }
        if (!saved) MarkDirty();
        else if (statusTxt != null && !dirty) { statusTxt.Text = L.T("הכיסוי עודכן ✓"); statusTxt.Foreground = new SolidColorBrush(Color.FromRgb(0x6C, 0xE6, 0x8A)); }
        if (lookHost != null) lookHost.Child = LookCard();
        RefreshPreview(); BuildSide();
        if (saved) HostApp.NotifyFolderChanged(cur.id);
    }
    // ---- v0.9.5: detailed custom color picker (hue rainbow, saturation, brightness, hex)
    double cpH = 210, cpS = 0.96, cpV = 1.0;
    string cpShownFor = null;
    Border cpPreview; TextBox cpHex; TextBlock cpHexErr;
    Border cpHueFill, cpSatFill, cpValFill; Border cpHueKnob, cpSatKnob, cpValKnob; Grid cpHue, cpSat, cpVal;
    public string CustomPickerHex { get { return ColorMath.Hex(ColorMath.FromHsv(cpH, cpS, cpV)); } }
    public bool ApplyCustomHex(string text)
    {
        string hx = ColorMath.ParseHex(text);
        if (hx.Length == 0) { if (cpHexErr != null) cpHexErr.Visibility = Visibility.Visible; return false; }
        if (cpHexErr != null) cpHexErr.Visibility = Visibility.Collapsed;
        SetLook(hx, null);
        return true;
    }
    public void ApplyCustomPicker() { ApplyCustomHex(CustomPickerHex); }
    FrameworkElement ColorTrack(Func<Brush> fill, Func<double> frac, Action<double> set, out Border fillB, out Border knob, out Grid host)
    {
        var g = new Grid { Height = 26, Background = Brushes.Transparent, Cursor = Cursors.Hand, FlowDirection = FlowDirection.LeftToRight, Margin = new Thickness(0, 2, 0, 2) };
        fillB = new Border { Height = 12, CornerRadius = new CornerRadius(6), Background = fill(), BorderBrush = new SolidColorBrush(W(0x30)), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(9, 0, 9, 0) };
        knob = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromArgb(0x80, 0, 0, 0)), BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false, Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 1, Opacity = 0.5 } };
        g.Children.Add(fillB); g.Children.Add(knob);
        var kb = knob; Action place = () => { double w = Math.Max(1, g.ActualWidth - 18); kb.Margin = new Thickness(frac() * w, 0, 0, 0); };
        g.SizeChanged += (s, e) => place();
        g.Tag = place;
        bool drag = false;
        Action<Point> mv = pt => { double w = Math.Max(1, g.ActualWidth - 18); set(Math.Max(0, Math.Min(1, (pt.X - 9) / w))); };
        g.MouseLeftButtonDown += (s, e) => { drag = true; g.CaptureMouse(); mv(e.GetPosition(g)); e.Handled = true; };
        g.MouseMove += (s, e) => { if (drag) mv(e.GetPosition(g)); };
        g.MouseLeftButtonUp += (s, e) => { if (!drag) return; drag = false; g.ReleaseMouseCapture(); e.Handled = true; };
        host = g; return g;
    }
    static LinearGradientBrush Grad(params Color[] cs)
    {
        var b = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
        for (int i = 0; i < cs.Length; i++) b.GradientStops.Add(new GradientStop(cs[i], cs.Length == 1 ? 0 : i / (double)(cs.Length - 1)));
        return b;
    }
    void PaintPicker()
    {
        var c = ColorMath.FromHsv(cpH, cpS, cpV);
        if (cpPreview != null) cpPreview.Background = new SolidColorBrush(c);
        if (cpHex != null && !cpHex.IsKeyboardFocusWithin) cpHex.Text = ColorMath.Hex(c);
        if (cpSatFill != null) cpSatFill.Background = Grad(ColorMath.FromHsv(cpH, 0, Math.Max(0.35, cpV)), ColorMath.FromHsv(cpH, 1, Math.Max(0.35, cpV)));
        if (cpValFill != null) cpValFill.Background = Grad(ColorMath.FromHsv(cpH, cpS, 0.15), ColorMath.FromHsv(cpH, cpS, 1));
        foreach (var g in new[] { cpHue, cpSat, cpVal }) { var a = g == null ? null : g.Tag as Action; if (a != null) a(); }
    }
    FrameworkElement CustomColorPicker(string curTint)
    {
        if (cpShownFor != curTint)
        {   // start from the folder's current custom color (keep the chosen hue for grays)
            cpShownFor = curTint;
            if (curTint.Length > 0) { double h, sa, v; ColorMath.ToHsv(Gfx.Parse(curTint), out h, out sa, out v); if (sa > 0.01) cpH = h; cpS = sa; cpV = Math.Max(0.15, v); }
        }
        var box = new Border { Background = new SolidColorBrush(W(0x0E)), CornerRadius = new CornerRadius(14), Padding = new Thickness(14, 10, 14, 12), Margin = new Thickness(0, 4, 0, 2), Tag = "custom-color", MaxWidth = 520, HorizontalAlignment = HorizontalAlignment.Left };
        var sp = new StackPanel();
        sp.Children.Add(UI.Lbl(L.T("צבע מותאם אישית"), 13, true, 0.85));
        Action<string> lab = t => { var l = UI.Lbl(t, 12, false, 0.6); l.Margin = new Thickness(0, 6, 0, 0); sp.Children.Add(l); };
        lab(L.T("גוון"));
        sp.Children.Add(ColorTrack(() => Grad(Color.FromRgb(255, 0, 0), Color.FromRgb(255, 255, 0), Color.FromRgb(0, 255, 0), Color.FromRgb(0, 255, 255), Color.FromRgb(0, 0, 255), Color.FromRgb(255, 0, 255), Color.FromRgb(255, 0, 0)),
            () => cpH / 360.0, f => { cpH = f * 360.0; PaintPicker(); }, out cpHueFill, out cpHueKnob, out cpHue));
        cpHue.Tag = (Action)(() => { double w = Math.Max(1, cpHue.ActualWidth - 18); cpHueKnob.Margin = new Thickness(cpH / 360.0 * w, 0, 0, 0); });
        lab(L.T("רוויה"));
        sp.Children.Add(ColorTrack(() => Brushes.Gray, () => cpS, f => { cpS = f; PaintPicker(); }, out cpSatFill, out cpSatKnob, out cpSat));
        lab(L.T("בהירות"));
        sp.Children.Add(ColorTrack(() => Brushes.Gray, () => (cpV - 0.15) / 0.85, f => { cpV = 0.15 + f * 0.85; PaintPicker(); }, out cpValFill, out cpValKnob, out cpVal));
        var row = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        cpPreview = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(17), BorderBrush = Brushes.White, BorderThickness = new Thickness(2), Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, Tag = "custom-preview" };
        row.Children.Add(cpPreview);
        cpHex = new TextBox { Width = 110, MaxLength = 7, FontSize = 14, Padding = new Thickness(8, 5, 8, 5), VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight, Tag = "custom-hex",
            FontFamily = Glass.Face("Consolas, Segoe UI") };
        cpHex.Text = CustomPickerHex;
        cpHex.KeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; ApplyCustomHex(cpHex.Text); } };
        row.Children.Add(cpHex);
        var ap = UI.Btn(rd, L.T("החל צבע"), Accent, Colors.White); ap.Padding = new Thickness(16, 7, 16, 7); ap.Margin = new Thickness(8, 0, 0, 0); ap.VerticalAlignment = VerticalAlignment.Center; ap.Tag = "custom-apply";
        ap.Click += (s, e) => { string typed = cpHex.Text == null ? "" : cpHex.Text.Trim(); if (typed.Length > 0 && !string.Equals(ColorMath.ParseHex(typed), cpShownFor ?? "", StringComparison.OrdinalIgnoreCase) && ColorMath.ParseHex(typed) != CustomPickerHex) ApplyCustomHex(typed); else ApplyCustomPicker(); };
        row.Children.Add(ap);
        sp.Children.Add(row);
        cpHexErr = UI.Lbl(L.T("קוד צבע לא תקין. לדוגמה: #0A84FF"), 12, false, 1); cpHexErr.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x7A, 0x70)); cpHexErr.Margin = new Thickness(0, 6, 0, 0); cpHexErr.Visibility = Visibility.Collapsed;
        sp.Children.Add(cpHexErr);
        box.Child = sp;
        PaintPicker();
        return box;
    }

    // tint / badge: null = keep. Saved at once for a saved folder (the host redraws its widget from the folder json); a new folder keeps it until Save
    public void SetLook(string tint, string badge)
    {
        if (cur == null) return;
        if (tint != null) cur.tint = FolderLook.NormTint(tint);
        if (badge != null) cur.badge = FolderLook.NormBadge(badge);
        bool saved = false;
        if (!newIds.Contains(cur.id))
        {
            var fresh = Store.Load(cur.id);
            if (fresh != null)
            {
                fresh.tint = cur.tint; fresh.badge = cur.badge;
                try { Store.Regenerate(fresh); cur.ico = fresh.ico; cur.shortcut = fresh.shortcut; saved = true; } catch (Exception ex) { Crash.Log("SetLook", ex); }
            }
        }
        if (!saved) MarkDirty();
        else if (statusTxt != null && !dirty) { statusTxt.Text = L.T("נשמר. האייקון בשולחן העבודה עודכן ✓"); statusTxt.Foreground = new SolidColorBrush(Color.FromRgb(0x6C, 0xE6, 0x8A)); }
        if (lookHost != null) lookHost.Child = LookCard();
        RefreshPreview(); BuildSide();
        if (saved) HostApp.NotifyFolderChanged(cur.id);   // desktop widget + popup update immediately
    }
    public void SortCur(bool byUse)
    {
        if (cur == null || cur.apps.Count < 2) return;
        if (!newIds.Contains(cur.id)) FolderSort.MergeUses(cur, Store.Load(cur.id));
        if (byUse) FolderSort.ByMostUsed(cur); else FolderSort.ByName(cur);
        if (newIds.Contains(cur.id)) { MarkDirty(); BuildApps(); BuildSide(); return; }
        BuildApps();
        if (!Save()) MarkDirty();
    }

    void RefreshPreview()
    {
        if (previewImg != null) previewImg.Source = FolderLook.Render(256, cur, st.accent);
        if (appsCount != null) appsCount.Text = L.T("אפליקציות (") + cur.apps.Count + ")";
    }

    void BuildApps()
    {
        if (appsPanel == null || cur == null) return;
        appsPanel.Children.Clear();
        RefreshPreview();
        bool filtering = !AppSearch.IsBlank(folderQuery);
        var vis = AppSearch.VisibleApps(cur, folderQuery);
        bool nameMatch = filtering && AppSearch.Contains(cur.name, folderQuery);
        if (cur.apps.Count == 0 && (!filtering || nameMatch))
        {
            var t = UI.Lbl(L.T("התיקייה ריקה. הוסף אפליקציות מתפריט התחל או מקבצים."), 14.5, false, 0.5); t.Margin = new Thickness(4, 14, 0, 0); appsPanel.Children.Add(t);
            return;
        }
        if (vis.Count == 0)
        {
            var t = UI.Lbl(L.T("אין תוצאות לחיפוש"), 14.5, false, 0.6); t.Margin = new Thickness(4, 14, 0, 0); t.Tag = "search-empty"; appsPanel.Children.Add(t);
            return;
        }
        bool partial = vis.Count != cur.apps.Count;
        bool showEvery = filtering && (AppSearch.Contains(cur.name, folderQuery) || AppSearch.Similar(folderQuery, new string[] { cur.name })) && vis.Count == cur.apps.Count;
        bool sawAppName = false, appBandPlaced = false;
        string sym = "Segoe Fluent Icons, Segoe MDL2 Assets";
        for (int n = 0; n < vis.Count; n++)
        {
            int idx = vis[n]; var a = cur.apps[idx];
            if (filtering && !showEvery)
            {
                bool byName = AppSearch.Contains(a.name, folderQuery);
                if (!byName && sawAppName && !appBandPlaced)
                {
                    appBandPlaced = true;
                    var band = UI.Lbl(L.T("נמצא בתיאור או בטקסט"), 12.5, true, 0.55);
                    band.Tag = "search-band"; band.Margin = new Thickness(4, 8, 4, 6); band.FlowDirection = L.Flow;
                    appsPanel.Children.Add(band);
                }
                if (byName) sawAppName = true;
            }
            var row = new Border { Background = new SolidColorBrush(W(0x14)), CornerRadius = new CornerRadius(16), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 8, 8) };
            var g = new Grid();
            for (int c = 0; c < 5; c++) g.ColumnDefinitions.Add(new ColumnDefinition { Width = c == 1 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
            var im = new System.Windows.Controls.Image { Width = 44, Height = 44, Source = IconCache.ForApp(a) };
            RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
            g.Children.Add(im);
            var nb = new TextBox { Text = a.name, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = a.path };
            nb.GotFocus += (s, e) => nb.Background = new SolidColorBrush(W(0x1E));
            nb.LostFocus += (s, e) => nb.Background = Brushes.Transparent;
            nb.TextChanged += (s, e) => { if (a.name != nb.Text) { a.name = nb.Text; MarkDirty(); } };
            Grid.SetColumn(nb, 1); g.Children.Add(nb);
            Func<string, int, bool, Action, bool, Button> Mk = (glyph, col, enabled, act, danger) =>
            {
                var b = new Button { Content = new TextBlock { Text = glyph, FontFamily = Glass.Face(sym), FontSize = 14 }, Style = (Style)rd["Btn"],
                    Padding = new Thickness(11, 9, 11, 9), Margin = new Thickness(4, 0, 0, 0), IsEnabled = enabled,
                    Background = new SolidColorBrush(danger ? Color.FromArgb(0x30, 0xFF, 0x45, 0x3A) : W(0x24)), Foreground = new SolidColorBrush(danger ? Color.FromRgb(0xFF, 0x7A, 0x70) : Colors.White) };
                b.Click += (s, e) => act(); Grid.SetColumn(b, col); g.Children.Add(b); return b;
            };
            Mk("\uE70E", 2, !partial && idx > 0, () => { var t = cur.apps[idx]; cur.apps.RemoveAt(idx); cur.apps.Insert(idx - 1, t); MarkDirty(); BuildApps(); BuildSide(); }, false);
            Mk("\uE70D", 3, !partial && idx < cur.apps.Count - 1, () => { var t = cur.apps[idx]; cur.apps.RemoveAt(idx); cur.apps.Insert(idx + 1, t); MarkDirty(); BuildApps(); BuildSide(); }, false);
            Mk("\uE711", 4, true, () => { Items.Detach(a); cur.apps.Remove(a); MarkDirty(); if (a.moved && !newIds.Contains(cur.id)) Save(); BuildApps(); BuildSide(); }, true);
            row.Child = g; appsPanel.Children.Add(row); RowDrag(row, a);
        }
    }

    void AddFromStart()
    {
        var dlg = new PickerWindow(this, st, L.T("הוספה מתפריט התחל"), L.T("חיפוש אפליקציה…"), L.T("הוסף"), L.T("ביטול"));
        if (dlg.ShowDialog() == true)
        {
            foreach (var p in dlg.Result) cur.apps.Add(new AppCfg { name = p.Name, path = p.Path });
            MarkDirty(); BuildApps(); BuildSide();
        }
    }
    void AddFromFiles()
    {
        var d = new OpenFileDialog { Multiselect = true, Title = L.T("בחר אפליקציות או קיצורי דרך"), Filter = L.T("אפליקציות וקיצורים|*.exe;*.lnk;*.url|כל הקבצים|*.*") };
        if (d.ShowDialog(this) == true)
        {
            foreach (var f in d.FileNames) cur.apps.Add(new AppCfg { name = System.IO.Path.GetFileNameWithoutExtension(f), path = f });
            MarkDirty(); BuildApps(); BuildSide();
        }
    }

    // ---- drag & drop
    void MakeDrop(UIElement el, Func<FolderCfg> target, Action<bool> hi)
    {
        el.AllowDrop = true;
        DragEventHandler over = (s, e) =>
        {
            bool item = Items.HasItem(e.Data); var f = target(); string sid = null;
            if (item) Items.ParseItem(e.Data, out sid);
            bool ok = f != null && (item || Items.HasFiles(e.Data)) && !(item && sid == f.id);
            e.Effects = ok ? (item ? DragDropEffects.Move : DragDropEffects.Copy) : DragDropEffects.None;
            hi(ok); e.Handled = true;
        };
        el.DragEnter += over; el.DragOver += over;
        el.DragLeave += (s, e) => hi(false);
        el.Drop += (s, e) => { hi(false); var f = target(); if (f != null) DropInto(f, e); e.Handled = true; };
    }
    void DropInto(FolderCfg f, DragEventArgs e)
    {
        int added = 0;
        if (Items.HasItem(e.Data))
        {
            string sid; var it = Items.ParseItem(e.Data, out sid); if (it == null) return;
            if (sid == f.id || (f.locked && !LockedVault.IsUnlocked(f.id))) { Items.Mark("keep"); return; }
            if (Items.Adopt(f, it)) added = 1;
            Items.Mark("move"); e.Effects = DragDropEffects.Move;
        }
        else if (Items.HasFiles(e.Data) && f.locked)
        {   // v0.11.1: encrypted in the background (password first when it is locked)
            var lp = Items.Paths(e.Data); string lid = f.id; e.Effects = DragDropEffects.Copy;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => LockedDesk.EncryptInto(this, lid, lp, L.T("גררת קבצים לתיקייה נעולה. הקלד את הסיסמה כדי להצפין אותם."), null)));
            return;
        }
        else if (Items.HasFiles(e.Data)) { added = Items.AddPaths(f, Items.Paths(e.Data)).Count; e.Effects = DragDropEffects.Copy; }
        if (added == 0) return;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() =>
        {
            if (newIds.Contains(f.id)) MarkDirty();
            else { try { Store.Regenerate(f); } catch { } if (f == cur) dirty = false; }
            BuildSide(); if (f == cur) { BuildApps(); }
            if (statusTxt != null && f == cur) { statusTxt.Text = L.T("＋ נוספו ") + added + L.T(" פריטים"); statusTxt.Foreground = new SolidColorBrush(Color.FromRgb(0x6C, 0xE6, 0x8A)); }
        }));
    }
    void RowDrag(Border row, AppCfg a)
    {
        bool pressed = false; Point o = new Point();
        row.PreviewMouseLeftButtonDown += (s, e) =>
        {
            var d = e.OriginalSource as DependencyObject;
            while (d != null && d != row) { if (d is TextBox || d is Button) return; d = VisualTreeHelper.GetParent(d); }
            pressed = true; o = e.GetPosition(this);
        };
        row.PreviewMouseLeftButtonUp += (s, e) => pressed = false;
        row.PreviewMouseMove += (s, e) =>
        {
            if (!pressed || e.LeftButton != MouseButtonState.Pressed) return;
            var p = e.GetPosition(this); if (Math.Abs(p.X - o.X) < 6 && Math.Abs(p.Y - o.Y) < 6) return;
            pressed = false; row.Opacity = 0.4;
            var f = cur; var r = Items.Drag(row, f, a); row.Opacity = 1;
            if (r == DragOutcome.Remove) { f.apps.Remove(a); MarkDirty(); if (!newIds.Contains(f.id)) Save(); BuildApps(); BuildSide(); }
            else if (r == DragOutcome.Keep) { MarkDirty(); BuildApps(); BuildSide(); }
        };
        row.AllowDrop = true;
        DragEventHandler over = (s, e) =>
        {
            bool item = Items.HasItem(e.Data);
            e.Effects = (item || Items.HasFiles(e.Data)) ? (item ? DragDropEffects.Move : DragDropEffects.Copy) : DragDropEffects.None;
            e.Handled = true;
        };
        row.DragEnter += over; row.DragOver += over;
        row.Drop += (s, e) =>
        {
            e.Handled = true;
            if (Items.HasItem(e.Data))
            {
                string sid; var it = Items.ParseItem(e.Data, out sid);
                if (it != null && sid == cur.id)
                {
                    int from = cur.apps.FindIndex(x => string.Equals(x.path, it.path, StringComparison.OrdinalIgnoreCase)); int to = cur.apps.IndexOf(a);
                    if (from >= 0 && to >= 0 && from != to) { var m = cur.apps[from]; cur.apps.RemoveAt(from); cur.apps.Insert(to, m); }
                    Items.Mark("keep"); MarkDirty(); BuildApps(); BuildSide(); return;
                }
            }
            DropInto(cur, e);
        };
    }
    void SetHost(bool on)
    {
        try
        {
            Store.SetHostMode(on); st = Store.LoadSettings();
            folders.Clear(); folders.AddRange(Nest.DesktopFolders());
            sysNote = on ? L.T("מצב מארח פעיל: התיקיות מוצגות כווידג׳טים על שולחן העבודה ונפתחות בלחיצה אחת. קיצורי הדרך של התיקיות הועברו הצידה ויחזרו כשתכבה.")
                         : L.T("המצב כבוי. קיצורי הדרך של התיקיות חזרו לשולחן העבודה והתוכנה ברקע נסגרה.");
        }
        catch (Exception ex) { sysNote = L.T("שגיאה: ") + ex.Message; }
        BuildSide(); BuildMain();
    }

    // ---- settings
    void SaveSt() { try { StarPrompt.SaveUser(st); } catch { } }

    FrameworkElement Toggle(bool on, Action<bool> cb)
    {
        var track = new Border { Tag = "toggle", Width = 50, Height = 30, CornerRadius = new CornerRadius(15), Cursor = Cursors.Hand, FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center };
        var knob = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Background = Brushes.White, Margin = new Thickness(3), Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 1, Opacity = 0.4 } };
        track.Child = knob;
        Action paint = () => { track.Background = new SolidColorBrush(on ? Accent : W(0x40)); knob.HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left; };
        paint();
        track.MouseLeftButtonUp += (s, e) => { e.Handled = true; on = !on; paint(); cb(on); };
        return track;
    }
    FrameworkElement Segmented(string[] opts, int sel, Action<int> cb, string tag = null)
    {
        var outer = new Border { Tag = tag, Background = new SolidColorBrush(W(0x1C)), CornerRadius = new CornerRadius(12), Padding = new Thickness(3), VerticalAlignment = VerticalAlignment.Center };
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        var cells = new List<Border>(); var texts = new List<TextBlock>();
        int chars = 0; foreach (var o in opts) chars += o.Length; double padX = chars > 34 ? 9 : 14;
        Action paint = () => { for (int i = 0; i < cells.Count; i++) cells[i].Background = i == sel ? new SolidColorBrush(Accent) : Brushes.Transparent; };
        for (int i = 0; i < opts.Length; i++)
        {
            int ix = i;
            var c = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(padX, 7, padX, 7), Cursor = Cursors.Hand, Child = UI.Lbl(opts[i], 13.5, false, 1) };
            ((TextBlock)c.Child).TextWrapping = TextWrapping.NoWrap;
            c.MouseLeftButtonUp += (s, e) => { e.Handled = true; sel = ix; paint(); cb(ix); };
            cells.Add(c); sp.Children.Add(c);
        }
        paint(); outer.Child = sp; return outer;
    }
    FrameworkElement Swatches()
    {
        string[] cols = WelcomeWindow.Accents;
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var ring = new List<Border>();
        Action paint = () => { for (int i = 0; i < cols.Length; i++) ring[i].BorderBrush = string.Equals(cols[i], st.accent, StringComparison.OrdinalIgnoreCase) ? Brushes.White : Brushes.Transparent; };
        for (int i = 0; i < cols.Length; i++)
        {
            string c = cols[i];
            var o = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), BorderThickness = new Thickness(2.5), Margin = new Thickness(3, 0, 3, 0), Cursor = Cursors.Hand, Padding = new Thickness(2.5),
                Child = new Border { CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Gfx.Parse(c)) } };
            o.MouseLeftButtonUp += (s, e) => { if (st.matchWallpaper) WallpaperColors.Disable(st); WallpaperColors.RememberManual(st, c); st.accent = c; SaveSt(); BuildSide(); paint(); newBtn.Background = new SolidColorBrush(Accent); };
            ring.Add(o); sp.Children.Add(o);
        }
        paint(); return sp;
    }
    FrameworkElement SRow(string title, string desc, FrameworkElement ctl, bool last)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 0) };
        sp.Children.Add(UI.Lbl(title, 15.5, true, 1));
        if (desc != null) { var d = UI.Lbl(desc, 12.5, false, 0.55); d.Margin = new Thickness(0, 3, 24, 0); sp.Children.Add(d); }
        FrameworkElement rowEl;
        bool compact = (ctl.Tag as string) == "toggle";   // v0.9.5: only compact switches stay beside the text
        if (compact)
        {
            var g = new Grid { Margin = new Thickness(0, 14, 0, 14) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 220 });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(sp);
            ctl.Margin = new Thickness(12, 0, 0, 0); ctl.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(ctl, 1); g.Children.Add(ctl);
            rowEl = g;
        }
        else
        {   // wide controls (segmented choices, sliders, swatches, buttons) go BELOW the title + description, so the text never gets crushed
            var v = new StackPanel { Margin = new Thickness(0, 14, 0, 14) };
            if (desc != null) { var dd = sp.Children[1] as TextBlock; if (dd != null) dd.Margin = new Thickness(0, 3, 0, 0); }
            v.Children.Add(sp);
            ctl.Margin = new Thickness(0, 10, 0, 0); ctl.HorizontalAlignment = HorizontalAlignment.Left; ctl.VerticalAlignment = VerticalAlignment.Center;
            v.Children.Add(ctl);
            rowEl = v;
        }
        rowEl.Tag = compact ? "srow:side" : "srow:stacked";
        var host = new StackPanel(); host.Children.Add(rowEl);
        if (!last) host.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(W(0x12)) });
        return host;
    }
    FrameworkElement Card(params FrameworkElement[] rows)
    {
        var sp = new StackPanel(); foreach (var r in rows) sp.Children.Add(r);
        return new Border { Background = new SolidColorBrush(W(0x12)), CornerRadius = new CornerRadius(18), Padding = new Thickness(22, 0, 22, 0), Child = sp, Margin = new Thickness(0, 0, 0, 22) };
    }
    // ---- v0.9.5: export / import settings
    string backupNote = ""; bool backupErr; TextBlock backupStatus;
    public Button exportBtn, importBtn;
    public TextBlock BackupStatus { get { return backupStatus; } }
    FrameworkElement BackupRow()
    {
        var col = new StackPanel();
        var wp = new WrapPanel { Orientation = Orientation.Horizontal };
        var ex = UI.Btn(rd, L.T("ייצוא הגדרות"), W(0x2E), Colors.White); ex.Padding = new Thickness(18, 8, 18, 8); ex.Margin = new Thickness(0, 0, 8, 0); ex.Tag = "settings-export";
        var im = UI.Btn(rd, L.T("ייבוא הגדרות"), W(0x2E), Colors.White); im.Padding = new Thickness(18, 8, 18, 8); im.Tag = "settings-import";
        ex.Click += (s, e) => ExportSettingsDialog(); im.Click += (s, e) => ImportSettingsDialog();
        exportBtn = ex; importBtn = im;
        wp.Children.Add(ex); wp.Children.Add(im); col.Children.Add(wp);
        backupStatus = UI.Lbl(backupNote, 12.5, false, 0.8); backupStatus.Margin = new Thickness(0, 8, 0, 0); backupStatus.TextWrapping = TextWrapping.Wrap;
        backupStatus.Foreground = new SolidColorBrush(backupErr ? Color.FromRgb(0xFF, 0x7A, 0x70) : Color.FromRgb(0x6C, 0xE6, 0x8A));
        backupStatus.Visibility = backupNote.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        col.Children.Add(backupStatus);
        return SRow(L.T("ייצוא וייבוא הגדרות"), L.T("שומר את כל ההגדרות בקובץ אחד ומשחזר אותן (למשל אחרי פרמוט או במחשב חדש). בייבוא, מתגי המערכת של המחשב הזה (מצב מארח, השתלטות, הפעלה עם Windows) לא משתנים."), col, true);
    }
    void SetBackupNote(string text, bool err)
    {
        backupNote = text ?? ""; backupErr = err;
        if (backupStatus != null)
        {
            backupStatus.Text = backupNote; backupStatus.Visibility = backupNote.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            backupStatus.Foreground = new SolidColorBrush(err ? Color.FromRgb(0xFF, 0x7A, 0x70) : Color.FromRgb(0x6C, 0xE6, 0x8A));
        }
    }
    void ExportSettingsDialog()
    {
        var dlg = new SaveFileDialog { FileName = SettingsBackup.DefaultFileName, DefaultExt = ".json", Filter = "JSON (*.json)|*.json", AddExtension = true, OverwritePrompt = true };
        if (dlg.ShowDialog(this) != true) return;
        ExportSettingsTo(dlg.FileName);
    }
    public bool ExportSettingsTo(string path)
    {
        try { SettingsBackup.ExportTo(path, st); SetBackupNote(string.Format(L.T("ההגדרות יוצאו בהצלחה: {0}"), System.IO.Path.GetFileName(path)), false); return true; }
        catch (Exception ex) { SetBackupNote(string.Format(L.T("הייצוא נכשל: {0}"), ex.Message), true); return false; }
    }
    void ImportSettingsDialog()
    {
        var dlg = new OpenFileDialog { DefaultExt = ".json", Filter = "JSON (*.json)|*.json|*.*|*.*", CheckFileExists = true, Multiselect = false };
        if (dlg.ShowDialog(this) != true) return;
        ImportSettingsFrom(dlg.FileName);
    }
    // validated import: an invalid file leaves settings.json untouched; a good one is saved and applied at once (language, accent, animations, this page); the host follows settings.json by itself
    public bool ImportSettingsFrom(string path)
    {
        Settings ns;
        try { ns = SettingsBackup.ImportFrom(path); }
        catch (Exception ex) { SetBackupNote(string.Format(L.T("הייבוא נכשל: {0}"), ex.Message), true); return false; }
        st = ns; Motion.Apply(st);
        backupNote = L.T("ההגדרות יובאו והוחלו ✓"); backupErr = false;
        RefreshFromStore(true);
        return true;
    }
    string rateNote = "";
    FrameworkElement RateRow()
    {
        var rates = Motion.Describe();
        string det = rates.Count > 0 ? string.Join("  ·  ", rates.ToArray()) : L.T("לא זוהה");
        var ctl = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        ctl.Children.Add(Segmented(new[] { L.T("סנכרון אוטומטי"), L.T("ידני") }, st.animSync ? 0 : 1, i => { st.animSync = i == 0; Motion.Apply(st); SaveSt(); BuildMain(); }));
        var sync = UI.Btn(rd, L.T("סנכרון עם המסך"), Accent, Colors.White); sync.Margin = new Thickness(10, 0, 0, 0); sync.VerticalAlignment = VerticalAlignment.Center;
        sync.Click += (s, e) =>
        {
            Motion.Refresh(); st.animSync = true; Motion.Apply(st); SaveSt();
            var r2 = Motion.Describe(); rateNote = L.T("סונכרן: ") + (r2.Count > 0 ? string.Join("  ·  ", r2.ToArray()) : L.T("לא זוהה")); BuildMain();
        };
        ctl.Children.Add(sync);
        string desc = L.T("חל על כל האנימציות באפליקציה: פתיחה וסגירה של תיקיות, גלילה, חלון פרטי משחק, מעבר עכבר, גרירה ומעברים. ") + L.T("קצב הרענון של האנימציות. סנכרון אוטומטי מריץ את האנימציות בקצב של המסך המהיר ביותר, כך שהן חלקות בכל המסכים, גם כשיש מסכים בקצבים שונים (למשל 144Hz ו-75Hz).  זוהה: ") + det + (rateNote.Length > 0 ? "\n" + rateNote : "");
        return SRow(L.T("קצב רענון לכל האנימציות") + (st.animSync ? L.T(" (אוטומטי)") : L.T(" (ידני: ") + st.animRate + "Hz)"), desc, ctl, !(!st.animSync));
    }
    FrameworkElement RateManualRow()
    {
        if (st.animSync) return new Border { Height = 0 };
        int[] pre = { 30, 60, 75, 120, 144, 165, 240 };
        int cur = st.animRate <= 0 ? 144 : st.animRate; int sel = Array.IndexOf(pre, cur);
        var val = UI.Lbl(cur + " Hz", 15, true, 1); val.Margin = new Thickness(0, 0, 14, 0); val.VerticalAlignment = VerticalAlignment.Center; val.MinWidth = 62;
        var chips = new List<Border>();
        var sl = MiniSliderLive(30, 360, cur, v => { val.Text = v + " Hz"; }, v => { st.animRate = v; Motion.Apply(st); SaveSt(); BuildMain(); });
        var top = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        top.Children.Add(val); top.Children.Add(sl);
        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        col.Children.Add(top);
        var seg = Segmented(Array.ConvertAll(pre, p => p.ToString()), sel, i => { st.animRate = pre[i]; Motion.Apply(st); SaveSt(); BuildMain(); });
        ((FrameworkElement)seg).Margin = new Thickness(0, 8, 0, 0); col.Children.Add(seg);
        return SRow(L.T("קצב ידני"), L.T("גרור את המחוון או בחר ערך מוכן (30–360Hz). ערך נמוך מקצב המסך נותן אנימציות פחות חלקות, ערך גבוה ממנו לא מוסיף חלקות."), col, true);
    }
    FrameworkElement MiniSliderLive(int min, int max, int val, Action<int> live, Action<int> done)
    {
        double W0 = 200; var host = new Grid { Width = W0 + 30, Height = 30, Background = Brushes.Transparent, Cursor = Cursors.Hand, FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center };
        var track = new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(W(0x30)), Margin = new Thickness(15, 0, 15, 0), VerticalAlignment = VerticalAlignment.Center };
        var fill = new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(Accent), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(15, 0, 0, 0) };
        var knob = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 1, Opacity = 0.4 } };
        host.Children.Add(track); host.Children.Add(fill); host.Children.Add(knob);
        Action<int> set = v => { double x = (v - min) / (double)(max - min) * W0; fill.Width = x; knob.Margin = new Thickness(x + 3, 0, 0, 0); };
        set(val);
        bool drag = false; int last = val;
        Action<Point> move = p => { double x = Math.Max(0, Math.Min(W0, p.X - 15)); last = (int)Math.Round(min + x / W0 * (max - min)); set(last); live(last); };
        host.MouseLeftButtonDown += (s, e) => { drag = true; host.CaptureMouse(); move(e.GetPosition(host)); };
        host.MouseMove += (s, e) => { if (drag) move(e.GetPosition(host)); };
        host.MouseLeftButtonUp += (s, e) => { if (!drag) return; drag = false; host.ReleaseMouseCapture(); done(last); };
        return host;
    }
    // a slider row with its live value next to it; saved when released
    FrameworkElement SliderRow(string title, string desc, int min, int max, int val, Func<int, string> fmt, Action<int> done, bool last)
    {
        var lab = UI.Lbl(fmt(val), 14.5, true, 1); lab.Margin = new Thickness(0, 0, 12, 0); lab.VerticalAlignment = VerticalAlignment.Center; lab.MinWidth = 56; lab.TextAlignment = TextAlignment.Center;
        var sl = MiniSliderLive(min, max, Math.Max(min, Math.Min(max, val)), v => lab.Text = fmt(v), done);
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(lab); row.Children.Add(sl);
        return SRow(title, desc, row, last);
    }
    TextBlock Sec(string t) { var l = UI.Lbl(t, 13, true, 0.55); l.Margin = new Thickness(6, 10, 0, 10); return l; }

    void SetSingleClick(bool on)
    {
        try
        {
            bool dbl = Native.IsDoubleClick();
            if (on) { if (st.origDoubleClick < 0) st.origDoubleClick = dbl ? 1 : 0; Native.SetDoubleClick(false); }
            else { int o = st.origDoubleClick < 0 ? 1 : st.origDoubleClick; Native.SetDoubleClick(o == 1); st.origDoubleClick = -1; }
            SaveSt();
            bool now = !Native.IsDoubleClick();
            sysNote = now ? L.T("פתיחה בלחיצה אחת פעילה. אם משהו לא התעדכן מיד, פתח מחדש את חלון סייר הקבצים.") : L.T("חזר ללחיצה כפולה (המצב המקורי).");
        }
        catch (Exception ex) { sysNote = L.T("שגיאה: ") + ex.Message; }
        BuildMain();
    }

    int settingsPage;   // index into SettingsCatalog (category + sub-category)
    readonly List<double> settingsScroll = new List<double>();
    Border paneBorder;   // content pane of the settings page (selftest)

    // ---- Games category: on/off (also right on its nav button), details window, online art, rescan, and the user's own list (hide / add / remove)
    void SetGamesOn(bool v)
    {
        if (v == st.gamesFolder) { BuildMain(); return; }
        if (!v && !GamesHost.ConfirmOff(this)) { BuildMain(); return; }   // cancelled: the switch goes back on
        st.gamesFolder = v; if (!v) { st.gamesOnlineArt = false; st.gamesNoDetails = false; }
        SaveSt();
        try { GamesHost.Apply(v); } catch (Exception ex) { Crash.Log("games toggle", ex); }
        BuildMain();
    }
    public FrameworkElement GamesNavToggle;   // selftest
    FrameworkElement GameRow(GameInfo g, GamesEngine e)
    {
        bool hidden = e.IsHidden(g.Key), manual = g.Launcher == "Manual";
        var gr = new Grid { Margin = new Thickness(0, 9, 0, 9), Tag = "game-row" };
        gr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        gr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        gr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        gr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ImageSource src = null; try { src = IconCache.ForApp(GamesHost.ToApp(g)); } catch { }
        var im = new Image { Width = 40, Height = 40, Source = src, Margin = new Thickness(0, 0, 12, 0), Opacity = hidden ? 0.45 : 1, VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight };
        RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
        gr.Children.Add(im);
        var tx = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var nm = UI.Lbl(g.Name, 14.5, true, hidden ? 0.5 : 1); nm.TextTrimming = TextTrimming.CharacterEllipsis; tx.Children.Add(nm);
        var sub = UI.Lbl(GamesHost.LauncherLabel(g) + (hidden ? "  ·  " + L.T("מוסתר מהתיקייה") : ""), 11.5, false, 0.5); sub.Margin = new Thickness(0, 2, 0, 0); tx.Children.Add(sub);
        Grid.SetColumn(tx, 1); gr.Children.Add(tx);
        if (manual)
        {
            var rm = UI.Btn(rd, L.T("הסר"), W(0x22), Colors.White); rm.Padding = new Thickness(14, 6, 14, 6); rm.Margin = new Thickness(10, 0, 10, 0); rm.Tag = "game-remove"; rm.VerticalAlignment = VerticalAlignment.Center;
            string key = g.Key; rm.Click += (s, ev) => { try { e.RemoveManual(key); } catch { } BuildMain(); };
            Grid.SetColumn(rm, 2); gr.Children.Add(rm);
        }
        var tg = Toggle(!hidden, v => { try { e.SetHidden(g.Key, !v); } catch { } BuildMain(); });
        tg.ToolTip = L.T("הצג בתיקייה"); tg.Margin = new Thickness(10, 0, 0, 0);
        Grid.SetColumn(tg, 3); gr.Children.Add(tg);
        return gr;
    }
    void AddGameDialog()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Title = L.T("הוסף משחק"), DereferenceLinks = false, CheckFileExists = true, Multiselect = false,
            Filter = L.T("משחק (קובץ הפעלה או קיצור דרך)") + "|*.exe;*.lnk;*.url" };
        bool? ok = null; try { ok = dlg.ShowDialog(this); } catch { }
        if (ok != true) return;
        string err = null; try { err = GamesHost.AddFromFile(dlg.FileName); } catch (Exception ex) { err = ex.Message; }
        if (err != null) Dlg.Info(this, L.T("הוסף משחק"), err);
        BuildMain();
    }
    
    ScrollViewer paneScroll;
    public ScrollViewer folderScroll;   // v0.9.5: scrolls the whole folder settings pane

    TextBlock AboutValue(string text, string tag)
    {
        var val = UI.Lbl(text, 14.5, false, 0.88);
        val.Tag = tag; val.FlowDirection = FlowDirection.LeftToRight; val.TextWrapping = TextWrapping.NoWrap;
        val.Margin = new Thickness(16, 0, 0, 0); val.VerticalAlignment = VerticalAlignment.Center;
        return val;
    }
    FrameworkElement AboutFact(string label, FrameworkElement value)
    {
        var g = new Grid { Margin = new Thickness(0, 11, 0, 11), Tag = "about-fact" };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var lab = UI.Lbl(label, 14.5, true, 0.95); lab.VerticalAlignment = VerticalAlignment.Center;
        g.Children.Add(lab);
        Grid.SetColumn(value, 1); g.Children.Add(value);
        return g;
    }
    TextBlock AboutLink(string text, string url, double size)
    {
        var tb = UI.Lbl(text, size, true, 1);
        tb.Foreground = new SolidColorBrush(Accent); tb.TextDecorations = TextDecorations.Underline; tb.Cursor = Cursors.Hand; tb.Tag = url;
        tb.Margin = new Thickness(0, 0, 16, 6);
        string u = url;
        tb.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; AboutInfo.Open(u); };
        return tb;
    }
    FrameworkElement AboutFoot()
    {
        var box = new StackPanel { Margin = new Thickness(8, 10, 8, 2) };
        var note = UI.Lbl(L.T(AboutInfo.KeyNote), 11, false, 0.4); note.TextAlignment = TextAlignment.Center; note.Tag = "about-note";
        box.Children.Add(note);
        var issues = AboutLink(L.T(AboutInfo.KeyIssues), AboutInfo.IssuesUrl, 11);
        issues.FontWeight = FontWeights.Normal; issues.Foreground = new SolidColorBrush(Color.FromArgb(0x73, 255, 255, 255));
        issues.HorizontalAlignment = HorizontalAlignment.Center; issues.Margin = new Thickness(0, 3, 0, 0);
        box.Children.Add(issues);
        return box;
    }
    void BuildAboutPage(StackPanel sp)
    {
        bool store = AboutInfo.IsStore;
        string ver = AboutInfo.VersionLabel();
        string tag = AboutInfo.TagOf(AboutInfo.VersionCore());
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 8, 6, 16) };
        var img = new System.Windows.Controls.Image { Width = 72, Height = 72, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center, Tag = "about-icon" };
        try { var src = AppIcon.Wpf(); if (src != null) img.Source = src; } catch { }
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        head.Children.Add(img);
        var ht = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var nm = UI.Lbl("DeskPods", 28, true, 1); nm.Tag = "about-name"; ht.Children.Add(nm);
        var vl = UI.Lbl(ver, 14, true, 0.72); vl.Tag = "about-version"; vl.FlowDirection = FlowDirection.LeftToRight; vl.Margin = new Thickness(0, 2, 0, 0); ht.Children.Add(vl);
        head.Children.Add(ht);
        sp.Children.Add(head);

        string cache = store ? "" : AboutInfo.ReadCache();
        string meta = store ? AboutInfo.StoreMetaUtc() : null;
        string kind;
        string iso = AboutInfo.ResolvePublishedUtc(store, tag, cache, null, meta, out kind);
        var pub = AboutValue(AboutInfo.FormatUtcIso(iso), "about-published");
        sp.Children.Add(Card(
            AboutFact(L.T(AboutInfo.KeyInstalled), AboutValue(ver, "about-installed")),
            new Border { Height = 1, Background = new SolidColorBrush(W(0x12)) },
            AboutFact(L.T(AboutInfo.KeyUpdated), AboutValue(AboutInfo.FormatLocal(AboutInfo.LastUpdatedLocal(st, Store.Exe)), "about-updated")),
            new Border { Height = 1, Background = new SolidColorBrush(W(0x12)) },
            AboutFact(L.T(AboutInfo.KeySource), AboutValue(AboutInfo.SourceName(store), "about-source")),
            new Border { Height = 1, Background = new SolidColorBrush(W(0x12)) },
            AboutFact(L.T(AboutInfo.KeyPublished), pub)));

        var credit = new StackPanel { Margin = new Thickness(0, 14, 0, 12) };
        var line = UI.Lbl(L.T(AboutInfo.KeyLicense), 13.5, false, 0.78); line.Tag = "about-license"; credit.Children.Add(line);
        var links = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        links.Children.Add(AboutLink("GitHub", AboutInfo.GitHubUrl, 14));
        links.Children.Add(AboutLink(L.T(AboutInfo.KeyNotes), AboutInfo.ReleasesUrl, 14));
        links.Children.Add(AboutLink("X", AboutInfo.XUrl, 14));
        credit.Children.Add(links);
        var priv = UI.Lbl(L.T(AboutInfo.KeyPrivacy), 13, false, 0.72); priv.Tag = "about-privacy"; priv.Margin = new Thickness(0, 12, 0, 0); credit.Children.Add(priv);
        var plink = AboutLink(L.T(AboutInfo.KeyPrivacyLink), AboutInfo.PrivacyUrl, 13.5); plink.Margin = new Thickness(0, 4, 0, 0); credit.Children.Add(plink);
        var actions = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
        var report = UI.Btn(rd, L.T(AboutInfo.KeyReport), Accent, Colors.White);
        report.Padding = new Thickness(18, 9, 18, 9); report.Margin = new Thickness(0, 0, 10, 8); report.Tag = "about-report"; report.FontSize = 14.5; report.FontWeight = FontWeights.SemiBold;
        report.Click += delegate(object s, RoutedEventArgs e) { AboutInfo.Open(AboutInfo.IssuesUrl); };
        var copy = UI.Btn(rd, L.T(AboutInfo.KeyCopy), Color.FromArgb(0x2E, 255, 255, 255), Colors.White);
        copy.Padding = new Thickness(16, 9, 16, 9); copy.Margin = new Thickness(0, 0, 10, 8); copy.Tag = "about-copy"; copy.FontSize = 14;
        var copied = UI.Lbl("", 13, true, 0.95); copied.Tag = "about-copied"; copied.VerticalAlignment = VerticalAlignment.Center; copied.Margin = new Thickness(0, 0, 0, 8);
        copy.Click += delegate(object s, RoutedEventArgs e)
        {
            bool ok = AboutInfo.CopyText(AboutInfo.DiagnosticText());
            copied.Text = L.T(ok ? AboutInfo.KeyCopied : AboutInfo.KeyCopyFail);
            copied.Foreground = new SolidColorBrush(ok ? Color.FromRgb(0x6C, 0xE6, 0x8A) : Color.FromRgb(0xFF, 0x7A, 0x70));
        };
        actions.Children.Add(report); actions.Children.Add(copy); actions.Children.Add(copied);
        credit.Children.Add(actions);
        var hint = UI.Lbl(L.T(AboutInfo.KeyCopyHint), 12, false, 0.48); hint.Tag = "about-copy-hint"; hint.Margin = new Thickness(0, 2, 0, 0); credit.Children.Add(hint);
        sp.Children.Add(Card(credit));

        if (AboutInfo.ShowSupport())
        {
            var coffee = new Border { Tag = AboutInfo.KofiUrl, Cursor = Cursors.Hand, CornerRadius = new CornerRadius(16), Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 0, 8),
                Background = new SolidColorBrush(Color.FromArgb(0x18, Accent.R, Accent.G, Accent.B)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, Accent.R, Accent.G, Accent.B)), BorderThickness = new Thickness(1) };
            var ct = UI.Lbl(L.T(AboutInfo.KeyKofi), 14.5, false, 1); ct.Foreground = new SolidColorBrush(Accent); ct.TextDecorations = TextDecorations.Underline; ct.Tag = "about-kofi";
            coffee.Child = ct;
            coffee.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; AboutInfo.Open(AboutInfo.KofiUrl); };
            sp.Children.Add(coffee);
        }

        if (!store && kind == AboutInfo.KindGitHubEmbedded && AboutInfo.AllowLiveFetch && !Glass.Offscreen)
        {
            string tagFetch = tag;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate(object _)
            {
                string got = null;
                try { got = AboutInfo.TryFetchPublished(tagFetch); } catch { }
                if (!AboutInfo.IsIsoUtc(got)) return;
                string text = AboutInfo.FormatUtcIso(got);
                try { pub.Dispatcher.BeginInvoke(new Action(delegate { try { pub.Text = text; } catch { } })); } catch { }
            });
        }
    }
    void AddSettingsNav(Panel np)
    {
        RememberAllTabs();
    }

    void FillSettingsBody(StackPanel sp)
    {
        string id = CurrentSubId();
        if (id == "design.color") FillDesignColor(sp);
        else if (id == "design.themes") FillDesignThemes(sp);
        else if (id == "design.size") FillDesignSize(sp);
        else if (id == "appear.hover") FillAppearHover(sp);
        else if (id == "appear.open") FillAppearOpen(sp);
        else if (id == "appear.drag") FillAppearDrag(sp);
        else if (id == "appear.rate") FillAppearRate(sp);
        else if (id == "desk.lang") FillDeskLang(sp);
        else if (id == "desk.host") FillDeskHost(sp);
        else if (id == "desk.win") FillDeskWin(sp);
        else if (id == "sys.backup") FillSysBackup(sp);
        else if (id == "sys.updates") FillSysUpdates(sp);
        else if (id == "sys.reset") FillSysReset(sp);
        else if (id == "games.mode") FillGameMode(sp);
        else if (id == "games.folder") FillGameFolder(sp);
        else if (id == "games.list") FillGameList(sp);
        else if (id == "about.main") FillAbout(sp);
        else if (id == "modules.main") FillModulesPage(sp);
        else FillDesignColor(sp);
        AddSettingsWelcome(sp);
        if (id == "about.main") sp.Children.Add(AboutFoot());
    }

    void BuildSettings() { RenderSettings(); }
    void BuildSettings(bool animate) { RenderSettings(); } // the content pane itself does not fade or slide

}

// ---------------------------------------------------------------- clean reset / uninstall (never deletes files or folders)
static class Uninstall
{
    public static readonly string[] LangKeys = {
        "איפוס Windows והסרה נקייה",
        "מחזיר את אייקוני שולחן העבודה ואת מצב הלחיצה של Windows, מסיר את ההפעלה האוטומטית ועוצר את התוכנה. שום קובץ או תיקייה לא נמחקים.",
        "אפס והסר",
        "הפעולה תחזיר את אייקוני שולחן העבודה של Windows, תחזיר את מצב הלחיצה המקורי (כפולה / אחת), תסיר את ההפעלה האוטומטית ותסגור את DeskPods.\nשום קובץ או תיקייה לא יימחקו, והתיקיות שלך יישארו בשולחן העבודה.\nלהמשיך?",
        "Windows אופס: אייקוני שולחן העבודה חזרו, מצב הלחיצה שוחזר וההפעלה האוטומטית הוסרה. שום קובץ לא נמחק. אפשר למחוק את תיקיית DeskPods ידנית.",
        "טיפ להתחלה: צור את התיקייה הראשונה שלך והפעל את ״מצב מארח״ כדי שהתיקיות יופיעו על שולחן העבודה." };
    // --uninstall [--quiet]: desktop icons back (HideIcons=0), original click mode back, Run\DeskPods removed, host + guard stopped
    public static int Run(bool quiet)
    {
        try { Take.MarkCleanExit(); } catch { }                                   // the guard must not restart the host
        try
        {
            var s = Store.LoadSettings();
            if (s.origDoubleClick >= 0) { Native.SetDoubleClick(s.origDoubleClick == 1); s.origDoubleClick = -1; Store.SaveSettings(s); }
        }
        catch { }
        try { Store.SetHostMode(false); } catch { }                                // folder shortcuts back to the Desktop, Run key removed, host stopped (it restores the icons on exit)
        for (int i = 0; i < 40 && Take.GuardAlive(); i++) Thread.Sleep(100);        // the guard restores the icons and exits by itself
        try { if (Take.Applied) { Take.Restore(); if (Take.Applied) Take.Force(); } } catch { }
        try { Fx.SetAutostart(false); } catch { }
        if (!quiet)
        {
            try { MessageBox.Show(L.T("Windows אופס: אייקוני שולחן העבודה חזרו, מצב הלחיצה שוחזר וההפעלה האוטומטית הוסרה. שום קובץ לא נמחק. אפשר למחוק את תיקיית DeskPods ידנית."), "DeskPods", MessageBoxButton.OK, MessageBoxImage.Information, MessageBoxResult.OK, L.IsRtl ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign : MessageBoxOptions.None); } catch { }
        }
        return 0;
    }
}

// ---------------------------------------------------------------- one host per logged-in user
// Local\ is the current Windows session, which is the logged-in user. The mutex object MUST stay
// referenced for the whole process: a local that is never touched again is collected, its handle
// closes, and the name disappears while this --host is still showing folders and widgets. The next
// launch then believes it is the first one. --selftest and --guard never call ClaimHost / ClaimManager.
static class HostGate
{
    public const string MutexName = "Local\\DeskPodsHost";
    public const string ManagerMutexName = "Local\\DeskPodsManager";
    static Mutex held, managerHeld;
    public static Mutex Held { get { return held; } }
    public static Mutex ManagerHeld { get { return managerHeld; } }

    public static bool TakesHostMutex(string[] a)
    {
        return a != null && a.Length >= 1 && a[0] == "--host";
    }
    // Shortcut / Start Menu / Run (no args) and a person starting "DeskPods.exe --host" should reveal
    // the window that is already open. The guard's "--host --guarded" restart must stay silent.
    public static bool SecondLaunchSignals(string[] a)
    {
        if (a == null || a.Length == 0) return true;
        if (a[0] != "--host") return false;
        for (int i = 1; i < a.Length; i++) if (a[i] == "--guarded") return false;
        return true;
    }
    // A name that cannot collide with a real host, so --selftest can run while DeskPods is open.
    public static string TestName() { return "Local\\DeskPodsSelfTest_" + Guid.NewGuid().ToString("N"); }

    public static bool Exists(string name)
    {
        Mutex open;
        if (!Mutex.TryOpenExisting(name, out open)) return false;
        open.Dispose();
        return true;
    }
    // Owns `name`, or null when another live owner holds it. An abandoned mutex (the previous owner
    // died and left the name behind) is taken over so a dead host does not block the next one forever.
    // Windows mutexes are recursive: a second call on the SAME thread would succeed, so "already
    // running" is decided by createdNew plus a wait from a thread that does not already own it.
    public static Mutex Acquire(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        bool created;
        var m = new Mutex(true, name, out created);
        if (created) return m;
        try
        {
            if (m.WaitOne(0)) return m;
        }
        catch (AbandonedMutexException) { return m; }
        catch { try { m.Dispose(); } catch { } return null; }
        try { m.Dispose(); } catch { }
        return null;
    }
    public static bool ClaimHost()
    {
        var m = Acquire(MutexName);
        if (m == null) return false;
        held = m;
        return true;
    }
    public static bool ClaimManager()
    {
        var m = Acquire(ManagerMutexName);
        if (m == null) return false;
        managerHeld = m;
        return true;
    }
    // Tests root a throwaway mutex in the same static the real host uses.
    public static void Root(Mutex m) { held = m; }
    public static void Release(Mutex m)
    {
        if (m == null) return;
        try { m.ReleaseMutex(); } catch { }
        try { m.Dispose(); } catch { }
        if (object.ReferenceEquals(held, m)) held = null;
        if (object.ReferenceEquals(managerHeld, m)) managerHeld = null;
    }
}

// ---------------------------------------------------------------- entry
static class Program
{
    public static bool IsHost;
    [STAThread]
    static int Main(string[] a)
    {
        // --guard must not JIT the host path: WPF, module DLLs, widgets and icon caches stay unloaded.
        if (ThinGuard.IsGuardArgs(a)) return ThinGuard.Run(a[1]);
        return RunApp(a);
    }
    static int RunApp(string[] a)
    {
        Perf.Init(a); Perf.Mark("main");
        // v0.9.4: multi-core JIT for the long-running modes (never in the one-shot / test modes; never throws)
        if (!(a.Length >= 1 && (a[0] == "--selftest" || a[0] == "--locktest" || a[0] == "--uninstall" || a[0] == "--restore-desktop" || a[0] == "--guard" || a[0] == "--regen" || a[0] == "--migrate" || a[0] == "--make-manager-icon" || a[0] == "--sethost")))
            StartupBoost.EnableJit(Store.Dir, (a.Length >= 1 && a[0] == "--host") ? StartupBoost.HostProfile : StartupBoost.UiProfile);
        if (a.Length >= 2 && a[0] == "--regen") { var f = Store.Load(a[1]); if (f == null) return 1; Store.Regenerate(f); return 0; }
        try { Modules.Boot(); } catch { }
        if (a.Length >= 1 && a[0] == "--migrate") { if (!Modules.Active(Modules.Folders)) return 1; bool ch = RealFolders.SyncAll(); RealFolders.WriteLog(); return ch ? 0 : 2; }
        if (a.Length >= 2 && a[0] == "--make-manager-icon") { Gfx.WriteIco(a[1], s => Gfx.RenderManagerIcon(s)); return 0; }

        if (a.Length >= 1 && a[0] == "--selftest") return SelfTest.Run(a);
        try { if (File.Exists((Store.Exe ?? "") + ".new") && Verify.StartPendingRepair()) { try { Environment.Exit(0); } catch { } return 0; } } catch { }
        if (a.Length >= 1 && a[0] == "--locktest") return Modules.Active(Modules.Locked) ? LockedSelfTest.Cli(a) : 1;
        if (a.Length >= 1 && a[0] == "--exittest") return HardExit.Cli(a);
        if (a.Length >= 1 && a[0] == "--bigtest") return BigTest.Cli(a);
        if (a.Length >= 1 && a[0] == "--storetest") return Modules.Active(Modules.Community) ? StoreTest.Cli(a) : 1;
        if (a.Length >= 1 && a[0] == "--officialshots") return Modules.Active(Modules.Widgets) ? OfficialShots.Cli(a) : 1;
        if (a.Length >= 1 && a[0] == "--storeshots") return Modules.Active(Modules.Widgets) ? OfficialShots.StoreCli(a) : 1;
        if (a.Length >= 1 && a[0] == "--v014shots") return Modules.Active(Modules.Widgets) ? V014Shots.Cli(a) : 1;
        if (a.Length >= 1 && a[0] == "--steamfriendsshot") return Modules.Active(Modules.Widgets) ? SteamFriendsTest.ShotCli(a) : 1;
        if (a.Length >= 1 && a[0] == "--steamfriendscheck") return Modules.Active(Modules.Widgets) ? SteamFriendsTest.CheckCli(a) : 1;
        if (a.Length >= 1 && a[0] == "--layoutaudit") return LayoutAudit.Cli(a);
        if (a.Length >= 2 && a[0] == "--netcheck") return Modules.Active(Modules.Widgets) ? WidgetSelfTest.NetCheck(a[1]) : 1;   // live check of the free data sources (read only)
        if (a.Length >= 1 && a[0] == "--restore-desktop") { Take.Force(); return 0; }
        if (a.Length >= 1 && a[0] == "--uninstall") return Uninstall.Run(a.Contains("--quiet"));
        if (!(a.Length >= 1 && a[0] == "--host")) Take.Watchdog();
        if (a.Length >= 2 && a[0] == "--sethost") { Store.SetHostMode(a[1] == "on"); return 0; }
        // --selftest / --guard / the other one-shot modes already returned. A second --host exits here,
        // before folders, widgets, the tray icon or the guard exist. A person launching it again
        // (shortcut, Start Menu, Run, or DeskPods.exe --host) is shown the window that is already open.
        if (HostGate.TakesHostMutex(a) && !HostGate.ClaimHost())
        {
            if (HostGate.SecondLaunchSignals(a)) { try { Ipc.SignalExisting(); } catch { } }
            return 0;
        }
        if (a.Length == 0 || a[0] == "--host" || a[0] == "--settings" || a[0] == "--folder" || a[0] == "--just-updated") Motion.InstallDefaultRate();   // every animation at the chosen refresh rate
        if (a.Length >= 1 && a[0] == "--host")
        {
            IsHost = true;
            try { File.WriteAllText(System.IO.Path.Combine(Store.Dir, "host.pid"), Process.GetCurrentProcess().Id.ToString()); } catch { }
            Take.ClearExitMarker();
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            Crash.Install(app);
            var host = new HostApp(app);
            bool showUpd = false; try { showUpd = UpdateNotice.Decide(a.Contains("--just-updated")); } catch (Exception ex) { Crash.Log("UpdateNotice", ex); }
            var quit = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\DeskPodsHostQuit");
            ThreadPool.RegisterWaitForSingleObject(quit, (o, to) => app.Dispatcher.BeginInvoke(new Action(() => app.Shutdown())), null, -1, true);
            host.Start();
            app.Exit += (s0, e0) => { try { if (Modules.IsLoaded(Modules.Locked)) LockedDesk.StopWatch(); } catch { } };
            app.Exit += (s0, e0) => { try { if (Modules.IsLoaded(Modules.Locked)) LockedVault.Shutdown(); } catch { } };
            // widgets after the desktop folders are already visible
            app.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                try
                {
                    if (HostApp.AnyLockedFolder() && Modules.Active(Modules.Locked))
                    {
                        LockedVault.Install(app.Dispatcher);
                        LockedVault.AutoLock += lid => { try { var hp = HostApp.Current; if (hp != null && hp.HasPopup(lid)) { var pw = hp.EnsurePopup(lid); if (pw != null && pw.IsOpen) pw.Quit(); } } catch { } };
                    }
                    if (Modules.Active(Modules.Widgets) && HostApp.AnyWidgetWanted()) WidgetHost.Start(app.Dispatcher);
                }
                catch (Exception ex) { Crash.Log("widgets", ex); }
            }));
            app.Exit += (s0, e0) => { try { if (Modules.IsLoaded(Modules.Widgets)) WidgetHost.Stop(); } catch { } };
            Updater.OnAutoFound = u => { if (!Pkg.IsPackaged && !GameMode.Active) Ipc.UpdateBalloon(u); };   // never a popup while a game runs; Store builds never offer a GitHub install
            if (!Pkg.IsPackaged) Updater.StartAuto(app.Dispatcher);   // does nothing (no network) unless Settings.autoUpdate is on; Store builds never check GitHub
            // v0.9.5: no floating corner popup any more; Decide stored the notice and the DeskPods window shows it as an in-app banner
            try { app.Run(); }
            finally { try { Ipc.HideTray(); } catch { } GC.KeepAlive(HostGate.Held); }   // static + KeepAlive: the host mutex cannot be collected
            HardExit.Exit(0); return 0;   // v0.12.3: hooks off first, then end without a second runtime shutdown (that was the 0xc0020001 exit crash)
        }
        if (a.Length >= 1 && a[0].StartsWith("--ui"))
        {
            var tapp = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            string mode = a[0];
            tapp.Dispatcher.BeginInvoke(new Action(() =>
            {
                var killer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(a.Length > 1 ? double.Parse(a[1]) : 12) }; killer.Tick += (s, e) => Environment.Exit(0); killer.Start();
                if (mode == "--uimenu")
                {
                    var l = new List<MItem>();
                    l.Add(new MItem(L.T("פתח"), "\uE8A7", null)); l.Add(new MItem(L.T("הפעל כמנהל"), "\uE7EF", null)); l.Add(MItem.Separator());
                    l.Add(new MItem(L.T("שנה שם"), "\uE8AC", null)); l.Add(new MItem(L.T("שנה סמל"), "\uE91B", null)); l.Add(new MItem(L.T("פתח מיקום קובץ"), "\uE838", null));
                    var mv = new MItem(L.T("העבר לתיקייה"), "\uE8DE", null) { Sub = new List<MItem> { new MItem(L.T("אפליקציות"), "\uE8B7", null), new MItem(L.T("משחקים"), "\uE8B7", null), new MItem(L.T("עבודה"), "\uE8B7", null) } };
                    l.Add(mv); l.Add(new MItem(L.T("הוצא לשולחן העבודה"), "\uE7F4", null)); l.Add(MItem.Separator());
                    l.Add(new MItem(L.T("הסר מהתיקייה"), "\uE74D", null) { Danger = true });
                    var mw = MenuWindow.Open(l, () => Environment.Exit(0)); if (a.Length > 2 && a[2] == "sub") mw.OpenFirstSub();
                }
                else if (mode == "--uidlg") { Dlg.Show(null, L.T("מחיקת תיקייה"), L.T("למחוק את התיקייה \"אפליקציות\"?\nהאייקון שלה בשולחן העבודה יימחק. האפליקציות עצמן לא יושפעו."), new[] { L.T("מחק"), L.T("ביטול") }, -1, 0); Environment.Exit(0); }
                else
                {
                    var f = Store.LoadAll().FirstOrDefault(); var g = new DragGhost(f != null && f.apps.Count > 0 ? IconCache.ForApp(f.apps[0]) : null, 96);
                    g.Begin(); g.SetEffect(DragDropEffects.Copy);
                }
            }));
            tapp.Run(); return 0;
        }
        if (a.Length >= 2 && a[0] == "--folder")
        {
            var cfg = Store.Load(a[1]); if (cfg == null) return 1;
            var extra = a.Skip(2).Where(x => x != "--bench").ToList();
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            if (cfg.locked && extra.Count > 0) { new ToastWindow(L.T("התיקייה נעולה. פתח אותה כדי להוסיף קבצים.")).Show(); var tq = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) }; tq.Tick += (s0, e0) => Environment.Exit(0); tq.Start(); app.Run(); return 0; }
            if (cfg.locked)
            {   // v0.11 (no resident host): ask for the password first
                if (!LockedUi.Unlock(null, cfg)) { Environment.Exit(0); return 0; }
                cfg = Store.Load(a[1]) ?? cfg; app.Exit += (s0, e0) => LockedVault.Shutdown();
            }
            if (extra.Count > 0)
            {   // files dropped onto the desktop shortcut
                var added = Items.AddPaths(cfg, extra);
                if (added.Count > 0) { try { Store.Regenerate(cfg); } catch { } }
                string msg = added.Count > 0 ? (L.T("נוספו ") + added.Count + L.T(" פריטים ל\"") + cfg.name + "\"") : L.T("הפריט כבר נמצא בתיקייה");
                new ToastWindow(msg).Show();
                app.Run();
                Environment.Exit(0); return 0;
            }
            bool created;
            var m = new Mutex(true, "Local\\DeskPods_" + a[1], out created);
            if (!created) return 0;
            var w = new FolderWindow(cfg, false); Perf.Mark("window");
            w.ContentRendered += (s, e) => { Perf.Mark("firstframe"); Perf.Flush(); };
            w.Present();
            app.Run();
            Environment.Exit(0); return 0;
        }
        else
        {
            if (Ipc.EnsureHostAndSignal()) return 0;
            if (!HostGate.ClaimManager()) { Ipc.SignalExisting(); return 0; }
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            bool showUpd = false; if (!Store.HostRunning()) { try { showUpd = UpdateNotice.Decide(a.Contains("--just-updated")); } catch (Exception ex) { Crash.Log("UpdateNotice", ex); } }
            try { WelcomeWindow.RunIfNeeded(); } catch (Exception ex) { Crash.Log("welcome", ex); }   // fresh install only: language + opt-in automatic updates
            try { L.Apply(Store.LoadSettings().language); } catch { }
            var mw = new ManagerWindow(a.Length >= 1 && a[0] == "--settings");
            Ipc.ListenManager(mw);
            app.MainWindow = mw; app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            Updater.OnAutoFound = u => { if (!Pkg.IsPackaged) mw.UpdateFound(u); };
            if (!Pkg.IsPackaged && !Store.HostRunning()) Updater.StartAuto(app.Dispatcher);   // the host runs its own check; Store builds never check GitHub
            if (showUpd) { }   // v0.9.5: shown as an in-app banner inside this window
            try { StarPrompt.StartClock(app.Dispatcher); } catch (Exception ex) { Crash.Log("star prompt", ex); }
            app.Run(mw);
            GC.KeepAlive(HostGate.ManagerHeld);
            Environment.Exit(0); return 0;
        }
    }
}