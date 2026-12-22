using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

// Search bars, the Ctrl+F overlay, and the settings index. The index is a throwaway build of each
// real Settings tab (the same FillSettingsBody the window shows), never a hand-written catalog.
partial class ManagerWindow
{
    string storeQuery = "", mineQuery = "", addQuery = "", folderQuery = "", settingsQuery = "", globalQuery = "";
    string pendingJumpTitle, pendingJumpDesc;
    public string LastRevealedSetting;
    public string SearchFocusTarget;
    bool globalOpen, settingsIndexing, settingsSearchOpen;
    List<AppSearchHit> settingsHits;
    string settingsHitsLang;
    readonly List<string> settingsTabTitles = new List<string>();
    readonly Dictionary<string, TextBox> searchBoxes = new Dictionary<string, TextBox>();
    readonly Dictionary<string, TextBlock> searchPlaceholders = new Dictionary<string, TextBlock>();
    readonly Dictionary<string, FrameworkElement> searchBars = new Dictionary<string, FrameworkElement>();
    readonly Dictionary<string, FrameworkElement> searchClears = new Dictionary<string, FrameworkElement>();
    readonly Dictionary<string, TextBlock> allFolderApps = new Dictionary<string, TextBlock>();
    StackPanel storeItemsHost, mineItemsHost, addItemsHost, settingsResultsHost, settingsBodyHost, globalResults, settingsSearchPanel;
    Border settingsSearchButton;
    Grid globalHost;
    TextBlock allFolderEmpty;

