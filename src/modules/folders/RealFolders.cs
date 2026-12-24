using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

// ---------------------------------------------------------------- app folders backed by REAL directories in the Desktop
// every app folder is  <Desktop>\<name>\  + a hidden ".deskpods.json" marker (the pre-rename ".matanfolder.json" is still recognised and renamed on first read) {"id":...}; its apps are the real files / .lnk inside it.
// folders\<id>.json keeps only metadata (widget position, order, custom names/icons) and "dir".
static class RealFolders
{
    public const string MarkerName = ".deskpods.json";
    public const string LegacyMarkerName = ".matanfolder.json";   // backward compatibility: markers written before the DeskPods rename
    public static string Root;                       // selftest override (a throwaway dir in %TEMP%); null = the user's Desktop
    public static string DeskDir { get { return Root ?? Store.Desktop; } }
    public static string PublicDesk { get { return Root != null ? null : Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory); } }
    public static readonly List<string> Log = new List<string>();
    static JavaScriptSerializer js = new JavaScriptSerializer();
    static bool Same(string a, string b) { return string.Equals((a ?? "").TrimEnd('\\'), (b ?? "").TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); }
    static string Parent(string p) { try { return System.IO.Path.GetDirectoryName(p.TrimEnd('\\')); } catch { return null; } }
    static bool Exists(string p) { return !string.IsNullOrEmpty(p) && (File.Exists(p) || Directory.Exists(p)); }
    static void Note(string s) { lock (Log) Log.Add(s); }

    // ---- marker
    public static bool IsAppDir(string dir) { try { return !string.IsNullOrEmpty(dir) && (File.Exists(System.IO.Path.Combine(dir, MarkerName)) || File.Exists(System.IO.Path.Combine(dir, LegacyMarkerName))); } catch { return false; } }
    static readonly object markerLock = new object();
    // the marker file of an app folder: the new name first, then the legacy one
    static string FindMarker(string dir)
    {
        var m = System.IO.Path.Combine(dir, MarkerName); if (File.Exists(m)) return m;
        m = System.IO.Path.Combine(dir, LegacyMarkerName); return File.Exists(m) ? m : null;
    }
    // .matanfolder.json -> .deskpods.json by a plain rename (nothing is deleted, the id is kept); the new file wins if both exist
    public static bool MigrateMarker(string dir)
    {
        lock (markerLock)
        {
            string lg = null, nw = null;
            try
            {
                lg = System.IO.Path.Combine(dir, LegacyMarkerName); nw = System.IO.Path.Combine(dir, MarkerName);
                if (!File.Exists(lg) || File.Exists(nw)) return false;
                File.SetAttributes(lg, FileAttributes.Normal);
                File.Move(lg, nw);
                try { File.SetAttributes(nw, FileAttributes.Hidden); } catch { }
                Note("marker migrated: " + dir);
                return true;
            }
            catch (Exception ex)
            {
                try { if (lg != null && File.Exists(lg)) File.SetAttributes(lg, FileAttributes.Hidden); } catch { }
                Note("marker migration failed " + dir + ": " + ex.Message); return false;
            }
        }
    }
    // rename every legacy marker found in the Desktop's sub-folders
    public static int MigrateAll()
    {
        int n = 0;
        try { foreach (var kv in Scan()) { if (File.Exists(System.IO.Path.Combine(kv.Value, LegacyMarkerName)) && MigrateMarker(kv.Value)) n++; } } catch { }
        return n;
    }
    public static string MarkerId(string dir)
    {
        try
        {
            var m = FindMarker(dir); if (m == null) return null;
            bool legacy = !string.Equals(System.IO.Path.GetFileName(m), MarkerName, StringComparison.OrdinalIgnoreCase);
            if (legacy && MigrateMarker(dir)) m = System.IO.Path.Combine(dir, MarkerName);
            var d = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(m, Encoding.UTF8)); object v;
            return d != null && d.TryGetValue("id", out v) ? v as string : null;
        }
        catch { return null; }
    }
    public static void WriteMarker(string dir, string id)
    {
        MigrateMarker(dir);
        var m = System.IO.Path.Combine(dir, MarkerName);
        try { if (File.Exists(m)) File.SetAttributes(m, FileAttributes.Normal); } catch { }
        File.WriteAllText(m, "{\"id\":\"" + id + "\",\"app\":\"DeskPods\",\"note\":\"app folder of DeskPods - do not delete this hidden file\"}", new UTF8Encoding(false));
        try { File.SetAttributes(m, FileAttributes.Hidden); } catch { }
    }
    // a path whose parent directory is an app folder
    public static bool InAppDir(string path) { var p = Parent(path); return p != null && IsAppDir(p); }
    public static bool Ignored(string p)
    {
        string n = System.IO.Path.GetFileName(p.TrimEnd('\\'));
        if (string.Equals(n, MarkerName, StringComparison.OrdinalIgnoreCase) || string.Equals(n, LegacyMarkerName, StringComparison.OrdinalIgnoreCase) || string.Equals(n, "desktop.ini", StringComparison.OrdinalIgnoreCase) || string.Equals(n, "thumbs.db", StringComparison.OrdinalIgnoreCase)) return true;
        try { var at = File.GetAttributes(p); return (at & (FileAttributes.Hidden | FileAttributes.System)) != 0; } catch { return true; }
    }
    public static List<string> Entries(string dir)
    {
        var l = new List<string>();
        try { foreach (var p in Directory.GetFileSystemEntries(dir)) if (!Ignored(p)) l.Add(p); } catch { }
        return l.OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
    // every app-folder directory in the Desktop: id -> dir
    public static Dictionary<string, string> Scan()
    {
        var r = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        ScanInto(DeskDir, r, 0);
        return r;
    }
    static void ScanInto(string dir, Dictionary<string, string> r, int depth)
    {
        if (depth > 32 || string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
        try
        {
            foreach (var d in Directory.GetDirectories(dir))
            {
                var id = MarkerId(d);
                if (id != null && !r.ContainsKey(id)) r[id] = d;
                if (id != null) ScanInto(d, r, depth + 1);
            }
        }
        catch { }
    }
    static string UniqueDir(string name) { return UniqueIn(DeskDir, name); }
    static string UniqueIn(string dir, string name)
    {
        string p = System.IO.Path.Combine(dir, name); int i = 2;
        while (Directory.Exists(p) || File.Exists(p)) p = System.IO.Path.Combine(dir, name + " (" + (i++) + ")");
        return p;
    }
    static string DisplayOf(string p)
    {
        if (Directory.Exists(p)) return System.IO.Path.GetFileName(p.TrimEnd('\\'));
        string ext = System.IO.Path.GetExtension(p).ToLowerInvariant();
        return (ext == ".lnk" || ext == ".url" || ext == ".exe") ? System.IO.Path.GetFileNameWithoutExtension(p) : System.IO.Path.GetFileName(p);
    }
    static void MovePath(string from, string to)
    {
        if (Directory.Exists(from)) Directory.Move(from, to); else File.Move(from, to);
        if (Root == null) { Native.Notify(0x4, from); Native.Notify(0x2, to); }
    }

    // ---- the directory of a folder: find (by marker, survives renames in Explorer), create, or rename to the folder's name
    public static string EnsureDir(FolderCfg f) { return EnsureDir(f, new HashSet<string>(StringComparer.OrdinalIgnoreCase)); }
    static string EnsureDir(FolderCfg f, HashSet<string> seen)
    {
        if (f == null) return null;
        if (!string.IsNullOrEmpty(f.id) && !seen.Add(f.id)) return f.dir;
        string want = Store.SafeName(f.name ?? "תיקייה");
        Nest.SyncParent(f);
        string home = DeskDir;
        if (!string.IsNullOrEmpty(f.parentId))
        {
            var parent = Store.Load(f.parentId);
            if (parent != null) { EnsureDir(parent, seen); if (!string.IsNullOrEmpty(parent.dir)) home = parent.dir; }
        }
        if (string.IsNullOrEmpty(f.dir) || !Directory.Exists(f.dir) || MarkerId(f.dir) != f.id)
        {
            string found; if (Scan().TryGetValue(f.id, out found)) f.dir = found;
            else
            {
                string p = System.IO.Path.Combine(home, want);
                if (Directory.Exists(p) && MarkerId(p) == null && Entries(p).Count == 0 && !File.Exists(System.IO.Path.Combine(p, "desktop.ini"))) { }   // adopt an empty regular folder with the same name
                else p = string.IsNullOrEmpty(f.parentId) ? UniqueDir(want) : UniqueIn(home, want);
                Directory.CreateDirectory(p); WriteMarker(p, f.id); f.dir = p;
                Note("created folder " + p);
                if (Root == null) Native.Notify(0x8, p);
            }
        }
        string cur = System.IO.Path.GetFileName(f.dir.TrimEnd('\\'));
        if (!string.Equals(cur, want, StringComparison.Ordinal) && Same(Parent(f.dir), home))
        {
            string np = System.IO.Path.Combine(home, want);
            if (string.Equals(cur, want, StringComparison.OrdinalIgnoreCase)) np = f.dir;   // case-only change: Directory.Move via a temp name
            try
            {
                if (np == f.dir) { var t = f.dir + ".dp_tmp"; Directory.Move(f.dir, t); Directory.Move(t, System.IO.Path.Combine(home, want)); np = System.IO.Path.Combine(home, want); }
                else { if (Directory.Exists(np) || File.Exists(np)) np = string.IsNullOrEmpty(f.parentId) ? UniqueDir(want) : UniqueIn(home, want); Directory.Move(f.dir, np); }
                // the apps keep their order: rebase their paths
                foreach (var a in f.apps) if (a.path != null && Same(Parent(a.path), f.dir)) a.path = System.IO.Path.Combine(np, System.IO.Path.GetFileName(a.path));
                if (Root == null) Native.Notify(0x20000, f.dir);
                f.dir = np;
                string nn = System.IO.Path.GetFileName(np); if (!string.Equals(Store.SafeName(f.name), nn, StringComparison.Ordinal)) f.name = nn;
            }
            catch (Exception ex) { Note("rename failed " + f.dir + " -> " + np + ": " + ex.Message); f.name = cur; }
        }
        return f.dir;
    }

    // ---- bring one app into the folder's directory: move (Desktop / Public Desktop / our old items store / another app folder) or create a real shortcut
    static bool Movable(string p)
    {
        var par = Parent(p); if (par == null) return false;
        if (Same(par, DeskDir) || Same(par, PublicDesk)) return true;
        if (Root == null && p.StartsWith(Items.ItemsDir + "\\", StringComparison.OrdinalIgnoreCase)) return true;
        return IsAppDir(par);
    }
    public static bool Place(FolderCfg f, AppCfg a, bool migrating)
    {
        string p = a.path; string dir = f.dir;
        if (string.IsNullOrEmpty(p) || string.IsNullOrEmpty(dir)) return false;
        if (Same(Parent(p), dir)) return true;
        if (Directory.Exists(p) && (IsAppDir(p) || Same(p, dir) || Same(p, DeskDir))) return false;   // never nest app folders / the Desktop itself
        try
        {
            if (!Exists(p) && migrating)
            {
                string res = Resolve(a);
                if (res == null) { Note("SKIPPED (source missing, no Start-menu or Recycle-Bin copy): " + a.name + "  [" + p + "]  in " + f.name); return false; }
                string dest0 = Store.UniquePath(dir, System.IO.Path.GetFileName(res.Split('|')[0]));
                File.Copy(res.Split('|')[0], dest0);
                Note("copied from " + res.Split('|')[1] + ": " + a.name + " -> " + dest0);
                a.path = dest0; a.moved = false; a.origName = null; return true;
            }
            if (!Exists(p)) return false;
            string ext = System.IO.Path.GetExtension(p).ToLowerInvariant(); bool isDir = Directory.Exists(p);
            string fileName = isDir ? System.IO.Path.GetFileName(p.TrimEnd('\\')) : System.IO.Path.GetFileName(p);
            if (a.moved && !string.IsNullOrEmpty(a.origName)) fileName = a.origName;
            if (Movable(p))
            {
                string dest = Store.UniquePath(dir, fileName);
                try
                {
                    string oldPar = Parent(p);
                    MovePath(p, dest);
                    Note("moved " + p + " -> " + dest);
                    if (Root == null && p.StartsWith(Items.ItemsDir + "\\", StringComparison.OrdinalIgnoreCase)) { try { if (Directory.GetFileSystemEntries(oldPar).Length == 0) Directory.Delete(oldPar); } catch { } }
                    a.path = dest; a.moved = false; a.origName = null; return true;
                }
                catch (Exception ex)
                {
                    if (isDir) { Note("could not move " + p + ": " + ex.Message); return false; }
                    if (ext == ".lnk" || ext == ".url") { File.Copy(p, dest); Note("copied (could not move: " + ex.Message + ") " + p + " -> " + dest); a.path = dest; a.moved = false; return true; }
                    // fall through: link to it
                }
            }
            if (!isDir && (ext == ".lnk" || ext == ".url"))
            {
                string dest = Store.UniquePath(dir, fileName); File.Copy(p, dest);
                Note("copied shortcut " + p + " -> " + dest); a.path = dest; a.moved = false; return true;
            }
            string lnk = Store.UniquePath(dir, Store.SafeName(a.name ?? fileName) + ".lnk");
            Store.MakeLnk(lnk, p, "", isDir ? null : p, a.name, isDir ? p : Parent(p));
            Note("created shortcut " + lnk + " -> " + p);
            a.path = lnk; a.moved = false; a.origName = null; return true;
        }
        catch (Exception ex) { Note("place failed " + a.name + " [" + p + "]: " + ex.Message); return false; }
    }
    // a missing source (e.g. a Public-Desktop shortcut that was deleted): same-named Start-menu shortcut, else a copy of the Recycle-Bin item (the bin is left as is)
    static string Resolve(AppCfg a)
    {
        string fn = System.IO.Path.GetFileName(a.path ?? ""); if (fn.Length == 0) return null;
        if (fn.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var sm in new[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), Environment.GetFolderPath(Environment.SpecialFolder.StartMenu) })
            {
                try
                {
                    if (string.IsNullOrEmpty(sm) || !Directory.Exists(sm)) continue;
                    var hit = Directory.GetFiles(sm, fn, SearchOption.AllDirectories).FirstOrDefault();
                    if (hit != null) return hit + "|Start menu (" + hit + ")";
                }
                catch { }
            }
        }
        try
        {
            dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            dynamic bin = sh.NameSpace(10);
            string want = a.path; string best = null; DateTime bestT = DateTime.MinValue;
            foreach (dynamic it in bin.Items())
            {
                try
                {
                    string real = (string)it.Path; string orig = (string)bin.GetDetailsOf(it, 1);   // "Original location"
                    string nm = System.IO.Path.GetFileName(real);
                    string shown = (string)it.Name;
                    bool nameOk = string.Equals(shown, fn, StringComparison.OrdinalIgnoreCase) || string.Equals(shown, System.IO.Path.GetFileNameWithoutExtension(fn), StringComparison.OrdinalIgnoreCase);
                    if (!nameOk || !Same(orig, Parent(want)) || !File.Exists(real)) continue;
                    if (!string.Equals(System.IO.Path.GetExtension(real), System.IO.Path.GetExtension(fn), StringComparison.OrdinalIgnoreCase)) continue;
                    var t = File.GetLastWriteTime(real); if (best == null || t > bestT) { best = real; bestT = t; }
                }
                catch { }
            }
            if (best != null)
            {   // copy under its original file name
                string tmpd = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DeskPods_rb"); Directory.CreateDirectory(tmpd);
                string tmp = System.IO.Path.Combine(tmpd, fn); File.Copy(best, tmp, true);
                return tmp + "|Recycle Bin copy";
            }
        }
        catch { }
        return null;
    }

    // ---- called from Store.Regenerate after every content change: the directory is the truth, the cfg keeps the order
    public static bool Normalize(FolderCfg f, bool migrating)
    {
        if (f.apps == null) f.apps = new List<AppCfg>();
        if (f.locked) return false;
        EnsureDir(f);
        bool changed = false;
        foreach (var a in f.apps.ToList())
        {
            if (a.path != null && Same(Parent(a.path), f.dir))
            {
                if (!Exists(a.path)) { f.apps.Remove(a); changed = true; continue; }
                RenameToName(f, a);
                continue;
            }
            if (Place(f, a, migrating)) { changed = true; continue; }
            if (!Exists(a.path)) { f.apps.Remove(a); changed = true; }   // gone (moved/deleted elsewhere)
        }
        // remove duplicates pointing at the same file
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in f.apps.ToList()) if (!seen.Add(a.path ?? "")) { f.apps.Remove(a); changed = true; }
        foreach (var p in Entries(f.dir))
            if (!seen.Contains(p)) { f.apps.Add(new AppCfg { name = DisplayOf(p), path = p }); seen.Add(p); changed = true; }
        Nest.StampApps(f);
        Nest.SyncParent(f);
        return changed;
    }
    // a renamed shortcut gets its real file name changed too
    static void RenameToName(FolderCfg f, AppCfg a)
    {
        try
        {
            string ext = System.IO.Path.GetExtension(a.path).ToLowerInvariant();
            if (ext != ".lnk" && ext != ".url") return;
            string want = Store.SafeName(a.name ?? ""); string cur = System.IO.Path.GetFileNameWithoutExtension(a.path);
            if (want.Length == 0 || string.Equals(want, cur, StringComparison.Ordinal)) return;
            if (cur.StartsWith(want + " (", StringComparison.Ordinal)) return;   // already a unique variant
            string np = System.IO.Path.Combine(f.dir, want + ext);
            if (string.Equals(want, cur, StringComparison.OrdinalIgnoreCase)) { var t = a.path + ".dp_tmp"; File.Move(a.path, t); File.Move(t, np); a.path = np; return; }
            np = Store.UniquePath(f.dir, want + ext); File.Move(a.path, np);
            if (Root == null) Native.Notify(0x800, a.path);
            a.path = np;
        }
        catch { }
    }
    // read-only refresh from disk (Explorer changes): renamed dir, files added/removed outside the app. false = the directory is gone
    public static bool Refresh(FolderCfg f, out bool changed)
    {
        changed = false;
        if (f.apps == null) f.apps = new List<AppCfg>();
        if (string.IsNullOrEmpty(f.dir) || !Directory.Exists(f.dir) || MarkerId(f.dir) != f.id)
        {
            string found; if (!Scan().TryGetValue(f.id, out found)) return false;
            string old = f.dir; f.dir = found; changed = true;
            foreach (var a in f.apps) if (a.path != null && old != null && Same(Parent(a.path), old)) a.path = System.IO.Path.Combine(found, System.IO.Path.GetFileName(a.path));
        }
        string dn = System.IO.Path.GetFileName(f.dir.TrimEnd('\\'));
        if (!string.Equals(Store.SafeName(f.name ?? ""), dn, StringComparison.Ordinal)) { f.name = dn; changed = true; }
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in f.apps.ToList())
        {
            if (a.path == null || !Exists(a.path) || !seen.Add(a.path)) { f.apps.Remove(a); changed = true; continue; }
        }
        foreach (var p in Entries(f.dir)) if (!seen.Contains(p)) { f.apps.Add(new AppCfg { name = DisplayOf(p), path = p }); seen.Add(p); changed = true; }
        Nest.StampApps(f);
        string was = f.parentId; Nest.SyncParent(f); if (was != f.parentId) changed = true;
        return true;
    }
    // host start + Desktop watcher: migrate old cfgs, follow Explorer renames/deletes, adopt marker dirs that have no cfg. true = something changed
    public static bool SyncAll()
    {
        bool any = false;
        try { MigrateAll(); } catch { }
        var all = Store.LoadAll(); var ids = new HashSet<string>(all.Select(c => c.id));
        foreach (var c in all)
        {
            if (c.locked) { try { bool lch; if (LockedDesk.Follow(c, out lch) && lch) { Store.Regenerate(c, true); any = true; } } catch { } continue; }   // v0.11.1: its Desktop folder holds only the encrypted vault; never deleted from here
            try
            {
                if (string.IsNullOrEmpty(c.dir))
                {   // one-time migration of a folder that lived only in JSON
                    Note("migrating \"" + c.name + "\" (" + c.id + ")");
                    Normalize(c, true); Store.Regenerate(c, true); any = true; continue;
                }
                bool ch; bool alive = Refresh(c, out ch);
                if (!alive) { Note("folder directory gone (deleted in Explorer): " + c.name + " - removing its widget, files untouched"); Store.Delete(c, false); any = true; continue; }
                if (ch) { Store.Regenerate(c, true); any = true; }
            }
            catch (Exception ex) { Note("sync " + c.name + ": " + ex.Message); }
        }
        foreach (var kv in Scan())
        {
            if (ids.Contains(kv.Key)) continue;
            var used = all.Any(c => Same(c.dir, kv.Value));
            if (used) continue;
            try
            {
                var existing = Store.Load(kv.Key);
                if (existing != null)
                {   // nested folder promoted to the desktop, or a known folder whose json is still here
                    existing.dir = kv.Value; Nest.SyncParent(existing);
                    bool ch0; Refresh(existing, out ch0); Store.Regenerate(existing, true); any = true; ids.Add(existing.id);
                    continue;
                }
                var c = new FolderCfg { id = kv.Key, name = System.IO.Path.GetFileName(kv.Value), dir = kv.Value };
                Nest.SyncParent(c);
                bool ch; Refresh(c, out ch); Store.Regenerate(c, true); any = true; ids.Add(c.id);
                Note("adopted app folder " + kv.Value);
            }
            catch { }
        }
        return any;
    }
    // folder removed (delete / convert): its directory stops being an app folder; leftovers go back to the Desktop; an empty dir is removed
    // returns the paths that were moved back to the Desktop (the caller places them tidily)
    public static List<string> Release(FolderCfg f, bool keepAsWindowsFolder)
    {
        var back = new List<string>();
        try
        {
            if (string.IsNullOrEmpty(f.dir) || !Directory.Exists(f.dir) || MarkerId(f.dir) != f.id) return back;
            if (!keepAsWindowsFolder)
            {   // the folder is deleted: its shortcuts go with it (Recycle Bin, undoable; their targets are never touched), real files are only moved
                foreach (var childDir in Entries(f.dir).Where(p => Directory.Exists(p) && IsAppDir(p)).ToList())
                {
                    var child = Nest.OfDir(childDir);
                    if (child == null) continue;
                    try { Store.Delete(child, true); } catch { }
                }
                var lnks = Entries(f.dir).Where(p => File.Exists(p) && FolderDelete.IsShortcut(p)).ToList();
                if (lnks.Count > 0) { try { var err = ShellOps.RecycleMany(lnks); if (!string.IsNullOrEmpty(err)) Note("release " + f.name + ": recycle " + err); else Note("release " + f.name + ": " + lnks.Count + " shortcuts to the Recycle Bin"); } catch { } }
                string land = DeskDir;
                Nest.SyncParent(f);
                if (!string.IsNullOrEmpty(f.parentId))
                {
                    var par = Store.Load(f.parentId);
                    if (par != null && !string.IsNullOrEmpty(par.dir) && Directory.Exists(par.dir)) land = par.dir;
                }
                foreach (var p in Entries(f.dir)) { try { var dest = Store.UniquePath(land, System.IO.Path.GetFileName(p)); MovePath(p, dest); back.Add(dest); Note("release " + f.name + ": back to " + dest); } catch { } }
            }
            foreach (var n in new[] { MarkerName, LegacyMarkerName, "desktop.ini" })
            {
                var m = System.IO.Path.Combine(f.dir, n);
                try { if (File.Exists(m)) { File.SetAttributes(m, FileAttributes.Normal); File.Delete(m); } } catch { }
            }
            try { var di = new DirectoryInfo(f.dir); di.Attributes &= ~(FileAttributes.ReadOnly | FileAttributes.System); } catch { }
            if (!keepAsWindowsFolder && Directory.GetFileSystemEntries(f.dir).Length == 0) { Directory.Delete(f.dir); if (Root == null) Native.Notify(0x10, f.dir); }
            else if (Root == null) Native.Notify(0x2000, f.dir);
        }
        catch { }
        return back;
    }
    // a regular Windows folder in the Desktop becomes an app folder (its files stay where they are)
    public static FolderCfg Convert(string dir, double px, double py, bool hasPos)
    {
        if (!Directory.Exists(dir) || IsAppDir(dir)) return null;
        var c = new FolderCfg { id = Guid.NewGuid().ToString("N").Substring(0, 8), name = System.IO.Path.GetFileName(dir.TrimEnd('\\')), dir = dir, hasPos = hasPos, px = px, py = py };
        WriteMarker(dir, c.id);
        bool ch; Refresh(c, out ch);
        return c;
    }
    // Explorer shows the folder with the same app-grid icon
    public static void WriteIcon(FolderCfg f)
    {
        try
        {
            if (string.IsNullOrEmpty(f.dir) || !Directory.Exists(f.dir) || string.IsNullOrEmpty(f.ico) || !File.Exists(f.ico)) return;
            var ini = System.IO.Path.Combine(f.dir, "desktop.ini");
            if (File.Exists(ini)) File.SetAttributes(ini, FileAttributes.Normal);
            File.WriteAllText(ini, "[.ShellClassInfo]\r\nIconResource=" + f.ico + ",0\r\n[ViewState]\r\nMode=\r\nVid=\r\nFolderType=Generic\r\n", Encoding.Unicode);
            File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System);
            var di = new DirectoryInfo(f.dir); di.Attributes |= FileAttributes.ReadOnly;
            if (Root == null) Native.Notify(0x2000, f.dir);
        }
        catch { }
    }
    // remove from folder / drag out to the Desktop: the real file moves back to the Desktop (never deleted)
    public static string ToDesktop(string path)
    {
        if (!Exists(path)) return null;
        string dest = Store.UniquePath(DeskDir, System.IO.Path.GetFileName(path.TrimEnd('\\')));
        MovePath(path, dest); return dest;
    }
    public static void WriteLog()
    {
        if (Root != null) return;
        try { lock (Log) { if (Log.Count == 0) return; File.AppendAllText(System.IO.Path.Combine(Store.Dir, "realfolders.log"), string.Join("\r\n", Log.Select(s => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + s)) + "\r\n", new UTF8Encoding(false)); Log.Clear(); } } catch { }
    }
}
