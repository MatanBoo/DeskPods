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
    string weatherNote = "";

    public void OpenWidget(string kind)
    {
        if (!ConfirmLeave()) return;
        if (Pkg.IsPackaged && (kind == "store" || kind == "add" || (kind != null && kind.StartsWith("store:")))) kind = OwnerWidgets.AddRemove ? "add" : "mine";   // Store build: there is no widget store
        else if (kind == "store" && !(OnWidgetPage && (widgetPage ?? "").StartsWith("store"))) { try { wcfg = WidgetStore.Update(c => { c.storeFilter = "official"; c.storeSort = "stars"; }); } catch { } }   // entering the store: official only, by GitHub stars
        widgetPage = kind; showSettings = false; showAll = false; cur = null; BuildSide(); BuildMain();
    }
    bool OnWidgetPage { get { return widgetPage != null && cur == null && !showAll && !showSettings; } }

    // "My folders" title with a fold arrow
    FrameworkElement FoldHeader(TextBlock title, Func<bool> isOpen, Action toggle, string tag)
    {
        var g = new Grid { Background = Brushes.Transparent, Cursor = Cursors.Hand, Tag = tag };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.Children.Add(title);
        var rot = new RotateTransform(isOpen() ? 180 : 0);
        var chev = new TextBlock { Text = "\uE70D", FontFamily = Glass.Face("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 13, Foreground = Brushes.White, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center,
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

    void Wupd(string kind, Action<WCfg> change, bool rebuildMain)
    {
        wcfg = WidgetStore.Update(c => { var w = c.Get(kind); if (w != null) change(w); });
        BuildSide(); if (rebuildMain) BuildMain();
    }

    void BuildWidgetPage()
    {
        if (Pkg.IsPackaged && widgetPage != null && (widgetPage == "store" || widgetPage == "add" || widgetPage.StartsWith("store:")))
            widgetPage = OwnerWidgets.AddRemove ? "add" : "mine";
        if (widgetPage == "add") { if (Pkg.IsPackaged && OwnerWidgets.AddRemove) { BuildAddWidgets(); return; } widgetPage = Pkg.IsPackaged ? "mine" : "store"; }
        if (widgetPage == "store") { BuildStoreApp(); return; }
        if (widgetPage == "mine") { BuildMyWidgets(); return; }
        if (widgetPage != null && widgetPage.StartsWith("store:")) { BuildStoreDetails(widgetPage.Substring(6)); return; }
        wcfg = WidgetStore.Load();
        string k = widgetPage; var w = wcfg.Get(k); if (w == null) { widgetPage = null; BuildMain(); return; }
        var root = new StackPanel { Margin = new Thickness(36, 30, 36, 30), Tag = "widget-page:" + k };
        root.Children.Add(UI.Lbl(WidgetStore.NameOf(k), 24, true, 1));
        string desc = DescOf(k) + (k.StartsWith("cw:") ? "\n" + (Pkg.IsPackaged ? L.T("ווידג'ט של DeskPods.") : L.T("ווידג'ט מהקהילה: לא רשמי ולא נבדק על ידי המפתח.")) : "");
        var sub = UI.Lbl(desc, 13, false, 0.6); sub.TextWrapping = TextWrapping.Wrap; sub.Margin = new Thickness(0, 4, 0, 4); root.Children.Add(sub);
        var net = NetLabel(k, wcfg); net.Margin = new Thickness(0, 0, 0, 16); root.Children.Add(net);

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
        else if (k == "cammic") root.Children.Add(CamMicOptions(w));
        else if (k == "steam") root.Children.Add(SteamOptions(w));
        else if (Array.IndexOf(WidgetStore.CreatorOnly, k) >= 2) root.Children.Add(V14Options(k, w));
        else if (k == "perf") root.Children.Add(PerfOptions(w));
        else if (k.StartsWith("cw:")) root.Children.Add(CommunityOptions(k.Substring(3)));
        else root.Children.Add(Card(SRow(L.T("איך זה עובד"), L.T("הווידג'ט מציג את מה שמתנגן בכל אפליקציה שמופיעה בפקדי המדיה של Windows. הסרגל משנה את עוצמת השמע של Windows, וגלגלת העכבר עליו משנה אותה בעדינות."), new Border(), true)));
        var note = UI.Lbl(L.T("טיפ: לחיצה ימנית על ווידג'ט בשולחן העבודה פותחת תפריט עם הגדרות, נעילה והסתרה."), 12.5, false, 0.5); note.Margin = new Thickness(6, 16, 0, 0); root.Children.Add(note);
        var page = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = root };
        SetMainScroll(page, "widget:" + (widgetPage ?? ""));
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
        // v0.14.0 holidays: which groups (chips), which holidays inside them (chips), and the user's own days (list + small form)
        var groups = new WrapPanel { Tag = "cal-groups" }; var items = new StackPanel { Tag = "cal-items" }; var mine = new StackPanel { Tag = "cal-mine" };
        string editId = null; string fName = "", fDay = "", fMonth = "", fYear = DateTime.Today.Year.ToString(); bool fYearly = true; string fMsg = "";
        Action refresh = null; FrameworkElement itemsRow = null;
        Action<Action<WCfg>> set = f => { Wupd("calendar", f, false); refresh(); };
        refresh = () =>
        {
            var cur = WidgetStore.Load().Get("calendar"); var on = Holidays.GroupsOn(cur);
            groups.Children.Clear();
            foreach (var g in Holidays.Groups) { string gg = g; bool isOn = on.Contains(g); groups.Children.Add(Chip(Holidays.GroupName(g), isOn, () => set(x => x.holidays = Holidays.WithGroup(x, gg, !isOn)), "cal-group:" + g)); }
            items.Children.Clear();
            foreach (var g in Holidays.Groups.Where(x => x != "mine" && on.Contains(x)))
            {
                items.Children.Add(UI.Lbl(Holidays.GroupName(g), 13, true, 0.8));
                if (g == "islamic") { var note = UI.Lbl(L.T("תאריכי החגים המוסלמיים מחושבים מראש ועשויים להשתנות ביום אחד לפי ראיית הירח."), 12, false, 0.55); note.TextWrapping = TextWrapping.Wrap; note.Margin = new Thickness(0, 2, 0, 0); items.Children.Add(note); }
                var wp = new WrapPanel { Margin = new Thickness(0, 6, 0, 8) };
                foreach (var h in Holidays.All.Where(x => x.Group == g))
                {
                    string id = h.Id; bool shown = !Holidays.Hidden(cur, id);
                    wp.Children.Add(Chip(L.T(h.He), shown, () => set(x => { var l = (x.holidayOff ?? new List<string>()).Where(z => z != id).ToList(); if (shown) l.Add(id); x.holidayOff = l; }), "cal-item:" + id));
                }
                items.Children.Add(wp);
            }
            if (itemsRow != null) itemsRow.Visibility = items.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;   // only when a holiday group is chosen
            // my days
            mine.Children.Clear();
            var list = Holidays.Sorted(cur.myDays); var ci = WCulture.Get();
            if (list.Count == 0) mine.Children.Add(UI.Lbl(L.T("עדיין לא הוספת ימים."), 12.5, false, 0.6));
            foreach (var m in list)
            {
                var md = m; var g = new Grid { Margin = new Thickness(0, 2, 0, 2), Tag = "cal-day:" + md.id };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var when = md.yearly ? new DateTime(2024, md.month, md.day).ToString("d MMMM", ci) + "  \u00B7  " + L.T("כל שנה") : new DateTime(md.year, md.month, md.day).ToString("d MMMM yyyy", ci);
                var nm = UI.Lbl("\u2605 " + md.name + "   " + when, 13.5, false, 0.95); nm.VerticalAlignment = VerticalAlignment.Center; nm.TextTrimming = TextTrimming.CharacterEllipsis; g.Children.Add(nm);
                var bs = new StackPanel { Orientation = Orientation.Horizontal }; Grid.SetColumn(bs, 1);
                var ed = SmallBtn(L.T("ערוך"), false, () => { editId = md.id; fName = md.name; fDay = md.day.ToString(); fMonth = md.month.ToString(); fYearly = md.yearly; fYear = (md.yearly ? DateTime.Today.Year : md.year).ToString(); fMsg = ""; refresh(); }); ed.Tag = "cal-edit:" + md.id;
                var rm = SmallBtn(L.T("הסר"), false, () => { if (editId == md.id) editId = null; set(x => x.myDays = Holidays.Sorted((x.myDays ?? new List<MyDay>()).Where(z => z.id != md.id).Select(z => z.Copy()))); }); rm.Tag = "cal-remove:" + md.id;
                foreach (var b in new[] { ed, rm }) { b.Margin = new Thickness(4, 0, 0, 0); bs.Children.Add(b); }
                g.Children.Add(bs); mine.Children.Add(g);
            }
            // the form (add, or edit the chosen day)
            Func<string, double, string, string, TextBox> box = (txt, bw, tag, label) => new TextBox { Text = txt, FontSize = 14, Padding = new Thickness(10, 7, 10, 7), Width = bw, Tag = tag, FlowDirection = L.Flow, ToolTip = label };
            var tName = box(fName, 220, "cal-name", L.T("שם היום")); tName.MaxLength = 40;
            var tDay = box(fDay, 56, "cal-dd", L.T("יום")); tDay.MaxLength = 2;
            var tMonth = box(fMonth, 56, "cal-mm", L.T("חודש")); tMonth.MaxLength = 2;
            var tYear = box(fYear, 76, "cal-yyyy", L.T("שנה")); tYear.MaxLength = 4; tYear.IsEnabled = !fYearly;
            Func<string, FrameworkElement, FrameworkElement> field = (label, ctl) => { var f = new StackPanel { Margin = new Thickness(0, 0, 10, 6) }; f.Children.Add(UI.Lbl(label, 11.5, false, 0.6)); ctl.Margin = new Thickness(0, 3, 0, 0); f.Children.Add(ctl); return f; };
            var form = new WrapPanel { Margin = new Thickness(0, 12, 0, 0), Tag = "cal-form" };
            form.Children.Add(field(L.T("שם היום"), tName)); form.Children.Add(field(L.T("יום"), tDay)); form.Children.Add(field(L.T("חודש"), tMonth)); form.Children.Add(field(L.T("שנה"), tYear));
            var yt = Toggle(fYearly, v => { fYearly = v; tYear.IsEnabled = !v; }); yt.Tag = "cal-yearly";
            var yrow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) }; yrow.Children.Add(yt); var yl = UI.Lbl(L.T("חוזר כל שנה"), 13, false, 0.85); yl.VerticalAlignment = VerticalAlignment.Center; yl.Margin = new Thickness(10, 0, 0, 0); yrow.Children.Add(yl);
            var btns = new WrapPanel();
            var save = SmallBtn(editId == null ? L.T("הוסף יום") : L.T("שמור שינויים"), true, () =>
            {
                fName = tName.Text; fDay = tDay.Text; fMonth = tMonth.Text; fYear = tYear.Text;
                int dd, mm, yy = 0; string nmv = (fName ?? "").Trim();
                bool ok = nmv.Length > 0 && int.TryParse(fDay.Trim(), out dd) & int.TryParse(fMonth.Trim(), out mm) && (fYearly || int.TryParse(fYear.Trim(), out yy)) && Holidays.ValidDay(dd, mm, yy, fYearly);
                if (!ok) { fMsg = L.T("כתוב שם ותאריך תקין."); refresh(); return; }
                int.TryParse(fDay.Trim(), out dd); int.TryParse(fMonth.Trim(), out mm);
                string id = editId ?? Guid.NewGuid().ToString("N").Substring(0, 8); bool yearly = fYearly; int y2 = yearly ? 0 : yy;
                editId = null; fName = ""; fDay = ""; fMonth = ""; fYearly = true; fYear = DateTime.Today.Year.ToString(); fMsg = "";
                set(x => { var l = (x.myDays ?? new List<MyDay>()).Where(z => z.id != id).Select(z => z.Copy()).ToList(); l.Add(new MyDay { id = id, name = nmv, day = dd, month = mm, year = y2, yearly = yearly }); x.myDays = Holidays.Sorted(l); });
            });
            save.Tag = "cal-save"; btns.Children.Add(save);
            if (editId != null) { var cancel = SmallBtn(L.T("בטל עריכה"), false, () => { editId = null; fName = ""; fDay = ""; fMonth = ""; fYearly = true; fYear = DateTime.Today.Year.ToString(); fMsg = ""; refresh(); }); cancel.Tag = "cal-cancel"; btns.Children.Add(cancel); }
            mine.Children.Add(form); mine.Children.Add(yrow); mine.Children.Add(btns);
            if (fMsg.Length > 0) { var ms = UI.Lbl(fMsg, 12.5, false, 0.7); ms.Margin = new Thickness(0, 6, 0, 0); ms.Tag = "cal-msg"; mine.Children.Add(ms); }
        };
        itemsRow = SRow(L.T("בחר מה להציג"), L.T("לחץ על חג כדי להסתיר אותו או להציג אותו שוב."), items, false);
        refresh();
        return Card(SRow(L.T("רק השבוע"), L.T("גרסה קטנה של לוח השנה שמציגה רק את השבוע הנוכחי."), wk, false),
            SRow(L.T("תאריך עברי"), L.T("מציג גם את התאריך העברי של היום ושל כל יום בחודש."), hb, false),
            SRow(L.T("חגים ומועדים"), L.T("בחר אילו חגים וימים מיוחדים יופיעו בלוח השנה."), groups, false),
            itemsRow,
            SRow(L.T("הימים שלי"), L.T("ימי הולדת, ימי נישואין וכל יום שחשוב לך. הם מופיעים בלוח השנה יחד עם החגים."), mine, true));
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