    void AttachSearchOverlay(Grid root)
    {
        globalHost = new Grid { Visibility = Visibility.Collapsed, Background = new SolidColorBrush(Color.FromArgb(0x88, 0x08, 0x08, 0x0C)) };
        Grid.SetColumnSpan(globalHost, 2);
        globalHost.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { if (e.OriginalSource == globalHost) CloseGlobal(); };
        var card = new Border
        {
            Width = 560, MaxHeight = 540, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(16, 48, 16, 0), CornerRadius = new CornerRadius(18), Padding = new Thickness(16, 14, 16, 12), Tag = "search-global-card",
            Background = new SolidColorBrush(Color.FromArgb(0xF2, 0x16, 0x16, 0x1C)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, 255, 255, 255)), BorderThickness = new Thickness(1)
        };
        var sp = new StackPanel();
        sp.Children.Add(MakeSearchBar("global", SearchPlaceholder("global"), globalQuery, OnGlobalQuery));
        globalResults = new StackPanel { Tag = "search-results:global" };
        var sv = new ScrollViewer { MaxHeight = 400, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = globalResults, Focusable = false };
        sp.Children.Add(sv);
        card.Child = sp;
        globalHost.Children.Add(card);
        root.Children.Add(globalHost);
    }

    void SearchPreviewKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && globalOpen)
        {
            var tb = Keyboard.FocusedElement as TextBox;
            if (tb != null && (tb.Tag as string) == "search:global" && !string.IsNullOrEmpty(tb.Text)) return;
            CloseGlobal();
            e.Handled = true;
            return;
        }
        if (!AppSearch.IsFindChord(e.Key, Keyboard.Modifiers)) return;
        e.Handled = true;
        if (showSettings) FocusSettingsSearch();
        else if (OnStoreSearchPage()) FocusStoreSearch();
        else OpenGlobal();
    }

    public void ApplyFindShortcut(Key key, ModifierKeys mods)
    {
        if (!AppSearch.IsFindChord(key, mods)) return;
        if (showSettings) FocusSettingsSearch();
        else if (OnStoreSearchPage()) FocusStoreSearch();
        else OpenGlobal();
    }

    public void CloseGlobalForTest() { CloseGlobal(); }
    public bool SettingsSearchOpenForTest { get { return settingsSearchOpen; } }

    bool OnStoreSearchPage()
    {
        if (Pkg.IsPackaged) return false;
        return OnWidgetPage && widgetPage != null && (widgetPage == "store" || widgetPage.StartsWith("store:"));
    }

    public bool GlobalSearchOpen { get { return globalOpen; } }
    public int SettingsPageForTest { get { return settingsPage; } }
    public string WidgetPageForTest { get { return widgetPage; } }
    public int SettingsTabCountForTest { get { EnsureSettingsTabs(); return settingsTabTitles.Count; } }
    public DependencyObject SettingsPaneForTest { get { return paneScroll; } }
    public IList<AppSearchHit> SettingsIndexForTest { get { return EnsureSettingsIndex(); } }
    public void RebuildSettingsIndex() { settingsHits = null; EnsureSettingsIndex(); }
    public void AddFolderForTest(FolderCfg f) { if (f != null) folders.Add(f); }
    public void OpenFolderForTest(string id)
    {
        FolderCfg f = null;
        foreach (var x in folders) if (x != null && x.id == id) f = x;
        if (f == null) return;
        folderQuery = "";
        cur = f; showSettings = false; showAll = false; widgetPage = null; dirty = false;
        BuildSide(); BuildMain();
    }
    public void ShowAllFoldersForTest()
    {
        if (!ConfirmLeave()) return;
        showAll = true; showSettings = false; cur = null; widgetPage = null;
        BuildSide(); BuildMain();
    }
    public void ShowSettingsTabForTest(int page)
    {
        if (!showSettings) CaptureBack();
        showSettings = true; showAll = false; cur = null; widgetPage = null;
        settingsPage = page;
        SettingsScrollSet(page, 0);
        builtSettingsPage = -1;
        OpenCategoryForPage(page);
        settingsQuery = "";
        settingsSearchOpen = false;
        BuildSide(); BuildMain();
    }

    static string SearchPlaceholder(string tag)
    {
        if (tag == "store") return L.T("חיפוש בחנות הווידג'טים…");
        if (tag == "add") return L.T("חיפוש ווידג'טים…");
        if (tag == "mine") return L.T(Pkg.IsPackaged && !OwnerWidgets.AddRemove ? "חיפוש ווידג'טים…" : "חיפוש בווידג'טים שלי…");
        if (tag == "folders") return L.T("חיפוש תיקיות ואפליקציות…");
        if (tag == "settings") return L.T("חיפוש בהגדרות…");
        return L.T("חיפוש מהיר…");
    }

    FrameworkElement MakeSearchBar(string tag, string placeholder, string text, Action<string> onChange)
    {
        if (!Modules.Active(Modules.Search)) return new Border { Visibility = Visibility.Collapsed, Tag = "search-bar:" + tag };
        var host = new Grid { Height = 44, Tag = "search-bar:" + tag, FlowDirection = L.Flow };
        searchBars[tag] = host;
        var chrome = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0xC4, 0x16, 0x16, 0x1C)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, 255, 255, 255)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Tag = "search:" + tag
        };
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var icon = new TextBlock
        {
            Text = "\uE721", FontFamily = Glass.Face("Segoe MDL2 Assets"), FontSize = 15, IsHitTestVisible = false,
            Foreground = new SolidColorBrush(Color.FromArgb(0xCC, 255, 255, 255)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 8, 0)
        };
        g.Children.Add(icon);
        var box = new TextBox
        {
            Background = Brushes.Transparent, BorderThickness = new Thickness(0), BorderBrush = Brushes.Transparent,
            Foreground = Brushes.White, CaretBrush = Brushes.White, FontSize = 15, Padding = new Thickness(0, 6, 0, 6),
            VerticalAlignment = VerticalAlignment.Center, Tag = "search:" + tag
        };
        box.Text = text ?? "";
        Grid.SetColumn(box, 1); g.Children.Add(box);
        var ph = new TextBlock
        {
            Text = placeholder ?? "", FontSize = 15, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromArgb(0x88, 255, 255, 255)), Margin = new Thickness(2, 0, 0, 0), Tag = "search-ph:" + tag
        };
        Grid.SetColumn(ph, 1); g.Children.Add(ph);
        searchPlaceholders[tag] = ph;
        var clear = new Border { Tag = "search-clear:" + tag, Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = L.T("נקה חיפוש"), Padding = new Thickness(8, 0, 12, 0) };
        clear.Child = new TextBlock { Text = "\u00D7", FontSize = 18, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        Grid.SetColumn(clear, 2); g.Children.Add(clear);
        searchClears[tag] = clear;
        searchBoxes[tag] = box;
        Action sync = delegate
        {
            bool empty = string.IsNullOrEmpty(box.Text);
            ph.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            clear.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        };
        sync();
        clear.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; box.Text = ""; try { box.Focus(); } catch { } };
        box.TextChanged += delegate { sync(); if (onChange != null) onChange(box.Text); };
        box.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                if (!string.IsNullOrEmpty(box.Text)) { box.Text = ""; e.Handled = true; }
                else if (tag == "settings") { CloseSettingsSearch(); e.Handled = true; }
                return;
            }
            if (e.Key == Key.Enter && tag == "global")
            {
                var first = FirstGlobalHit();
                if (first != null) { ActivateHit(first); e.Handled = true; }
            }
        };
        chrome.Child = g;
        host.Children.Add(chrome);
        return host;
    }

    void SyncSearchChrome()
    {
        foreach (var kv in searchPlaceholders) if (kv.Value != null) kv.Value.Text = SearchPlaceholder(kv.Key);
        foreach (var kv in searchBars) if (kv.Value != null) kv.Value.FlowDirection = L.Flow;
        foreach (var kv in searchClears) if (kv.Value != null) kv.Value.ToolTip = L.T("נקה חיפוש");
        if (globalOpen) RefreshGlobalResults();
    }

    void FocusStoreSearch()
    {
        SearchFocusTarget = "store";
        if (widgetPage != null && widgetPage.StartsWith("store:")) OpenWidget("store");
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate
        {
            TextBox b;
            if (searchBoxes.TryGetValue("store", out b) && b != null) { try { b.Focus(); Keyboard.Focus(b); } catch { } }
        }));
    }

    void FocusSettingsSearch()
    {
        SearchFocusTarget = "settings";
        if (!showSettings) return;
        settingsSearchOpen = true;
        if (settingsSearchPanel != null) settingsSearchPanel.Visibility = Visibility.Visible;
        ApplySettingsFilter();
        PaintSettingsSearchButton();
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate
        {
            TextBox b;
            if (searchBoxes.TryGetValue("settings", out b) && b != null) { try { b.Focus(); Keyboard.Focus(b); b.SelectAll(); } catch { } }
        }));
    }

    void CloseSettingsSearch()
    {
        settingsSearchOpen = false;
        settingsQuery = "";
        TextBox b;
        if (searchBoxes.TryGetValue("settings", out b) && b != null && b.Text.Length > 0) b.Text = "";
        if (settingsSearchPanel != null) settingsSearchPanel.Visibility = Visibility.Collapsed;
        ApplySettingsFilter();
        PaintSettingsSearchButton();
    }

    void ToggleSettingsSearch()
    {
        if (settingsSearchOpen) CloseSettingsSearch();
        else FocusSettingsSearch();
        PaintSettingsSearchButton();
    }

    void PaintSettingsSearchButton()
    {
        if (settingsSearchButton == null) return;
        settingsSearchButton.Background = new SolidColorBrush(settingsSearchOpen ? Color.FromArgb(0x46, Accent.R, Accent.G, Accent.B) : Color.FromArgb(0x18, 255, 255, 255));
    }

    void OpenGlobal()
    {
        if (globalHost == null) return;
        SearchFocusTarget = "global";
        globalHost.Visibility = Visibility.Visible;
        globalOpen = true;
        RefreshGlobalResults();
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate
        {
            TextBox b;
            if (searchBoxes.TryGetValue("global", out b) && b != null) { try { b.Focus(); Keyboard.Focus(b); b.SelectAll(); } catch { } }
        }));
    }

    void CloseGlobal()
    {
        globalOpen = false;
        if (globalHost != null) globalHost.Visibility = Visibility.Collapsed;
    }

    void OnGlobalQuery(string q) { globalQuery = q ?? ""; RefreshGlobalResults(); }

    AppSearchHit FirstGlobalHit()
    {
        if (AppSearch.IsBlank(globalQuery)) return null;
        if (wcfg == null) wcfg = WidgetStore.Load();
        var hits = AppSearch.Global(globalQuery, EnsureSettingsIndex(), StoreQuery.Mine(wcfg), folders);
        return hits.Count > 0 ? hits[0] : null;
    }

    void RefreshGlobalResults()
    {
        if (globalResults == null) return;
        globalResults.Children.Clear();
        if (AppSearch.IsBlank(globalQuery))
        {
            var hint = UI.Lbl(L.T("חיפוש מהיר…"), 13, false, 0.45);
            hint.Margin = new Thickness(4, 8, 4, 4);
            globalResults.Children.Add(hint);
            return;
        }
        if (wcfg == null) wcfg = WidgetStore.Load();
        var hits = AppSearch.Global(globalQuery, EnsureSettingsIndex(), StoreQuery.Mine(wcfg), folders);
        string[] scopes = { AppSearch.ScopeSettings, AppSearch.ScopeWidgets, AppSearch.ScopeFolders };
        string[] labels = { L.T("הגדרות"), L.T("ווידג'טים"), L.T("תיקיות") };
        int n = 0;
        for (int i = 0; i < scopes.Length; i++)
        {
            var group = new List<AppSearchHit>();
            for (int j = 0; j < hits.Count; j++) if (hits[j].Scope == scopes[i]) group.Add(hits[j]);
            if (group.Count == 0) continue;
            var hd = UI.Lbl(labels[i], 12.5, true, 0.55);
            hd.Margin = new Thickness(4, 10, 4, 4);
            globalResults.Children.Add(hd);
            AddBandedHits(globalResults, group);
            n += group.Count;
        }
        if (n == 0)
        {
            var empty = UI.Lbl(L.T("אין תוצאות לחיפוש"), 14, false, 0.6);
            empty.Tag = "search-empty"; empty.Margin = new Thickness(4, 12, 4, 8);
            globalResults.Children.Add(empty);
        }
    }

    FrameworkElement SearchBandHead()
    {
        var hd = UI.Lbl(L.T("נמצא בתיאור או בטקסט"), 12.5, true, 0.55);
        hd.Tag = "search-band";
        hd.Margin = new Thickness(4, 12, 4, 4);
        hd.FlowDirection = L.Flow;
        return hd;
    }

    void AddBandedHits(Panel host, IList<AppSearchHit> hits)
    {
        if (host == null || hits == null) return;
        bool sawName = false, headed = false;
        for (int i = 0; i < hits.Count; i++)
        {
            var h = hits[i];
            if (h == null) continue;
            if (h.Band != 0)
            {
                if (sawName && !headed) { host.Children.Add(SearchBandHead()); headed = true; }
            }
            else sawName = true;
            host.Children.Add(HitRow(h));
        }
    }

    public void ShowSettingsHitsForTest(IList<AppSearchHit> hits)
    {
        settingsSearchOpen = true;
        if (settingsSearchPanel != null) settingsSearchPanel.Visibility = Visibility.Visible;
        if (settingsResultsHost == null) return;
        settingsResultsHost.Visibility = Visibility.Visible;
        settingsResultsHost.Children.Clear();
        AddBandedHits(settingsResultsHost, hits);
        PaintSettingsSearchButton();
    }

    FrameworkElement HitRow(AppSearchHit h)
    {
        var hit = h;
        var b = new Border
        {
            Tag = "search-hit:" + (h.Scope ?? "") + ":" + (h.Id ?? ""), Cursor = Cursors.Hand, CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 2, 0, 2), Background = Brushes.Transparent
        };
        var sp = new StackPanel();
        var title = UI.Lbl(h.Title ?? "", 15, true, 1);
        title.TextWrapping = TextWrapping.Wrap;
        sp.Children.Add(title);
        if (!string.IsNullOrEmpty(h.Badge))
        {
            var badge = UI.Lbl(h.Badge, 12, false, 0.55);
            badge.Margin = new Thickness(0, 2, 0, 0);
            sp.Children.Add(badge);
        }
        if (!string.IsNullOrEmpty(h.Sub))
        {
            var sub = UI.Lbl(h.Sub, 12.5, false, 0.7);
            sub.Margin = new Thickness(0, 2, 0, 0);
            sub.TextTrimming = TextTrimming.CharacterEllipsis;
            sub.MaxHeight = 40;
            sp.Children.Add(sub);
        }
        b.Child = sp;
        b.MouseEnter += delegate { b.Background = new SolidColorBrush(Color.FromArgb(0x18, 255, 255, 255)); };
        b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
        b.MouseLeftButtonUp += delegate { ActivateHit(hit); };
        return b;
    }

    void ActivateHit(AppSearchHit h)
    {
        if (h == null) return;
        if (h.Scope == AppSearch.ScopeSettings) JumpToSetting(h.Tab, h.Title, h.Desc);
        else if (h.Scope == AppSearch.ScopeWidgets)
        {
            CloseGlobal();
            if (!string.IsNullOrEmpty(h.Id)) OpenWidget(h.Id);
        }
        else if (h.Scope == AppSearch.ScopeFolders)
        {
            CloseGlobal();
            folderQuery = "";
            FolderCfg f = null;
            foreach (var x in folders) if (x != null && x.id == h.Id) { f = x; break; }
            if (f != null) Select(f);
        }
    }

    public void JumpToSetting(int tab, string title, string desc)
    {
        CloseGlobal();
        settingsQuery = "";
        settingsSearchOpen = false;
        if (!showSettings) CaptureBack();
        showSettings = true; showAll = false; cur = null; widgetPage = null;
        settingsPage = tab;
        SettingsScrollSet(tab, 0);
        OpenCategoryForPage(tab);
        pendingJumpTitle = title ?? "";
        pendingJumpDesc = desc ?? "";
        BuildSide(); BuildMain();
    }

    void ScheduleSettingReveal(ScrollViewer sv)
    {
        if (string.IsNullOrEmpty(pendingJumpTitle)) return;
        string title = pendingJumpTitle, desc = pendingJumpDesc;
        pendingJumpTitle = null; pendingJumpDesc = null;
        if (sv != null) sv.Loaded += delegate { RevealSetting(title, desc); };
        RevealSetting(title, desc);
    }

    class FoundLabel { public FrameworkElement Exact, Title, Prefix; }

    void RevealSetting(string title, string desc)
    {
        if (paneScroll == null || string.IsNullOrEmpty(title)) return;
        var found = new FoundLabel();
        WalkFind(paneScroll, title, desc, found);
        FrameworkElement match = found.Exact ?? found.Title ?? found.Prefix;
        if (match == null) return;
        var row = SettingRow(match) as FrameworkElement;
        if (row == null) row = match;
        try { row.BringIntoView(); } catch { }
        try
        {
            var pt = row.TranslatePoint(new Point(0, 0), paneScroll);
            paneScroll.ScrollToVerticalOffset(Math.Max(0, paneScroll.VerticalOffset + pt.Y - 24));
        }
        catch { }
        Flash(row);
        LastRevealedSetting = title;
    }

    void WalkFind(DependencyObject d, string title, string desc, FoundLabel f)
    {
        if (d == null || f == null || !SettingLabelRules.Shown(d)) return;
        var tb = d as TextBlock;
        if (tb != null && SettingLabelRules.IsTitle(tb))
        {
            string t = (tb.Text ?? "").Trim();
            string want = (title ?? "").Trim();
            if (t == want)
            {
                string near = (AppSearch.DescNear(tb) ?? "").Trim();
                if (!string.IsNullOrEmpty(desc) && near == desc.Trim()) f.Exact = tb;
                else if (f.Title == null) f.Title = tb;
            }
            else if (f.Prefix == null && want.Length >= 8 && t.StartsWith(want, StringComparison.Ordinal)) f.Prefix = tb;
            else if (f.Prefix == null && t.Length >= 8 && want.StartsWith(t, StringComparison.Ordinal)) f.Prefix = tb;
        }
        var btn = d as Button;
        if (btn != null && SettingLabelRules.IsAction(btn))
        {
            string t = ((string)btn.Content).Trim();
            if (t == (title ?? "").Trim() && f.Exact == null) f.Exact = btn;
        }
        foreach (object c in LogicalTreeHelper.GetChildren(d))
        {
            var dep = c as DependencyObject;
            if (dep != null) WalkFind(dep, title, desc, f);
        }
    }

    static DependencyObject SettingRow(DependencyObject d)
    {
        DependencyObject last = d;
        while (d != null)
        {
            var fe = d as FrameworkElement;
            if (fe != null)
            {
                var t = fe.Tag as string;
                if (t == "srow:side" || t == "srow:stacked" || t == "about-fact" || t == "set:lang") return fe;
            }
            last = d;
            d = LogicalTreeHelper.GetParent(d) as DependencyObject;
        }
        return last;
    }

    void Flash(FrameworkElement row)
    {
        Color accent = Accent;
        var brush = new SolidColorBrush(Color.FromArgb(0x66, accent.R, accent.G, accent.B));
        Brush old = null;
        var panel = row as Panel;
        var border = row as Border;
        var ctrl = row as Control;
        if (panel != null) { old = panel.Background; panel.Background = brush; }
        else if (border != null) { old = border.Background; border.Background = brush; }
        else if (ctrl != null) { old = ctrl.Background; ctrl.Background = brush; }
        else return;
        var anim = new ColorAnimation(Color.FromArgb(0x66, accent.R, accent.G, accent.B), Color.FromArgb(0x00, accent.R, accent.G, accent.B), new Duration(TimeSpan.FromMilliseconds(1100)));
        anim.BeginTime = TimeSpan.FromMilliseconds(180);
        anim.Completed += delegate
        {
            try
            {
                if (panel != null) panel.Background = old;
                else if (border != null) border.Background = old;
                else if (ctrl != null) ctrl.Background = old;
            }
            catch { }
        };
        brush.BeginAnimation(SolidColorBrush.ColorProperty, anim);
    }

    void RememberSettingsTab(int page, string title)
    {
        if (page < 0) return;
        while (settingsTabTitles.Count <= page) settingsTabTitles.Add("");
        settingsTabTitles[page] = title ?? "";
    }

    string TabTitle(int page)
    {
        if (page < 0 || page >= settingsTabTitles.Count) return "";
        return settingsTabTitles[page] ?? "";
    }

    void EnsureSettingsTabs()
    {
        if (settingsTabTitles.Count > 0) return;
        var saved = GamesNavToggle;
        AddSettingsNav(new StackPanel());
        GamesNavToggle = saved;
    }

    void InvalidateSettingsIndex() { if (!settingsIndexing) settingsHits = null; }

    public List<AppSearchHit> EnsureSettingsIndex()
    {
        if (settingsHits != null && settingsHitsLang == L.Code) return settingsHits;
        if (settingsIndexing) return settingsHits ?? new List<AppSearchHit>();
        settingsIndexing = true;
        int saved = settingsPage;
        var sw = welcomeBtn; var exb = exportBtn; var imb = importBtn;
        var uc = updCheck; var ui = updInstall; var us = updStatus; var bs = backupStatus;
        var gn = GamesNavToggle;
        try
        {
            EnsureSettingsTabs();
            var all = new List<AppSearchHit>();
            for (int i = 0; i < settingsTabTitles.Count; i++)
            {
                settingsPage = i;
                var body = new StackPanel();
                try { FillSettingsBody(body); }
                catch (Exception ex2) { try { Crash.Log("settings-index", ex2); } catch { } }
                foreach (var h in AppSearch.Harvest(body, i, TabTitle(i))) all.Add(h);
            }
            settingsHits = all;
            settingsHitsLang = L.Code;
            return all;
        }
        finally
        {
            settingsPage = saved;
            welcomeBtn = sw; exportBtn = exb; importBtn = imb;
            updCheck = uc; updInstall = ui; updStatus = us; backupStatus = bs;
            GamesNavToggle = gn;
            settingsIndexing = false;
        }
    }

    void OnSettingsQuery(string q) { settingsQuery = q ?? ""; ApplySettingsFilter(); }

    void ApplySettingsFilter()
    {
        if (settingsResultsHost == null) return;
        settingsResultsHost.Children.Clear();
        bool on = settingsSearchOpen && !AppSearch.IsBlank(settingsQuery);
        settingsResultsHost.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        if (!on) return;
        var hits = AppSearch.Match(EnsureSettingsIndex(), settingsQuery);
        if (hits.Count == 0)
        {
            var empty = UI.Lbl(L.T("אין תוצאות לחיפוש"), 14, false, 0.65);
            empty.Tag = "search-empty"; empty.Margin = new Thickness(6, 12, 6, 8);
            settingsResultsHost.Children.Add(empty);
        }
        else AddBandedHits(settingsResultsHost, hits);
    }

    FrameworkElement WidgetSearchBar(string tag)
    {
        string cur = tag == "mine" ? mineQuery : tag == "add" ? addQuery : storeQuery;
        return MakeSearchBar(tag, SearchPlaceholder(tag), cur, delegate(string q)
        {
            if (tag == "mine") { mineQuery = q ?? ""; FillMineItems(); }
            else if (tag == "add") { addQuery = q ?? ""; FillAddItems(); }
            else { storeQuery = q ?? ""; FillStoreItems(false); }
        });
    }

    void FillStoreItems(bool stars)
    {
        if (storeItemsHost == null) return;
        storeItemsHost.Children.Clear();
        if (wcfg == null) wcfg = WidgetStore.Load();
        var all = StoreQuery.Official(wcfg);
        if (CommunityVisible && wcfg.storeFilter != "official") all.AddRange(StoreQuery.Community(communityList, wcfg.storeUrl, wcfg));
        var chips = wcfg.storeChips ?? new List<string>();
        var sorted = StoreQuery.Sort(StoreQuery.Filter(all, wcfg.storeFilter, chips), wcfg.storeSort, StarCache.Get, storeSeed);
        if (stars) RefreshStars(sorted);
        var shown = AppSearch.FilterStore(sorted, storeQuery);
        var nameItems = new List<StoreItem>();
        var otherItems = new List<StoreItem>();
        if (AppSearch.IsBlank(storeQuery)) nameItems.AddRange(shown);
        else foreach (var it in shown)
        {
            if (AppSearch.StoreBand(it, storeQuery) == 0) nameItems.Add(it);
            else otherItems.Add(it);
        }
        AddStoreGroup(nameItems);
        if (nameItems.Count > 0 && otherItems.Count > 0) storeItemsHost.Children.Add(SearchBandHead());
        AddStoreGroup(otherItems);
        if (shown.Count == 0)
        {
            string msg = AppSearch.IsBlank(storeQuery) ? L.T("אין ווידג'טים שמתאימים לסינון הזה.") : L.T("אין תוצאות לחיפוש");
            var empty = UI.Lbl(msg, 13.5, false, 0.6);
            if (!AppSearch.IsBlank(storeQuery)) empty.Tag = "search-empty";
            storeItemsHost.Children.Add(empty);
        }
    }

    void AddStoreGroup(List<StoreItem> items)
    {
        if (storeItemsHost == null || items == null || items.Count == 0 || wcfg == null) return;
        if (wcfg.storeView == "list")
        {
            var list = new StackPanel { Tag = "store-list", Margin = new Thickness(0, 6, 0, 0) };
            foreach (var it in items) list.Children.Add(StoreRow(it));
            storeItemsHost.Children.Add(list);
        }
        else
        {
            var grid = new AutoGrid { Tag = "store-grid", Margin = new Thickness(0, 6, 0, 0), MinItemWidth = 260, Gap = 14, Uniform = true };
            foreach (var it in items) grid.Children.Add(StoreCardBig(it));
            storeItemsHost.Children.Add(grid);
        }
    }

    void FillMineItems()
    {
        if (mineItemsHost == null) return;
        mineItemsHost.Children.Clear();
        if (wcfg == null) wcfg = WidgetStore.Load();
        var mine = StoreQuery.Mine(wcfg);
        var nameKeys = new List<string>();
        var otherKeys = new List<string>();
        foreach (var k in mine)
        {
            if (AppSearch.IsBlank(mineQuery)) { nameKeys.Add(k); continue; }
            int b = AppSearch.WidgetBand(k, mineQuery);
            if (b == 0) nameKeys.Add(k);
            else if (b == 1) otherKeys.Add(k);
        }
        if (mine.Count == 0 && AppSearch.IsBlank(mineQuery))
        {
            var e = UI.Lbl(Pkg.IsPackaged ? L.T("עוד לא הוספת ווידג'טים.") : L.T("עוד לא הוספת ווידג'טים. אפשר להוסיף אותם מהחנות."), 14, false, 0.65);
            e.Margin = new Thickness(0, 12, 0, 10); mineItemsHost.Children.Add(e);
            if (!(Pkg.IsPackaged && !OwnerWidgets.AddRemove))
            {
                var go = Pkg.IsPackaged ? SmallBtn(L.T("הוסף ווידג'ט"), true, delegate { OpenWidget("add"); }) : SmallBtn(L.T("פתח את החנות"), true, delegate { OpenWidget("store"); });
                go.HorizontalAlignment = HorizontalAlignment.Left; go.Tag = Pkg.IsPackaged ? "mine-open-add" : "mine-open-store"; mineItemsHost.Children.Add(go);
            }
            return;
        }
        if (nameKeys.Count == 0 && otherKeys.Count == 0)
        {
            var e = UI.Lbl(L.T("אין תוצאות לחיפוש"), 14, false, 0.65);
            e.Tag = "search-empty"; e.Margin = new Thickness(0, 12, 0, 10); mineItemsHost.Children.Add(e);
            return;
        }
        AddMineGrid(nameKeys);
        if (nameKeys.Count > 0 && otherKeys.Count > 0) mineItemsHost.Children.Add(SearchBandHead());
        AddMineGrid(otherKeys);
    }

    void AddMineGrid(List<string> shown)
    {
        if (mineItemsHost == null || shown == null || shown.Count == 0) return;
        var grid = new AutoGrid { Margin = new Thickness(0, 8, 0, 0), Tag = "mine-grid", MinItemWidth = 340, Gap = 12, Uniform = true };
        foreach (var k in shown)
        {
            string kk = k; var w = wcfg.Get(k); if (w == null) continue;
            var b = new Border { CornerRadius = new CornerRadius(18), Background = new SolidColorBrush(W(0x14)), Padding = new Thickness(14), Tag = "mine-item:" + k };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var tl = Tile(WidgetStore.GlyphOf(k), w.on, 52); tl.VerticalAlignment = VerticalAlignment.Top; g.Children.Add(tl);
            var sp = new StackPanel { Margin = new Thickness(12, 0, 8, 0), VerticalAlignment = VerticalAlignment.Top, Tag = "mine-head" };
            sp.Children.Add(NameWithBadges(WidgetStore.NameOf(k), k, 15, 14));
            string stt = w.on ? L.T("מוצג על שולחן העבודה") : L.T("כבוי");
            if (k == "note") { int n = 1 + wcfg.notes.Count; stt += " · " + string.Format(L.T("{0} פתקים"), n); }
            if (k == "stocks" && wcfg.pins.Count > 0) stt += " · " + string.Format(L.T("{0} מוצמדות"), wcfg.pins.Count);
            var stl = UI.Lbl(stt, 12, false, 0.55); stl.TextWrapping = TextWrapping.NoWrap; stl.TextTrimming = TextTrimming.CharacterEllipsis; sp.Children.Add(stl);
            sp.Children.Add(NetLabel(k, wcfg));
            var bt = new WrapPanel { Tag = "mine-buttons", VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(12, 10, 0, 0) };
            bt.Children.Add(SmallBtn(L.T("הגדרות"), false, delegate { OpenWidget(kk); }));
            if (k == "note")
            {
                var nb = SmallBtn("\uFF0B", true, delegate { wcfg = WidgetStore.Update(c => { c.note.added = true; NoteWidget.Add(c, c.note, false, 0, 0); }); BuildSide(); BuildMain(); });
                nb.Tag = "mine-new-note"; nb.ToolTip = L.T("פתק חדש"); bt.Children.Add(nb);
            }
            if (OwnerWidgets.AddRemove) { var rm = SmallBtn(L.T("הסר"), false, delegate { DeleteWidget(kk); }); rm.Tag = "mine-remove:" + k; bt.Children.Add(rm); }
            foreach (FrameworkElement x in bt.Children) x.Margin = new Thickness(0, 0, 6, 0);
            Grid.SetRow(bt, 2); Grid.SetColumn(bt, 1); Grid.SetColumnSpan(bt, 2); g.Children.Add(bt);
            Grid.SetColumn(sp, 1); g.Children.Add(sp);
            var tg = Toggle(w.on, delegate(bool v) { Wupd(kk, delegate(WCfg x) { x.on = v; if (v) x.added = true; }, false); BuildMain(); });
            tg.Tag = "toggle"; tg.VerticalAlignment = VerticalAlignment.Top; tg.Margin = new Thickness(4, 0, 0, 0); Grid.SetColumn(tg, 2); g.Children.Add(tg);
            b.Child = g; grid.Children.Add(b);
        }
        mineItemsHost.Children.Add(grid);
    }

    bool FolderShownInSide(FolderCfg f)
    {
        if (f == null) return false;
        if (AppSearch.IsBlank(folderQuery)) return true;
        if (showSettings || OnWidgetPage) return true;
        if (f == cur) return true;
        return AppSearch.FolderHit(f, folderQuery, null);
    }

    void OnFolderQuery(string q)
    {
        folderQuery = q ?? "";
        if (!showAll && cur != null && !AppSearch.IsBlank(folderQuery)) RevealSection("apps");
        if (showAll && cur == null) ApplyAllFolderFilter();
        else BuildApps();
        BuildSide();
    }

    // The apps block starts folded. A search has to open it, or the matches sit inside a collapsed panel.
    void RevealSection(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        openSecs.Add(key);
        var body = FindTagged(mainHost, "section-body:" + key) as FrameworkElement;
        if (body != null) { body.Visibility = Visibility.Visible; body.Opacity = 1; body.MaxHeight = double.PositiveInfinity; }
        var chev = FindTagged(mainHost, "section-chevron:" + key) as TextBlock;
        if (chev != null && chev.RenderTransform is RotateTransform) ((RotateTransform)chev.RenderTransform).Angle = 180;
    }

    static DependencyObject FindTagged(DependencyObject d, string tag)
    {
        var fe = d as FrameworkElement;
        if (fe != null && (fe.Tag as string) == tag) return fe;
        if (d == null) return null;
        foreach (object c in LogicalTreeHelper.GetChildren(d))
        {
            var dep = c as DependencyObject;
            if (dep == null) continue;
            var r = FindTagged(dep, tag);
            if (r != null) return r;
        }
        return null;
    }

    void ApplyAllFolderFilter()
    {
        if (!showAll || cur != null) return;
        int shown = 0;
        foreach (var f in folders)
        {
            if (f == null || string.IsNullOrEmpty(f.id)) continue;
            KeyValuePair<Border, CheckBox> kv;
            if (!bulkRows.TryGetValue(f.id, out kv) || kv.Key == null) continue;
            var apps = new List<string>();
            bool ok = AppSearch.IsBlank(folderQuery) || AppSearch.FolderHit(f, folderQuery, apps);
            kv.Key.Visibility = ok ? Visibility.Visible : Visibility.Collapsed;
            if (ok) shown++;
            TextBlock line;
            if (allFolderApps.TryGetValue(f.id, out line) && line != null)
            {
                if (apps.Count == 0 || AppSearch.IsBlank(folderQuery)) { line.Text = ""; line.Visibility = Visibility.Collapsed; }
                else { line.Text = string.Join(" · ", apps.ToArray()); line.Visibility = Visibility.Visible; }
            }
        }
        if (allFolderEmpty != null) allFolderEmpty.Visibility = (!AppSearch.IsBlank(folderQuery) && shown == 0) ? Visibility.Visible : Visibility.Collapsed;
    }
}
