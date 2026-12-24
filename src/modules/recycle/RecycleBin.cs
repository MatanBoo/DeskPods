using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;

// ---------------------------------------------------------------- the Recycle Bin (read-only helpers): how full it is, open it, a shortcut to it
// DeskPods NEVER empties the Recycle Bin. There is deliberately no "empty" action anywhere.
static class RecycleBin
{
    public const string Clsid = "{645FF040-5081-101B-9F08-00AA002F954E}";
    public const string Parse = "::" + Clsid;
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct SHQUERYRBINFO { public int cbSize; public long i64Size; public long i64NumItems; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBin(string root, ref SHQUERYRBINFO info);
    // number of items in the Recycle Bin on all drives (-1 = unknown); read-only
    public static long Count()
    {
        try { var i = new SHQUERYRBINFO { cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO)) }; return SHQueryRecycleBin(null, ref i) == 0 ? i.i64NumItems : -1; } catch { return -1; }
    }
    // pure: the menu label with its state
    public static string Label(long count, Func<string, string> tr)
    {
        string n = tr("סל מיחזור");
        if (count < 0) return n;
        if (count == 0) return n + " (" + tr("ריק") + ")";
        return n + " (" + string.Format(tr("{0} פריטים"), count) + ")";
    }
    // v0.13.2: the Recycle Bin is dragged into folders like any shortcut (no Settings option anymore).
    // A DeskPods shortcut to it is "Recycle Bin.lnk" in any of the 9 languages (Windows may add " (2)").
    public static bool IsShortcut(string path)
    {
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return false;
        string n = Regex.Replace(Path.GetFileNameWithoutExtension(path), @"\s*\(\d+\)$", "").Trim();
        return L.All("סל מיחזור").Concat(new[] { "Recycle Bin" }).Any(x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase));
    }
    public static Func<bool> InFolderOverride;   // tests
    static DateTime inAt = DateTime.MinValue; static bool inVal;
    // pure rule (tested): the bin tile is on DeskPods' desktop unless it was moved into a folder (so it can never get lost)
    public static bool OnDesktop(bool inFolder) { return !inFolder; }
    public static bool InAnyFolder()
    {
        if (InFolderOverride != null) return InFolderOverride();
        if ((DateTime.UtcNow - inAt).TotalSeconds < 3) return inVal;
        bool v = false;
        try { v = Store.LoadAll().Any(f => f.apps != null && f.apps.Any(a => a != null && IsShortcut(a.path) && File.Exists(a.path))); } catch { }
        inVal = v; inAt = DateTime.UtcNow; return v;
    }
    public static void Invalidate() { inAt = DateTime.MinValue; }
    // a real shortcut to the bin inside the folder's directory (nothing is moved or deleted)
    public static bool AddToFolder(FolderCfg f, bool sync = true)
    {
        try
        {
            if (f == null || string.IsNullOrEmpty(f.dir) || !Directory.Exists(f.dir)) return false;
            if (f.apps != null && f.apps.Any(a => a != null && IsShortcut(a.path) && File.Exists(a.path))) return true;
            if (Directory.GetFiles(f.dir, "*.lnk").Any(IsShortcut)) return true;
            var lnk = Store.UniquePath(f.dir, L.T("סל מיחזור") + ".lnk");
            if (!ShellLinkW.CreateForItem(lnk, Parse, "DeskPods: Recycle Bin")) return false;
            if (sync) { try { RealFolders.SyncAll(); } catch { } }
            Invalidate(); return true;
        }
        catch (Exception ex) { Crash.Log("RecycleBin.AddToFolder", ex); return false; }
    }
    public static void Open() { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "shell:RecycleBinFolder") { UseShellExecute = true }); } catch { } }
}
