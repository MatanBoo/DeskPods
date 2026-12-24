using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// Nested DeskPods folders: each child is a real directory inside its parent, with its own .deskpods.json and folders\<id>.json.
static class Nest
{
    public static readonly string[] LangKeys =
    {
        "תיקיית משנה חדשה", "חזרה", "התאם צבע וסמל", "הוצא לשולחן העבודה",
        "לא ניתן לקנן תיקייה נעולה", "לא ניתן להעביר תיקייה לתוך עצמה או לתוך תיקייה שבתוכה",
        "תיקיות בתוך תיקיות"
    };

    public static bool IsTop(FolderCfg c)
    {
        if (c == null) return false;
        SyncParent(c);
        return string.IsNullOrEmpty(c.parentId);
    }

    public static List<FolderCfg> DesktopFolders()
    {
        return Store.LoadAll().Where(IsTop).ToList();
    }

    public static void SyncParent(FolderCfg c)
    {
        if (c == null || c.locked) { if (c != null) c.parentId = ""; return; }
        try
        {
            if (string.IsNullOrEmpty(c.dir) || !Directory.Exists(c.dir)) return;
            string parent = Path.GetDirectoryName(c.dir.TrimEnd('\\'));
            if (parent != null && RealFolders.IsAppDir(parent) && !Same(parent, RealFolders.DeskDir))
            {
                string pid = RealFolders.MarkerId(parent);
                c.parentId = pid ?? c.parentId ?? "";
            }
            else c.parentId = "";
        }
        catch { }
    }

    public static FolderCfg ById(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        var c = Store.Load(id);
        if (c != null) SyncParent(c);
        return c;
    }

    public static FolderCfg OfDir(string dir)
    {
        if (string.IsNullOrEmpty(dir) || !RealFolders.IsAppDir(dir)) return null;
        string id = RealFolders.MarkerId(dir);
        var c = ById(id);
        if (c != null) { c.dir = dir; SyncParent(c); return c; }
        return null;
    }

    public static FolderCfg OfApp(AppCfg a)
    {
        if (a == null || string.IsNullOrEmpty(a.path) || !Directory.Exists(a.path)) return null;
        if (!string.IsNullOrEmpty(a.folderId))
        {
            var known = ById(a.folderId);
            if (known != null) return known;
        }
        return OfDir(a.path);
    }

    public static bool IsFolderApp(AppCfg a) { return OfApp(a) != null; }

    public static List<FolderCfg> Chain(FolderCfg c)
    {
        var list = new List<FolderCfg>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (c != null && seen.Add(c.id))
        {
            list.Insert(0, c);
            if (string.IsNullOrEmpty(c.parentId)) break;
            c = ById(c.parentId);
        }
        return list;
    }

    public static bool IsInside(FolderCfg maybeChild, FolderCfg ancestor)
    {
        if (maybeChild == null || ancestor == null) return false;
        if (string.Equals(maybeChild.id, ancestor.id, StringComparison.OrdinalIgnoreCase)) return true;
        if (!string.IsNullOrEmpty(maybeChild.dir) && !string.IsNullOrEmpty(ancestor.dir))
        {
            string a = ancestor.dir.TrimEnd('\\') + "\\";
            string b = maybeChild.dir.TrimEnd('\\') + "\\";
            if (b.StartsWith(a, StringComparison.OrdinalIgnoreCase)) return true;
        }
        var cur = maybeChild;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (cur != null && !string.IsNullOrEmpty(cur.parentId) && seen.Add(cur.id))
        {
            if (string.Equals(cur.parentId, ancestor.id, StringComparison.OrdinalIgnoreCase)) return true;
            cur = ById(cur.parentId);
        }
        return false;
    }

    public static string BlockReason(FolderCfg moving, FolderCfg target)
    {
        if (moving == null || target == null) return L.T("לא ניתן להעביר תיקייה לתוך עצמה או לתוך תיקייה שבתוכה");
        if (moving.locked || target.locked) return L.T("לא ניתן לקנן תיקייה נעולה");
        if (GamesHost.IsGames(moving) || GamesHost.IsGames(target)) return L.T("לא ניתן להעביר תיקייה לתוך עצמה או לתוך תיקייה שבתוכה");
        if (IsInside(target, moving)) return L.T("לא ניתן להעביר תיקייה לתוך עצמה או לתוך תיקייה שבתוכה");
        return null;
    }

    public static bool CanMove(FolderCfg moving, FolderCfg target) { return BlockReason(moving, target) == null; }

    public static FolderCfg Create(FolderCfg parent, string name)
    {
        if (parent == null || parent.locked || GamesHost.IsGames(parent)) return null;
        RealFolders.EnsureDir(parent);
        if (string.IsNullOrEmpty(parent.dir) || !Directory.Exists(parent.dir)) return null;
        string want = Store.SafeName(string.IsNullOrEmpty(name) ? L.T("תיקיית משנה חדשה") : name);
        string dir = UniqueChild(parent.dir, want);
        Directory.CreateDirectory(dir);
        var c = new FolderCfg
        {
            id = Guid.NewGuid().ToString("N").Substring(0, 8),
            name = Path.GetFileName(dir),
            dir = dir,
            parentId = parent.id
        };
        RealFolders.WriteMarker(dir, c.id);
        Store.Regenerate(c);
        try { Store.Regenerate(parent); } catch { }
        return c;
    }

