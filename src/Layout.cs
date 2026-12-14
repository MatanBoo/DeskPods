using System;
using System.Collections.Generic;
using System.Linq;

// ---------------------------------------------------------------- desktop folders keep their exact place across restarts
// A saved spot is the user's choice and is only changed by the user (drag / an explicit move). The automatic layout at startup
// (Explorer, the taskbar, monitors and DPI may still be settling) never rewrites it: when the saved spot is free and on a connected
// monitor the item goes there EXACTLY (no re-snapping, so no rounding drift); when something is in the way or its monitor is missing,
// the item is shown in the nearest free spot for now and its saved spot is kept, so it returns there on the next layout pass.
public static class LayoutRestore
{
    public enum Decision { Exact, Temporary, NewSpot }
    public static Decision Decide(bool fresh, bool monitorMissing, bool savedSpotFree)
    {
        if (fresh) return Decision.NewSpot;                     // never placed before: pick a free spot and remember it
        if (!monitorMissing && savedSpotFree) return Decision.Exact;
        return Decision.Temporary;                              // shown elsewhere for now, the saved spot is NOT overwritten
    }
    public static bool Persist(Decision d) { return d == Decision.NewSpot; }
    // two cells overlap (a hair of tolerance so neighbours that only touch don't count)
    public static bool Overlaps(double ax, double ay, double aw, double ah, double bx, double by, double bw, double bh)
    {
        const double t = 0.5;
        return ax < bx + bw - t && bx < ax + aw - t && ay < by + bh - t && by < ay + ah - t;
    }
    public static bool Free(double x, double y, double w, double h, IEnumerable<double[]> occupied)
    {
        foreach (var o in occupied ?? new double[0][]) if (o != null && o.Length >= 4 && Overlaps(x, y, w, h, o[0], o[1], o[2], o[3])) return false;
        return true;
    }
}

// what the desktop host does when the DeskPods window saved a folder: refresh its icon, or add a new icon for a brand-new folder
public static class FolderSync
{
    public enum Step { None, Refresh, Add }
    public static Step Decide(bool hasWidget, bool savedOnDisk)
    {
        if (!savedOnDisk) return Step.None;
        return hasWidget ? Step.Refresh : Step.Add;
    }
}

// drag target tracking (pure): the target cell is picked on EVERY mouse move from a snapshot taken at drag start; the frame moves only when the cell changes
public class DragSnap
{
    readonly Func<double, double, double[]> pick; double lx = double.NaN, ly = double.NaN;
    public int Picks, Moves;
    public DragSnap(Func<double, double, double[]> pick) { this.pick = pick; }
    public bool Update(double x, double y, out double[] target)
    {
        target = pick(x, y); Picks++;
        if (target == null) return false;
        if (target[0] == lx && target[1] == ly) return false;
        lx = target[0]; ly = target[1]; Moves++; return true;
    }
}

// deleting a folder: its items come back as one tidy block at the folder's spot (pure planning; the desktop grid snaps each wanted cell)
public static class RestorePlan
{
    public static int Cols(int n) { return n <= 1 ? 1 : (int)Math.Ceiling(Math.Sqrt(n)); }
    // wanted top-left of item i (folder order = reading order). The block grows right / down from the folder, or left / up when the
    // folder sits near the right / bottom edge of its monitor's work area (bl, bt, br, bb), so it stays on that screen.
    public static double[][] Wanted(int n, double ox, double oy, double cw, double ch, double bl, double bt, double br, double bb)
    {
        int cols = Cols(n), rows = (n + cols - 1) / Math.Max(1, cols);
        bool left = ox + cols * cw > br && ox - (cols - 1) * cw >= bl;
        bool up = oy + rows * ch > bb && oy - (rows - 1) * ch >= bt;
        var r = new double[n][];
        int skip = up ? cols * rows - n : 0;   // growing up: the short row goes on top, so the last item sits on the folder's own cell
        for (int i = 0; i < n; i++)
        {
            int k = i + skip, c = k % cols, w = k / cols;
            double x = left ? ox - (cols - 1 - c) * cw : ox + c * cw;
            double y = up ? oy - (rows - 1 - w) * ch : oy + w * ch;
            r[i] = new[] { x, y };
        }
        return r;
    }
}

