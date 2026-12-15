using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// v0.13: the widget store page ("Official and verified" + "Community") and the page of an installed community widget
partial class ManagerWindow
{
    bool communityOpen; List<CwEntry> communityList; string communityErr; bool communityBusy;

    public static string DescOf(string k)
    {
        if (k != null && k.StartsWith("cw:")) { var p = CommunityStore.Load(k.Substring(3)); return p == null ? "" : p.Desc; }
        return k == "stocks" ? L.T("מחירים חיים של מניות, קרנות סל, מטבעות וקריפטו, עם גרפים, השוואה והצמדה לשולחן העבודה.")
            : k == "music" ? L.T("מה שמתנגן עכשיו בכל נגן שמופיע בפקדי המדיה של Windows (Spotify, YouTube בדפדפן ועוד), עם כפתורי שליטה ועוצמת שמע.")
            : k == "clock" ? L.T("שעון על שולחן העבודה בכמה עיצובים.")
            : k == "perf" ? L.T("כמה המעבד, כרטיס המסך, הזיכרון והדיסקים בשימוש עכשיו, עם טמפרטורות.")
            : k == "worldclock" ? L.T("השעה עכשיו בערים שאתה בוחר מכל העולם, בסדר שלך.")
            : k == "listen" ? L.T("סיכום פרטי של מה ששמעת במחשב הזה: השירים והאמנים המובילים וכמה זמן האזנת.")
            : k == "note" ? L.T("פתק קטן על שולחן העבודה. כותבים בו כאן, או בלחיצה כפולה עליו.")
            : k == "timer" ? L.T("טיימר עם התחל, השהה ואיפוס, או פומודורו: עבודה והפסקה לסירוגין.")
            : k == "calendar" ? L.T("לוח שנה חודשי עם התאריך העברי.")
            : L.T("מזג האוויר עכשיו ותחזית לימים הקרובים.");
    }

