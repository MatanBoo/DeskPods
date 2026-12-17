using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

// In-app search is built from live data: widget names and descriptions (every language), the user's
// folders, and the controls actually drawn on each Settings tab. Nothing here is a hand-written list
// of settings, so a new widget, folder, or setting shows up with no extra search code.
public class AppSearchHit
{
    public string Scope = "";
    public string Id = "";
    public string Title = "";
    public string Badge = "";
    public string Sub = "";
    public string Desc = "";
    public string Section = "";
    public int Tab = -1;
    public List<string> Fields = new List<string>();
}

public static class SettingLabelRules
{
    // A setting's own title: the semi-bold labels SRow and the language row use (15–15.5),
    // and the About facts (14.5). Section headers are 13. Page titles are 24. Slider readouts
    // ("100%", "×1.08", "144 Hz") share the title weight but are values, not names.
    public static bool IsTitle(TextBlock tb)
    {
        if (tb == null || tb.FontWeight != FontWeights.SemiBold) return false;
        if (tb.FontSize < 14.4 || tb.FontSize >= 20) return false;
        string t = (tb.Text ?? "").Trim();
        if (t.Length < 2 || IsValue(t)) return false;
        if (Inside(tb, "game-row") || Inside(tb, "search-")) return false;
        return true;
    }

    // A button that is the setting itself (reset, report a bug, add a game), not a control inside a row.
    public static bool IsAction(Button b)
    {
        if (b == null) return false;
        string s = b.Content as string;
        if (s == null) return false;
        s = s.Trim();
        if (s.Length < 2 || IsValue(s)) return false;
        if (Inside(b, "srow:") || Inside(b, "game-row") || Inside(b, "search-")) return false;
        return true;
    }

    public static bool IsSection(TextBlock tb)
    {
        if (tb == null || tb.FontWeight != FontWeights.SemiBold) return false;
        if (tb.FontSize < 12.5 || tb.FontSize >= 14) return false;
        string t = (tb.Text ?? "").Trim();
        if (t.Length < 2) return false;
        if (Inside(tb, "srow:") || Inside(tb, "game-row") || Inside(tb, "set:lang") || Inside(tb, "about-fact") || Inside(tb, "search-")) return false;
        return LogicalTreeHelper.GetParent(tb) is StackPanel;
    }

    public static bool IsValue(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        text = text.Trim();
        int i = 0;
        if (text.Length > 0 && (text[0] == '\u00D7' || text[0] == 'x' || text[0] == 'X')) i++;
        if (i >= text.Length || !char.IsDigit(text[i])) return false;
        while (i < text.Length && char.IsDigit(text[i])) i++;
        if (i < text.Length && (text[i] == '.' || text[i] == ','))
        {
            i++;
            if (i >= text.Length || !char.IsDigit(text[i])) return false;
            while (i < text.Length && char.IsDigit(text[i])) i++;
        }
        while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
        if (i >= text.Length) return true;
        string rest = text.Substring(i);
        return rest == "%" || rest.Equals("px", StringComparison.OrdinalIgnoreCase) || rest.Equals("hz", StringComparison.OrdinalIgnoreCase);
    }

    public static bool Shown(DependencyObject d)
    {
        while (d != null)
        {
            var ui = d as UIElement;
            if (ui != null && ui.Visibility != Visibility.Visible) return false;
            d = LogicalTreeHelper.GetParent(d) as DependencyObject;
        }
        return true;
    }

    public static bool Inside(DependencyObject d, string tagPrefix)
    {
        while (d != null)
        {
            var fe = d as FrameworkElement;
            if (fe != null)
            {
                var t = fe.Tag as string;
                if (t != null && (t == tagPrefix || t.StartsWith(tagPrefix))) return true;
            }
            d = LogicalTreeHelper.GetParent(d) as DependencyObject;
        }
        return false;
    }
}

