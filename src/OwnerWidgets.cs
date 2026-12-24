using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

// Microsoft Store (MSIX) only. The widget store is not shown there, and nothing is downloaded.
// The widgets Matan prepared (Crypto + trending, World clocks, GitHub repo stats) are built into
// DeskPods.exe. Seeding copies those bytes onto this PC. For now every widget is already listed
// on one Widgets page, and Add / Remove stay in the code but are hidden. A community submission
// stays out: only these packages, and only when the file still matches the copy in the exe.
// The GitHub build never calls Seed or EnsureAdded.
static class OwnerWidgets
{
    public const string Author = "MatanBoo";
    // the three packages published in the official catalog, embedded by build.ps1
    public static readonly string[] Ids = { "matanboo.crypto-trending", "matanboo.github-repo", "matanboo.world-clocks" };
    public static bool Active { get { return Pkg.IsPackaged; } }
    // false: the Store build lists every widget and hides Add and Remove. Set true to show those buttons again.
    // The GitHub build ignores this and keeps its store, Add, and Remove.
    public const bool StoreAddRemove = false;
    public static bool AddRemove { get { return !Active || StoreAddRemove; } }
    public static bool HoldForTest;   // --selftest: do not write the real widgets.json when a Store flag is forced
    public static event Action Changed;
    static readonly object gate = new object();
    static Dictionary<string, string> allow = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    static bool loaded;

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

    // What's new, Store build: lines that mention the widget store or community widgets use Store wording.
    public const string SearchNote = "חיפוש בתוך האפליקציה לפי הגדרות, ווידג'טים ותיקיות. התאמות לשם מופיעות קודם, ומתחתיהן התאמות בתיאור.";
    public const string ModulesNote = "מודולים בהגדרות: אפשר לכבות, למחוק או להתקין מחדש כל אחת מ-8 התכונות בנפרד (תיקיות שולחן העבודה, ווידג'טים, תיקיית משחקים, חיפוש בתוך התוכנה, תיקיות נעולות, ווידג'טים נוספים, סל המיחזור ומצב משחק).";
    public const string VerifyNote = "אימות ותיקון בהגדרות, בעמוד אודות: בודק את DeskPods.exe, את קובצי המודולים ואת הווידג'טים שמותקנים עם האפליקציה, מדווח על בעיה, ומציע תיקון בלחיצה אחת עם גיבוי קודם.";
    public const string NetNote = "תוויות אוטומטיות על הווידג'טים, שמראות אם הם מתחברים לאינטרנט ולאילו אתרים.";
    public const string SplitNote = "פיצול מודולים אמיתי: כל 8 מודולי התכונות (תיקיות שולחן העבודה, ווידג'טים, תיקיית משחקים, חיפוש בתוך התוכנה, תיקיות נעולות, ווידג'טים נוספים, סל המיחזור ומצב משחק) נמצאים עכשיו בקובצי DLL נפרדים בתיקייה modules, במקום בתוך DeskPods.exe. DeskPods.exe קטן מכ־5.06 MB לכ־3.91 MB.";
    public const string ModuleLoadNote = "כיבוי או מחיקה של מודול מונעים עכשיו באמת את טעינת הקוד שלו. מודול שנמחק נשאר מוסר עד שמשתמשים בתיקון.";
    public static string Highlight(string key)
    {
        if (!Active || key == null) return key;
        if (key == Release0143.LangKeys[0]) return SearchNote;
        if (key == Release0144.LangKeys[0]) return ModulesNote;
        if (key == Release0144.LangKeys[1]) return VerifyNote;
        if (key == Release0144.LangKeys[3]) return NetNote;
        if (key == Release0145.LangKeys[0]) return SplitNote;
        if (key == Release0145.LangKeys[1]) return ModuleLoadNote;
        return key;
    }

    public const string AddNote = "הווידג'טים של DeskPods. הם מותקנים עם האפליקציה, ואפשר להוסיף כל אחד לשולחן העבודה או למחוק אותו.";
    public const string PageNote = "אפשר להדליק ולכבות כל ווידג'ט ולשנות את ההגדרות שלו.";
    public static void ResetForTest()
    {
        lock (gate) { allow = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); loaded = false; }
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

