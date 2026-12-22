using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

// Search is indexed from live data. These checks fail when a new setting's label is drawn but missing from that index.
static class SearchSelfTest
{
    static void Pump(int ms)
    {
        var end = DateTime.Now.AddMilliseconds(ms);
        while (DateTime.Now < end)
        {
            var f = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { f.Continue = false; }));
            Dispatcher.PushFrame(f);
            System.Threading.Thread.Sleep(5);
        }
    }

    static void WalkLabels(DependencyObject d, List<string> labels)
    {
        if (d == null || !SettingLabelRules.Shown(d)) return;
        var tb = d as TextBlock;
        if (SettingLabelRules.IsTitle(tb)) labels.Add((tb.Text ?? "").Trim());
        var btn = d as Button;
        if (SettingLabelRules.IsAction(btn)) labels.Add(((string)btn.Content).Trim());
        foreach (object c in LogicalTreeHelper.GetChildren(d))
        {
            var dep = c as DependencyObject;
            if (dep != null) WalkLabels(dep, labels);
        }
    }

    static FrameworkElement FindTag(DependencyObject d, string tag)
    {
        var fe = d as FrameworkElement;
        if (fe != null && (fe.Tag as string) == tag) return fe;
        foreach (object c in LogicalTreeHelper.GetChildren(d))
        {
            var dep = c as DependencyObject;
            if (dep == null) continue;
            var r = FindTag(dep, tag);
            if (r != null) return r;
        }
        return null;
    }

    static TextBox FindBox(DependencyObject d, string tag)
    {
        var tb = d as TextBox;
        if (tb != null && (tb.Tag as string) == tag) return tb;
        foreach (object c in LogicalTreeHelper.GetChildren(d))
        {
            var dep = c as DependencyObject;
            if (dep == null) continue;
            var r = FindBox(dep, tag);
            if (r != null) return r;
        }
        return null;
    }

    static int CountPrefix(DependencyObject d, string prefix)
    {
        int n = 0;
        var fe = d as FrameworkElement;
        if (fe != null && SettingLabelRules.Shown(fe))
        {
            var t = fe.Tag as string;
            if (t != null && t.StartsWith(prefix)) n++;
        }
        foreach (object c in LogicalTreeHelper.GetChildren(d))
        {
            var dep = c as DependencyObject;
            if (dep != null) n += CountPrefix(dep, prefix);
        }
        return n;
    }

    static string Short(string s)
    {
        if (s == null) return "";
        s = s.Replace("\r", " ").Replace("\n", " ");
        if (s.Length > 42) s = s.Substring(0, 42);
        return s;
    }

    public static void Run(Action<string, bool> chk)
    {
        string saved = L.Setting;
        ManagerWindow w = null;
        try
        {
            try { L.Apply("he"); } catch { }
            var official = StoreQuery.Official(new WidgetsCfg());
            foreach (var k in WidgetStore.Kinds)
            {
                string kk = k;
                string name = WidgetStore.NameOf(kk);
                chk("store search finds " + kk + " by its live name", AppSearch.FilterStore(official, name).Any(i => i.Key == kk));
                chk("store search finds " + kk + " by English", AppSearch.FilterStore(official, AppSearch.EnglishOf(name)).Any(i => i.Key == kk));
                chk("store search finds " + kk + " by its id", AppSearch.FilterStore(official, kk).Any(i => i.Key == kk));
            }
            chk("store search matches the clock description in English", AppSearch.FilterStore(official, "desktop clock").Any(i => i.Key == "clock"));
            chk("store search matches Pomodoro from the timer text", AppSearch.FilterStore(official, "Pomodoro").Any(i => i.Key == "timer"));
            chk("store search matches CPU from the performance text", AppSearch.FilterStore(official, "CPU").Any(i => i.Key == "perf"));
            chk("Hebrew clock name still finds the clock", AppSearch.FilterStore(official, "שעון").Any(i => i.Key == "clock"));

            var zebra = new StoreItem();
            zebra.Key = "cw:zebra.only"; zebra.Name = "ZebraCatalogOnly"; zebra.Desc = "only in the store catalog"; zebra.Official = false;
            var justZebra = new List<StoreItem>(); justZebra.Add(zebra);
            chk("store search finds a catalog-only item", AppSearch.FilterStore(justZebra, "ZebraCatalogOnly").Count == 1);
            var noMine = AppSearch.Global("ZebraCatalogOnly", new List<AppSearchHit>(), new string[0], new FolderCfg[0]);
            chk("global search does not list a store-only catalog item", !noMine.Any(h => h.Scope == AppSearch.ScopeStore || h.Scope == AppSearch.ScopeWidgets || (h.Id != null && h.Id.IndexOf("zebra") >= 0)));
            var planted = new AppSearchHit(); planted.Scope = AppSearch.ScopeStore; planted.Id = "cw:zebra.only"; planted.Title = "ZebraCatalogOnly"; planted.Fields = new List<string>(); planted.Fields.Add("ZebraCatalogOnly");
            var plantedList = new List<AppSearchHit>(); plantedList.Add(planted);
            chk("global search drops anything tagged as the store", !AppSearch.Global("ZebraCatalogOnly", plantedList, new string[0], new FolderCfg[0]).Any(h => h.Scope == AppSearch.ScopeStore));

            string clockName = WidgetStore.NameOf("clock");
            chk("my widgets ignores a catalog widget that is not added", AppSearch.MineHits(clockName, new[] { "note" }).Count == 0);
            chk("my widgets finds an added widget by its English name", AppSearch.MineHits(AppSearch.EnglishOf(clockName), new[] { "clock" }).Any(h => h.Scope == AppSearch.ScopeWidgets && h.Id == "clock"));
            chk("global search omits a widget the user has not added", !AppSearch.Global(clockName, new List<AppSearchHit>(), new string[0], new FolderCfg[0]).Any(h => h.Scope == AppSearch.ScopeWidgets || h.Scope == AppSearch.ScopeStore));
            chk("global search lists an added widget under widgets", AppSearch.Global("Pomodoro", new List<AppSearchHit>(), new[] { "timer" }, new FolderCfg[0]).Any(h => h.Scope == AppSearch.ScopeWidgets && h.Id == "timer"));

            var folder = new FolderCfg { id = "z", name = "ZebraFolder", apps = new List<AppCfg>() };
            folder.apps.Add(new AppCfg { name = "Notepad", path = "C:\\secret\\taskmgr.exe" });
            folder.apps.Add(new AppCfg { name = "Paint", path = "C:\\paint.exe" });
            chk("folder search matches the folder name", AppSearch.FolderHits("zebrafolder", new[] { folder }).Any(h => h.Scope == AppSearch.ScopeFolders && h.Id == "z"));
            chk("folder search matches an app inside the folder", AppSearch.FolderHits("paint", new[] { folder }).Any(h => h.Id == "z" && h.Sub.IndexOf("Paint") >= 0));
            chk("folder search does not match an app path", AppSearch.FolderHits("taskmgr", new[] { folder }).Count == 0);
            var apps = AppSearch.VisibleApps(folder, "paint");
            chk("an app-name filter shows that app and keeps its real index", apps.Count == 1 && apps[0] == 1);
            chk("a folder-name filter shows every app", AppSearch.VisibleApps(folder, "zebra").Count == 2);
            chk("a blank folder filter shows every app", AppSearch.VisibleApps(folder, "  ").Count == 2);
            chk("a miss shows no apps", AppSearch.VisibleApps(folder, "no-such-app").Count == 0);
            chk("global search lists the folder, not the store", AppSearch.Global("paint", new List<AppSearchHit>(), new string[0], new[] { folder }).Any(h => h.Scope == AppSearch.ScopeFolders && h.Id == "z")
                && !AppSearch.Global("paint", new List<AppSearchHit>(), new string[0], new[] { folder }).Any(h => h.Scope == AppSearch.ScopeStore));

            chk("Ctrl+F is the find chord", AppSearch.IsFindChord(Key.F, ModifierKeys.Control));
            chk("Ctrl+Shift+F is still the find chord", AppSearch.IsFindChord(Key.F, ModifierKeys.Control | ModifierKeys.Shift));
            chk("Ctrl+Alt+F is not the find chord", !AppSearch.IsFindChord(Key.F, ModifierKeys.Control | ModifierKeys.Alt));
            chk("F alone is not the find chord", !AppSearch.IsFindChord(Key.F, ModifierKeys.None));
            chk("a blank query matches nothing in a result list", AppSearch.Match(new List<AppSearchHit>(), "   ").Count == 0);

            var nameHit = new AppSearchHit { Scope = AppSearch.ScopeSettings, Id = "n", Title = "Paint" };
            nameHit.NameFields.Add("Paint"); nameHit.NameFields.Add("צבע");
            var descHit = new AppSearchHit { Scope = AppSearch.ScopeSettings, Id = "d", Title = "Brush" };
            descHit.NameFields.Add("Brush"); descHit.OtherFields.Add("a paint roller");
            var mixed = new List<AppSearchHit>(); mixed.Add(descHit); mixed.Add(nameHit);
            var ranked = AppSearch.Match(mixed, "paint");
            chk("name matches rank above description-only matches", ranked.Count == 2 && ranked[0].Id == "n" && ranked[0].Band == 0 && ranked[1].Id == "d" && ranked[1].Band == 1);
            chk("a similar description still matches in the second group", AppSearch.BandOf("paints", new[] { "Brush" }, new[] { "use a paint roller" }) == 1 && AppSearch.Similar("paints", new[] { "use a paint roller" }));
            var hi = new StoreItem { Key = "hi", Name = "PaintBox", Desc = "plain" };
            var lo = new StoreItem { Key = "lo", Name = "Other", Desc = "a paint brush" };
            var storeMix = new List<StoreItem>(); storeMix.Add(lo); storeMix.Add(hi);
            var storeRanked = AppSearch.FilterStore(storeMix, "paint");
            chk("store name matches rank above description-only matches", storeRanked.Count == 2 && storeRanked[0].Key == "hi" && storeRanked[1].Key == "lo" && AppSearch.StoreBand(hi, "paint") == 0 && AppSearch.StoreBand(lo, "paint") == 1);
            var byName = new FolderCfg { id = "n", name = "PaintBox", apps = new List<AppCfg>() };
            var byApp = new FolderCfg { id = "a", name = "Work", apps = new List<AppCfg> { new AppCfg { name = "Paint", path = "C:\\p.exe" } } };
            var folderRanked = AppSearch.FolderHits("paint", new[] { byApp, byName });
            chk("folder name matches rank above description-only matches", folderRanked.Count == 2 && folderRanked[0].Id == "n" && folderRanked[0].Band == 0 && folderRanked[1].Id == "a" && folderRanked[1].Band == 1);
            var mineRanked = AppSearch.MineHits("clock", WidgetStore.Kinds);
            bool mineOrder = true; bool sawOther = false; bool sawName = false;
            foreach (var mh in mineRanked)
            {
                if (mh.Band == 0) { sawName = true; if (sawOther) mineOrder = false; }
                else { sawOther = true; }
            }
            chk("widget name matches rank above description-only matches", mineOrder && sawName && AppSearch.WidgetBand("clock", "desktop clock") == 1 && AppSearch.WidgetBand("clock", "Clock") == 0);

            foreach (var key in SearchLang.KeysForTest.Concat(SettingsTreeLang.KeysForTest))
            {
                string kk = key;
                foreach (var code in L.Codes)
                {
                    string cc = code;
                    string v = L.In(cc, kk);
                    chk("search string " + cc + " " + Short(kk), !string.IsNullOrEmpty(v) && (cc == "he" || v != kk));
                }
            }

            Glass.Offscreen = true;
            w = new ManagerWindow(true);
            w.ShowActivated = false; w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -20000; w.Top = 0;
            w.Show(); w.UpdateLayout(); Pump(60);
            int tabs = w.SettingsTabCountForTest;
            chk("settings search discovers every nav tab", tabs >= 4);
            var snapshot = new List<AppSearchHit>(w.SettingsIndexForTest);
            chk("settings index is built from the real pages", snapshot.Count > 0 && snapshot.All(h => h.Scope == AppSearch.ScopeSettings));
            string[] must = { "שפה", "צבע הדגשה", "גודל התיקיות על שולחן העבודה", "הצג שמות אפליקציות", "מספר עמודות", "גודל אייקונים בתיקייה", "מיקום פתיחה", "אנימציות מעבר עכבר", "סגנון", "ריחוף בתוך תיקיות", "ריחוף על שולחן העבודה", "עוצמת ההגדלה", "מהירות", "עוצמת הזוהר", "אנימציית פתיחה וסגירה", "זום", "דהייה", "טשטוש הרקע", "אטימות הלוח", "אייקון רוח רפאים", "הטיה וצל", "מסגרת יעד", "נחיתה אלסטית", "חלקות המעקב", "אנימציות קטנות נוספות", "פתיחה בלחיצה אחת", "מצב מארח (תוכנה קטנה ברקע)", "הפעלה עם Windows", "תיקיות Windows רגילות", "התיקיות אמיתיות", "ייצוא וייבוא הגדרות", "איפוס הגדרות לברירת מחדל", "איפוס Windows והסרה נקייה", "מצב משחק", "הסתר סמלים כשמשחק במסך מלא", "תיקיית משחקים אוטומטית", "המשחקים בתיקייה", "מסך פתיחה", "גרסה מותקנת" };
            foreach (var mk in must) { string title = L.T(mk); chk("every setting stays reachable: " + Short(mk), snapshot.Any(h => h.Title == title || (h.Title != null && h.Title.StartsWith(title)))); }
            chk("takeover stays reachable", snapshot.Any(h => h.Title != null && h.Title.StartsWith(L.T("השתלטות על שולחן העבודה"))));
            chk("refresh rate stays reachable", snapshot.Any(h => h.Title != null && h.Title.StartsWith(L.T("קצב רענון לכל האנימציות"))));
            if (!Pkg.IsPackaged) chk("updates stay reachable", snapshot.Any(h => h.Title == L.T("עדכונים אוטומטיים (GitHub Releases)")) && snapshot.Any(h => h.Title == L.T("בדוק עדכונים")) && snapshot.Any(h => h.Title == L.T("בחירת גרסה")));
            if (Store.LoadSettings().gamesFolder) chk("the game list actions stay reachable", snapshot.Any(h => h.Title == L.T("הוסף משחק…")) && snapshot.Any(h => h.Title == L.T("חלון פרטי משחק")) && snapshot.Any(h => h.Title == L.T("הורד תמונות משחקים חסרות")));
            var perTab = new List<List<string>>();
            for (int i = 0; i < tabs; i++)
            {
                w.ShowSettingsTabForTest(i);
                w.UpdateLayout(); Pump(30);
                var labels = new List<string>();
                WalkLabels(w.SettingsPaneForTest, labels);
                perTab.Add(labels);
                chk("settings tab " + i + " shows setting labels", labels.Count > 0);
                foreach (var grp in labels.GroupBy(x => x))
                {
                    string title = grp.Key;
                    int have = snapshot.Count(h => h.Tab == i && h.Title == title);
                    chk("tab " + i + " index includes \"" + Short(title) + "\"", have >= grp.Count());
                }
            }
            string only0 = perTab.Count > 1 ? perTab[0].FirstOrDefault(t => !perTab[1].Contains(t)) : null;
            string only1 = perTab.Count > 1 ? perTab[1].FirstOrDefault(t => !perTab[0].Contains(t)) : null;
            chk("a general-tab label is not an animations-tab label", !string.IsNullOrEmpty(only0) && snapshot.Any(h => h.Tab == 0 && h.Title == only0) && !snapshot.Any(h => h.Tab == 1 && h.Title == only0));
            chk("an animations-tab label resolves to that tab", !string.IsNullOrEmpty(only1) && snapshot.Any(h => h.Tab == 1 && h.Title == only1) && !snapshot.Any(h => h.Tab == 0 && h.Title == only1));
            string en = AppSearch.EnglishOf(only0 ?? "");
            chk("English fallback finds the same setting", !string.IsNullOrEmpty(only0) && snapshot.Any(h => h.Tab == 0 && h.Title == only0 && AppSearch.Hits(en, h.Fields)));
            var jump = snapshot.FirstOrDefault(h => h.Tab == 1 && h.Title == only1);
            if (jump != null)
            {
                w.ShowSettingsTabForTest(0);
                w.JumpToSetting(jump.Tab, jump.Title, jump.Desc);
                w.UpdateLayout(); Pump(200);
                chk("clicking a setting opens its tab and highlights it", w.SettingsPageForTest == jump.Tab && w.LastRevealedSetting == jump.Title);
            }
            else chk("clicking a setting opens its tab and highlights it", false);
            w.ShowSettingsTabForTest(0);
            var settingsTitle = FindTag(w.Content as DependencyObject, "settings-title") as TextBlock;
            var mag = FindTag(w.Content as DependencyObject, "settings-search-btn");
            var settingsBody = FindTag(w.Content as DependencyObject, "settings-body");
            chk("magnifier sits beside the Settings title", settingsTitle != null && mag != null && settingsTitle.Text == L.T("הגדרות") && LogicalTreeHelper.GetParent(settingsTitle) == LogicalTreeHelper.GetParent(mag));
            chk("the settings page has no search bar", settingsBody != null && FindBox(settingsBody, "search:settings") == null);
            Click(mag); w.UpdateLayout(); Pump(40);
            var setBox = FindBox(w.Content as DependencyObject, "search:settings");
            chk("the magnifier opens settings search", setBox != null && SettingLabelRules.Shown(setBox) && w.SettingsSearchOpenForTest && !SettingLabelRules.Inside(setBox, "settings-body"));
            if (setBox != null && !string.IsNullOrEmpty(only1))
            {
                setBox.Text = only1;
                w.UpdateLayout();
                chk("settings search lists a hit from another tab", CountPrefix(w.Content as DependencyObject, "search-hit:settings:") > 0 && w.SettingsPageForTest == 0);
                setBox.Text = "zzz-no-such-setting";
                w.UpdateLayout();
                var empty = FindTag(w.Content as DependencyObject, "search-empty");
                chk("settings search shows no results", empty != null && empty.Visibility == Visibility.Visible);
            }
            var bandName = new AppSearchHit { Scope = AppSearch.ScopeSettings, Id = "bn", Title = "Paint", Band = 0 };
            var bandDesc = new AppSearchHit { Scope = AppSearch.ScopeSettings, Id = "bd", Title = "Brush", Band = 1 };
            var bandList = new List<AppSearchHit>(); bandList.Add(bandName); bandList.Add(bandDesc);
            w.ShowSettingsHitsForTest(bandList); w.UpdateLayout();
            var band = FindTag(w.Content as DependencyObject, "search-band") as TextBlock;
            chk("description matches sit under a heading", band != null && band.Visibility == Visibility.Visible && band.Text == L.T("נמצא בתיאור או בטקסט"));
            chk("settings hides the app navigation", w.AppNavHiddenForTest());
            w.ShowSettingsSubForTest("design.color");
            w.SetSettingsCategoryOpenForTest("appear", false); w.UpdateLayout();
            chk("a collapsed category hides its sub-categories", FindTag(w.Content as DependencyObject, "settings-sub:appear.hover") == null && FindTag(w.Content as DependencyObject, "settings-sub-on:appear.hover") == null);
            var expand = snapshot.FirstOrDefault(h => h.Tab == w.SettingsPageForSub("appear.hover"));
            if (expand != null)
            {
                w.JumpToSetting(expand.Tab, expand.Title, expand.Desc);
                w.UpdateLayout(); Pump(200);
                chk("a search jump expands the category and selects the sub-category", w.SettingsCategoryOpenForTest("appear") && w.SettingsSubIdForTest() == "appear.hover" && w.LastRevealedSetting == expand.Title);
            }
            else chk("a search jump expands the category and selects the sub-category", false);

            w.MinHeight = 320;
            w.Height = 420;
            w.ShowSettingsSubForTest("design.size"); w.UpdateLayout(); Pump(60);
            var scroll = FindTag(w.Content as DependencyObject, "settings-scroll") as ScrollViewer;
            double target = scroll == null ? 0 : Math.Min(160, scroll.ScrollableHeight);
            if (scroll != null) scroll.ScrollToVerticalOffset(target);
            w.UpdateLayout(); Pump(30);
            double before = scroll == null ? 0 : scroll.VerticalOffset;
            var toggle = FindTag(w.Content as DependencyObject, "toggle");
            Click(toggle); w.UpdateLayout(); Pump(40);
            Click(toggle); w.UpdateLayout(); Pump(40);
            scroll = FindTag(w.Content as DependencyObject, "settings-scroll") as ScrollViewer;
            double afterToggle = scroll == null ? -1 : scroll.VerticalOffset;
            chk("scroll position preserved after a switch", scroll != null && before > 20 && Math.Abs(afterToggle - before) < 8);
            string sizeWas = w.WidgetSizeForTest;
            try
            {
                var sizeSeg = FindTag(w.Content as DependencyObject, "setting-widget-size") as Border;
                var sizeStack = sizeSeg == null ? null : sizeSeg.Child as StackPanel;
                var sizeCell = (sizeStack != null && sizeStack.Children.Count > 1) ? sizeStack.Children[1] as Border : null;
                Click(sizeCell); w.UpdateLayout(); Pump(160);
                var scroll2 = FindTag(w.Content as DependencyObject, "settings-scroll") as ScrollViewer;
                double afterSize = scroll2 == null ? -1 : scroll2.VerticalOffset;
                chk("scroll position preserved after changing a setting", scroll2 != null && before > 20 && Math.Abs(afterSize - before) < 8 && w.WidgetSizeForTest != sizeWas);
            }
            finally { w.SetWidgetSizeForTest(sizeWas); }
            w.MinHeight = 620;
            w.Height = 700;

            w.ShowSettingsSubForTest("design.color"); w.UpdateLayout(); Pump(40);
            string stayed = w.SettingsSubIdForTest();
            Click(FindTag(w.Content as DependencyObject, "settings-cat-open:design"));
            var closeHeights = SampleCatHeight(w, "design");
            bool closeMoved = HeightMoved(closeHeights, false) || HeightMoved(w.SettingsCatHeightsForTest, false);
            int closeMs = w.SettingsCatAnimMsForTest;
            chk("category close changes height over time", w.SettingsCatAnimForTest == "close:design" && (closeMoved || (closeMs <= 1 && w.SettingsCatFromForTest > w.SettingsCatToForTest + 4)));
            Pump(closeMs + 120);
            var closedSub = FindTag(w.Content as DependencyObject, "settings-sub-on:design.color");
            if (closedSub == null) closedSub = FindTag(w.Content as DependencyObject, "settings-sub:design.color");
            var body = FindTag(w.Content as DependencyObject, "settings-body");
            chk("closing the current category keeps its page and hides the sub-categories", stayed == "design.color" && w.SettingsSubIdForTest() == stayed && !SettingLabelRules.Shown(closedSub) && SettingLabelRules.Shown(body));
            Click(FindTag(w.Content as DependencyObject, "settings-cat:design"));
            var openHeights = SampleCatHeight(w, "design");
            bool openMoved = HeightMoved(openHeights, true) || HeightMoved(w.SettingsCatHeightsForTest, true);
            int openMs = w.SettingsCatAnimMsForTest;
            chk("category open changes height over time", w.SettingsCatAnimForTest == "open:design" && (openMoved || (openMs <= 1 && w.SettingsCatToForTest > w.SettingsCatFromForTest + 4)));
            Pump(openMs + 80);
            var openedSub = FindTag(w.Content as DependencyObject, "settings-sub-on:design.color");
            chk("opening the category shows its sub-categories again", openedSub != null && SettingLabelRules.Shown(openedSub));
            chk("category animation follows the refresh rate", w.SettingsCatAnimRateForTest >= 30);
            try { w.SetSmallAnimationsForTest(false); chk("category animation respects reduced motion", w.CatAnimMsForTest() == 1); } finally { w.SetSmallAnimationsForTest(true); }
            bool dormantWas = Motion.Dormant;
            try { Motion.Dormant = true; chk("category animation stops while a game is running", w.CatAnimMsForTest() == 1); }
            finally { Motion.Dormant = dormantWas; }

            w.ShowSettingsSubForTest("design.color");
            w.SetSettingsCategoryOpenForTest("design", true);
            w.SetSettingsCategoryOpenForTest("appear", false);
            w.UpdateLayout(); Pump(40);
            w.SetClientAreaAnimationForTest(false);
            try
            {
                Click(FindTag(w.Content as DependencyObject, "settings-cat:appear"));
                var appearH = new List<double>();
                var designH = new List<double>();
                for (int i = 0; i < 10; i++)
                {
                    Pump(28);
                    NoteCatHeight(w, "appear", appearH);
                    NoteCatHeight(w, "design", designH);
                }
                int winMs = w.SettingsCatAnimMsForTest;
                bool appearMoved = HeightMoved(appearH, true) || HeightMoved(w.SettingsCatHeightsForTest, true);
                chk("category animation keeps its duration when Windows visual effects are off", !w.SettingsWinAnimForTest && winMs >= 240 && winMs <= 320 && w.SettingsCatAnimForTest == "open:appear");
                chk("category height still changes when Windows visual effects are off", appearMoved);
                chk("the category that closes when another opens slides closed", HeightMoved(designH, false));
                Pump(winMs + 120);
                var designLeft = FindTag(w.Content as DependencyObject, "settings-sub-on:design.color");
                if (designLeft == null) designLeft = FindTag(w.Content as DependencyObject, "settings-sub:design.color");
                var appearOn = FindTag(w.Content as DependencyObject, "settings-sub-on:appear.hover");
                chk("opening another category keeps the new page and hides the one that slid closed", w.SettingsSubIdForTest() == "appear.hover" && appearOn != null && SettingLabelRules.Shown(appearOn) && !SettingLabelRules.Shown(designLeft));
            }
            finally { w.ClearClientAreaAnimationForTest(); }

            w.OpenWidget("mine"); w.UpdateLayout();
            chk("leaving settings for my widgets restores the app navigation", w.WidgetPageForTest == "mine" && !w.AppNavHiddenForTest());
            w.OpenSettingsForAudit(); w.UpdateLayout();
            chk("opening settings again hides the app navigation", w.AppNavHiddenForTest());
            var backBtn = FindTag(w.Content as DependencyObject, "settings-back") as Button;
            if (backBtn != null) backBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            w.UpdateLayout(); Pump(40);
            chk("Back returns to my widgets and shows the app navigation", backBtn != null && w.WidgetPageForTest == "mine" && !w.AppNavHiddenForTest());

            var clockWas = WidgetStore.Load().clock;
            string anchorWas = clockWas == null ? "tl" : clockWas.anchor;
            int stampWas = clockWas == null ? 0 : clockWas.anchorStamp;
            bool placedWas = clockWas != null && clockWas.placed;
            double winH = w.Height, winMin = w.MinHeight;
            try
            {
                w.MinHeight = 280; w.Height = 360;
                w.OpenWidget("clock"); w.UpdateLayout(); Pump(50);
                var center = FindButton(w.Content as DependencyObject, L.T("במרכז"));
                KeepPageScroll(w, center, chk, "widget page keeps its scroll position after a button rebuilds it");
            }
            finally
            {
                try { WidgetStore.Update(c => { if (c.clock == null) return; c.clock.anchor = anchorWas; c.clock.anchorStamp = stampWas; c.clock.placed = placedWas; }); } catch { }
                w.MinHeight = winMin; w.Height = winH;
            }

            w.OpenWidget("store"); w.UpdateLayout(); Pump(40);
            string viewWas = "grid";
            try { var loaded = WidgetStore.Load(); if (loaded != null && !string.IsNullOrEmpty(loaded.storeView)) viewWas = loaded.storeView; } catch { }
            try
            {
                w.MinHeight = 280; w.Height = 360; w.UpdateLayout(); Pump(30);
                var listBtn = FindTag(w.Content as DependencyObject, "store-view:list");
                KeepPageScroll(w, listBtn, chk, "store page keeps its scroll position after a control rebuilds it");
            }
            finally
            {
                try { WidgetStore.Update(c => c.storeView = viewWas); } catch { }
                w.MinHeight = winMin; w.Height = winH;
                w.OpenWidget("store"); w.UpdateLayout(); Pump(40);
            }
            var storeBox = FindBox(w.Content as DependencyObject, "search:store");
            int allCards = CountPrefix(w.Content as DependencyObject, "store-item:");
            chk("widget store search bar is there and the catalog is listed", storeBox != null && allCards == WidgetStore.Kinds.Length);
            if (storeBox != null)
            {
                storeBox.Text = "Pomodoro"; w.UpdateLayout();
                int narrowed = CountPrefix(w.Content as DependencyObject, "store-item:");
                chk("store search narrows to the timer", narrowed > 0 && narrowed < allCards && FindTag(w.Content as DependencyObject, "store-item:timer") != null);
                storeBox.Text = "zzz-no-such-widget"; w.UpdateLayout();
                var none = FindTag(w.Content as DependencyObject, "search-empty");
                chk("store search shows no results", CountPrefix(w.Content as DependencyObject, "store-item:") == 0 && none != null && none.Visibility == Visibility.Visible);
                var clear = FindTag(w.Content as DependencyObject, "search-clear:store");
                try
                {
                    if (clear != null && Mouse.PrimaryDevice != null) clear.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                }
                catch { }
                if (storeBox.Text.Length > 0) storeBox.Text = "";
                w.UpdateLayout();
                chk("clearing the store search restores the catalog", storeBox.Text.Length == 0 && CountPrefix(w.Content as DependencyObject, "store-item:") == allCards);
            }
            w.ApplyFindShortcut(Key.F, ModifierKeys.Control); Pump(50);
            chk("Ctrl+F in the store focuses the store search", !w.GlobalSearchOpen && w.SearchFocusTarget == "store");
            w.ApplyFindShortcut(Key.F, ModifierKeys.Control | ModifierKeys.Alt);
            chk("Ctrl+Alt+F does not open search", !w.GlobalSearchOpen);
            w.OpenWidget("store:clock"); w.UpdateLayout(); Pump(30);
            w.ApplyFindShortcut(Key.F, ModifierKeys.Control); Pump(60);
            chk("Ctrl+F on a store details page returns to the store search", w.WidgetPageForTest == "store" && w.SearchFocusTarget == "store" && !w.GlobalSearchOpen);

            w.OpenWidget("mine"); w.UpdateLayout();
            chk("my widgets has a search bar", FindBox(w.Content as DependencyObject, "search:mine") != null);

            var demo = new FolderCfg { id = "srchz", name = "ZebraFolder", apps = new List<AppCfg>() };
            demo.apps.Add(new AppCfg { name = "ZebraApp", path = "C:\\secret\\taskmgr.exe" });
            demo.apps.Add(new AppCfg { name = "OtherApp", path = "C:\\other.exe" });
            w.AddFolderForTest(demo);
            w.ShowAllFoldersForTest(); w.UpdateLayout();
            var folderBox = FindBox(w.Content as DependencyObject, "search:folders");
            chk("folders page has a search bar", folderBox != null);
            if (folderBox != null)
            {
                folderBox.Text = "ZebraApp"; w.UpdateLayout();
                var line = FindTag(w.Content as DependencyObject, "folder-apps:srchz") as TextBlock;
                chk("all-folders search shows the folder and the matching app", line != null && line.Text.IndexOf("ZebraApp") >= 0 && line.Visibility == Visibility.Visible);
                folderBox.Text = "zzz-no-such-folder"; w.UpdateLayout();
                var miss = FindTag(w.Content as DependencyObject, "search-empty");
                chk("all-folders search shows no results", miss != null && miss.Visibility == Visibility.Visible);
            }
            w.OpenFolderForTest("srchz"); w.UpdateLayout();
            var oneBox = FindBox(w.Content as DependencyObject, "search:folders");
            if (oneBox != null)
            {
                oneBox.Text = "ZebraApp"; w.UpdateLayout();
                chk("a folder search shows the matching app", FindBoxText(w.Content as DependencyObject, "ZebraApp") && !FindBoxText(w.Content as DependencyObject, "OtherApp"));
                oneBox.Text = "taskmgr"; w.UpdateLayout();
                var missApp = FindTag(w.Content as DependencyObject, "search-empty");
                chk("a folder search ignores the app path", missApp != null && missApp.Visibility == Visibility.Visible);
                oneBox.Text = "ZebraFolder"; w.UpdateLayout();
                chk("matching only the folder name shows its apps", FindBoxText(w.Content as DependencyObject, "ZebraApp") && FindBoxText(w.Content as DependencyObject, "OtherApp"));
            }
            else chk("a folder search shows the matching app", false);

            w.ApplyFindShortcut(Key.F, ModifierKeys.Control); Pump(40);
            chk("Ctrl+F outside the store opens quick search", w.GlobalSearchOpen && !w.SettingsSearchOpenForTest);
            var gbox = FindBox(w.Content as DependencyObject, "search:global");
            chk("quick search has its own bar", gbox != null);
            if (gbox != null)
            {
                gbox.Text = "ZebraCatalogOnly"; w.UpdateLayout();
                chk("quick search has no store hits", CountPrefix(w.Content as DependencyObject, "search-hit:store") == 0);
                gbox.Text = only0 ?? "שפה"; w.UpdateLayout();
                chk("quick search lists settings", CountPrefix(w.Content as DependencyObject, "search-hit:settings:") > 0);
                gbox.Text = "";
            }
            w.CloseGlobalForTest();
            w.ShowSettingsTabForTest(0);
            w.ApplyFindShortcut(Key.F, ModifierKeys.Control); Pump(40);
            chk("Ctrl+F in settings opens settings search", !w.GlobalSearchOpen && w.SearchFocusTarget == "settings" && w.SettingsSearchOpenForTest);

            try { L.Apply("en"); } catch { }
            Pump(80);
            var ltr = FindTag(w.Content as DependencyObject, "search-bar:settings");
            var ltrIcon = FindTag(w.Content as DependencyObject, "settings-back-icon") as TextBlock;
            var ltrScale = ltrIcon == null ? null : ltrIcon.RenderTransform as ScaleTransform;
            chk("search bars follow LTR", ltr != null && ltr.FlowDirection == FlowDirection.LeftToRight);
            var ltrLab = FindTag(w.Content as DependencyObject, "settings-back-label") as TextBlock;
            chk("Back points left in English", ltrIcon != null && ltrLab != null && ltrLab.Text == "Back" && (ltrScale == null || ltrScale.ScaleX > 0));
            try { L.Apply("ar"); } catch { }
            Pump(80);
            var rtl = FindTag(w.Content as DependencyObject, "search-bar:settings");
            var rtlIcon = FindTag(w.Content as DependencyObject, "settings-back-icon") as TextBlock;
            var rtlScale = rtlIcon == null ? null : rtlIcon.RenderTransform as ScaleTransform;
            chk("search bars follow RTL", rtl != null && rtl.FlowDirection == FlowDirection.RightToLeft);
            chk("Back points right in Arabic", rtlIcon != null && rtlScale != null && rtlScale.ScaleX < 0);
        }
        catch (Exception ex)
        {
            chk("search self-test " + ex.GetType().Name + " " + ex.Message, false);
        }
        finally
        {
            try { if (w != null) w.Close(); } catch { }
            try { L.Apply(saved); } catch { }
        }
    }

    static bool FindBoxText(DependencyObject d, string text)
    {
        var tb = d as TextBox;
        if (tb != null && SettingLabelRules.Shown(tb) && (tb.Text ?? "") == text && (tb.Tag as string) != "search:folders") return true;
        foreach (object c in LogicalTreeHelper.GetChildren(d))
        {
            var dep = c as DependencyObject;
            if (dep != null && FindBoxText(dep, text)) return true;
        }
        return false;
    }

    static void NoteCatHeight(ManagerWindow w, string id, List<double> seen)
    {
        var clip = FindTag(w.Content as DependencyObject, "settings-cat-body:" + id) as FrameworkElement;
        if (clip == null || seen == null) return;
        double h = clip.MaxHeight;
        if (!double.IsNaN(h) && !double.IsInfinity(h) && h >= 0) seen.Add(h);
    }

    static List<double> SampleCatHeight(ManagerWindow w, string id)
    {
        var seen = new List<double>();
        for (int i = 0; i < 10; i++)
        {
            Pump(28);
            var clip = FindTag(w.Content as DependencyObject, "settings-cat-body:" + id) as FrameworkElement;
            if (clip == null) continue;
            double h = clip.MaxHeight;
            if (!double.IsNaN(h) && !double.IsInfinity(h) && h >= 0) seen.Add(h);
        }
        return seen;
    }

    static bool HeightMoved(IList<double> seen, bool opening)
    {
        if (seen == null || seen.Count < 2) return false;
        double first = seen[0];
        for (int i = 1; i < seen.Count; i++)
        {
            if (opening && seen[i] > first + 4) return true;
            if (!opening && seen[i] < first - 4) return true;
        }
        return false;
    }

    static void KeepPageScroll(ManagerWindow w, FrameworkElement click, Action<string, bool> chk, string name)
    {
        if (click == null) { chk(name, false); return; }
        w.UpdateLayout(); Pump(40);
        var sv = FindTag(w.Content as DependencyObject, "page-scroll") as ScrollViewer;
        double target = sv == null ? 0 : Math.Min(180, sv.ScrollableHeight);
        if (sv != null) sv.ScrollToVerticalOffset(target);
        w.UpdateLayout(); Pump(30);
        double before = sv == null ? 0 : sv.VerticalOffset;
        if (click is Button) click.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        else Click(click);
        w.UpdateLayout(); Pump(180);
        var sv2 = FindTag(w.Content as DependencyObject, "page-scroll") as ScrollViewer;
        double after = sv2 == null ? -1 : sv2.VerticalOffset;
        chk(name, sv2 != null && before > 20 && Math.Abs(after - before) < 8);
    }

    static Button FindButton(DependencyObject d, string text)
    {
        var b = d as Button;
        if (b != null && (b.Content as string) == text) return b;
        if (d == null) return null;
        foreach (object c in LogicalTreeHelper.GetChildren(d))
        {
            var dep = c as DependencyObject;
            if (dep == null) continue;
            var r = FindButton(dep, text);
            if (r != null) return r;
        }
        return null;
    }

    static void Click(FrameworkElement el)
    {
        if (el == null || Mouse.PrimaryDevice == null) return;
        try { el.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent }); }
        catch { }
    }
}
