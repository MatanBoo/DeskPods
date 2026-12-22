using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

// ---------------------------------------------------------------- the big "Stocks & crypto" window: search, unlimited watchlist, chart 1D..MAX, compare, pin to desktop
class StocksWindow : Window
{
    static StocksWindow open;
    public static StocksWindow Open(string sym, bool search)
    {
        try
        {
            if (open == null || open.closed) open = new StocksWindow();
            var w = open;
            if (!w.IsVisible) w.Show();
            if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
            w.Activate();
            if (!string.IsNullOrEmpty(sym)) w.Select(sym);
            if (search) { w.searchBox.Focus(); Keyboard.Focus(w.searchBox); }
            return w;
        }
        catch (Exception ex) { Crash.Log("stocks-window", ex); return null; }
    }
    public static readonly string[] Ranges = { "1d", "5d", "1mo", "6mo", "ytd", "1y", "5y", "10y", "max" };
    public static readonly string[] RangeLbl = { "1D", "5D", "1M", "6M", "YTD", "1Y", "5Y", "10Y", "MAX" };
    static readonly Color[] Pal = { Color.FromRgb(0x0A, 0x84, 0xFF), Color.FromRgb(0xFF, 0x9F, 0x0A), Color.FromRgb(0xBF, 0x5A, 0xF2), Color.FromRgb(0x30, 0xD1, 0x58), Color.FromRgb(0xFF, 0x37, 0x5F), Color.FromRgb(0x64, 0xD2, 0xFF), Color.FromRgb(0xFF, 0xD6, 0x0A), Color.FromRgb(0xAC, 0x8E, 0x68), Color.FromRgb(0xFF, 0xFF, 0xFF) };

    bool closed;
    WidgetsCfg cfg = WidgetStore.Load();
    string selSym; readonly ResourceDictionary rd = UI.Dict();
    public readonly TextBox searchBox = new TextBox();
    readonly StackPanel results = new StackPanel(), watchList = new StackPanel(), chips = new StackPanel { Orientation = Orientation.Horizontal };
    readonly Border resultsBox = new Border();
    readonly TextBlock title = new TextBlock(), subTitle = new TextBlock(), priceT = new TextBlock(), changeT = new TextBlock(), stateT = new TextBlock(), chartMsg = new TextBlock();
    TextBlock hdT, phT, whT, cmpLbl, noteT;
    string chartPhase = "";
    Action onLang;
    readonly StackPanel rangeBar = new StackPanel { Orientation = Orientation.Horizontal };
    readonly Canvas chart = new Canvas { ClipToBounds = true, Background = Brushes.Transparent };
    readonly Button pinBtn, watchBtn, cmpBtn;
    readonly DispatcherTimer searchT;
    Color Acc = Color.FromRgb(0x0A, 0x84, 0xFF);
    readonly Dictionary<string, Series> shown = new Dictionary<string, Series>();
    int reqId, chartId;

    static Color Wc(byte a) { return Color.FromArgb(a, 255, 255, 255); }
    static TextBlock Lb(string t, double s, bool b, double a) { return UI.Lbl(t, s, b, a); }

