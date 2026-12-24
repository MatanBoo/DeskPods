using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

partial class ManagerWindow
{
    int storeSeed = Environment.TickCount; bool starsBusy;
    public static Func<string, string, bool> TestConfirmDelete;   // selftest: (title, message) -> user confirmed. Null shows the real dialog.
    bool CommunityVisible { get { return Pkg.CommunityAllowed && Modules.Active(Modules.Community) && (communityOpen || (wcfg != null && wcfg.communityWarnSkip)); } }
    bool OnMinePage { get { return OnWidgetPage && (widgetPage == "mine" || widgetPage == "add" || WidgetStore.Kinds.Contains(widgetPage) || (widgetPage ?? "").StartsWith("cw:")); } }
    bool OnStorePage { get { return OnWidgetPage && (widgetPage == "store" || (widgetPage ?? "").StartsWith("store:")); } }

    // ---- sidebar: "Widgets" with two buttons that open pages in the main window
    FrameworkElement NavRow(string page, string glyph, string title, string sub, bool sel)
    {
        var row = new Border { CornerRadius = new CornerRadius(16), Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 6), Cursor = Cursors.Hand, Tag = "widget-nav:" + page, Background = sel ? new SolidColorBrush(W(0x2A)) : Brushes.Transparent };
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.Children.Add(Tile(glyph, sel, 52));
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        sp.Children.Add(UI.Lbl(title, 15.5, true, 1)); sp.Children.Add(UI.Lbl(sub, 12.5, false, 0.55));
        Grid.SetColumn(sp, 1); g.Children.Add(sp); row.Child = g;
        row.MouseEnter += (s, e) => { if (!sel) row.Background = new SolidColorBrush(W(0x16)); };
        row.MouseLeave += (s, e) => { row.Background = sel ? new SolidColorBrush(W(0x2A)) : Brushes.Transparent; };
        row.MouseLeftButtonUp += (s, e) => { if (widgetPage != page || !OnWidgetPage) OpenWidget(page); };
        return row;
    }
    void AddWidgetNav()
    {
        var mine = StoreQuery.Mine(wcfg); int on = mine.Count(k => { var w = wcfg.Get(k); return w != null && w.on; });
        string sub = mine.Count == 0 ? L.T("עוד לא הוספת ווידג'טים") : string.Format(L.T("{0} ווידג'טים · {1} מוצגים"), mine.Count, on);
        if (Pkg.IsPackaged && !OwnerWidgets.AddRemove)
        {
            sideList.Children.Add(NavRow("mine", "\uECA5", L.T("ווידג'טים"), sub, OnMinePage));
            return;
        }
        sideList.Children.Add(NavRow("mine", "\uECA5", L.T("הווידג'טים שלי"), sub, OnMinePage));
        if (Pkg.IsPackaged) sideList.Children.Add(NavRow("add", "\uE710", L.T("הוסף ווידג'ט"), L.T("ווידג'טים מוכנים"), widgetPage == "add"));
        else sideList.Children.Add(NavRow("store", "\uE719", L.T("חנות ווידג'טים"), (Pkg.CommunityAllowed && Modules.Active(Modules.Community)) ? L.T("רשמיים וקהילה") : L.T("רשמי ומאומת"), OnStorePage));
    }


    // v0.13.1 badges next to a widget's name: star = recommended by the developer, check = created by the developer, shield = verified and checked
    public static readonly string[] BadgeTips = { "מומלץ על ידי המפתח", "נוצר על ידי המפתח", "מאומת ונבדק" };   // check = created by the developer
    FrameworkElement BadgeIcon(int which, double size)
    {
        var g = new Grid { Width = size + 4, Height = size + 4, Margin = new Thickness(4, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Background = Brushes.Transparent, Tag = "badge:" + (which == 0 ? "recommended" : which == 1 ? "developer" : "verified") };
        if (which == 0) g.Children.Add(new TextBlock { Text = "\uE735", FontFamily = Glass.Face("Segoe MDL2 Assets"), FontSize = size, Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xC4, 0x2E)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        else if (which == 1)
        {
            g.Children.Add(new System.Windows.Shapes.Ellipse { Width = size + 2, Height = size + 2, Fill = new SolidColorBrush(Accent) });
            g.Children.Add(new TextBlock { Text = "\uE73E", FontFamily = Glass.Face("Segoe MDL2 Assets"), FontSize = size * 0.62, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold });
        }
        else
        {
            g.Children.Add(new TextBlock { Text = "\uEA18", FontFamily = Glass.Face("Segoe MDL2 Assets"), FontSize = size, Foreground = new SolidColorBrush(Color.FromRgb(0x34, 0xC7, 0x59)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
            g.Children.Add(new TextBlock { Text = "\uE73E", FontFamily = Glass.Face("Segoe MDL2 Assets"), FontSize = size * 0.45, Foreground = Brushes.White, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, size * 0.08) });
        }
        // the tooltip opens right next to the icon, fast
        var tip = new ToolTip { Content = L.T(BadgeTips[which]), Placement = PlacementMode.Right, HorizontalOffset = 4, PlacementTarget = g };
        g.ToolTip = tip; ToolTipService.SetInitialShowDelay(g, 120); ToolTipService.SetShowDuration(g, 15000); ToolTipService.SetPlacement(g, PlacementMode.Right);
        return g;
    }
    FrameworkElement BadgeIcons(bool rec, bool dev, bool ver, double size)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Tag = "badges" };
        if (rec) sp.Children.Add(BadgeIcon(0, size)); if (dev) sp.Children.Add(BadgeIcon(1, size)); if (ver) sp.Children.Add(BadgeIcon(2, size));
        return sp;
    }
    // badges of any widget key (official: ours, checked; community: only what the official catalog says)
    void FlagsOf(string key, out bool rec, out bool dev, out bool ver)
    {
        rec = dev = ver = false;
        if (!key.StartsWith("cw:")) { WidgetStore.ListingBadges(key, out rec, out dev, out ver); return; }   // v0.14.0 new widgets: only "created by the developer"; Discord: none of these badges
        if (communityList == null || !StoreQuery.Trusted(wcfg != null ? wcfg.storeUrl : "")) return;
        var e = communityList.FirstOrDefault(x => "cw:" + x.Id == key); if (e == null) return;
        rec = e.Recommended; dev = e.ByDeveloper; ver = e.Verified;
    }
    // the name takes what's left and ellipsizes (full name in the tooltip); the badges sit right after it and are never cut
    public static FrameworkElement NameRow(TextBlock nm, FrameworkElement badges)
    {
        var g = new Grid { HorizontalAlignment = HorizontalAlignment.Left, Tag = "name-row" };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        nm.TextTrimming = TextTrimming.CharacterEllipsis; nm.TextWrapping = TextWrapping.NoWrap; nm.MaxWidth = double.PositiveInfinity; nm.ToolTip = nm.Text; nm.MinWidth = 24;
        g.Children.Add(nm); badges.Margin = new Thickness(2, 0, 0, 0); Grid.SetColumn(badges, 1); g.Children.Add(badges);
        return g;
    }
    FrameworkElement NameWithBadges(string name, string key, double fontSize, double badgeSize)
    {
        bool a, b, c; FlagsOf(key, out a, out b, out c);
        if (Array.IndexOf(WidgetStore.CreatorOnly, key) >= 0) { a = false; b = false; c = false; }   // v0.14.0 new widgets: no icon next to the name, only the "created by the developer" text
        var nm = UI.Lbl(name, fontSize, true, 1); nm.VerticalAlignment = VerticalAlignment.Center;
        return NameRow(nm, BadgeIcons(a, b, c, badgeSize));
    }

    // v0.13.1 grid view: a large card with a big screenshot; list view: one row per widget (small logo, name, short description)
    string ShotOf(StoreItem it, out string host)
    {
        host = it.Host;
        if (it.Official) return OfficialInfo.Shots(it.Key).FirstOrDefault() ?? "";
        var p = it.Entry != null ? it.Entry.Pkg : null; if (p == null) return "";
        var m = p.Media.FirstOrDefault(x => x.Type == "image"); if (m == null) return "";
        return StoreMedia.Resolve(it.Entry.Loc, m.Url) ?? "";
    }
    FrameworkElement StoreCardBig(StoreItem it)
    {
        var b = new Border { CornerRadius = new CornerRadius(18), Background = new SolidColorBrush(W(0x14)), Cursor = Cursors.Hand, Tag = "store-item:" + it.Key, ClipToBounds = true };
        var sp = new StackPanel();
        var pic = new Border { Height = 170, CornerRadius = new CornerRadius(18, 18, 0, 0), Background = new LinearGradientBrush(Color.FromArgb(0x55, Accent.R, Accent.G, Accent.B), Color.FromArgb(0x22, 255, 255, 255), 35), Tag = "store-shot", FlowDirection = FlowDirection.LeftToRight };   // images never mirror in RTL
        var gl = new TextBlock { Text = it.Glyph, FontFamily = Glass.Face("Segoe MDL2 Assets"), FontSize = 54, Foreground = new SolidColorBrush(W(0xCC)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        pic.Child = gl;
        string host; string shot = ShotOf(it, out host);
        if (shot != "") LoadImg(shot, host, 600, bmp => { pic.Child = null; pic.Background = new ImageBrush(bmp) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top }; });
        sp.Children.Add(pic);
        var body = new StackPanel { Margin = new Thickness(14, 10, 14, 14) };
        var nm = UI.Lbl(it.Name, 15.5, true, 1); nm.VerticalAlignment = VerticalAlignment.Center;
        body.Children.Add(NameRow(nm, BadgeIcons(it.Recommended, it.ByDeveloper, it.Verified, 14)));
        var sub = new List<string> { it.Author }; int st = it.Repo == "" ? -1 : StarCache.Get(it.Repo); if (st >= 0) sub.Add("\u2605 " + st); if (!it.Official) sub.Add(L.T("קהילה"));
        body.Children.Add(UI.Lbl(string.Join(" · ", sub), 11.5, false, 0.5));
        var d = UI.Lbl(it.Desc, 12, false, 0.65); d.TextWrapping = TextWrapping.Wrap; d.TextTrimming = TextTrimming.CharacterEllipsis; d.Height = 34; d.Margin = new Thickness(0, 6, 0, 4); body.Children.Add(d);
        body.Children.Add(NetLabel(it.Key, wcfg));
        if (it.Official || it.Entry == null || it.Entry.Pkg != null) { var ab = SmallBtn(StoreQuery.ActionText(it.Official, it.Added), !it.Added, () => AddRemove(it)); ab.Tag = it.Added ? "store-remove:" + it.Key : it.Official ? "store-add:" + it.Key : "store-download:" + it.Key; ab.HorizontalAlignment = HorizontalAlignment.Left; body.Children.Add(ab); }
        sp.Children.Add(body); b.Child = sp;
        b.MouseEnter += (s, e) => b.Background = new SolidColorBrush(W(0x1C)); b.MouseLeave += (s, e) => b.Background = new SolidColorBrush(W(0x14));
        b.MouseLeftButtonUp += (s, e) => { if (e.OriginalSource is DependencyObject && FindParentButton((DependencyObject)e.OriginalSource)) return; OpenWidget("store:" + it.Key); };
        return b;
    }
    FrameworkElement StoreRow(StoreItem it)
    {
        var b = new Border { CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(W(0x14)), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 0, 0, 8), Cursor = Cursors.Hand, Tag = "store-item:" + it.Key };
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.Children.Add(ItemLogo(it, 40));
        var sp = new StackPanel { Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
        var nm = UI.Lbl(it.Name, 14.5, true, 1); nm.VerticalAlignment = VerticalAlignment.Center;
        var bdg = new StackPanel { Orientation = Orientation.Horizontal }; bdg.Children.Add(BadgeIcons(it.Recommended, it.ByDeveloper, it.Verified, 13));
        int st = it.Repo == "" ? -1 : StarCache.Get(it.Repo); if (st >= 0) { var sl = UI.Lbl("  \u2605 " + st, 11.5, false, 0.5); sl.VerticalAlignment = VerticalAlignment.Center; bdg.Children.Add(sl); }
        sp.Children.Add(NameRow(nm, bdg));
        var d = UI.Lbl(it.Desc, 12, false, 0.6); d.TextTrimming = TextTrimming.CharacterEllipsis; d.TextWrapping = TextWrapping.NoWrap; sp.Children.Add(d);
        sp.Children.Add(NetLabel(it.Key, wcfg));
        Grid.SetColumn(sp, 1); g.Children.Add(sp);
        if (it.Official || it.Entry == null || it.Entry.Pkg != null) { var ab = SmallBtn(StoreQuery.ActionText(it.Official, it.Added), !it.Added, () => AddRemove(it)); ab.Tag = it.Added ? "store-remove:" + it.Key : it.Official ? "store-add:" + it.Key : "store-download:" + it.Key; ab.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(ab, 2); g.Children.Add(ab); }
        b.Child = g;
        b.MouseEnter += (s, e) => b.Background = new SolidColorBrush(W(0x1C)); b.MouseLeave += (s, e) => b.Background = new SolidColorBrush(W(0x14));
        b.MouseLeftButtonUp += (s, e) => { if (e.OriginalSource is DependencyObject && FindParentButton((DependencyObject)e.OriginalSource)) return; OpenWidget("store:" + it.Key); };
        return b;
    }
    FrameworkElement ViewToggle()
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        foreach (var v in new[] { "grid", "list" })
        {
            string vv = v; bool on = (wcfg.storeView ?? "grid") == v;
            var bt = new Border { Width = 34, Height = 30, CornerRadius = new CornerRadius(v == "grid" ? 10 : 0, v == "list" ? 10 : 0, v == "list" ? 10 : 0, v == "grid" ? 10 : 0), Cursor = Cursors.Hand, Tag = "store-view:" + v,
                Background = on ? new SolidColorBrush(Accent) : new SolidColorBrush(W(0x22)), ToolTip = v == "grid" ? L.T("תצוגת כרטיסים") : L.T("תצוגת רשימה"),
                Child = new TextBlock { Text = v == "grid" ? "\uF0E2" : "\uE8FD", FontFamily = Glass.Face("Segoe MDL2 Assets"), FontSize = 14, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            bt.MouseLeftButtonUp += (s, e) => { if (wcfg.storeView == vv) return; wcfg = WidgetStore.Update(c => c.storeView = vv); BuildMain(); };
            sp.Children.Add(bt);
        }
        return sp;
    }
    Border Pill(string text, Color bg, string tag)
    {
        return new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(8, 2, 8, 3), Margin = new Thickness(0, 4, 6, 0), Background = new SolidColorBrush(bg), Tag = tag,
            Child = new TextBlock { Text = text, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White } };
    }
    WrapPanel Badges(StoreItem it)
    {
        var wp = new WrapPanel();
        if (!it.Official) wp.Children.Add(Pill(L.T("קהילה"), W(0x3A), "badge-community"));
        return wp;
    }
    FrameworkElement ItemLogo(StoreItem it, double size)
    {
        var t = Tile(it.Glyph, it.On, size); t.FlowDirection = FlowDirection.LeftToRight;
        if (it.Logo != "") LoadImg(it.Logo, it.Host, (int)(size * 2), b => { t.Child = null; t.Background = new ImageBrush(b) { Stretch = Stretch.UniformToFill }; });
        return t;
    }
    void AddRemove(StoreItem it)
    {
        if (it.Added) { DeleteWidget(it.Key); return; }
        if (it.Official) Wupd(it.Key, x => { x.added = true; x.on = true; }, false);
        else { string err; if (!CommunityStore.Install(it.Entry, out err)) SetCommunityErr("add", err); }
        wcfg = WidgetStore.Load(); BuildSide(); BuildMain();
    }
    // full delete, after a confirmation: a community widget loses its files, settings and cached images; a built-in one leaves My widgets and its settings reset
    public void DeleteWidget(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        if (Pkg.IsPackaged && !OwnerWidgets.AddRemove) return;
        bool community = key.StartsWith("cw:");
        string name = WidgetStore.NameOf(key); if (string.IsNullOrEmpty(name)) name = key;
        string title = L.T("מחיקת ווידג'ט");
        string msg = Pkg.IsPackaged
            ? string.Format(L.T("למחוק את \"{0}\"? הוא יוסר מהווידג'טים שלך וההגדרות שלו יתאפסו. אפשר להוסיף אותו שוב."), name)
            : string.Format(community
                ? L.T("למחוק את \"{0}\"? הוא יימחק מהמחשב, כולל הקבצים שהורדו וההגדרות שלו. אפשר להוריד אותו שוב מהחנות.")
                : L.T("למחוק את \"{0}\"? הוא יוסר מהווידג'טים שלך וההגדרות שלו יתאפסו. אפשר להוסיף אותו שוב מהחנות."), name);
        bool yes = TestConfirmDelete != null ? TestConfirmDelete(title, msg) : Dlg.Confirm(this, title, msg, L.T("מחק"), L.T("ביטול"), true);
        if (!yes) return;
        if (community && Pkg.IsPackaged) OwnerWidgets.Unadd(key.Substring(3));
        else if (community) CommunityStore.Remove(key.Substring(3));
        else WidgetStore.DeleteBuiltin(key);
        if (widgetPage == key) widgetPage = "mine";
        wcfg = WidgetStore.Load(); BuildSide(); BuildMain();
    }
    static bool FindParentButton(DependencyObject d) { while (d != null) { if (d is ButtonBase) return true; d = VisualTreeHelper.GetParent(d); } return false; }
    FrameworkElement Chip(string label, bool on, Action click, string tag)
    {
        var b = new Border { CornerRadius = new CornerRadius(14), Padding = new Thickness(12, 5, 12, 6), Margin = new Thickness(0, 0, 8, 8), Cursor = Cursors.Hand, Tag = tag,
            Background = on ? new SolidColorBrush(Accent) : new SolidColorBrush(W(0x22)), BorderBrush = new SolidColorBrush(W(0x40)), BorderThickness = new Thickness(on ? 0 : 1) };
        b.Child = new TextBlock { Text = (on ? "\u2713 " : "") + label, FontSize = 12.5, Foreground = Brushes.White };
        b.MouseLeftButtonUp += (s, e) => click();
        return b;
    }
    string SortName(string s)
    {
        return s == "updated" ? L.T("עודכן לאחרונה") : s == "name" ? L.T("שם") : s == "random" ? L.T("סדר אקראי") : L.T("כוכבים ב-GitHub");
    }
    FrameworkElement SortButton()
    {
        var btn = SmallBtn(L.T("מיין לפי") + ": " + SortName(wcfg.storeSort) + "  \u25BE", false, () => { }); btn.Tag = "store-sort";
        var pop = new Popup { PlacementTarget = btn, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true };
        var list = new StackPanel();
        foreach (var s in StoreQuery.Sorts)
        {
            string ss = s; bool sel = wcfg.storeSort == s;
            var row = new Border { Padding = new Thickness(14, 8, 14, 8), Cursor = Cursors.Hand, Background = sel ? new SolidColorBrush(W(0x33)) : Brushes.Transparent, Tag = "store-sort:" + s,
                Child = new TextBlock { Text = (sel ? "\u2713 " : "    ") + SortName(s), Foreground = Brushes.White, FontSize = 13 } };
            row.MouseEnter += (a, e) => row.Background = new SolidColorBrush(W(0x2A)); row.MouseLeave += (a, e) => row.Background = sel ? new SolidColorBrush(W(0x33)) : Brushes.Transparent;
            row.MouseLeftButtonUp += (a, e) => { pop.IsOpen = false; if (ss == "random") storeSeed = Environment.TickCount; wcfg = WidgetStore.Update(c => c.storeSort = ss); BuildMain(); };
            list.Children.Add(row);
        }
        pop.Child = new Border { Background = new SolidColorBrush(Color.FromArgb(0xF2, 0x26, 0x26, 0x2C)), CornerRadius = new CornerRadius(12), Padding = new Thickness(4), BorderBrush = new SolidColorBrush(W(0x40)), BorderThickness = new Thickness(1), Child = list, FlowDirection = L.Flow };
        btn.Click += (s, e) => pop.IsOpen = true;
        return btn;
    }
    bool AskCommunity()
    {
        if (CommunityVisible) return true;
        if (!LockedUi.WarnBox(this, L.T("ווידג'טים מהקהילה"), L.T("הווידג'טים בקהילה אינם רשמיים ולא נבדקו על ידי המפתח. ההורדה והשימוש בהם על אחריותך בלבד.") + "\n\n" + L.T("כדי לשמור עליך, ווידג'ט מהקהילה לא יכול להריץ קוד ולא יכול לגשת לקבצים או למחשב. הוא רק מציג טקסט ותמונות, ומתחבר לאינטרנט רק לכתובות שהוא מצהיר עליהן."),
            wcfg.communityWarnSkip, () => { wcfg = WidgetStore.Update(c => c.communityWarnSkip = true); })) return false;
        communityOpen = true; LoadCommunity(); return true;
    }
    void RefreshStars(IEnumerable<StoreItem> items)
    {
        if (starsBusy) return; var repos = items.Select(x => x.Repo).Where(StarCache.RepoOk).Distinct().ToList();
        if (StarCache.Blocked(DateTime.UtcNow) || StarCache.Stale(repos, DateTime.UtcNow).Count == 0) return;
        starsBusy = true;
        WNet.Async(Dispatcher, () => StarCache.Refresh(repos), ch => { starsBusy = false; if (ch && OnWidgetPage && widgetPage == "store") BuildMain(); }, ex => { starsBusy = false; });
    }

    // ---- the store page (GitHub build). The Store build never builds it.
    void BuildStoreApp()
    {
        if (Pkg.IsPackaged) { widgetPage = OwnerWidgets.AddRemove ? "add" : "mine"; if (OwnerWidgets.AddRemove) BuildAddWidgets(); else BuildMyWidgets(); return; }
        wcfg = WidgetStore.Load();
        if ((!Pkg.CommunityAllowed || !Modules.Active(Modules.Community)) && wcfg.storeFilter != "official") wcfg.storeFilter = "official";
        if (CommunityVisible && communityList == null && !communityBusy && string.IsNullOrEmpty(communityErr)) LoadCommunity();
        var root = new StackPanel { Margin = new Thickness(36, 28, 36, 30), Tag = "widget-page:store" };
        var head = new Grid(); head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var ht = new StackPanel(); ht.Children.Add(UI.Lbl(L.T("חנות ווידג'טים"), 26, true, 1));
        var sub = UI.Lbl((Pkg.CommunityAllowed && Modules.Active(Modules.Community)) ? L.T("הוסף ווידג'טים לשולחן העבודה. הרשמיים נבנו ונבדקו על ידי DeskPods; ווידג'טים מהקהילה נוצרו על ידי משתמשים.") : L.T("הוסף ווידג'טים לשולחן העבודה. כל הווידג'טים כאן רשמיים, נבנו ונבדקו על ידי DeskPods."), 13, false, 0.6);
        sub.TextWrapping = TextWrapping.Wrap; ht.Children.Add(sub); head.Children.Add(ht);
        var mineB = SmallBtn(L.T("הווידג'טים שלי"), false, () => OpenWidget("mine")); mineB.VerticalAlignment = VerticalAlignment.Top; Grid.SetColumn(mineB, 1); head.Children.Add(mineB);
        root.Children.Add(head);
        var storeBar = WidgetSearchBar("store"); storeBar.Margin = new Thickness(0, 14, 0, 2); root.Children.Add(storeBar);
        // filter + sort
        var bar = new Grid { Margin = new Thickness(0, 16, 0, 8) }; bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        if (Pkg.CommunityAllowed && Modules.Active(Modules.Community))
        {
            string[] fl = { L.T("כולם"), L.T("רשמיים"), L.T("קהילה") };
            var seg = Segmented(fl, Math.Max(0, Array.IndexOf(StoreQuery.Filters, wcfg.storeFilter)), i =>
            {
                string f = StoreQuery.Filters[i];
                if (f != "official" && !AskCommunity()) { BuildMain(); return; }
                wcfg = WidgetStore.Update(c => c.storeFilter = f); BuildMain();
            });
            ((FrameworkElement)seg).Tag = "store-filter"; ((FrameworkElement)seg).HorizontalAlignment = HorizontalAlignment.Left; bar.Children.Add(seg);
        }
        var tools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; tools.Children.Add(ViewToggle());
        var sb = SortButton(); ((FrameworkElement)sb).VerticalAlignment = VerticalAlignment.Center; tools.Children.Add(sb); Grid.SetColumn(tools, 1); bar.Children.Add(tools);
        root.Children.Add(bar);
        var chips = new WrapPanel { Tag = "store-chips" }; var on = wcfg.storeChips ?? new List<string>();
        string[] cl = { L.T("מומלצים על ידי המפתח"), L.T("נוצרו על ידי המפתח"), L.T("מאומתים") };
        for (int i = 0; i < StoreQuery.Chips.Length; i++)
        {
            string ch = StoreQuery.Chips[i];
            chips.Children.Add(Chip(cl[i], on.Contains(ch), () => { wcfg = WidgetStore.Update(c => { if (c.storeChips.Contains(ch)) c.storeChips.Remove(ch); else c.storeChips.Add(ch); }); BuildMain(); }, "store-chip:" + ch));
        }
        root.Children.Add(chips);
        storeItemsHost = new StackPanel { Tag = "store-items" };
        root.Children.Add(storeItemsHost);
        FillStoreItems(true);
        // community: invitation / status / catalog address
        if (Pkg.CommunityAllowed && Modules.Active(Modules.Community) && wcfg.storeFilter != "official")
        {
            if (!CommunityVisible)
            {
                var inv = new Border { CornerRadius = new CornerRadius(18), Background = new SolidColorBrush(W(0x14)), Padding = new Thickness(16), Margin = new Thickness(0, 6, 0, 0), Tag = "store-community-invite" };
                var isp = new StackPanel(); isp.Children.Add(UI.Lbl(L.T("ווידג'טים מהקהילה"), 15, true, 1));
                var it2 = UI.Lbl(L.T("ווידג'טים שאנשים מהקהילה יצרו ושיתפו. הם לא רשמיים ולא נבדקים על ידי המפתח."), 12.5, false, 0.65); it2.TextWrapping = TextWrapping.Wrap; isp.Children.Add(it2);
                var go = SmallBtn(L.T("הצג ווידג'טים מהקהילה"), true, () => { if (AskCommunity()) BuildMain(); }); go.Tag = "store-enter"; go.HorizontalAlignment = HorizontalAlignment.Left; isp.Children.Add(go);
                inv.Child = isp; root.Children.Add(inv);
            }
            else
            {
                if (communityBusy) root.Children.Add(UI.Lbl(L.T("טוען את הקטלוג…"), 13, false, 0.6));
                else if (!string.IsNullOrEmpty(communityErr)) { var er = UI.Lbl(communityErr, 13, false, 0.7); er.TextWrapping = TextWrapping.Wrap; root.Children.Add(er); }
                var box = new TextBox { Text = wcfg.storeUrl ?? "", MinWidth = 320, FlowDirection = FlowDirection.LeftToRight, Margin = new Thickness(0, 6, 8, 0), Tag = "store-url" };
                var row = new WrapPanel(); row.Children.Add(box);
                row.Children.Add(SmallBtn(L.T("טען מחדש"), false, () => { string u = box.Text.Trim(); if (u == "") u = CwCatalog.DefaultUrl; wcfg = WidgetStore.Update(c => c.storeUrl = u); communityList = null; communityErr = null; LoadCommunity(); BuildMain(); }));
                var rd2 = SmallBtn(L.T("שחזר ברירת מחדל"), false, () => { wcfg = WidgetStore.Update(c => c.storeUrl = CwCatalog.DefaultUrl); communityList = null; communityErr = null; LoadCommunity(); BuildMain(); }); rd2.Tag = "store-url-default"; row.Children.Add(rd2);
                root.Children.Add(Sec(L.T("קהילה")));
                root.Children.Add(Card(SRow(L.T("כתובת הקטלוג"), L.T("מאיפה נטענת רשימת הווידג'טים של הקהילה. \"שחזר ברירת מחדל\" מחזיר את הקטלוג הרשמי של הקהילה."), row, true)));
            }
        }
        var page = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = root };
        SetMainScroll(page, "widget:" + (widgetPage ?? ""));
    }

    // ---- "My widgets"
    void BuildMyWidgets()
    {
        if (Pkg.IsPackaged) { try { OwnerWidgets.EnsureAdded(); } catch { } }
        wcfg = WidgetStore.Load();
        bool listed = Pkg.IsPackaged && !OwnerWidgets.AddRemove;
        var root = new StackPanel { Margin = new Thickness(36, 28, 36, 30), Tag = "widget-page:mine" };
        var head = new Grid(); head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var ht = new StackPanel(); ht.Children.Add(UI.Lbl(listed ? L.T("ווידג'טים") : L.T("הווידג'טים שלי"), 26, true, 1));
        var s1 = UI.Lbl(listed ? L.T(OwnerWidgets.PageNote) : L.T("הווידג'טים שהוספת. אפשר להדליק ולכבות, לשנות הגדרות או להסיר."), 13, false, 0.6); s1.TextWrapping = TextWrapping.Wrap; ht.Children.Add(s1); head.Children.Add(ht);
        if (!listed)
        {
            var add = SmallBtn("\uFF0B " + L.T("הוסף ווידג'טים"), true, () => OpenWidget(Pkg.IsPackaged ? "add" : "store")); add.VerticalAlignment = VerticalAlignment.Top; Grid.SetColumn(add, 1); head.Children.Add(add);
        }
        root.Children.Add(head);
        var mineBar = WidgetSearchBar("mine"); mineBar.Margin = new Thickness(0, 14, 0, 0); root.Children.Add(mineBar);
        mineItemsHost = new StackPanel { Tag = "mine-items" };
        root.Children.Add(mineItemsHost);
        FillMineItems();
        var page = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = root };
        SetMainScroll(page, "widget:" + (widgetPage ?? ""));
    }

    // Store build only: add or remove a widget. Not a store — no catalog address, no GitHub, no community column.
    void RefreshOwnerWidgets()
    {
        if (!Pkg.IsPackaged || !OnWidgetPage) return;
        if (widgetPage != "add" && widgetPage != "mine" && (widgetPage == null || (!widgetPage.StartsWith("cw:") && !WidgetStore.Kinds.Contains(widgetPage)))) return;
        try { wcfg = WidgetStore.Load(); BuildSide(); BuildMain(); } catch { }
    }
    public void AddFromList(string key)
    {
        if (!Pkg.IsPackaged || !OwnerWidgets.AddRemove || string.IsNullOrEmpty(key)) return;
        if (key.StartsWith("cw:")) { if (!OwnerWidgets.Add(key.Substring(3))) return; }
        else Wupd(key, x => { x.added = true; x.on = true; }, false);
        wcfg = WidgetStore.Load(); BuildSide(); BuildMain();
    }
    void BuildAddWidgets()
    {
        wcfg = WidgetStore.Load();
        var root = new StackPanel { Margin = new Thickness(36, 28, 36, 30), Tag = "widget-page:add" };
        var head = new Grid(); head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var ht = new StackPanel(); ht.Children.Add(UI.Lbl(L.T("הוסף ווידג'ט"), 26, true, 1));
        var sub = UI.Lbl(L.T(OwnerWidgets.AddNote), 13, false, 0.6);
        sub.TextWrapping = TextWrapping.Wrap; ht.Children.Add(sub); head.Children.Add(ht);
        var mineB = SmallBtn(L.T("הווידג'טים שלי"), false, () => OpenWidget("mine")); mineB.VerticalAlignment = VerticalAlignment.Top; Grid.SetColumn(mineB, 1); head.Children.Add(mineB);
        root.Children.Add(head);
        var bar = WidgetSearchBar("add"); bar.Margin = new Thickness(0, 14, 0, 2); root.Children.Add(bar);
        addItemsHost = new StackPanel { Tag = "add-items" };
        root.Children.Add(addItemsHost);
        FillAddItems();
        var page = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = root };
        SetMainScroll(page, "widget:" + (widgetPage ?? ""));
    }
    void FillAddItems()
    {
        if (addItemsHost == null) return;
        addItemsHost.Children.Clear();
        if (wcfg == null) wcfg = WidgetStore.Load();
        var keys = new List<string>();
        foreach (var k in WidgetStore.Kinds) { var w = wcfg.Get(k); if (w != null && !w.added) keys.Add(k); }
        foreach (var id in OwnerWidgets.Ready(wcfg)) keys.Add("cw:" + id);
        string q = addQuery ?? "";
        var shown = new List<string>();
        foreach (var k in keys) if (AppSearch.IsBlank(q) || AppSearch.Contains(WidgetStore.NameOf(k), q) || AppSearch.Contains(DescOf(k), q)) shown.Add(k);
        if (shown.Count == 0)
        {
            var e = UI.Lbl(AppSearch.IsBlank(q) ? L.T("אין ווידג'טים להוספה.") : L.T("אין תוצאות לחיפוש"), 14, false, 0.65);
            e.Margin = new Thickness(0, 12, 0, 10); if (!AppSearch.IsBlank(q)) e.Tag = "search-empty"; addItemsHost.Children.Add(e);
            return;
        }
        foreach (var k in shown) addItemsHost.Children.Add(AddRow(k));
    }
    FrameworkElement AddRow(string key)
    {
        string kk = key;
        var b = new Border { CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(W(0x14)), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 8, 0, 0), Tag = "add-item:" + key };
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.Children.Add(Tile(WidgetStore.GlyphOf(key), false, 40));
        var sp = new StackPanel { Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(UI.Lbl(WidgetStore.NameOf(key), 14.5, true, 1));
        var d = UI.Lbl(DescOf(key), 12, false, 0.6); d.TextTrimming = TextTrimming.CharacterEllipsis; d.TextWrapping = TextWrapping.NoWrap; sp.Children.Add(d);
        Grid.SetColumn(sp, 1); g.Children.Add(sp);
        var ab = SmallBtn(L.T("הוסף"), true, () => AddFromList(kk)); ab.Tag = "add-do:" + key; ab.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(ab, 2); g.Children.Add(ab);
        b.Child = g; return b;
    }
}