    public static string ResourceName(string id) { return "bundled." + id + ".json"; }
    // the package bytes built into this exe, or null. No network.
    public static byte[] Package(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var src = asm.GetManifestResourceStream(ResourceName(id)))
            {
                if (src == null) return null;
                var ms = new MemoryStream();
                src.CopyTo(ms);
                return ms.ToArray();
            }
        }
        catch { return null; }
    }

    // Store build only. Copies the embedded packages next to the other widget files. Does not add them
    // to the desktop and does not contact a catalog. Returns how many were installed, or -1 on the GitHub build.
    public static int Seed()
    {
        if (!Active) return -1;
        var next = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        int n = 0;
        foreach (var id in Ids)
        {
            byte[] bytes = Package(id);
            if (bytes == null || bytes.Length == 0) continue;
            List<string> pe; var p = CwPackage.Parse(Encoding.UTF8.GetString(bytes), out pe);
            if (p == null || !string.Equals(p.Id, id, StringComparison.Ordinal)) continue;
            if (!IsHis(new CwEntry { Id = id, Author = p.Author, Pkg = p })) continue;
            if (!InstallFile(id, bytes)) continue;
            next[id] = CwCatalog.Sha(bytes);
            n++;
        }
        lock (gate) { allow = next; loaded = true; }
        SaveAllow();
        Raise();
        return n;
    }

    static bool InstallFile(string id, byte[] bytes)
    {
        try
        {
            Directory.CreateDirectory(CommunityStore.Dir);
            string f = Path.Combine(CommunityStore.Dir, id + ".json");
            string sha = CwCatalog.Sha(bytes);
            bool same = false;
            try { if (File.Exists(f)) same = CwCatalog.Sha(File.ReadAllBytes(f)).Equals(sha, StringComparison.OrdinalIgnoreCase); } catch { same = false; }
            if (!same) CommunityStore.WriteFile(f, bytes);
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

    // installed with the app, and not already in My widgets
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

    // leaves the installed package, so Add can put it back
    public static void Unadd(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        WidgetStore.Update(delegate(WidgetsCfg c) { c.community.RemoveAll(x => x.id == id); });
    }

    // Store build, while Add and Remove are hidden. Every built-in widget and the three bundled
    // widgets are listed. Clock and calendar stay the only ones on unless the user already chose
    // otherwise. Does not change a widget that is already on. The GitHub build does nothing.
    public static void EnsureAdded()
    {
        if (!Active || AddRemove) return;
        if (HoldForTest && (string.IsNullOrEmpty(WidgetStore.PathOverride) || string.IsNullOrEmpty(CommunityStore.DirOverride))) return;
        bool missing = false;
        foreach (var id in Ids) if (!IsAllowed(id)) { missing = true; break; }
        if (missing) Seed();
        var cur = WidgetStore.Load();
        bool need = false;
        foreach (var k in WidgetStore.Kinds)
        {
            var w = cur.Get(k);
            if (w != null && !w.added) { need = true; break; }
        }
        if (!need)
        {
            foreach (var id in Ids)
            {
                if (!IsAllowed(id)) continue;
                var w = cur.Get("cw:" + id);
                if (w == null || !w.added) { need = true; break; }
            }
        }
        if (!need) return;
        WidgetStore.Update(delegate(WidgetsCfg c)
        {
            foreach (var k in WidgetStore.Kinds)
            {
                var w = c.Get(k);
                if (w != null) w.added = true;
            }
            foreach (var id in Ids)
            {
                if (!IsAllowed(id)) continue;
                var w = c.community.FirstOrDefault(x => x != null && string.Equals(x.id, id, StringComparison.OrdinalIgnoreCase));
                if (w == null)
                {
                    w = new WCfg { id = id, anchor = "tr", on = false, added = true };
                    c.community.Add(w);
                }
                else w.added = true;
            }
        });
    }
}