public static class AppSearch
{
    public const string ScopeSettings = "settings";
    public const string ScopeWidgets = "widgets";
    public const string ScopeFolders = "folders";
    public const string ScopeStore = "store";

    public static bool IsBlank(string q) { return string.IsNullOrEmpty(q) || q.Trim().Length == 0; }

    public static bool IsFindChord(Key key, ModifierKeys mods)
    {
        if (key != Key.F) return false;
        if ((mods & ModifierKeys.Control) == 0) return false;
        if ((mods & ModifierKeys.Alt) != 0) return false;
        return true;
    }

    public static bool Contains(string hay, string needle)
    {
        if (string.IsNullOrEmpty(hay) || string.IsNullOrEmpty(needle)) return false;
        if (hay.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        try { if (hay.IndexOf(needle, StringComparison.CurrentCultureIgnoreCase) >= 0) return true; } catch { }
        return false;
    }

    public static bool Hits(string query, IEnumerable<string> fields)
    {
        string q = (query ?? "").Trim();
        if (q.Length == 0 || fields == null) return false;
        foreach (var f in fields) if (Contains(f, q)) return true;
        return false;
    }

    static string mapLang;
    static Dictionary<string, string> shownToKey;

    static void EnsureMap()
    {
        if (mapLang == L.Code && shownToKey != null) return;
        shownToKey = new Dictionary<string, string>(StringComparer.Ordinal);
        mapLang = L.Code;
        foreach (var k in L.Keys)
        {
            string shown = L.In(L.Code, k);
            if (!string.IsNullOrEmpty(shown) && !shownToKey.ContainsKey(shown)) shownToKey[shown] = k;
            if (!string.IsNullOrEmpty(k) && !shownToKey.ContainsKey(k)) shownToKey[k] = k;
        }
    }

    public static string EnglishOf(string shown)
    {
        if (string.IsNullOrEmpty(shown)) return "";
        EnsureMap();
        string s = shown.Trim();
        string key;
        if (shownToKey.TryGetValue(s, out key)) return L.In("en", key) ?? s;
        string prefix = LongestKey(s, true);
        if (prefix != null) return L.In("en", prefix) ?? s;
        return s;
    }

    static string LongestKey(string shown, bool prefixOnly)
    {
        string best = null; int bestLen = 0;
        foreach (var kv in shownToKey)
        {
            if (kv.Key == null || kv.Key.Length < 8 || kv.Key.Length <= bestLen) continue;
            bool ok = prefixOnly ? shown.StartsWith(kv.Key, StringComparison.Ordinal) : shown.IndexOf(kv.Key, StringComparison.Ordinal) >= 0;
            if (ok) { best = kv.Value; bestLen = kv.Key.Length; }
        }
        return best;
    }

    static void Add(List<string> list, string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        s = s.Trim();
        if (s.Length == 0) return;
        for (int i = 0; i < list.Count; i++) if (string.Equals(list[i], s, StringComparison.Ordinal)) return;
        list.Add(s);
    }

    static void AddKey(List<string> list, string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        Add(list, key);
        foreach (var c in L.Codes) Add(list, L.In(c, key));
    }

    // The displayed string, plus every translation of the phrase it is (or starts with, for titles that append a live suffix).
    public static void AddTranslations(List<string> list, string shown)
    {
        if (list == null || string.IsNullOrEmpty(shown)) return;
        Add(list, shown);
        EnsureMap();
        string s = shown.Trim();
        string key;
        if (shownToKey.TryGetValue(s, out key)) AddKey(list, key);
        else
        {
            string prefix = LongestKey(s, true);
            if (prefix != null) AddKey(list, prefix);
        }
        foreach (var kv in shownToKey)
        {
            if (kv.Key == null || kv.Key.Length < 8) continue;
            if (s.IndexOf(kv.Key, StringComparison.Ordinal) >= 0) AddKey(list, kv.Value);
        }
    }

    public static List<string> WidgetFields(string kind)
    {
        var list = new List<string>();
        if (string.IsNullOrEmpty(kind)) return list;
        AddTranslations(list, WidgetStore.NameOf(kind));
        AddTranslations(list, ManagerWindow.DescOf(kind));
        Add(list, kind);
        if (kind.StartsWith("cw:"))
        {
            try
            {
                var p = CommunityStore.Load(kind.Substring(3));
                if (p != null)
                {
                    foreach (var v in p.Names.Values) Add(list, v);
                    foreach (var v in p.Descs.Values) Add(list, v);
                    Add(list, p.Author);
                    Add(list, p.Id);
                }
            }
            catch { }
        }
        return list;
    }

    internal static List<string> StoreFields(StoreItem it)
    {
        var list = new List<string>();
        if (it == null) return list;
        if (!string.IsNullOrEmpty(it.Key))
        {
            foreach (var s in WidgetFields(it.Key)) Add(list, s);
        }
        Add(list, it.Name);
        Add(list, it.Desc);
        Add(list, it.Author);
        Add(list, it.Key);
        if (it.Entry != null && it.Entry.Pkg != null)
        {
            var p = it.Entry.Pkg;
            foreach (var v in p.Names.Values) Add(list, v);
            foreach (var v in p.Descs.Values) Add(list, v);
            Add(list, p.Author);
            Add(list, p.Id);
        }
        return list;
    }

    internal static List<StoreItem> FilterStore(IEnumerable<StoreItem> items, string query)
    {
        var r = new List<StoreItem>();
        if (items == null) return r;
        if (IsBlank(query)) { foreach (var it in items) r.Add(it); return r; }
        foreach (var it in items) if (Hits(query, StoreFields(it))) r.Add(it);
        return r;
    }

    public static List<AppSearchHit> MineHits(string query, IEnumerable<string> keys)
    {
        var r = new List<AppSearchHit>();
        if (IsBlank(query) || keys == null) return r;
        foreach (var k in keys)
        {
            if (string.IsNullOrEmpty(k)) continue;
            var fields = WidgetFields(k);
            if (!Hits(query, fields)) continue;
            var h = new AppSearchHit();
            h.Scope = ScopeWidgets;
            h.Id = k;
            h.Title = WidgetStore.NameOf(k);
            h.Sub = ManagerWindow.DescOf(k);
            h.Badge = L.T("ווידג'טים");
            h.Fields = fields;
            r.Add(h);
        }
        return r;
    }

    public static bool FolderHit(FolderCfg f, string query, List<string> matchedApps)
    {
        if (f == null) return false;
        if (IsBlank(query)) return true;
        bool name = Contains(f.name, query);
        bool app = false;
        if (f.apps != null) foreach (var a in f.apps)
        {
            if (a == null || !Contains(a.name, query)) continue;
            app = true;
            if (matchedApps != null)
            {
                bool seen = false;
                for (int i = 0; i < matchedApps.Count; i++) if (matchedApps[i] == a.name) seen = true;
                if (!seen) matchedApps.Add(a.name);
            }
        }
        return name || app;
    }

    // Blank query: every app. A matching app name: just those apps. Only the folder name: every app. Neither: nothing.
    public static List<int> VisibleApps(FolderCfg f, string query)
    {
        var ix = new List<int>();
        if (f == null || f.apps == null) return ix;
        if (IsBlank(query)) { for (int i = 0; i < f.apps.Count; i++) ix.Add(i); return ix; }
        var apps = new List<int>();
        for (int i = 0; i < f.apps.Count; i++) if (f.apps[i] != null && Contains(f.apps[i].name, query)) apps.Add(i);
        if (apps.Count > 0) return apps;
        if (Contains(f.name, query)) { for (int i = 0; i < f.apps.Count; i++) ix.Add(i); return ix; }
        return ix;
    }

    public static List<AppSearchHit> FolderHits(string query, IEnumerable<FolderCfg> folders)
    {
        var r = new List<AppSearchHit>();
        if (IsBlank(query) || folders == null) return r;
        foreach (var f in folders)
        {
            if (f == null) continue;
            var apps = new List<string>();
            if (!FolderHit(f, query, apps)) continue;
            var h = new AppSearchHit();
            h.Scope = ScopeFolders;
            h.Id = f.id ?? "";
            h.Title = f.name ?? "";
            h.Badge = L.T("תיקיות");
            h.Sub = apps.Count == 0 ? "" : string.Join(" · ", apps.ToArray());
            h.Fields = new List<string>();
            Add(h.Fields, f.name);
            if (f.apps != null) foreach (var a in f.apps) if (a != null) Add(h.Fields, a.name);
            r.Add(h);
        }
        return r;
    }

    public static string DescNear(TextBlock title)
    {
        if (title == null) return "";
        var p = LogicalTreeHelper.GetParent(title) as DependencyObject;
        if (p == null) return "";
        foreach (object c in LogicalTreeHelper.GetChildren(p))
        {
            var tb = c as TextBlock;
            if (tb == null || tb == title || tb.FontWeight == FontWeights.SemiBold) continue;
            string t = (tb.Text ?? "").Trim();
            if (t.Length > 0) return tb.Text ?? "";
        }
        return "";
    }

    public static List<AppSearchHit> Harvest(DependencyObject root, int tab, string tabTitle)
    {
        var hits = new List<AppSearchHit>();
        var st = new HarvestState();
        st.Hits = hits;
        st.Tab = tab;
        st.TabTitle = tabTitle ?? "";
        Walk(root, st);
        return hits;
    }

    class HarvestState
    {
        public List<AppSearchHit> Hits;
        public int Tab;
        public string TabTitle = "";
        public string Section = "";
        public int N;
    }

    static void Walk(DependencyObject d, HarvestState st)
    {
        if (d == null || !SettingLabelRules.Shown(d)) return;
        var tb = d as TextBlock;
        if (SettingLabelRules.IsSection(tb)) st.Section = (tb.Text ?? "").Trim();
        if (SettingLabelRules.IsTitle(tb)) AddHit(st, (tb.Text ?? "").Trim(), DescNear(tb));
        var btn = d as Button;
        if (SettingLabelRules.IsAction(btn)) AddHit(st, ((string)btn.Content).Trim(), "");
        foreach (object c in LogicalTreeHelper.GetChildren(d))
        {
            var dep = c as DependencyObject;
            if (dep != null) Walk(dep, st);
        }
    }

    static void AddHit(HarvestState st, string title, string desc)
    {
        if (string.IsNullOrEmpty(title)) return;
        var h = new AppSearchHit();
        h.Scope = ScopeSettings;
        h.Tab = st.Tab;
        h.Title = title;
        h.Desc = desc ?? "";
        h.Section = st.Section ?? "";
        h.Sub = h.Desc;
        h.Badge = st.TabTitle;
        if (h.Section.Length > 0) h.Badge = h.Badge.Length > 0 ? h.Badge + " · " + h.Section : h.Section;
        h.Id = st.Tab + ":" + st.N;
        st.N++;
        h.Fields = new List<string>();
        AddTranslations(h.Fields, title);
        AddTranslations(h.Fields, h.Desc);
        AddTranslations(h.Fields, h.Section);
        AddTranslations(h.Fields, st.TabTitle);
        st.Hits.Add(h);
    }

    public static List<AppSearchHit> Match(IList<AppSearchHit> hits, string query)
    {
        var r = new List<AppSearchHit>();
        if (hits == null || IsBlank(query)) return r;
        for (int i = 0; i < hits.Count; i++) if (hits[i] != null && Hits(query, hits[i].Fields)) r.Add(hits[i]);
        return r;
    }

    // Settings + the user's widgets + folders. Store catalog items are never added, and a store-scoped hit is dropped.
    public static List<AppSearchHit> Global(string query, IList<AppSearchHit> settings, IEnumerable<string> mineKeys, IEnumerable<FolderCfg> folders)
    {
        var r = new List<AppSearchHit>();
        if (IsBlank(query)) return r;
        if (settings != null) foreach (var h in settings) if (h != null && h.Scope != ScopeStore && Hits(query, h.Fields)) r.Add(h);
        foreach (var h in MineHits(query, mineKeys)) r.Add(h);
        foreach (var h in FolderHits(query, folders)) r.Add(h);
        r.RemoveAll(x => x == null || x.Scope == ScopeStore);
        return r;
    }
}

// Placeholders and the empty state. Hebrew is the key; en, ru, ar, es, fr, de, pt, zh.
static class SearchLang
{
    public static readonly string[] KeysForTest = {
        "חיפוש בחנות הווידג'טים…",
        "חיפוש בווידג'טים שלי…",
        "חיפוש תיקיות ואפליקציות…",
        "חיפוש בהגדרות…",
        "חיפוש מהיר…",
        "אין תוצאות לחיפוש",
        "נקה חיפוש",
        "תיקיות",
    };
    public static void Add(Dictionary<string, string[]> tr)
    {
        if (!tr.ContainsKey("חיפוש בחנות הווידג'טים…")) tr["חיפוש בחנות הווידג'טים…"] = new[] { "Search the widget store…", "Поиск в магазине виджетов…", "البحث في متجر الأدوات…", "Buscar en la tienda de widgets…", "Rechercher dans la boutique de widgets…", "Im Widget-Store suchen…", "Pesquisar na loja de widgets…", "在小组件商店中搜索…" };
        if (!tr.ContainsKey("חיפוש בווידג'טים שלי…")) tr["חיפוש בווידג'טים שלי…"] = new[] { "Search my widgets…", "Поиск в моих виджетах…", "البحث في أدواتي…", "Buscar en mis widgets…", "Rechercher dans mes widgets…", "Meine Widgets durchsuchen…", "Pesquisar nos meus widgets…", "搜索我的小组件…" };
        if (!tr.ContainsKey("חיפוש תיקיות ואפליקציות…")) tr["חיפוש תיקיות ואפליקציות…"] = new[] { "Search folders and apps…", "Поиск папок и приложений…", "البحث في المجلدات والتطبيقات…", "Buscar carpetas y aplicaciones…", "Rechercher des dossiers et des applications…", "Ordner und Apps durchsuchen…", "Pesquisar pastas e aplicativos…", "搜索文件夹和应用…" };
        if (!tr.ContainsKey("חיפוש בהגדרות…")) tr["חיפוש בהגדרות…"] = new[] { "Search settings…", "Поиск в настройках…", "البحث في الإعدادات…", "Buscar en la configuración…", "Rechercher dans les paramètres…", "Einstellungen durchsuchen…", "Pesquisar nas configurações…", "搜索设置…" };
        if (!tr.ContainsKey("חיפוש מהיר…")) tr["חיפוש מהיר…"] = new[] { "Quick search…", "Быстрый поиск…", "بحث سريع…", "Búsqueda rápida…", "Recherche rapide…", "Schnellsuche…", "Busca rápida…", "快速搜索…" };
        if (!tr.ContainsKey("אין תוצאות לחיפוש")) tr["אין תוצאות לחיפוש"] = new[] { "No results", "Нет результатов", "لا توجد نتائج", "No hay resultados", "Aucun résultat", "Keine Ergebnisse", "Nenhum resultado", "没有结果" };
        if (!tr.ContainsKey("נקה חיפוש")) tr["נקה חיפוש"] = new[] { "Clear search", "Очистить поиск", "مسح البحث", "Borrar búsqueda", "Effacer la recherche", "Suche löschen", "Limpar pesquisa", "清除搜索" };
        if (!tr.ContainsKey("תיקיות")) tr["תיקיות"] = new[] { "Folders", "Папки", "المجلدات", "Carpetas", "Dossiers", "Ordner", "Pastas", "文件夹" };
    }
}