    FrameworkElement StoreSideRow()
    {
        bool sel = WidgetSel("store") || (widgetPage != null && widgetPage.StartsWith("store:") && cur == null && !showAll && !showSettings);
        var row = new Border { CornerRadius = new CornerRadius(16), Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 6), Cursor = Cursors.Hand, Tag = "widget-row:store", Background = sel ? new SolidColorBrush(W(0x2A)) : Brushes.Transparent };
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.Children.Add(Tile("\uE719", true, 52));
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        sp.Children.Add(UI.Lbl(L.T("חנות ווידג'טים"), 15.5, true, 1)); sp.Children.Add(UI.Lbl(Pkg.CommunityAllowed ? L.T("רשמיים וקהילה") : L.T("רשמי ומאומת"), 12.5, false, 0.55));
        Grid.SetColumn(sp, 1); g.Children.Add(sp); row.Child = g;
        row.MouseEnter += (s, e) => { if (!WidgetSel("store")) row.Background = new SolidColorBrush(W(0x16)); };
        row.MouseLeave += (s, e) => { row.Background = WidgetSel("store") ? new SolidColorBrush(W(0x2A)) : Brushes.Transparent; };
        row.MouseLeftButtonUp += (s, e) => { if (!WidgetSel("store")) OpenWidget("store"); };
        return row;
    }
    Border Tile(string glyph, bool on, double size)
    {
        return new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size * 0.27), VerticalAlignment = VerticalAlignment.Top,
            Background = on ? new LinearGradientBrush(Color.FromArgb(0xCC, Accent.R, Accent.G, Accent.B), Color.FromArgb(0x77, Accent.R, Accent.G, Accent.B), 90) : (Brush)new SolidColorBrush(W(0x1E)),
            Child = new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = size * 0.42, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
    }
    FrameworkElement StoreCard(FrameworkElement preview, string name, string meta, string desc, FrameworkElement buttons, string tag)
    {
        string dkey = tag.StartsWith("store-item:") ? tag.Substring(11) : null;
        if (dkey != null && buttons is Panel) ((Panel)buttons).Children.Add(SmallBtn(L.T("פרטים"), false, () => OpenWidget("store:" + dkey)));
        var b = new Border { CornerRadius = new CornerRadius(18), Background = new SolidColorBrush(W(0x14)), Padding = new Thickness(14), Margin = new Thickness(0, 0, 0, 10), Tag = tag };
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.Children.Add(preview);
        var sp = new StackPanel { Margin = new Thickness(14, 0, 0, 0) };
        var nl = UI.Lbl(name, 15, true, 1); if (dkey != null) { nl.Cursor = Cursors.Hand; nl.MouseLeftButtonUp += (s, e) => OpenWidget("store:" + dkey); preview.Cursor = Cursors.Hand; preview.MouseLeftButtonUp += (s, e) => OpenWidget("store:" + dkey); } sp.Children.Add(nl);
        if (!string.IsNullOrEmpty(meta)) sp.Children.Add(UI.Lbl(meta, 11.5, false, 0.5));
        var d = UI.Lbl(desc, 12.5, false, 0.7); d.TextWrapping = TextWrapping.Wrap; d.Margin = new Thickness(0, 4, 0, 0); sp.Children.Add(d);
        sp.Children.Add(buttons);
        Grid.SetColumn(sp, 1); g.Children.Add(sp); b.Child = g; return b;
    }
    // a small live preview of a community widget, drawn from its sample data (no network)
    FrameworkElement CwPreview(CwPackage p)
    {
        var inner = CwRender.Build(p, p.Sample.ToDictionary(kv => kv.Key, kv => kv.Value), (s, size, bold, a) => new TextBlock { Text = s, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Foreground = new SolidColorBrush(Color.FromArgb((byte)(a * 255), 255, 255, 255)), TextWrapping = TextWrapping.NoWrap },
            a => new SolidColorBrush(Color.FromArgb((byte)(a * 255), 255, 255, 255)), Accent, null, null);
        var card = new Border { CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(Color.FromArgb(0x40, 0x80, 0x80, 0x90)), Padding = new Thickness(14), Child = inner };
        return new Border { Width = 132, MaxHeight = 170, ClipToBounds = true, VerticalAlignment = VerticalAlignment.Top, Child = new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, VerticalAlignment = VerticalAlignment.Top, Child = card } };
    }

    void BuildStorePage()
    {
        wcfg = WidgetStore.Load();
        var root = new StackPanel { Margin = new Thickness(36, 30, 36, 30), Tag = "widget-page:store" };
        root.Children.Add(UI.Lbl(L.T("חנות ווידג'טים"), 24, true, 1));
        var sub = UI.Lbl(Pkg.CommunityAllowed ? L.T("הוסף ווידג'טים לשולחן העבודה. הרשמיים נבנו ונבדקו על ידי DeskPods; ווידג'טים מהקהילה נוצרו על ידי משתמשים.") : L.T("הוסף ווידג'טים לשולחן העבודה. כל הווידג'טים כאן רשמיים, נבנו ונבדקו על ידי DeskPods."), 13, false, 0.6); sub.TextWrapping = TextWrapping.Wrap; sub.Margin = new Thickness(0, 4, 0, 16); root.Children.Add(sub);
        var grid = new Grid(); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) }); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        // ---- official and verified
        var off = new StackPanel { Tag = "store-official" };
        var oh = new StackPanel { Orientation = Orientation.Horizontal };
        oh.Children.Add(new TextBlock { Text = "\uE73E", FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 14, Foreground = new SolidColorBrush(Accent), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 10, 6, 10) });
        var ot = Sec(L.T("רשמיים ומאומתים")); ot.Margin = new Thickness(0, 10, 0, 10); oh.Children.Add(ot); off.Children.Add(oh);
        Action<string> item = k =>
        {
            var w = wcfg.Get(k); string kk = k; var bt = new WrapPanel();
            bt.Children.Add(SmallBtn(w.added ? L.T("הסר") : L.T("הוסף"), !w.added, () => { Wupd(kk, x => { bool add = !x.added; x.added = add; x.on = add; }, true); }));
            if (w.added) bt.Children.Add(SmallBtn(L.T("הגדרות"), false, () => OpenWidget(kk)));
            off.Children.Add(StoreCard(Tile(WidgetStore.GlyphOf(k), w.on, 64), WidgetStore.NameOf(k), w.added ? (w.on ? L.T("מוצג על שולחן העבודה") : L.T("נוסף · כבוי")) : L.T("רשמי"), DescOf(k), bt, "store-item:" + k));
        };
        var rh = UI.Lbl("★ " + L.T("מומלצים על ידי המפתח"), 13.5, true, 0.85); rh.Margin = new Thickness(6, 0, 0, 8); rh.Tag = "store-recommended"; off.Children.Add(rh);
        foreach (var k in WidgetStore.Recommended) item(k);
        var ah = UI.Lbl(L.T("עוד ווידג'טים רשמיים"), 13.5, true, 0.85); ah.Margin = new Thickness(6, 8, 0, 8); off.Children.Add(ah);
        foreach (var k in WidgetStore.Kinds.Where(x => !WidgetStore.Recommended.Contains(x))) item(k);
        grid.Children.Add(off);
        // ---- community
        var com = new StackPanel { Tag = "store-community" }; Grid.SetColumn(com, 2);
        var ch = new StackPanel { Orientation = Orientation.Horizontal };
        ch.Children.Add(new TextBlock { Text = "\uE716", FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 14, Foreground = Brushes.White, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 10, 6, 10) });
        var ct = Sec(L.T("קהילה")); ct.Margin = new Thickness(0, 10, 0, 10); ch.Children.Add(ct); com.Children.Add(ch);
        if (!communityOpen)
        {
            var info = UI.Lbl(L.T("ווידג'טים שאנשים מהקהילה יצרו ושיתפו. הם לא רשמיים ולא נבדקים על ידי המפתח."), 13, false, 0.7); info.TextWrapping = TextWrapping.Wrap; com.Children.Add(info);
            var go = SmallBtn(L.T("כניסה לקהילה"), true, () =>
            {
                if (!LockedUi.WarnBox(this, L.T("ווידג'טים מהקהילה"), L.T("הווידג'טים בקהילה אינם רשמיים ולא נבדקו על ידי המפתח. ההורדה והשימוש בהם על אחריותך בלבד.") + "\n\n" + L.T("כדי לשמור עליך, ווידג'ט מהקהילה לא יכול להריץ קוד ולא יכול לגשת לקבצים או למחשב. הוא רק מציג טקסט ותמונות, ומתחבר לאינטרנט רק לכתובות שהוא מצהיר עליהן."),
                    wcfg.communityWarnSkip, () => { wcfg = WidgetStore.Update(c => c.communityWarnSkip = true); })) return;
                communityOpen = true; LoadCommunity(); BuildMain();
            });
            go.Tag = "store-enter"; com.Children.Add(go);
        }
        else
        {
            if (communityBusy) com.Children.Add(UI.Lbl(L.T("טוען את הקטלוג…"), 13, false, 0.6));
            else if (!string.IsNullOrEmpty(communityErr)) { var er = UI.Lbl(communityErr, 13, false, 0.7); er.TextWrapping = TextWrapping.Wrap; com.Children.Add(er); }
            else if (communityList != null && communityList.Count == 0) com.Children.Add(UI.Lbl(L.T("אין עדיין ווידג'טים בקהילה."), 13, false, 0.6));
            if (communityList != null)
                foreach (var e in communityList)
                {
                    var en = e; bool inst = CommunityStore.Installed(e.Id) && wcfg.community.Any(x => x.id == en.Id);
                    var bt = new WrapPanel();
                    if (e.Pkg == null) bt.Children.Add(UI.Lbl(L.T("החבילה לא תקינה ולא ניתן להוסיף אותה.") + " (" + e.Problem + ")", 11.5, false, 0.55));
                    else
                    {
                        bt.Children.Add(SmallBtn(inst ? L.T("הסר") : L.T("הוסף"), !inst, () =>
                        {
                            if (inst) CommunityStore.Remove(en.Id); else { string err; if (!CommunityStore.Install(en, out err)) communityErr = L.T("לא ניתן להוסיף את הווידג'ט") + ": " + err; }
                            wcfg = WidgetStore.Load(); BuildSide(); BuildMain();
                        }));
                        if (inst) bt.Children.Add(SmallBtn(L.T("הגדרות"), false, () => OpenWidget("cw:" + en.Id)));
                    }
                    string net = e.Pkg == null ? "" : e.Pkg.Network.Count == 0 ? L.T("לא מתחבר לאינטרנט") : L.T("מתחבר אל: ") + string.Join(", ", e.Pkg.Network);
                    string meta = string.Format(L.T("מאת {0} · גרסה {1}"), e.Pkg != null ? e.Pkg.Author : e.Author, e.Pkg != null ? e.Pkg.Version : e.Version) + (net == "" ? "" : "\n" + net);
                    FrameworkElement pv = e.Pkg != null ? CwPreview(e.Pkg) : (FrameworkElement)Tile("\uE7B8", false, 64);
                    com.Children.Add(StoreCard(pv, e.Pkg != null ? e.Pkg.Name : e.Name, meta, e.Pkg != null ? e.Pkg.Desc : e.Desc, bt, "store-item:cw:" + e.Id));
                }
            // catalog address (configurable; a local folder or file works for testing)
            var box = new TextBox { Text = wcfg.storeUrl ?? "", MinWidth = 220, FlowDirection = FlowDirection.LeftToRight, Margin = new Thickness(0, 6, 0, 0) };
            var row = new WrapPanel(); row.Children.Add(box);
            row.Children.Add(SmallBtn(L.T("טען מחדש"), false, () => { string u = box.Text.Trim(); if (u == "") u = CwCatalog.DefaultUrl; wcfg = WidgetStore.Update(c => c.storeUrl = u); LoadCommunity(); BuildMain(); }));
            com.Children.Add(Card(SRow(L.T("כתובת הקטלוג"), L.T("מאיפה נטענת רשימת הווידג'טים של הקהילה."), row, true)));
        }
        if (Pkg.CommunityAllowed) grid.Children.Add(com);
        else { Grid.SetColumnSpan(off, 3); }   // Store (MSIX) build: official widgets only
        root.Children.Add(grid);
        mainHost.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = root, Focusable = false };
    }
    void LoadCommunity()
    {
        if (communityBusy) return; communityBusy = true; communityErr = null; string url = (wcfg ?? WidgetStore.Load()).storeUrl;
        WNet.Async(Dispatcher, () => { string err; var l = CwCatalog.Load(url, out err); if (err != "") throw new InvalidOperationException(err); return l; },
            l => { communityBusy = false; communityList = l; try { CommunityStore.UpdateFrom(l); } catch { } if (OnWidgetPage && widgetPage == "store") BuildMain(); },
            ex => { communityBusy = false; communityList = null; communityErr = (ex is System.Net.WebException && ((System.Net.WebException)ex).Response is System.Net.HttpWebResponse && (int)((System.Net.HttpWebResponse)((System.Net.WebException)ex).Response).StatusCode == 404) ? L.T("הקטלוג של הקהילה עוד לא באוויר.") : L.T("אי אפשר לטעון את הקטלוג כרגע.") + " (" + ex.Message + ")"; if (OnWidgetPage && widgetPage == "store") BuildMain(); });
    }
    // v0.13.5 the line under the name on a details page: a verified community widget no longer says "not checked by the developer"
    public static string TrustLine(bool official, bool verified)
    {
        if (official) return "\u2713 " + L.T("רשמי ומאומת");
        return verified ? "\u2713 " + L.T("קהילה · נבדק ואומת על ידי המפתח") : L.T("קהילה · לא נבדק על ידי המפתח");
    }
    FrameworkElement CommunityOptions(string id)
    {
        var p = CommunityStore.Load(id);
        string net = p == null ? "" : p.Network.Count == 0 ? L.T("לא מתחבר לאינטרנט") : L.T("מתחבר אל: ") + string.Join(", ", p.Network);
        var rm = new WrapPanel(); rm.Children.Add(SmallBtn(L.T("הסר מהמחשב"), false, () => { CommunityStore.Remove(id); widgetPage = "store"; wcfg = WidgetStore.Load(); BuildSide(); BuildMain(); }));
        return Card(SRow(L.T("ווידג'ט מהקהילה"), L.T("לא רשמי ולא נבדק על ידי המפתח. לא מריץ קוד ולא ניגש לקבצים או למחשב.") + (p == null ? "" : "\n" + string.Format(L.T("מאת {0} · גרסה {1}"), p.Author, p.Version) + "\n" + net), new Border(), false),
            SRow(L.T("הסר"), L.T("מוחק את הווידג'ט מהמחשב."), rm, true));
    }

    // ---------------------------------------------------------------- v0.13 a widget's own details page in the store
    class StoreDetail
    {
        public string Key = "", Name = "", Desc = "", Author = "", Github = "", Version = "", Glyph = "", Logo = "", Host = "", Pkg = "", Repo = ""; public bool Official;
        public DateTime Published = DateTime.MinValue, Updated = DateTime.MinValue; public List<CwMedia> Media = new List<CwMedia>(); public List<string> Network = new List<string>(); public CwEntry Entry;
    }
    StoreDetail DetailOf(string key)
    {
        var d = new StoreDetail { Key = key };
        if (!key.StartsWith("cw:"))
        {
            d.Official = true; d.Name = WidgetStore.NameOf(key); d.Desc = DescOf(key); d.Author = OfficialInfo.Author; d.Github = OfficialInfo.Author; d.Glyph = WidgetStore.GlyphOf(key);
            d.Published = OfficialInfo.Published(key); d.Updated = OfficialInfo.Updated(key); d.Version = OfficialInfo.Version; d.Repo = StoreQuery.OfficialRepo;
            foreach (var f in OfficialInfo.Shots(key)) d.Media.Add(new CwMedia { Type = "image", Url = f, Caption = "", Poster = "" });
            return d;
        }
        string id = key.Substring(3); CwPackage p = null; string loc = "", cat = "";
        var en = communityList == null ? null : communityList.FirstOrDefault(x => x.Id == id && x.Pkg != null);
        if (en != null) { p = en.Pkg; loc = en.Loc; cat = en.Catalog; d.Entry = en; }
        else { p = CommunityStore.Load(id); var src = CommunityStore.Source(id); loc = src.Length > 0 ? src[0] : ""; cat = src.Length > 1 ? src[1] : ""; }
        if (p == null) return null;
        d.Repo = p.Repo != "" ? p.Repo : (en != null ? en.Repo : "");
        d.Name = p.Name; d.Desc = p.Desc; d.Author = p.Author; d.Github = p.AuthorGithub; d.Version = p.Version; d.Glyph = "\uE7B8"; d.Network = p.Network;
        d.Published = p.Published; d.Updated = p.Updated; d.Host = StoreMedia.CatalogHost(cat); d.Pkg = loc;
        d.Logo = p.Logo == "" ? "" : StoreMedia.Resolve(loc, p.Logo) ?? "";
        foreach (var m in p.Media) { var r = StoreMedia.Resolve(loc, m.Url); if (r == null) continue; d.Media.Add(new CwMedia { Type = m.Type, Url = r, Caption = m.Here(), Poster = m.Poster == "" ? "" : StoreMedia.Resolve(loc, m.Poster) ?? "" }); }
        return d;
    }
    // loads a (cached, checked) image off the UI thread, then shows it
    void LoadImg(string loc, string host, int width, Action<BitmapSource> show)
    {
        if (string.IsNullOrEmpty(loc)) return;
        WNet.Async(Dispatcher, () => StoreMedia.Image(loc, host), f => { if (f == null) return; var bmp = StoreMedia.Load(f, width); if (bmp != null) show(bmp); }, ex => { });
    }
    void Enlarge(string loc, string host)
    {
        var img = new Image { Stretch = Stretch.Uniform, Margin = new Thickness(40) };
        var w = new Window { Owner = this, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = new SolidColorBrush(Color.FromArgb(0xE6, 0, 0, 0)), ShowInTaskbar = false, Content = img, Tag = "store-enlarge",
            Left = Left, Top = Top, Width = ActualWidth, Height = ActualHeight, Cursor = Cursors.Hand };
        w.MouseLeftButtonUp += (s, e) => w.Close(); w.KeyDown += (s, e) => { if (e.Key == Key.Escape) w.Close(); };
        LoadImg(loc, host, 1600, b => img.Source = b);
        w.Show();
    }
    void BuildStoreDetails(string key)
    {
        wcfg = WidgetStore.Load();
        var d = (key.StartsWith("cw:") && !Pkg.CommunityAllowed) ? null : DetailOf(key); if (d == null) { widgetPage = "store"; BuildStoreApp(); return; }
        var root = new StackPanel { Margin = new Thickness(36, 24, 36, 30), Tag = "store-details:" + key };
        var back = SmallBtn((L.Flow == FlowDirection.RightToLeft ? "\u2192 " : "\u2190 ") + L.T("חזרה לחנות"), false, () => OpenWidget("store")); back.HorizontalAlignment = HorizontalAlignment.Left; back.Margin = new Thickness(0, 0, 0, 14); root.Children.Add(back);
        // header: logo / icon, name, creator
        var hg = new Grid(); hg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); hg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var logo = Tile(d.Glyph, true, 88); logo.FlowDirection = FlowDirection.LeftToRight;
        if (d.Logo != "") { var lb = logo; LoadImg(d.Logo, d.Host, 176, b => { lb.Child = null; lb.Background = new ImageBrush(b) { Stretch = Stretch.UniformToFill }; }); }
        hg.Children.Add(logo);
        var hs = new StackPanel { Margin = new Thickness(18, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        hs.Children.Add(NameWithBadges(d.Name, d.Key, 26, 20));
        var by = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0), Tag = "store-author" };
        var av = new System.Windows.Shapes.Ellipse { Width = 26, Height = 26, Fill = new SolidColorBrush(W(0x2E)), Margin = new Thickness(0, 0, 8, 0) };
        by.Children.Add(av);
        var an = UI.Lbl(string.Format(L.T("מאת {0}"), d.Author), 13.5, true, 0.85); an.VerticalAlignment = VerticalAlignment.Center; by.Children.Add(an);
        string prof = StoreMedia.Profile(d.Github);
        if (prof != null)
        {
            LoadImg(StoreMedia.Avatar(d.Github), d.Host, 64, b => av.Fill = new ImageBrush(b) { Stretch = Stretch.UniformToFill });
            by.Cursor = Cursors.Hand; by.ToolTip = prof; an.TextDecorations = TextDecorations.Underline;
            by.MouseLeftButtonUp += (s, e) => StoreMedia.Open(prof, null);
        }
        hs.Children.Add(by);
        bool chk = !d.Official && d.Entry != null && d.Entry.Verified && StoreQuery.Trusted(wcfg != null ? wcfg.storeUrl : "");   // v0.13.5 same rule as the verified badge icon
        var badge = UI.Lbl(TrustLine(d.Official, chk), 12, true, d.Official || chk ? 1 : 0.7); badge.Margin = new Thickness(0, 6, 0, 0); if (d.Official || chk) badge.Foreground = new SolidColorBrush(Accent); hs.Children.Add(badge);
        Grid.SetColumn(hs, 1); hg.Children.Add(hs); root.Children.Add(hg);
        // add / remove
        var bt = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
        if (d.Official)
        {
            var w = wcfg.Get(key);
            bt.Children.Add(SmallBtn(w.added ? L.T("הסר") : L.T("הוסף"), !w.added, () => Wupd(key, x => { bool add = !x.added; x.added = add; x.on = add; }, true)));
            if (w.added) bt.Children.Add(SmallBtn(L.T("הגדרות"), false, () => OpenWidget(key)));
        }
        else
        {
            string id = key.Substring(3); bool inst = CommunityStore.Installed(id) && wcfg.community.Any(x => x.id == id);
            if (inst) { bt.Children.Add(SmallBtn(L.T("הסר"), false, () => { CommunityStore.Remove(id); wcfg = WidgetStore.Load(); BuildSide(); BuildMain(); })); bt.Children.Add(SmallBtn(L.T("הגדרות"), false, () => OpenWidget(key))); }
            else if (d.Entry != null) bt.Children.Add(SmallBtn(L.T("הוסף"), true, () => { string err; if (!CommunityStore.Install(d.Entry, out err)) communityErr = L.T("לא ניתן להוסיף את הווידג'ט") + ": " + err; wcfg = WidgetStore.Load(); BuildSide(); BuildMain(); }));
        }
        root.Children.Add(bt);
        // description + facts
        root.Children.Add(Sec(L.T("תיאור")));
        var ds = UI.Lbl(d.Desc, 14, false, 0.85); ds.TextWrapping = TextWrapping.Wrap; ds.Margin = new Thickness(6, 0, 6, 8); root.Children.Add(ds);
        var facts = new List<string>();
        if (d.Published != DateTime.MinValue) facts.Add(string.Format(L.T("פורסם: {0}"), d.Published.ToString("d", System.Globalization.CultureInfo.CurrentCulture)));
        if (d.Updated != DateTime.MinValue) facts.Add(string.Format(L.T("עודכן לאחרונה: {0}"), d.Updated.ToString("d", System.Globalization.CultureInfo.CurrentCulture)));
        if (d.Version != "") facts.Add(string.Format(L.T("גרסה {0}"), d.Version));
        if (d.Repo != "") { int stc = StarCache.Get(d.Repo); facts.Add("GitHub: " + d.Repo + (stc >= 0 ? " · \u2605 " + stc : "")); }
        if (!d.Official) facts.Add(d.Network.Count == 0 ? L.T("לא מתחבר לאינטרנט") : L.T("מתחבר אל: ") + string.Join(", ", d.Network));
        foreach (var f in facts) { var fl = UI.Lbl(f, 12.5, false, 0.6); fl.Margin = new Thickness(6, 2, 0, 0); root.Children.Add(fl); }
        // gallery
        if (d.Media.Count > 0)
        {
            root.Children.Add(Sec(L.T("צילומי מסך וסרטונים")));
            var gal = new WrapPanel { Tag = "store-gallery" };
            foreach (var m in d.Media)
            {
                var mm = m; bool vid = m.Type == "video";
                var th = new Border { Width = 200, Height = 125, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 10, 10), Background = new SolidColorBrush(W(0x1E)), Cursor = Cursors.Hand, ClipToBounds = true, ToolTip = m.Caption == "" ? null : m.Caption };
                var tg = new Grid(); th.Child = tg;
                var img = new Image { Stretch = Stretch.UniformToFill }; tg.Children.Add(img);
                string pic = vid ? m.Poster : m.Url; if (pic != "") LoadImg(pic, d.Host, 400, b => img.Source = b);
                if (vid)
                {
                    tg.Children.Add(new Border { Width = 46, Height = 46, CornerRadius = new CornerRadius(23), Background = new SolidColorBrush(Color.FromArgb(0xAA, 0, 0, 0)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                        Child = new TextBlock { Text = "\uE768", FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 18, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
                    th.ToolTip = L.T("הסרטון ייפתח בנגן או בדפדפן");
                }
                th.MouseLeftButtonUp += (s, e) => { if (vid) StoreMedia.Open(mm.Url, d.Host); else Enlarge(mm.Url, d.Host); };
                gal.Children.Add(th);
            }
            root.Children.Add(gal);
        }
        mainHost.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = root, Focusable = false };
    }
}
