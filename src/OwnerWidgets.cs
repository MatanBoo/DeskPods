using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

// Microsoft Store (MSIX) only. The widget store is not shown there. Widgets Matan prepared and uploaded
// to the official catalog (github.com/MatanBoo/DeskPods-Widgets) download on their own. The user adds
// one to the desktop or removes it. A community submission stays out: a widget counts as his only when
// the package names him (author or author_github "MatanBoo"). The "by_developer" curation flag is not
// enough, because that flag can also be set on a widget someone else wrote. The GitHub build never
// calls this: Pkg.IsPackaged is false there, and its store is unchanged.
static class OwnerWidgets
{
    public const string Author = "MatanBoo";
    public static bool Active { get { return Pkg.IsPackaged; } }
    public static event Action Changed;
    static readonly object gate = new object();
    static Dictionary<string, string> allow = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    static bool loaded, busy;
    public static bool Busy { get { lock (gate) return busy; } }

    // the official catalog only. A Store install never reads the user-typed community address.
    public static string UrlOverride;   // selftest: a local catalog file. Empty in the real app.
    public static string CatalogUrl { get { return string.IsNullOrEmpty(UrlOverride) ? CwCatalog.DefaultUrl : UrlOverride; } }

    public static bool IsHis(CwEntry e)
    {
        if (e == null || e.Pkg == null) return false;
        string gh = e.Pkg.AuthorGithub ?? "";
        if (gh.Length > 0 && !gh.Equals(Author, StringComparison.OrdinalIgnoreCase)) return false;
        string name = e.Pkg.Author ?? "";
        if (name.Length == 0) name = e.Author ?? "";
        if (gh.Equals(Author, StringComparison.OrdinalIgnoreCase)) return true;
        return name.Equals(Author, StringComparison.OrdinalIgnoreCase);
    }

    // What's new, Store build: the current version's search line must not mention the widget store.
    public const string SearchNote = "חיפוש בתוך האפליקציה לפי הגדרות, ווידג'טים ותיקיות. התאמות לשם מופיעות קודם, ומתחתיהן התאמות בתיאור.";
    public static string Highlight(string key)
    {
        if (!Active || key == null) return key;
        if (key == Release0143.LangKeys[0]) return SearchNote;
        return key;
    }

    public static void ResetForTest()
    {
        lock (gate) { allow = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); loaded = false; busy = false; }
        UrlOverride = null;
    }

    static string AllowFile { get { return Path.Combine(CommunityStore.Dir, "owner-allow.json"); } }
    static void EnsureLoaded()
    {
        lock (gate)
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (!File.Exists(AllowFile)) return;
                var d = new JavaScriptSerializer().Deserialize<Dictionary<string, string>>(File.ReadAllText(AllowFile, Encoding.UTF8));
                if (d != null) allow = new Dictionary<string, string>(d, StringComparer.OrdinalIgnoreCase);
            }
            catch { allow = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
        }
    }
    static void SaveAllow()
    {
        try
        {
            Directory.CreateDirectory(CommunityStore.Dir);
            Dictionary<string, string> copy;
            lock (gate) copy = new Dictionary<string, string>(allow, StringComparer.OrdinalIgnoreCase);
            File.WriteAllText(AllowFile, new JavaScriptSerializer().Serialize(copy), new UTF8Encoding(false));
        }
        catch { }
    }
    static void Raise() { var h = Changed; if (h != null) try { h(); } catch { } }

    // background, Store build only. Failures stay quiet: the built-in widgets can still be added.
    public static void StartAuto()
    {
        if (!Active) return;
        lock (gate) { if (busy) return; busy = true; }
        System.Threading.ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                string err;
                var list = CwCatalog.Load(CatalogUrl, out err);
                if (err == "") Take(list);
            }
            catch (Exception ex) { Crash.Log("owner-widgets", ex); }
            finally { lock (gate) busy = false; Raise(); }
        });
    }

    // verified catalog entries -> packages on disk. Does not put them on the desktop. Returns how many
    // were kept, or -1 when this is not the Store build (the GitHub build must not download them here).
    public static int Take(IEnumerable<CwEntry> catalog)
    {
        if (!Active) return -1;
        var next = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        int n = 0;
        if (catalog != null) foreach (var e in catalog)
        {
            if (e == null || e.Bytes == null || e.Pkg == null) continue;
            if (!string.IsNullOrEmpty(e.Sha) && !CwCatalog.Sha(e.Bytes).Equals(e.Sha, StringComparison.OrdinalIgnoreCase)) continue;
            List<string> pe; var p = CwPackage.Parse(Encoding.UTF8.GetString(e.Bytes), out pe);
            if (p == null || p.Id != e.Id) continue;
            e.Pkg = p;
            if (!IsHis(e)) continue;
            if (!SavePackage(e)) continue;
            next[e.Id] = CwCatalog.Sha(e.Bytes);
            n++;
        }
        lock (gate) { allow = next; loaded = true; }
        SaveAllow();
        return n;
    }

    static bool SavePackage(CwEntry e)
    {
        try
        {
            Directory.CreateDirectory(CommunityStore.Dir);
            string f = Path.Combine(CommunityStore.Dir, e.Id + ".json");
            string sha = CwCatalog.Sha(e.Bytes);
            bool same = false;
            try { if (File.Exists(f)) same = CwCatalog.Sha(File.ReadAllBytes(f)).Equals(sha, StringComparison.OrdinalIgnoreCase); } catch { same = false; }
            if (!same) CommunityStore.WriteFile(f, e.Bytes);
            try { File.WriteAllLines(Path.Combine(CommunityStore.Dir, e.Id + ".src"), new[] { e.Loc ?? "", string.IsNullOrEmpty(e.Catalog) ? CatalogUrl : e.Catalog }); } catch { }
            return true;
        }
        catch { return false; }
    }

    public static bool IsAllowed(string id)
    {
        if (!Active || string.IsNullOrEmpty(id) || !CwPackage.IdRx.IsMatch(id)) return false;
        EnsureLoaded();
        string sha;
        lock (gate) { if (!allow.TryGetValue(id, out sha) || string.IsNullOrEmpty(sha)) return false; }
        try
        {
            string f = Path.Combine(CommunityStore.Dir, id + ".json");
            if (!File.Exists(f)) return false;
            return CwCatalog.Sha(File.ReadAllBytes(f)).Equals(sha, StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    // downloaded, and not already in My widgets
    public static List<string> Ready(WidgetsCfg c)
    {
        EnsureLoaded();
        var have = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (c != null && c.community != null) foreach (var w in c.community) if (w != null && !string.IsNullOrEmpty(w.id)) have.Add(w.id);
        List<string> ids;
        lock (gate) ids = allow.Keys.ToList();
        var r = new List<string>();
        foreach (var id in ids) if (!have.Contains(id) && IsAllowed(id)) r.Add(id);
        r.Sort(StringComparer.OrdinalIgnoreCase);
        return r;
    }

    public static bool Add(string id)
    {
        if (!IsAllowed(id)) return false;
        WidgetStore.Update(delegate(WidgetsCfg c)
        {
            var w = c.community.FirstOrDefault(x => x.id == id);
            if (w == null) { w = new WCfg { id = id, anchor = "tr" }; c.community.Add(w); }
            w.added = true; w.on = true;
        });
        return true;
    }

    // leaves the downloaded package, so Add can put it back without another download
    public static void Unadd(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        WidgetStore.Update(delegate(WidgetsCfg c) { c.community.RemoveAll(x => x.id == id); });
    }
}