// deleting a folder (pure): its shortcuts go to the Recycle Bin with it; real files are never deleted (they go back to the desktop);
// items the folder only points to (not stored in the folder) are left alone, and no shortcut target is ever touched
public static class FolderDelete
{
    public enum Act { Recycle, Restore, Leave }
    public static bool IsShortcut(string path)
    {
        if (string.IsNullOrEmpty(path)) return false;
        string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
        return ext == ".lnk" || ext == ".url";
    }
    // owned = the file lives in the folder (its Desktop directory, or moved into DeskPods when it was added); isDir = a real directory
    public static Act Classify(string path, bool owned, bool isDir)
    {
        if (!owned || string.IsNullOrEmpty(path)) return Act.Leave;
        if (!isDir && IsShortcut(path)) return Act.Recycle;
        return Act.Restore;
    }
}

// ---------------------------------------------------------------- v0.10 "All folders": list order + bulk rename (pure, tested on Linux)
static class FolderOrder
{
    public static string Norm(string mode) { return mode == "color" || mode == "custom" ? mode : "name"; }
    // hue (rotated so all reds are first) of "#RRGGBB"; -1 = no color (those come first, then by hue)
    public static double Hue(string hex)
    {
        if (string.IsNullOrEmpty(hex) || hex.Length != 7 || hex[0] != '#') return -1;
        int v; if (!int.TryParse(hex.Substring(1), System.Globalization.NumberStyles.HexNumber, null, out v)) return -1;
        double r = ((v >> 16) & 255) / 255.0, g = ((v >> 8) & 255) / 255.0, b = (v & 255) / 255.0;
        double mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), d = mx - mn;
        if (d < 1e-9) return 0;
        double h = mx == r ? ((g - b) / d) % 6 : mx == g ? (b - r) / d + 2 : (r - g) / d + 4;
        h *= 60; if (h < 0) h += 360; return (h + 30) % 360;   // pinkish reds sit with the reds at the start
    }
    public static List<T> Apply<T>(IEnumerable<T> items, string mode, IList<string> custom, Func<T, string> id, Func<T, string> name, Func<T, string> tint)
    {
        var cmp = StringComparer.CurrentCultureIgnoreCase; mode = Norm(mode);
        var byName = items.OrderBy(x => name(x) ?? "", cmp).ToList();
        if (mode == "color") return byName.OrderBy(x => Hue(tint(x))).ThenBy(x => name(x) ?? "", cmp).ToList();
        if (mode == "custom")
        {   // the saved order first; folders not in it yet (new ones) follow by name
            var pos = new Dictionary<string, int>(); if (custom != null) for (int i = 0; i < custom.Count; i++) if (custom[i] != null && !pos.ContainsKey(custom[i])) pos[custom[i]] = i;
            return byName.OrderBy(x => { int p; return pos.TryGetValue(id(x) ?? "", out p) ? p : int.MaxValue; }).ToList();
        }
        return byName;
    }
    // move one id up (-1) or down (+1) in the full current order; returns the new custom list
    public static List<string> Move(IList<string> order, string id, int delta)
    {
        var l = order.ToList(); int i = l.IndexOf(id), j = i + delta;
        if (i < 0 || j < 0 || j >= l.Count) return l;
        l.RemoveAt(i); l.Insert(j, id); return l;
    }
}
static class BulkRename
{
    // "Work {n}" -> "Work 1", "Work 2"…; without {n} and more than one folder a number is added so names stay distinct
    public static string Name(string pattern, int n, int total)
    {
        var p = (pattern ?? "").Trim(); if (p.Length == 0) return null;
        if (p.Contains("{n}")) return p.Replace("{n}", n.ToString()).Trim();
        return total > 1 ? p + " " + n : p;
    }
}
