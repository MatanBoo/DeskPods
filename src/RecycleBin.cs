using System;
using System.IO;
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
    public static void Open() { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "shell:RecycleBinFolder") { UseShellExecute = true }); } catch { } }
}
