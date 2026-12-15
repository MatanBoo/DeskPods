using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

// v0.12: the DeskPods window's side list: "My folders" folds away, and a "Widgets" section below it with a page per widget
partial class ManagerWindow
{
    public static string StartWidget;
    string widgetPage = StartWidget; bool foldersOpen = true, widgetsOpen = true;
    WidgetsCfg wcfg;
    string weatherNote = ""; List<GeoHit> geoHits;

    public void OpenWidget(string kind)
    {
        if (!ConfirmLeave()) return;
        if (kind == "store" && !(OnWidgetPage && (widgetPage ?? "").StartsWith("store"))) { try { wcfg = WidgetStore.Update(c => { c.storeFilter = "official"; c.storeSort = "stars"; }); } catch { } }   // entering the store: official only, by GitHub stars
        widgetPage = kind; showSettings = false; showAll = false; cur = null; BuildSide(); BuildMain();
    }
    bool WidgetSel(string k) { return widgetPage == k && cur == null && !showAll && !showSettings; }
    bool OnWidgetPage { get { return widgetPage != null && cur == null && !showAll && !showSettings; } }

    // "My folders" title with a fold arrow
    FrameworkElement FoldHeader(TextBlock title, Func<bool> isOpen, Action toggle, string tag)
    {
        var g = new Grid { Background = Brushes.Transparent, Cursor = Cursors.Hand, Tag = tag };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.Children.Add(title);
        var rot = new RotateTransform(isOpen() ? 180 : 0);
        var chev = new TextBlock { Text = "\uE70D", FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 13, Foreground = Brushes.White, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 8, title.Margin.Bottom), RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = rot };
        Grid.SetColumn(chev, 1); g.Children.Add(chev);
        g.MouseLeftButtonUp += (s, e) =>
        {
            toggle();
            rot.BeginAnimation(RotateTransform.AngleProperty, Motion.P(new DoubleAnimation(isOpen() ? 180 : 0, TimeSpan.FromMilliseconds(Motion.Dormant ? 1 : 200))));
            BuildSide();
        };
        return g;
    }
    FrameworkElement FoldersHeader(TextBlock hd) { return FoldHeader(hd, () => foldersOpen, () => foldersOpen = !foldersOpen, "folders-head"); }

    void AddWidgetsSide()
    {
        if (wcfg == null) wcfg = WidgetStore.Load();
        var t = UI.Lbl(L.T("ווידג'טים"), 22, true, 1); t.Margin = new Thickness(6, 0, 0, 12);
        var h = FoldHeader(t, () => widgetsOpen, () => widgetsOpen = !widgetsOpen, "widgets-head");
        ((FrameworkElement)h).Margin = new Thickness(0, 18, 0, 0);
        sideList.Children.Add(h);
        if (!widgetsOpen) return;
        AddWidgetNav();   // v0.13.1 "My widgets" + "Widget store" pages in the main window
    }
    FrameworkElement WidgetSideRow(string kind)
    {
        var w = wcfg.Get(kind); bool sel = WidgetSel(kind);
        var row = new Border { CornerRadius = new CornerRadius(16), Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 6), Cursor = Cursors.Hand, Tag = "widget-row:" + kind,
            Background = sel ? new SolidColorBrush(W(0x2A)) : Brushes.Transparent };
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var ic = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(14),
            Background = w.on ? new LinearGradientBrush(Color.FromArgb(0xCC, Accent.R, Accent.G, Accent.B), Color.FromArgb(0x77, Accent.R, Accent.G, Accent.B), 90) : (Brush)new SolidColorBrush(W(0x1E)),
            Child = new TextBlock { Text = WidgetStore.GlyphOf(kind), FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 22, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        g.Children.Add(ic);
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        sp.Children.Add(UI.Lbl(WidgetStore.NameOf(kind), 15.5, true, 1));
        string st = w.on ? L.T("מוצג על שולחן העבודה") : L.T("כבוי");
        if (kind == "stocks" && wcfg.pins.Count > 0) st += " · " + string.Format(L.T("{0} מוצמדות"), wcfg.pins.Count);
        sp.Children.Add(UI.Lbl(st, 12.5, false, 0.55));
        Grid.SetColumn(sp, 1); g.Children.Add(sp);
        row.Child = g;
        row.MouseEnter += (s, e) => { if (!WidgetSel(kind)) row.Background = new SolidColorBrush(W(0x16)); };
        row.MouseLeave += (s, e) => { row.Background = WidgetSel(kind) ? new SolidColorBrush(W(0x2A)) : Brushes.Transparent; };
        row.MouseLeftButtonUp += (s, e) => { if (WidgetSel(kind)) return; OpenWidget(kind); };
        return row;
    }

    void Wupd(string kind, Action<WCfg> change, bool rebuildMain)
    {
        wcfg = WidgetStore.Update(c => { var w = c.Get(kind); if (w != null) change(w); });
        BuildSide(); if (rebuildMain) BuildMain();
    }

    void BuildWidgetPage()
    {
        if (widgetPage == "store") { BuildStoreApp(); return; }
        if (widgetPage == "mine") { BuildMyWidgets(); return; }
        if (widgetPage != null && widgetPage.StartsWith("store:")) { BuildStoreDetails(widgetPage.Substring(6)); return; }
        wcfg = WidgetStore.Load();
        string k = widgetPage; var w = wcfg.Get(k); if (w == null) { widgetPage = null; BuildMain(); return; }
        var root = new StackPanel { Margin = new Thickness(36, 30, 36, 30), Tag = "widget-page:" + k };
        root.Children.Add(UI.Lbl(WidgetStore.NameOf(k), 24, true, 1));
        string desc = DescOf(k) + (k.StartsWith("cw:") ? "\n" + L.T("ווידג'ט מהקהילה: לא רשמי ולא נבדק על ידי המפתח.") : "");
        var sub = UI.Lbl(desc, 13, false, 0.6); sub.TextWrapping = TextWrapping.Wrap; sub.Margin = new Thickness(0, 4, 0, 16); root.Children.Add(sub);

        var onT = Toggle(w.on, v => Wupd(k, x => { x.on = v; if (v) x.added = true; }, false)); onT.Tag = "toggle";
        string[] stl = { L.T("זכוכית"), L.T("בהיר"), L.T("כהה"), L.T("צבע הדגשה"), L.T("שקוף") };
        string[] ori = { L.T("לאורך"), L.T("לרוחב") };
        root.Children.Add(Sec(L.T("תצוגה")));
        root.Children.Add(Card(
            SRow(L.T("הצג על שולחן העבודה"), L.T("כשהווידג'ט כבוי הוא לא רץ בכלל ולא משתמש באינטרנט"), onT, false),
            SRow(L.T("עיצוב"), null, Segmented(stl, Math.Max(0, Array.IndexOf(WidgetStore.Styles, w.style)), i => Wupd(k, x => x.style = WidgetStore.Styles[i], false)), false),
            SliderRow(L.T("שקיפות הרקע"), L.T("כמה הרקע של הווידג'ט אטום"), 20, 100, w.opacity, v => v + "%", v => Wupd(k, x => x.opacity = v, false), false),
            SliderRow(L.T("גודל"), null, 70, 160, w.scale, v => v + "%", v => Wupd(k, x => x.scale = v, false), false),
            SRow(L.T("כיוון"), null, Segmented(ori, w.orient == "h" ? 1 : 0, i => Wupd(k, x => x.orient = i == 1 ? "h" : "v", false)), true)));

        root.Children.Add(Sec(L.T("מיקום")));
        var pos = new WrapPanel();
        Action<string, string> pb = (lbl, a) => pos.Children.Add(SmallBtn(lbl, w.anchor == a, () => Wupd(k, x => { x.anchor = a; x.anchorStamp++; x.placed = false; }, true)));
        pb(L.T("למעלה משמאל"), "tl"); pb(L.T("למעלה מימין"), "tr"); pb(L.T("למטה משמאל"), "bl"); pb(L.T("למטה מימין"), "br"); pb(L.T("במרכז"), "c");
        if (System.Windows.Forms.Screen.AllScreens.Length > 1) { pb(L.T("מסך שני, למעלה"), "tr2"); pb(L.T("מסך שני, למטה"), "br2"); }
        var lockT = Toggle(w.locked, v => Wupd(k, x => x.locked = v, false)); lockT.Tag = "toggle";
        root.Children.Add(Card(
            SRow(L.T("מיקום על המסך"), L.T("אפשר לגרור את הווידג'ט לכל מקום בשולחן העבודה, או לבחור פינה:"), pos, false),
            SRow(L.T("נעל מיקום"), L.T("מונע הזזה בטעות"), lockT, true)));

        root.Children.Add(Sec(L.T("אפשרויות")));
        if (k == "stocks") root.Children.Add(StocksOptions(w));
        else if (k == "clock") root.Children.Add(ClockOptions(w));
        else if (k == "weather") root.Children.Add(WeatherOptions(w));
        else if (k == "note") root.Children.Add(NoteOptions(w));
        else if (k == "timer") root.Children.Add(TimerOptions(w));
        else if (k == "calendar") root.Children.Add(CalendarOptions(w));
        else if (k == "listen") root.Children.Add(ListenOptions(w));
        else if (k == "worldclock") root.Children.Add(WorldClockOptions(w));
        else if (k == "perf") root.Children.Add(PerfOptions(w));
        else if (k.StartsWith("cw:")) root.Children.Add(CommunityOptions(k.Substring(3)));
        else root.Children.Add(Card(SRow(L.T("איך זה עובד"), L.T("הווידג'ט מציג את מה שמתנגן בכל אפליקציה שמופיעה בפקדי המדיה של Windows. הסרגל משנה את עוצמת השמע של Windows, וגלגלת העכבר עליו משנה אותה בעדינות."), new Border(), true)));
        var note = UI.Lbl(L.T("טיפ: לחיצה ימנית על ווידג'ט בשולחן העבודה פותחת תפריט עם הגדרות, נעילה והסתרה."), 12.5, false, 0.5); note.Margin = new Thickness(6, 16, 0, 0); root.Children.Add(note);
        mainHost.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = root, Focusable = false };
    }

    FrameworkElement StocksOptions(WCfg w)
    {
        var rows = new List<FrameworkElement>();
        var open = new WrapPanel(); open.Children.Add(SmallBtn(L.T("פתח מניות וקריפטו"), true, () => StocksWindow.Open(null, false)));
        open.Children.Add(SmallBtn(L.T("חפש והוסף"), false, () => StocksWindow.Open(null, true)));
        rows.Add(SRow(L.T("רשימת המעקב"), string.Format(L.T("{0} סמלים ברשימה (אין הגבלה): "), wcfg.watch.Count) + string.Join(", ", wcfg.watch.Take(12).Select(Market.Short)) + (wcfg.watch.Count > 12 ? "…" : ""), open, false));
        rows.Add(SliderRow(L.T("שורות בווידג'ט"), L.T("כמה מהרשימה מוצגים על שולחן העבודה"), 1, 15, w.rows, v => v.ToString(), v => Wupd("stocks", x => x.rows = v, false), wcfg.pins.Count == 0));
        string[] stl = { L.T("זכוכית"), L.T("בהיר"), L.T("כהה"), L.T("צבע הדגשה"), L.T("שקוף") };
        for (int i = 0; i < wcfg.pins.Count; i++)
        {
            var p = wcfg.pins[i]; string pk = "pin:" + p.id;
            var ctl = new StackPanel();
            ctl.Children.Add(Segmented(stl, Math.Max(0, Array.IndexOf(WidgetStore.Styles, p.style)), ix => Wupd(pk, x => x.style = WidgetStore.Styles[ix], false)));
            var wp = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            wp.Children.Add(SmallBtn(p.orient == "h" ? L.T("לאורך") : L.T("לרוחב"), false, () => Wupd(pk, x => x.orient = x.orient == "h" ? "v" : "h", true)));
            wp.Children.Add(SmallBtn(L.T("בטל הצמדה"), false, () => { string id = p.id; wcfg = WidgetStore.Update(c => c.pins.RemoveAll(x => x.id == id)); BuildSide(); BuildMain(); }));
            ctl.Children.Add(wp);
            rows.Add(SRow(Market.Short(p.sym) + " — " + L.T("מוצמד לשולחן העבודה"), null, ctl, i == wcfg.pins.Count - 1));
        }
        return Card(rows.ToArray());
    }
    FrameworkElement ClockOptions(WCfg w)
    {
        string[] ds = { L.T("דיגיטלי"), L.T("מחוגים"), L.T("מינימלי"), L.T("טבעת") };
        var t24 = Toggle(w.h24, v => Wupd("clock", x => x.h24 = v, false)); t24.Tag = "toggle";
        var sec = Toggle(w.seconds, v => Wupd("clock", x => x.seconds = v, false)); sec.Tag = "toggle";
        return Card(
            SRow(L.T("עיצוב השעון"), null, Segmented(ds, Math.Max(0, Array.IndexOf(WidgetStore.Designs, w.design)), i => Wupd("clock", x => x.design = WidgetStore.Designs[i], false)), false),
            SRow(L.T("שעון 24 שעות"), null, t24, false),
            SRow(L.T("הצג שניות"), null, sec, true));
    }
    FrameworkElement NoteOptions(WCfg w)
    {
        // v0.13.1 every note: its text (saved while typing), shown / hidden, delete; plus "New note"
        var rows = new List<FrameworkElement>();
        var all = new List<string> { "note" }; all.AddRange(wcfg.notes.Select(n => "note:" + n.id));
        int i = 0;
        foreach (var nk in all)
        {
            string k = nk; var nw = wcfg.Get(k); if (nw == null) continue; i++;
            var tb = new TextBox { Text = nw.text ?? "", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 80, MaxLength = 4000, FontSize = 14, Padding = new Thickness(10), FlowDirection = L.Flow, Tag = "note-text", VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MinWidth = 300 };
            var deb = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            deb.Tick += (s, e) => { deb.Stop(); string v = tb.Text; Wupd(k, x => x.text = NoteWidget.Clean(v), false); };
            tb.TextChanged += (s, e) => { deb.Stop(); deb.Start(); };
            tb.LostFocus += (s, e) => { if (deb.IsEnabled) { deb.Stop(); string v = tb.Text; Wupd(k, x => x.text = NoteWidget.Clean(v), false); } };
            var shown = Toggle(nw.on, v => { Wupd(k, x => x.on = v, false); }); shown.Tag = "toggle";
            var del = SmallBtn(L.T("מחק פתק"), false, () =>
            {
                var cur2 = WidgetStore.Load().Get(k);
                if (cur2 != null && !string.IsNullOrWhiteSpace(cur2.text) && Dlg.Show(this, L.T("למחוק את הפתק?"), L.T("הטקסט שבפתק יימחק."), new[] { L.T("מחק"), L.T("ביטול") }, 1, 0) != 0) return;
                wcfg = WidgetStore.Update(c => NoteWidget.Delete(c, k)); BuildSide(); BuildMain();
            }); del.Tag = "note-delete";
            var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            bar.Children.Add(shown); var sl = UI.Lbl(L.T("מוצג על שולחן העבודה"), 12.5, false, 0.65); sl.VerticalAlignment = VerticalAlignment.Center; sl.Margin = new Thickness(8, 0, 16, 0); bar.Children.Add(sl); bar.Children.Add(del);
            var cols = new WrapPanel { Margin = new Thickness(0, 8, 0, 0), Tag = "note-colors" };
            for (int ci = 0; ci < NoteWidget.Colors.Length; ci++)
            {
                string cc = NoteWidget.Colors[ci]; bool sel = (nw.color ?? "") == cc;
                var dot = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Hand, Tag = "note-color:" + (cc == "" ? "default" : cc), ToolTip = L.T(NoteWidget.ColorNames[ci]),
                    Background = cc == "" ? (Brush)new LinearGradientBrush(Colors.White, Color.FromRgb(0x30, 0x30, 0x38), 45) : new SolidColorBrush(NoteWidget.ColorOf(cc)),
                    BorderBrush = new SolidColorBrush(sel ? Colors.White : W(0x55)), BorderThickness = new Thickness(sel ? 2.5 : 1) };
                dot.MouseLeftButtonUp += (s2, e2) => Wupd(k, x => x.color = cc, true);
                cols.Children.Add(dot);
            }
            var sp = new StackPanel(); sp.Children.Add(tb); sp.Children.Add(cols); sp.Children.Add(bar);
            rows.Add(SRow(string.Format(L.T("פתק {0}"), i), i == 1 ? L.T("נשמר לבד תוך כדי כתיבה. אפשר גם ללחוץ פעמיים על פתק בשולחן העבודה ולכתוב בו ישירות.") : null, sp, false));
        }
        var add = SmallBtn("\uFF0B " + L.T("פתק חדש"), true, () =>
        {
            string made = null; wcfg = WidgetStore.Update(c => { made = NoteWidget.Add(c, c.note, false, 0, 0); });
            if (made == null) Dlg.Show(this, L.T("פתקים"), string.Format(L.T("אפשר עד {0} פתקים."), NoteWidget.MaxNotes), new[] { L.T("אישור") }, 0, -1);
            BuildSide(); BuildMain();
        }); add.Tag = "note-add"; add.HorizontalAlignment = HorizontalAlignment.Left;
        rows.Add(SRow(L.T("פתקים"), L.T("אפשר להוסיף כמה פתקים שרוצים. כל פתק נגרר למקום משלו על שולחן העבודה."), add, true));
        return Card(rows.ToArray());
    }
    FrameworkElement TimerOptions(WCfg w)
    {
        var pomo = Toggle(w.pomodoro, v => Wupd("timer", x => x.pomodoro = v, true)); pomo.Tag = "toggle";
        var rows = new List<FrameworkElement>();
        rows.Add(SliderRow(w.pomodoro ? L.T("זמן עבודה") : L.T("אורך הטיימר"), null, 1, 180, w.minutes, v => string.Format(L.T("{0} דק'"), v), v => Wupd("timer", x => x.minutes = v, false), false));
        rows.Add(SRow(L.T("פומודורו"), L.T("עבודה והפסקה לסירוגין, עם צליל בסוף כל שלב."), pomo, !w.pomodoro));
        if (w.pomodoro) rows.Add(SliderRow(L.T("זמן הפסקה"), null, 1, 60, w.breakMin, v => string.Format(L.T("{0} דק'"), v), v => Wupd("timer", x => x.breakMin = v, false), true));
        return Card(rows.ToArray());
    }
    FrameworkElement PerfOptions(WCfg w)
    {
        var on = PerfWidget.On(w); var rows = new List<FrameworkElement>();
        string[] names = { L.T("מעבד"), L.T("כרטיס מסך"), L.T("זיכרון"), L.T("דיסקים"), L.T("טמפרטורות") };
        string[] descs = { L.T("כמה מהמעבד בשימוש."), L.T("שימוש בכרטיס המסך וזיכרון הכרטיס."), L.T("כמה זיכרון RAM בשימוש."), L.T("מקום פנוי בכל דיסק."), L.T("מעלות קטנות ליד המדד, כשאפשר לקרוא אותן.") };
        for (int i = 0; i < PerfWidget.All.Length; i++)
        {
            string m = PerfWidget.All[i];
            var tg = Toggle(on.Contains(m), v => Wupd("perf", x => { var s = PerfWidget.On(x); if (v) s.Add(m); else s.Remove(m); x.metrics = string.Join(",", PerfWidget.All.Where(s.Contains)); }, false)); tg.Tag = "toggle";
            rows.Add(SRow(names[i], descs[i], tg, false));
        }
        string gpuT = GpuInfo.SmiPath() != "" ? L.T("טמפרטורת כרטיס המסך: זמינה.") : L.T("טמפרטורת כרטיס המסך: לא זמינה במחשב הזה.");
        rows.Add(SRow(L.T("איך זה עובד"), L.T("המספרים מתעדכנים כל 2 שניות. הווידג'ט רק קורא נתונים מ-Windows ולא משנה כלום.") + "\n" + gpuT + "\n" + L.T("טמפרטורת המעבד והזיכרון: Windows לא מאפשר לקרוא אותן בלי הרשאות מנהל או התקנת מנהל התקן, ולכן הן לא מוצגות."), new Border(), true));
        return Card(rows.ToArray());
    }
    FrameworkElement ListenOptions(WCfg w)
    {
        int n = ListenLog.All().Count;
        var clr = new WrapPanel(); TextBlock cnt = UI.Lbl(string.Format(L.T("{0} השמעות"), n), 12.5, false, 0.6); cnt.Margin = new Thickness(10, 6, 0, 0);
        clr.Children.Add(SmallBtn(L.T("נקה היסטוריה"), false, () => { ListenLog.Clear(); cnt.Text = string.Format(L.T("{0} השמעות"), 0); })); clr.Children.Add(cnt);
        return Card(SRow(L.T("פרטיות"), L.T("ההיסטוריה נשמרת רק במחשב הזה (בתיקייה של DeskPods) ולא נשלחת לשום מקום."), new Border(), false),
            SRow(L.T("מתי זה נשמר"), L.T("ההיסטוריה מתחילה מהרגע שהפעלת את הווידג'ט הזה או את ווידג'ט המוזיקה, ונשמרת רק כשאחד מהם פועל. שיר נספר אחרי 30 שניות האזנה."), new Border(), false),
            SRow(L.T("נקה היסטוריה"), L.T("מוחק את כל היסטוריית ההאזנה מהמחשב."), clr, true));
    }
    // v0.13.2 world clocks: the chosen cities (reorder / remove) + a searchable list to add from
    FrameworkElement WorldClockOptions(WCfg w)
    {
        var chosen = new StackPanel { Tag = "wc-chosen" }; var results = new StackPanel { Tag = "wc-results" };
        var search = new TextBox { FontSize = 14, Padding = new Thickness(12, 8, 12, 8), MinWidth = 260, Tag = "wc-search", FlowDirection = L.Flow };
        Action refresh = null;
        Action<Func<List<string>, List<string>>> set = f => { Wupd("worldclock", x => x.cities = WorldCities.Fix(f(WorldCities.Fix(x.cities))), false); refresh(); };
        refresh = () =>
        {
            var cur = WorldCities.Fix(WidgetStore.Load().Get("worldclock").cities);
            chosen.Children.Clear();
            if (cur.Count == 0) chosen.Children.Add(UI.Lbl(L.T("לא נבחרו ערים. בחר ערים בהגדרות הווידג'ט."), 12.5, false, 0.6));
            for (int i = 0; i < cur.Count; i++)
            {
                string id = cur[i]; var g = new Grid { Margin = new Thickness(0, 2, 0, 2), Tag = "wc-row:" + id };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var nm = UI.Lbl((i + 1) + ".  " + WorldCities.Name(id), 14, true, 0.95); nm.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(nm);
                var bs = new StackPanel { Orientation = Orientation.Horizontal }; Grid.SetColumn(bs, 1);
                var up = SmallBtn("▲", false, () => set(l => WorldCities.Move(l, id, -1))); up.Tag = "wc-up:" + id; up.IsEnabled = i > 0; up.ToolTip = L.T("הזז למעלה");
                var dn = SmallBtn("▼", false, () => set(l => WorldCities.Move(l, id, 1))); dn.Tag = "wc-down:" + id; dn.IsEnabled = i < cur.Count - 1; dn.ToolTip = L.T("הזז למטה");
                var rm = SmallBtn(L.T("הסר"), false, () => set(l => l.Where(x => x != id).ToList())); rm.Tag = "wc-remove:" + id;
                foreach (var b in new[] { up, dn, rm }) { b.Margin = new Thickness(4, 0, 0, 0); bs.Children.Add(b); }
                g.Children.Add(bs); chosen.Children.Add(g);
            }
            results.Children.Clear();
            foreach (var c in WorldCities.Search(search.Text).Take(8))
            {
                string id = c.Id; var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var nm = UI.Lbl(WorldCities.Name(c), 13.5, false, 0.9); nm.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(nm);
                bool has = cur.Contains(id);
                var add = SmallBtn(has ? L.T("נוסף") : L.T("הוסף"), !has, () => set(l => l.Concat(new[] { id }).ToList())); add.Tag = "wc-add:" + id;
                add.IsEnabled = !has && cur.Count < WorldCities.Max; Grid.SetColumn(add, 1); g.Children.Add(add); results.Children.Add(g);
            }
            if (results.Children.Count == 0) results.Children.Add(UI.Lbl(L.T("לא נמצאה עיר בשם הזה."), 12.5, false, 0.6));
        };
        search.TextChanged += (s, e) => refresh();
        refresh();
        var addBox = new StackPanel(); addBox.Children.Add(search); results.Margin = new Thickness(0, 8, 0, 0); addBox.Children.Add(results);
        return Card(SRow(L.T("הערים שלך"), string.Format(L.T("מופיעות בווידג'ט לפי הסדר הזה (עד {0})."), WorldCities.Max), chosen, false),
            SRow(L.T("הוסף עיר"), L.T("חפש עיר בכל שפה."), addBox, true));
    }
    FrameworkElement CalendarOptions(WCfg w)
    {
        var hb = Toggle(w.hebrew, v => Wupd("calendar", x => x.hebrew = v, false)); hb.Tag = "toggle";
        var wk = Toggle(w.week, v => Wupd("calendar", x => x.week = v, false)); wk.Tag = "toggle";
        return Card(SRow(L.T("רק השבוע"), L.T("גרסה קטנה של לוח השנה שמציגה רק את השבוע הנוכחי."), wk, false),
            SRow(L.T("תאריך עברי"), L.T("מציג גם את התאריך העברי של היום ושל כל יום בחודש."), hb, true));
    }
    FrameworkElement WeatherOptions(WCfg w)
    {
        var auto = Toggle(w.autoLoc, v => Wupd("weather", x => x.autoLoc = v, true)); auto.Tag = "toggle";
        var box = new StackPanel();
        var row = new Grid(); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var tb = new TextBox { FontSize = 14, Padding = new Thickness(12, 8, 12, 8), MinWidth = 260, Tag = "weather-city" };
        var go = SmallBtn(L.T("חפש"), true, () => { }); go.Margin = new Thickness(8, 0, 0, 0); Grid.SetColumn(go, 1);
        row.Children.Add(tb); row.Children.Add(go); box.Children.Add(row);
        var res = new StackPanel { Margin = new Thickness(0, 6, 0, 0) }; box.Children.Add(res);
        var msg = UI.Lbl(weatherNote, 12.5, false, 0.6); msg.Margin = new Thickness(0, 6, 0, 0); box.Children.Add(msg);
        Action search = () =>
        {
            string q = tb.Text.Trim(); if (q.Length < 2) return; msg.Text = L.T("מחפש…"); res.Children.Clear();
            WNet.Async(Dispatcher, () => Weather.Geocode(q), list =>
            {
                msg.Text = list.Count == 0 ? L.T("לא נמצאו תוצאות") : "";
                foreach (var g in list)
                {
                    var gg = g;
                    var b = SmallBtn(g.ToString(), false, () => { weatherNote = L.T("נבחר: ") + gg.ToString(); Wupd("weather", x => { x.city = gg.Name; x.lat = gg.Lat; x.lon = gg.Lon; x.autoLoc = false; }, true); });
                    res.Children.Add(b);
                }
            }, ex => { msg.Text = L.T("אין חיבור לנתונים כרגע"); });
        };
        go.Click += (s, e) => search();
        tb.KeyDown += (s, e) => { if (e.Key == Key.Enter) search(); };
        string curCity = w.autoLoc ? L.T("לפי כתובת האינטרנט (משוער)") : (string.IsNullOrEmpty(w.city) ? "—" : w.city);
        return Card(
            SRow(L.T("מיקום אוטומטי"), L.T("לפי כתובת האינטרנט בלבד. בלי בקשת מיקום מ-Windows."), auto, false),
            SRow(L.T("עיר וארץ"), L.T("המיקום עכשיו: ") + curCity + "\n" + L.T("כל עיר בעולם. אפשר להוסיף פסיק וארץ, למשל: פריז, צרפת"), box, false),
            SRow(L.T("יחידות"), null, Segmented(new[] { "\u00B0C", "\u00B0F" }, w.units == "f" ? 1 : 0, i => Wupd("weather", x => x.units = i == 1 ? "f" : "c", false)), true));
    }
}