    public static bool MoveInto(FolderCfg moving, FolderCfg target)
    {
        if (!CanMove(moving, target)) return false;
        try
        {
            RealFolders.EnsureDir(moving);
            RealFolders.EnsureDir(target);
            if (string.IsNullOrEmpty(moving.dir) || string.IsNullOrEmpty(target.dir)) return false;
            if (Same(Path.GetDirectoryName(moving.dir.TrimEnd('\\')), target.dir)) { moving.parentId = target.id; Store.SaveJson(moving); return true; }
            string dest = UniqueChild(target.dir, Path.GetFileName(moving.dir.TrimEnd('\\')));
            string old = moving.dir;
            Directory.Move(old, dest);
            Rebase(moving, old, dest);
            moving.dir = dest;
            moving.parentId = target.id;
            moving.hasPos = false;
            DropShortcut(moving);
            Store.Regenerate(moving);
            Store.Regenerate(target);
            var oldParent = ParentOfPath(old);
            if (oldParent != null && oldParent.id != target.id) { try { Store.Regenerate(oldParent); } catch { } }
            if (RealFolders.Root == null) { Native.Notify(0x4, old); Native.Notify(0x8, dest); }
            return true;
        }
        catch (Exception ex) { Crash.Log("nest move", ex); return false; }
    }

    public static bool MovePathInto(string path, FolderCfg target)
    {
        var moving = OfDir(path);
        return moving != null && MoveInto(moving, target);
    }

    public static bool Promote(FolderCfg nested, double px, double py, bool hasPos)
    {
        if (nested == null || nested.locked) return false;
        SyncParent(nested);
        if (string.IsNullOrEmpty(nested.parentId)) return true;
        try
        {
            RealFolders.EnsureDir(nested);
            string old = nested.dir;
            string dest = UniqueDesktop(Path.GetFileName(old.TrimEnd('\\')));
            Directory.Move(old, dest);
            Rebase(nested, old, dest);
            nested.dir = dest;
            nested.parentId = "";
            nested.hasPos = hasPos; nested.px = px; nested.py = py;
            Store.Regenerate(nested);
            var parent = ParentOfPath(old);
            if (parent != null) { try { Store.Regenerate(parent); } catch { } }
            if (RealFolders.Root == null) { Native.Notify(0x4, old); Native.Notify(0x8, dest); }
            return true;
        }
        catch (Exception ex) { Crash.Log("nest promote", ex); return false; }
    }

    public static void StampApps(FolderCfg f)
    {
        if (f == null || f.apps == null) return;
        foreach (var a in f.apps)
        {
            if (a == null || string.IsNullOrEmpty(a.path) || !Directory.Exists(a.path) || !RealFolders.IsAppDir(a.path)) continue;
            string id = RealFolders.MarkerId(a.path);
            a.folderId = id;
            var child = ById(id);
            if (child != null && !string.IsNullOrEmpty(child.name)) a.name = child.name;
        }
    }

    static FolderCfg ParentOfPath(string dir)
    {
        try
        {
            string parent = Path.GetDirectoryName((dir ?? "").TrimEnd('\\'));
            return parent == null ? null : OfDir(parent);
        }
        catch { return null; }
    }

    static void Rebase(FolderCfg f, string oldDir, string newDir)
    {
        Rebase(f, oldDir, newDir, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
    }

    static void Rebase(FolderCfg f, string oldDir, string newDir, HashSet<string> seen)
    {
        if (f == null || string.IsNullOrEmpty(f.id) || !seen.Add(f.id)) return;
        if (f.apps != null) foreach (var a in f.apps)
        {
            if (a == null || a.path == null) continue;
            if (a.path.StartsWith(oldDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                a.path = newDir.TrimEnd('\\') + a.path.Substring(oldDir.TrimEnd('\\').Length);
        }
        foreach (var child in Store.LoadAll())
        {
            // LoadAll includes this folder while its dir is still the old path. Recursing into it never ends.
            if (child == null || string.IsNullOrEmpty(child.dir) || string.Equals(child.id, f.id, StringComparison.OrdinalIgnoreCase)) continue;
            if (!child.dir.StartsWith(oldDir.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) continue;
            string nd = newDir.TrimEnd('\\') + child.dir.Substring(oldDir.TrimEnd('\\').Length);
            Rebase(child, child.dir, nd, seen);
            child.dir = nd;
            Store.SaveJson(child);
        }
    }

    static void DropShortcut(FolderCfg f)
    {
        try { if (!string.IsNullOrEmpty(f.shortcut) && File.Exists(f.shortcut)) { File.Delete(f.shortcut); Native.Notify(0x4, f.shortcut); } } catch { }
        f.shortcut = null;
    }

    static string UniqueChild(string parent, string name)
    {
        string p = Path.Combine(parent, name); int i = 2;
        while (Directory.Exists(p) || File.Exists(p)) p = Path.Combine(parent, name + " (" + (i++) + ")");
        return p;
    }

    static string UniqueDesktop(string name)
    {
        string p = Path.Combine(RealFolders.DeskDir, name); int i = 2;
        while (Directory.Exists(p) || File.Exists(p)) p = Path.Combine(RealFolders.DeskDir, name + " (" + (i++) + ")");
        return p;
    }

    static bool Same(string a, string b)
    {
        return string.Equals((a ?? "").TrimEnd('\\'), (b ?? "").TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
    }
}
