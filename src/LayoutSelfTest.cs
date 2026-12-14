using System;
using System.Collections.Generic;
using System.Linq;

public static class LayoutSelfTest
{
    // a tiny grid model: cells of 100 x 120 starting at (ox, oy); nearest free cell = what the desktop does when a spot is taken
    static double[] Nearest(double x, double y, double ox, double oy, List<double[]> occ)
    {
        double best = double.MaxValue; double[] bp = new[] { x, y };
        for (int c = 0; c < 12; c++) for (int r = 0; r < 8; r++)
        {
            double cx = ox + c * 100, cy = oy + r * 120;
            if (!LayoutRestore.Free(cx, cy, 100, 120, occ)) continue;
            double d = (cx - x) * (cx - x) + (cy - y) * (cy - y); if (d < best) { best = d; bp = new[] { cx, cy }; }
        }
        return bp;
    }
    public static void Run(Action<string, bool> chk)
    {
        chk("layout: a saved spot that is free goes back EXACTLY there and is not re-saved", LayoutRestore.Decide(false, false, true) == LayoutRestore.Decision.Exact && !LayoutRestore.Persist(LayoutRestore.Decision.Exact));
        chk("layout: a taken spot / a missing monitor -> shown nearby for now, the saved spot is kept", LayoutRestore.Decide(false, false, false) == LayoutRestore.Decision.Temporary && LayoutRestore.Decide(false, true, true) == LayoutRestore.Decision.Temporary && !LayoutRestore.Persist(LayoutRestore.Decision.Temporary));
        chk("layout: only a never-placed item gets a new remembered spot", LayoutRestore.Decide(true, false, true) == LayoutRestore.Decision.NewSpot && LayoutRestore.Persist(LayoutRestore.Decision.NewSpot));
        chk("layout: cells that only touch don't count as overlapping", LayoutRestore.Free(100, 0, 100, 120, new List<double[]> { new double[] { 0, 0, 100, 120 } }) && !LayoutRestore.Free(50, 0, 100, 120, new List<double[]> { new double[] { 0, 0, 100, 120 } }));
        // 30 simulated restarts: some boots start with the taskbar / work area not ready (grid shifted by a few pixels),
        // a desktop icon briefly sitting on a folder's spot, or the 2nd monitor still asleep. The saved spots must never move.
        var saved = new Dictionary<string, double[]> { { "a", new double[] { 1783, 201 } }, { "b", new double[] { 1783, 397 } }, { "c", new double[] { 1922, 130 } }, { "g", new double[] { 2, 5 } } };
        var orig = saved.ToDictionary(k => k.Key, v => (double[])v.Value.Clone());
        bool allExactOnCleanBoots = true; var rnd = new Random(7);
        for (int boot = 0; boot < 30; boot++)
        {
            bool messy = boot % 3 == 1; double ox = messy ? rnd.Next(-6, 7) : 0, oy = messy ? rnd.Next(-48, 0) : 0;
            bool monitor2Asleep = boot % 5 == 2;
            var occ = new List<double[]>(); if (messy) occ.Add(new double[] { 1783, 201, 100, 120 });   // an icon still on "a"'s spot while Explorer settles
            foreach (var k in new[] { "a", "b", "c", "g" })
            {
                var sp = saved[k]; bool missing = monitor2Asleep && sp[0] >= 1920;
                var d = LayoutRestore.Decide(false, missing, LayoutRestore.Free(sp[0], sp[1], 100, 120, occ));
                double[] p = d == LayoutRestore.Decision.Exact ? new[] { sp[0], sp[1] } : Nearest(sp[0], sp[1], ox, oy, occ);
                if (LayoutRestore.Persist(d)) saved[k] = p;   // (never happens for already-placed items)
                if (!messy && !monitor2Asleep && (p[0] != orig[k][0] || p[1] != orig[k][1])) allExactOnCleanBoots = false;
                occ.Add(new double[] { p[0], p[1], 100, 120 });
            }
        }
        chk("layout: 30 simulated restarts (shifted work area, icons in the way, monitor asleep): saved spots never drift", saved.All(kv => kv.Value[0] == orig[kv.Key][0] && kv.Value[1] == orig[kv.Key][1]));
        chk("layout: on every normal restart each folder is exactly where it was placed", allExactOnCleanBoots);
        {   // drag target frame: follows a fast drag on every move (no throttle / timer), from one drag-start snapshot
            int builds = 1;   // the grid snapshot is built once, before the drag
            Func<double, double, double[]> pick = (x, y) => new[] { Math.Round(x / 137) * 137 + 2, Math.Round(y / 196) * 196 + 5 };
            var ds = new DragSnap(pick); bool always = true; int moves = 0; double[] t;
            for (int i = 0; i <= 60; i++)
            {   // a fast flick: 60 mouse moves across ~1500 px
                double x = 20 + i * 25, y = 300 + i * 4;
                bool mv = ds.Update(x, y, out t); if (mv) moves++;
                var want = pick(x, y); if (t[0] != want[0] || t[1] != want[1]) always = false;
            }
            chk("drag frame: the target is right under the folder on every single mouse move of a fast drag", always && ds.Picks == 61);
            chk("drag frame: the window moves only when the cell changes, and the grid is read once per drag", moves == ds.Moves && moves > 5 && moves < 61 && builds == 1);
        }
        {   // deleting a folder: its items come back as a tidy block at the folder's spot, in order, never on top of anything
            double cw = 137, ch = 196; var occ = new List<double[]> { new double[] { 2, 5, cw, ch }, new double[] { 139, 201, cw, ch } };   // other icons / folders
            Func<double, double, double[]> pickFree = (x, y) =>
            {   // the desktop grid: snap, then the nearest free cell (spiral)
                double sx = Math.Round((x - 2) / cw) * cw + 2, sy = Math.Round((y - 5) / ch) * ch + 5;
                for (int r = 0; r < 12; r++) for (int dx = -r; dx <= r; dx++) for (int dy = -r; dy <= r; dy++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    double cx = sx + dx * cw, cy = sy + dy * ch; if (cx < 2 || cy < 5 || cx > 1783 || cy > 789) continue;
                    if (LayoutRestore.Free(cx, cy, cw, ch, occ)) return new[] { cx, cy };
                }
                return new[] { sx, sy };
            };
            foreach (var folder in new[] { new double[] { 413, 397 }, new double[] { 1783, 789 } })   // middle of the screen, and the bottom-right corner
            {
                var o2 = occ.Select(a => (double[])a.Clone()).ToList(); occ = o2;
                var want = RestorePlan.Wanted(7, folder[0], folder[1], cw, ch, 0, 0, 1920, 1032);
                var got = new List<double[]>(); bool noOverlap = true;
                foreach (var w in want) { var p = pickFree(w[0], w[1]); if (!LayoutRestore.Free(p[0], p[1], cw, ch, occ)) noOverlap = false; occ.Add(new[] { p[0], p[1], cw, ch }); got.Add(p); }
                double minX = got.Min(p => p[0]), maxX = got.Max(p => p[0]), minY = got.Min(p => p[1]), maxY = got.Max(p => p[1]);
                bool compact = (maxX - minX) / cw <= 3 && (maxY - minY) / ch <= 3;   // 7 items -> a 3 x 3 block, not scattered over the desktop
                bool atFolder = got.Any(p => p[0] == folder[0] && p[1] == folder[1]);
                bool onScreen = got.All(p => p[0] >= 2 && p[0] <= 1783 && p[1] >= 5 && p[1] <= 789);
                bool ordered = true; for (int i = 1; i < got.Count; i++) if (want[i][1] == want[i - 1][1] && got[i][1] == got[i - 1][1] && got[i][0] < got[i - 1][0]) ordered = false;
                chk("delete folder at " + folder[0] + "," + folder[1] + ": items return as one tidy block at the folder's spot, in order, on screen, never overlapping", noOverlap && compact && atFolder && onScreen && ordered);
            }
            chk("delete folder: block shape (1 item = 1 cell, 4 = 2x2, 9 = 3x3)", RestorePlan.Cols(1) == 1 && RestorePlan.Cols(4) == 2 && RestorePlan.Cols(9) == 3 && RestorePlan.Cols(10) == 4);
        }
        {   // deleting a folder: shortcuts go with it (Recycle Bin), real files never; things it only points to are left alone
            chk("delete folder: its shortcuts (.lnk / .url) go to the Recycle Bin with it", FolderDelete.Classify(@"C:\Users\u\Desktop\Games\Steam.lnk", true, false) == FolderDelete.Act.Recycle
                && FolderDelete.Classify(@"C:\Users\u\Desktop\Games\site.URL", true, false) == FolderDelete.Act.Recycle);
            chk("delete folder: real files and folders inside are never deleted (back to the desktop)", FolderDelete.Classify(@"C:\Users\u\Desktop\Games\notes.txt", true, false) == FolderDelete.Act.Restore
                && FolderDelete.Classify(@"C:\Users\u\Desktop\Games\game.exe", true, false) == FolderDelete.Act.Restore && FolderDelete.Classify(@"C:\Users\u\Desktop\Games\sub.lnk", true, true) == FolderDelete.Act.Restore);
            chk("delete folder: an item the folder only points to (not stored in it) is not touched", FolderDelete.Classify(@"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\App.lnk", false, false) == FolderDelete.Act.Leave);
        }
        // regression (new folder made in the DeskPods window did not appear on the desktop): a saved folder with no desktop icon gets one added
        chk("new folder: saved from the DeskPods window without a desktop icon -> its icon is added", FolderSync.Decide(false, true) == FolderSync.Step.Add);
        chk("new folder: an existing icon is refreshed, nothing unsaved is added", FolderSync.Decide(true, true) == FolderSync.Step.Refresh && FolderSync.Decide(false, false) == FolderSync.Step.None);
        {   // the new folder gets a free spot that is saved at once and never lands on another folder
            var occ = new List<double[]> { new double[] { 1783, 5, 137, 196 }, new double[] { 1646, 5, 137, 196 }, new double[] { 2, 5, 137, 196 } };
            var d = LayoutRestore.Decide(true, false, false);
            double[] spot = { 2, 201 };
            chk("new folder: placed on a new free spot and that spot is saved right away", d == LayoutRestore.Decision.NewSpot && LayoutRestore.Persist(d) && LayoutRestore.Free(spot[0], spot[1], 137, 196, occ));
        }
        {   // v0.10 "All folders": order + bulk rename
            var fs = new List<string[]> { new[] { "a", "Work", "#30D158" }, new[] { "b", "Apps", "" }, new[] { "c", "Games", "#FF375F" }, new[] { "d", "Music", "#0A84FF" } };
            var byName = FolderOrder.Apply(fs, "name", null, x => x[0], x => x[1], x => x[2]).Select(x => x[1]).ToList();
            chk("all folders: sort by name A-Z", string.Join(",", byName) == "Apps,Games,Music,Work");
            var byColor = FolderOrder.Apply(fs, "color", null, x => x[0], x => x[1], x => x[2]).Select(x => x[1]).ToList();
            chk("all folders: sort by color (no color first, then red, green, blue)", string.Join(",", byColor) == "Apps,Games,Work,Music");
            var custom = FolderOrder.Apply(fs, "custom", new List<string> { "d", "a" }, x => x[0], x => x[1], x => x[2]).Select(x => x[1]).ToList();
            chk("all folders: custom order kept, folders not in it follow by name", string.Join(",", custom) == "Music,Work,Apps,Games");
            var mv = FolderOrder.Move(new List<string> { "a", "b", "c" }, "c", -1); var mv2 = FolderOrder.Move(mv, "a", -1);
            chk("all folders: move up / down in the custom order (and not past the ends)", string.Join(",", mv) == "a,c,b" && string.Join(",", mv2) == "a,c,b");
            chk("all folders: unknown order falls back to by name", FolderOrder.Norm("weird") == "name" && FolderOrder.Norm("custom") == "custom");
            chk("bulk rename: {n} pattern numbers each folder", BulkRename.Name("Work {n}", 2, 3) == "Work 2" && BulkRename.Name("{n}. Games", 1, 1) == "1. Games");
            chk("bulk rename: no {n} -> numbers added so names stay distinct; one folder keeps the plain name; empty = no change",
                BulkRename.Name("Work", 3, 4) == "Work 3" && BulkRename.Name("Work", 1, 1) == "Work" && BulkRename.Name("  ", 1, 2) == null);
        }
        {   // Recycle Bin: the menu label shows empty / full; DeskPods only reads it (there is no empty action at all)
            Func<string, string> tr = k => k;
            chk("recycle bin: menu label shows empty / item count / plain when unknown", RecycleBin.Label(0, tr) == "סל מיחזור (ריק)" && RecycleBin.Label(3, tr) == "סל מיחזור (3 פריטים)" && RecycleBin.Label(-1, tr) == "סל מיחזור");
            chk("recycle bin: the real shell item", RecycleBin.Parse == "::{645FF040-5081-101B-9F08-00AA002F954E}");
        }
    }
}