    public StocksWindow()
    {
        try { Acc = Gfx.Parse(Store.LoadSettings().accent); } catch { }
        Title = L.T("מניות וקריפטו") + " — DeskPods"; try { var ic = AppIcon.Wpf(); if (ic != null) Icon = ic; } catch { }
        Width = 1120; Height = 720; MinWidth = 900; MinHeight = 560; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FlowDirection = L.Flow; FontFamily = Glass.Face("Segoe UI"); UseLayoutRounding = true;
        Background = new LinearGradientBrush(Color.FromRgb(0x1F, 0x1F, 0x28), Color.FromRgb(0x14, 0x14, 0x19), 90);
        Resources.MergedDictionaries.Add(rd); UI.DarkTitle(this);
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        Closed += (s, e) => { closed = true; Market.Updated -= OnLive; Market.Unwant(this); L.Changed -= onLang; if (open == this) open = null; };

        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        // ---- left: search + watchlist
        var side = new Border { Background = new SolidColorBrush(Color.FromArgb(0x55, 0, 0, 0)), BorderBrush = new SolidColorBrush(Wc(0x14)), BorderThickness = new Thickness(0, 0, 1, 0) };
        var sg = new Grid { Margin = new Thickness(18, 22, 18, 18) };
        sg.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); sg.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        sg.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); sg.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        hdT = Lb(L.T("מניות וקריפטו"), 22, true, 1); hdT.Margin = new Thickness(4, 0, 0, 14); sg.Children.Add(hdT);
        var sbHost = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        searchBox.FontSize = 14.5; searchBox.Padding = new Thickness(12, 9, 12, 9);
        phT = Lb(L.T("חפש מניה, קרן סל, מטבע או קריפטו…"), 14, false, 0.4); phT.IsHitTestVisible = false; phT.Margin = new Thickness(16, 10, 16, 0); phT.TextWrapping = TextWrapping.NoWrap;
        sbHost.Children.Add(searchBox); sbHost.Children.Add(phT);
        Grid.SetRow(sbHost, 1); sg.Children.Add(sbHost);
        resultsBox.Background = new SolidColorBrush(Color.FromArgb(0xF0, 0x26, 0x26, 0x30)); resultsBox.CornerRadius = new CornerRadius(14); resultsBox.Padding = new Thickness(6); resultsBox.Margin = new Thickness(0, 0, 0, 10);
        resultsBox.Visibility = Visibility.Collapsed; resultsBox.Child = new ScrollViewer { MaxHeight = 330, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = results };
        Grid.SetRow(resultsBox, 2); sg.Children.Add(resultsBox);
        var wl = new StackPanel();
        whT = Lb(L.T("רשימת המעקב"), 13, true, 0.6); whT.Margin = new Thickness(4, 4, 0, 6); wl.Children.Add(whT); wl.Children.Add(watchList);
        var wsv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = wl };
        Grid.SetRow(wsv, 3); sg.Children.Add(wsv);
        side.Child = sg; root.Children.Add(side);
        // ---- right: chart
        var mg = new Grid { Margin = new Thickness(30, 24, 30, 20) };
        for (int i = 0; i < 4; i++) mg.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        mg.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        mg.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var head = new StackPanel();
        title.FontSize = 26; title.FontWeight = FontWeights.SemiBold; title.Foreground = Brushes.White; title.TextTrimming = TextTrimming.CharacterEllipsis;
        subTitle.FontSize = 13; subTitle.Foreground = new SolidColorBrush(Wc(0x90));
        head.Children.Add(title); head.Children.Add(subTitle);
        var pr = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        priceT.FontSize = 30; priceT.FontWeight = FontWeights.SemiBold; priceT.Foreground = Brushes.White; priceT.FlowDirection = FlowDirection.LeftToRight;
        changeT.FontSize = 15; changeT.FontWeight = FontWeights.SemiBold; changeT.Margin = new Thickness(14, 0, 14, 4); changeT.VerticalAlignment = VerticalAlignment.Bottom; changeT.FlowDirection = FlowDirection.LeftToRight;
        stateT.FontSize = 12.5; stateT.Foreground = new SolidColorBrush(Wc(0x80)); stateT.VerticalAlignment = VerticalAlignment.Bottom; stateT.Margin = new Thickness(0, 0, 0, 6);
        pr.Children.Add(priceT); pr.Children.Add(changeT); pr.Children.Add(stateT); head.Children.Add(pr);
        mg.Children.Add(head);
        var rb = new Border { Background = new SolidColorBrush(Wc(0x1C)), CornerRadius = new CornerRadius(12), Padding = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 14, 0, 0), Child = rangeBar, FlowDirection = FlowDirection.LeftToRight };
        Grid.SetRow(rb, 1); mg.Children.Add(rb);
        var cr = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        cmpLbl = Lb(L.T("השוואה:"), 13, true, 0.6); cmpLbl.VerticalAlignment = VerticalAlignment.Center; cmpLbl.Margin = new Thickness(0, 0, 8, 0);
        cr.Children.Add(cmpLbl); cr.Children.Add(chips);
        Grid.SetRow(cr, 2); mg.Children.Add(cr);
        var chartBox = new Border { Background = new SolidColorBrush(Wc(0x0A)), CornerRadius = new CornerRadius(18), Margin = new Thickness(0, 12, 0, 0), Padding = new Thickness(10), FlowDirection = FlowDirection.LeftToRight };
        var chg = new Grid(); chg.Children.Add(chart);
        chartMsg.Foreground = new SolidColorBrush(Wc(0x90)); chartMsg.FontSize = 14; chartMsg.HorizontalAlignment = HorizontalAlignment.Center; chartMsg.VerticalAlignment = VerticalAlignment.Center; chartMsg.IsHitTestVisible = false;
        chg.Children.Add(chartMsg); chartBox.Child = chg;
        Grid.SetRow(chartBox, 4); mg.Children.Add(chartBox);
        var bot = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
        pinBtn = Btn(L.T("הצמד לשולחן העבודה"), true, () => TogglePin());
        watchBtn = Btn(L.T("הוסף לרשימה"), false, () => ToggleWatch(selSym));
        cmpBtn = Btn(L.T("הוסף להשוואה"), false, () => ToggleCompare(selSym));
        bot.Children.Add(pinBtn); bot.Children.Add(watchBtn); bot.Children.Add(cmpBtn);
        noteT = Lb(L.T("נתונים: Yahoo Finance. בחלק מהבורסות המחירים באיחור של 15-20 דקות. לא ייעוץ השקעות."), 11.5, false, 0.45); noteT.VerticalAlignment = VerticalAlignment.Center; noteT.Margin = new Thickness(8, 6, 0, 0); noteT.MaxWidth = 380;
        bot.Children.Add(noteT);
        Grid.SetRow(bot, 5); mg.Children.Add(bot);
        Grid.SetColumn(mg, 1); root.Children.Add(mg);
        Content = root;

        for (int i = 0; i < Ranges.Length; i++)
        {
            int ix = i;
            var c = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(13, 6, 13, 6), Cursor = Cursors.Hand, Child = Lb(RangeLbl[i], 13, true, 1) };
            c.MouseLeftButtonUp += (s, e) => { cfg.range = Ranges[ix]; string r = cfg.range; WidgetStore.Update(x => x.range = r); PaintRanges(); LoadChart(); };
            rangeBar.Children.Add(c);
        }
        searchT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(380) };
        searchT.Tick += (s, e) => { searchT.Stop(); DoSearch(); };
        searchBox.TextChanged += (s, e) => { phT.Visibility = searchBox.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible; searchT.Stop(); searchT.Start(); };
        searchBox.KeyDown += (s, e) => { if (e.Key == Key.Escape) { searchBox.Text = ""; resultsBox.Visibility = Visibility.Collapsed; } else if (e.Key == Key.Enter) { searchT.Stop(); DoSearch(); } };
        chart.SizeChanged += (s, e) => Draw();
        chart.MouseMove += (s, e) => Hover(e.GetPosition(chart));
        chart.MouseLeave += (s, e) => Hover(null);
        Market.Updated += OnLive;
        selSym = cfg.watch.FirstOrDefault() ?? "BTC-USD";
        PaintRanges(); BuildWatch(); Select(selSym);
        Market.Want(this, cfg.watch, Dispatcher);
        onLang = () =>
        {
            if (closed) return;
            try
            {
                if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(onLang); return; }
                ApplyStocksLanguage();
            }
            catch (Exception ex) { Crash.Log("stocks-lang", ex); }
        };
        L.Changed += onLang;
    }
    void ApplyStocksLanguage()
    {
        FlowDirection = L.Flow;
        Title = L.T("מניות וקריפטו") + " — DeskPods";
        if (hdT != null) hdT.Text = L.T("מניות וקריפטו");
        if (phT != null) phT.Text = L.T("חפש מניה, קרן סל, מטבע או קריפטו…");
        if (whT != null) whT.Text = L.T("רשימת המעקב");
        if (cmpLbl != null) cmpLbl.Text = L.T("השוואה:");
        if (noteT != null) noteT.Text = L.T("נתונים: Yahoo Finance. בחלק מהבורסות המחירים באיחור של 15-20 דקות. לא ייעוץ השקעות.");
        if (chartPhase == "load") chartMsg.Text = L.T("טוען…");
        priceT.FlowDirection = FlowDirection.LeftToRight; changeT.FlowDirection = FlowDirection.LeftToRight;
        BuildWatch(); UpdateButtons(); UpdateHead();
        if (chart.ActualWidth >= 50 && chart.ActualHeight >= 50) Draw();
    }
    Button Btn(string t, bool accent, Action a)
    {
        var b = UI.Btn(rd, t, accent ? Acc : Wc(0x2E), Colors.White); b.Margin = new Thickness(0, 0, 8, 0); b.Padding = new Thickness(16, 8, 16, 8);
        b.Click += (s, e) => a(); return b;
    }
    void PaintRanges()
    {
        for (int i = 0; i < rangeBar.Children.Count; i++) ((Border)rangeBar.Children[i]).Background = Ranges[i] == cfg.range ? new SolidColorBrush(Acc) : Brushes.Transparent;
    }
    void OnLive() { if (!closed) { BuildWatch(); UpdateHead(); } }

    // ---- search
    void DoSearch()
    {
        string q = searchBox.Text; int id = ++reqId;
        if (string.IsNullOrWhiteSpace(q)) { resultsBox.Visibility = Visibility.Collapsed; return; }
        Market.Search(Dispatcher, q, list =>
        {
            if (id != reqId || closed) return;
            results.Children.Clear(); resultsBox.Visibility = Visibility.Visible;
            if (list == null) { results.Children.Add(Pad(Lb(L.T("אין חיבור לנתונים כרגע"), 13, false, 0.6))); return; }
            if (list.Count == 0) { results.Children.Add(Pad(Lb(L.T("לא נמצאו תוצאות"), 13, false, 0.6))); return; }
            foreach (var h in list) results.Children.Add(HitRow(h));
        });
    }
    static FrameworkElement Pad(FrameworkElement e) { e.Margin = new Thickness(10, 8, 10, 8); return e; }
    FrameworkElement HitRow(SearchHit h)
    {
        var row = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 7, 6, 7), Cursor = Cursors.Hand, Background = Brushes.Transparent };
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var a = new StackPanel();
        var t1 = Lb(Market.Short(h.Sym) + "  ·  " + h.Type, 13.5, true, 1); t1.TextWrapping = TextWrapping.NoWrap; a.Children.Add(t1);
        var t2 = Lb(h.Name + (string.IsNullOrEmpty(h.Exch) ? "" : " · " + h.Exch), 11.5, false, 0.55); t2.TextWrapping = TextWrapping.NoWrap; t2.TextTrimming = TextTrimming.CharacterEllipsis; a.Children.Add(t2);
        g.Children.Add(a);
        bool inW = cfg.watch.Contains(h.Sym);
        var add = UI.Btn(rd, inW ? "\u2713" : "+", inW ? Wc(0x22) : Acc, Colors.White); add.Padding = new Thickness(11, 3, 11, 3); add.VerticalAlignment = VerticalAlignment.Center; add.ToolTip = L.T("הוסף לרשימה");
        add.Click += (s, e) => { if (!cfg.watch.Contains(h.Sym)) ToggleWatch(h.Sym); add.Content = "\u2713"; };
        Grid.SetColumn(add, 1); g.Children.Add(add);
        row.Child = g;
        row.MouseEnter += (s, e) => row.Background = new SolidColorBrush(Wc(0x16));
        row.MouseLeave += (s, e) => row.Background = Brushes.Transparent;
        row.MouseLeftButtonUp += (s, e) => { Select(h.Sym); };
        return row;
    }

    // ---- watchlist
    void BuildWatch()
    {
        watchList.Children.Clear();
        if (cfg.watch.Count == 0) { var t = Lb(L.T("הרשימה ריקה. חפש למעלה כדי להוסיף"), 13, false, 0.55); t.Margin = new Thickness(6); watchList.Children.Add(t); return; }
        foreach (var s in cfg.watch) watchList.Children.Add(WatchRow(s));
    }
    FrameworkElement WatchRow(string sym)
    {
        var q = Market.Get(sym); bool sel = sym == selSym;
        var row = new Border { CornerRadius = new CornerRadius(14), Padding = new Thickness(10, 8, 6, 8), Margin = new Thickness(0, 0, 0, 4), Cursor = Cursors.Hand, Background = new SolidColorBrush(sel ? Wc(0x2A) : Wc(0x08)) };
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var a = new StackPanel();
        var t1 = Lb(Market.Short(sym), 14, true, 1); a.Children.Add(t1);
        var t2 = Lb(q == null ? "…" : q.Name, 11.5, false, 0.55); t2.TextWrapping = TextWrapping.NoWrap; t2.TextTrimming = TextTrimming.CharacterEllipsis; a.Children.Add(t2);
        g.Children.Add(a);
        var b = new StackPanel { Margin = new Thickness(8, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
        if (q != null)
        {
            var col = q.Pct >= 0 ? Color.FromRgb(0x34, 0xD3, 0x6A) : Color.FromRgb(0xFF, 0x5A, 0x5F);
            var p = Lb(Market.Price(q.Price, q.Cur), 13.5, true, 1); p.HorizontalAlignment = HorizontalAlignment.Right; p.FlowDirection = FlowDirection.LeftToRight; p.TextWrapping = TextWrapping.NoWrap; b.Children.Add(p);
            var c = new TextBlock { Text = Market.Pct(q.Pct), FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(col), HorizontalAlignment = HorizontalAlignment.Right, FlowDirection = FlowDirection.LeftToRight };
            b.Children.Add(c);
            row.ToolTip = Market.StateText(q);
        }
        Grid.SetColumn(b, 1); g.Children.Add(b);
        var x = new TextBlock { Text = "\uE711", FontFamily = Glass.Face("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 11, Foreground = new SolidColorBrush(Wc(0x80)), VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(6), Cursor = Cursors.Hand, ToolTip = L.T("הסר מהרשימה") };
        x.MouseLeftButtonUp += (s, e) => { e.Handled = true; ToggleWatch(sym); };
        Grid.SetColumn(x, 2); g.Children.Add(x);
        row.Child = g;
        row.MouseLeftButtonUp += (s, e) => Select(sym);
        return row;
    }
    void ToggleWatch(string sym)
    {
        if (string.IsNullOrEmpty(sym)) return;
        bool has = cfg.watch.Contains(sym);
        cfg = WidgetStore.Update(c => { if (has) c.watch.Remove(sym); else if (!c.watch.Contains(sym)) c.watch.Add(sym); });
        Market.Want(this, cfg.watch, Dispatcher);
        BuildWatch(); UpdateButtons();
    }
    void ToggleCompare(string sym)
    {
        if (string.IsNullOrEmpty(sym)) return;
        bool has = cfg.compare.Contains(sym);
        cfg = WidgetStore.Update(c => { if (has) c.compare.Remove(sym); else if (!c.compare.Contains(sym) && c.compare.Count < 8) c.compare.Add(sym); });
        UpdateButtons(); LoadChart();
    }
    void TogglePin()
    {
        string sym = selSym; if (string.IsNullOrEmpty(sym)) return;
        bool has = cfg.pins.Any(p => p.sym == sym);
        Action<WidgetsCfg> ch = c =>
        {
            if (has) c.pins.RemoveAll(p => p.sym == sym);
            else c.pins.Add(new WCfg { id = Guid.NewGuid().ToString("N").Substring(0, 8), on = true, sym = sym, anchor = "c" });
        };
        if (HostApp.Current != null) WidgetHost.Save(ch); else WidgetStore.Update(ch);
        cfg = WidgetStore.Load(); UpdateButtons();
    }
    void UpdateButtons()
    {
        bool w = cfg.watch.Contains(selSym ?? ""), c = cfg.compare.Contains(selSym ?? ""), p = cfg.pins.Any(x => x.sym == selSym);
        watchBtn.Content = w ? L.T("הסר מהרשימה") : L.T("הוסף לרשימה");
        cmpBtn.Content = c ? L.T("הסר מההשוואה") : L.T("הוסף להשוואה");
        pinBtn.Content = p ? L.T("בטל הצמדה") : L.T("הצמד לשולחן העבודה");
        chips.Children.Clear();
        var list = ChartSyms();
        for (int i = 0; i < list.Count; i++)
        {
            string s = list[i]; var col = Pal[i % Pal.Length];
            var chip = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(9, 4, 6, 4), Margin = new Thickness(0, 2, 6, 2), Background = new SolidColorBrush(Color.FromArgb(0x30, col.R, col.G, col.B)), BorderBrush = new SolidColorBrush(col), BorderThickness = new Thickness(1) };
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(Lb(Market.Short(s), 12.5, true, 1));
            if (s != selSym || cfg.compare.Contains(s))
            {
                var x = new TextBlock { Text = " \u2715", FontSize = 11.5, Foreground = new SolidColorBrush(Wc(0xB0)), Cursor = Cursors.Hand, Margin = new Thickness(4, 0, 0, 0) };
                string ss = s; x.MouseLeftButtonUp += (o, e) => { e.Handled = true; if (cfg.compare.Contains(ss)) ToggleCompare(ss); };
                sp.Children.Add(x);
            }
            chip.Child = sp; chips.Children.Add(chip);
        }
        if (list.Count <= 1) chips.Children.Add(Lb(L.T("בחר מניה ולחץ \"הוסף להשוואה\" כדי להשוות כמה על אותו גרף"), 12, false, 0.45));
    }
    List<string> ChartSyms()
    {
        var l = new List<string>(); if (!string.IsNullOrEmpty(selSym)) l.Add(selSym);
        foreach (var s in cfg.compare) if (!l.Contains(s)) l.Add(s);
        return l;
    }
    public void Select(string sym)
    {
        if (string.IsNullOrEmpty(sym)) return;
        selSym = sym.ToUpperInvariant(); resultsBox.Visibility = Visibility.Collapsed;
        Market.Want(this, cfg.watch.Concat(new[] { selSym }), Dispatcher);
        BuildWatch(); UpdateButtons(); UpdateHead(); LoadChart();
    }
    void UpdateHead()
    {
        var q = Market.Get(selSym); Series s; shown.TryGetValue(selSym ?? "", out s);
        if (q == null && s != null) q = s.Q;
        title.Text = q != null ? q.Name : Market.Short(selSym);
        subTitle.Text = Market.Short(selSym) + (q != null && !string.IsNullOrEmpty(q.Exch) ? "  ·  " + q.Exch : "") + (q != null && !string.IsNullOrEmpty(q.Cur) ? "  ·  " + q.Cur : "");
        priceT.Text = q == null ? "…" : Market.Price(q.Price, q.Cur);
        double chg = double.NaN, pct = double.NaN;
        if (s != null && s.V.Length > 1 && cfg.range != "1d") { double f = s.V[0], l = q != null ? q.Price : s.V[s.V.Length - 1]; chg = l - f; pct = f != 0 ? chg / f * 100 : 0; }
        else if (q != null) { pct = q.Pct; chg = q.Prev > 0 ? q.Price - q.Prev : double.NaN; }
        if (!double.IsNaN(pct))
        {
            var col = pct >= 0 ? Color.FromRgb(0x34, 0xD3, 0x6A) : Color.FromRgb(0xFF, 0x5A, 0x5F);
            changeT.Text = (double.IsNaN(chg) ? "" : (chg >= 0 ? "+" : "\u2212") + Market.Price(Math.Abs(chg), q != null ? q.Cur : "") + "  ") + "(" + Market.Pct(pct) + ")  " + RangeLbl[Math.Max(0, Array.IndexOf(Ranges, cfg.range))];
            changeT.Foreground = new SolidColorBrush(col);
        }
        else changeT.Text = "";
        stateT.Text = q == null ? "" : Market.StateText(q) + (q.Time > 0 ? "  ·  " + Market.FromUnix(q.Time).ToLocalTime().ToString("HH:mm") : "");
    }

    // ---- chart
    void LoadChart()
    {
        var syms = ChartSyms(); string range = cfg.range; int id = ++chartId;
        shown.Clear(); chartPhase = "load"; chartMsg.Text = L.T("טוען…"); Draw();
        int left = syms.Count;
        foreach (var s0 in syms)
        {
            string s = s0;
            Market.Chart(Dispatcher, s, range, ser =>
            {
                if (closed || id != chartId) return;
                shown[s] = ser; left--; if (left <= 0 || s == selSym) { chartPhase = ""; chartMsg.Text = ""; Draw(); UpdateHead(); }
            }, msg =>
            {
                if (closed || id != chartId) return;
                left--; if (s == selSym) { chartPhase = ""; chartMsg.Text = msg; } Draw();
            });
        }
    }
    double x0, x1, y0, y1; long t0, t1; readonly List<UIElement> hoverEls = new List<UIElement>();
    void Draw()
    {
        chart.Children.Clear(); hoverEls.Clear();
        double W = chart.ActualWidth, H = chart.ActualHeight; if (W < 50 || H < 50) return;
        var syms = ChartSyms().Where(s => shown.ContainsKey(s) && shown[s].V.Length > 1).ToList();
        if (syms.Count == 0) return;
        bool pm = syms.Count > 1;
        Func<Series, int, double> val = (s, i) => pm ? (s.V[i] / s.V[0] - 1) * 100 : s.V[i];
        t0 = syms.Min(s => shown[s].T[0]); t1 = syms.Max(s => shown[s].T[shown[s].T.Length - 1]); if (t1 <= t0) t1 = t0 + 1;
        double mn = double.MaxValue, mx = double.MinValue;
        foreach (var s in syms) { var ser = shown[s]; for (int i = 0; i < ser.V.Length; i++) { double v = val(ser, i); if (v < mn) mn = v; if (v > mx) mx = v; } }
        if (mx - mn < 1e-9) { mx += 1; mn -= 1; }
        double pad = (mx - mn) * 0.08; mn -= pad; mx += pad;
        x0 = 8; x1 = W - 74; y0 = 10; y1 = H - 26;
        y0v = mn; y1v = mx;
        // grid + y labels
        for (int k = 0; k <= 4; k++)
        {
            double v = mn + (mx - mn) * k / 4, y = Y(v);
            chart.Children.Add(new Line { X1 = x0, X2 = x1, Y1 = y, Y2 = y, Stroke = new SolidColorBrush(Wc(0x12)), StrokeThickness = 1 });
            var lb = Lb(pm ? Market.Pct(v) : Market.Price(v, ""), 11, false, 0.5); Canvas.SetLeft(lb, x1 + 8); Canvas.SetTop(lb, y - 8); chart.Children.Add(lb);
        }
        // x labels
        for (int k = 0; k <= 4; k++)
        {
            long t = t0 + (t1 - t0) * k / 4; var lb = Lb(TimeLabel(t), 11, false, 0.5);
            lb.Measure(new Size(200, 50)); double x = X(t) - lb.DesiredSize.Width / 2; x = Math.Max(0, Math.Min(x1 - lb.DesiredSize.Width, x));
            Canvas.SetLeft(lb, x); Canvas.SetTop(lb, y1 + 6); chart.Children.Add(lb);
        }
        for (int j = syms.Count - 1; j >= 0; j--)
        {
            var ser = shown[syms[j]]; var col = Pal[j % Pal.Length];
            if (!pm) { double f = ser.V[0], l = ser.V[ser.V.Length - 1]; col = l >= f ? Color.FromRgb(0x34, 0xD3, 0x6A) : Color.FromRgb(0xFF, 0x5A, 0x5F); }
            var pts = new PointCollection();
            int step = Math.Max(1, ser.V.Length / 1500);
            for (int i = 0; i < ser.V.Length; i += step) pts.Add(new Point(X(ser.T[i]), Y(val(ser, i))));
            pts.Add(new Point(X(ser.T[ser.T.Length - 1]), Y(val(ser, ser.V.Length - 1))));
            if (!pm)
            {
                var fill = new PointCollection(pts); fill.Add(new Point(pts[pts.Count - 1].X, y1)); fill.Add(new Point(pts[0].X, y1));
                chart.Children.Add(new Polygon { Points = fill, Fill = new LinearGradientBrush(Color.FromArgb(0x50, col.R, col.G, col.B), Color.FromArgb(0, col.R, col.G, col.B), 90), IsHitTestVisible = false });
            }
            chart.Children.Add(new Polyline { Points = pts, Stroke = new SolidColorBrush(col), StrokeThickness = j == 0 ? 2.2 : 1.8, StrokeLineJoin = PenLineJoin.Round, IsHitTestVisible = false });
            if (pm)
            {
                var last = pts[pts.Count - 1]; var tag = new Border { Background = new SolidColorBrush(col), CornerRadius = new CornerRadius(6), Padding = new Thickness(5, 1, 5, 1), Child = new TextBlock { Text = Market.Short(ser.Sym) + " " + Market.Pct(val(ser, ser.V.Length - 1)), FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = Brushes.Black } };
                Canvas.SetLeft(tag, x1 + 4); Canvas.SetTop(tag, last.Y - 9); chart.Children.Add(tag);
            }
        }
    }
    double y0v, y1v;
    double X(long t) { return x0 + (x1 - x0) * (t - t0) / (double)(t1 - t0); }
    double Y(double v) { return y1 - (y1 - y0) * (v - y0v) / (y1v - y0v); }
    string TimeLabel(long t)
    {
        var d = Market.FromUnix(t).ToLocalTime(); var ci = WCulture.Get();
        if (cfg.range == "1d") return d.ToString("HH:mm", ci);
        if (cfg.range == "5d") return d.ToString("ddd HH:mm", ci);
        if (cfg.range == "5y" || cfg.range == "10y" || cfg.range == "max") return d.ToString("yyyy", ci);
        return d.ToString("d MMM", ci);
    }
    void Hover(Point? p)
    {
        foreach (var e in hoverEls) chart.Children.Remove(e); hoverEls.Clear();
        if (p == null || x1 <= x0) return;
        var syms = ChartSyms().Where(s => shown.ContainsKey(s) && shown[s].V.Length > 1).ToList(); if (syms.Count == 0) return;
        double px = Math.Max(x0, Math.Min(x1, p.Value.X));
        long t = t0 + (long)((t1 - t0) * (px - x0) / (x1 - x0));
        var line = new Line { X1 = px, X2 = px, Y1 = y0, Y2 = y1, Stroke = new SolidColorBrush(Wc(0x50)), StrokeThickness = 1, IsHitTestVisible = false };
        hoverEls.Add(line);
        var sb = new System.Text.StringBuilder(); bool pm = syms.Count > 1;
        var d = Market.FromUnix(t).ToLocalTime();
        sb.Append(d.ToString(cfg.range == "1d" || cfg.range == "5d" ? "ddd d MMM HH:mm" : "d MMM yyyy", WCulture.Get()));
        for (int j = 0; j < syms.Count; j++)
        {
            var ser = shown[syms[j]]; int i = Nearest(ser.T, t); double v = pm ? (ser.V[i] / ser.V[0] - 1) * 100 : ser.V[i];
            sb.Append("\n" + Market.Short(ser.Sym) + ":  " + (pm ? Market.Pct(v) + "  (" + Market.Price(ser.V[i], ser.Q != null ? ser.Q.Cur : "") + ")" : Market.Price(v, ser.Q != null ? ser.Q.Cur : "")));
            var dot = new Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(pm ? Pal[j % Pal.Length] : Colors.White), IsHitTestVisible = false };
            Canvas.SetLeft(dot, X(ser.T[i]) - 4); Canvas.SetTop(dot, Y(v) - 4); hoverEls.Add(dot);
        }
        var tip = new Border { Background = new SolidColorBrush(Color.FromArgb(0xEE, 0x22, 0x22, 0x2A)), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 6, 10, 6), IsHitTestVisible = false,
            BorderBrush = new SolidColorBrush(Wc(0x30)), BorderThickness = new Thickness(1), Child = new TextBlock { Text = sb.ToString(), Foreground = Brushes.White, FontSize = 12 } };
        tip.Measure(new Size(400, 400));
        double tx = px + 12; if (tx + tip.DesiredSize.Width > x1) tx = px - 12 - tip.DesiredSize.Width;
        Canvas.SetLeft(tip, Math.Max(0, tx)); Canvas.SetTop(tip, y0 + 4); hoverEls.Add(tip);
        foreach (var e in hoverEls) chart.Children.Add(e);
    }
    public static int Nearest(long[] T, long t)
    {
        int lo = 0, hi = T.Length - 1;
        while (lo < hi) { int m = (lo + hi) / 2; if (T[m] < t) lo = m + 1; else hi = m; }
        if (lo > 0 && Math.Abs(T[lo - 1] - t) < Math.Abs(T[lo] - t)) lo--;
        return lo;
    }
}
