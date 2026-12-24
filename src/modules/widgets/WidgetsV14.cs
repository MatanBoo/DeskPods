using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

// v0.14.0: the twelve new desktop widgets. Same rules as every widget: OFF by default, nothing runs while off,
// style / size / position / lock from the DeskPods window, draggable, and every text in all 9 languages.
abstract class V14Card : DeskCard
{
    protected const double W = 260;
    protected V14Card(string kind, WCfg c) : base(kind, c) { }
    protected readonly List<DispatcherTimer> timers = new List<DispatcherTimer>();
    protected DispatcherTimer Every(double sec, Action a)
    {
        var t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(sec) };
        t.Tick += (s, e) => { if (DeskCard.Quiet) return; try { a(); } catch (Exception ex) { Crash.Log("widget-" + Kind, ex); } };
        timers.Add(t); return t;
    }
    public override void Stop() { foreach (var t in timers) t.Stop(); OnStop(); }
    protected virtual void OnStop() { }
    protected StackPanel Head(string glyph, string title)
    {
        var hd = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        hd.Children.Add(Icon(glyph, 14, 0.7)); var ht = T(title, 12.5, true, 0.7); ht.Margin = new Thickness(6, 0, 0, 0); hd.Children.Add(ht); return hd;
    }
    protected Grid HeadRow(string glyph, string title, FrameworkElement right)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var h = Head(glyph, title); h.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(h);
        if (right != null) { right.VerticalAlignment = VerticalAlignment.Top; right.Margin = new Thickness(6, -6, -6, 0); Grid.SetColumn(right, 1); g.Children.Add(right); }
        return g;
    }
    protected Border Pill(string text, string glyph, bool accent, Action click)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        if (glyph != null) { var ic = Icon(glyph, 13, 1); ic.VerticalAlignment = VerticalAlignment.Center; if (accent) ic.Foreground = Brushes.White; if (!string.IsNullOrEmpty(text)) ic.Margin = new Thickness(0, 0, 6, 0); sp.Children.Add(ic); }
        if (!string.IsNullOrEmpty(text)) { var t = T(text, 12.5, true, 1); t.VerticalAlignment = VerticalAlignment.Center; if (accent) t.Foreground = Brushes.White; sp.Children.Add(t); }
        var b = new Border { Tag = "ia", CornerRadius = new CornerRadius(14), Padding = new Thickness(11, 6, 11, 6), Margin = new Thickness(0, 0, 6, 6), Cursor = Cursors.Hand, Child = sp,
            Background = accent ? new SolidColorBrush(Color.FromArgb(0xDD, AccentC.R, AccentC.G, AccentC.B)) : Fg(0.12) };
        b.MouseLeftButtonUp += (s, e) => { e.Handled = true; try { click(); } catch (Exception ex) { Crash.Log("widget-" + Kind, ex); } };
        return b;
    }
    protected TextBlock Wrap(string s, double size, bool bold, double a) { var t = T(s, size, bold, a); t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; t.MaxWidth = W; return t; }
    protected FrameworkElement Bar(double frac, Color c, double w)
    {
        var g = new Grid { Width = w, Height = 6, Margin = new Thickness(0, 4, 0, 0) };
        g.Children.Add(new Border { CornerRadius = new CornerRadius(3), Background = Fg(0.12) });
        g.Children.Add(new Border { CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(c), Width = Math.Max(4, w * Math.Max(0, Math.Min(1, frac))), HorizontalAlignment = HorizontalAlignment.Left });
        return g;
    }
    protected FrameworkElement Ring(double frac, double size, string big, string small)
    {
        var g = new Grid { Width = size, Height = size };
        g.Children.Add(new Ellipse { Stroke = Fg(0.14), StrokeThickness = 8 });
        frac = Math.Max(0, Math.Min(1, frac));
        if (frac >= 0.999) g.Children.Add(new Ellipse { Stroke = new SolidColorBrush(AccentC), StrokeThickness = 8 });
        else if (frac > 0.001)
        {
            double r = size / 2 - 4, a = frac * 2 * Math.PI; var c = new Point(size / 2, size / 2);
            var st = new Point(c.X, c.Y - r); var en = new Point(c.X + r * Math.Sin(a), c.Y - r * Math.Cos(a));
            var fig = new PathFigure { StartPoint = st, IsClosed = false }; fig.Segments.Add(new ArcSegment(en, new Size(r, r), 0, frac > 0.5, SweepDirection.Clockwise, true));
            var geo = new PathGeometry(); geo.Figures.Add(fig);
            g.Children.Add(new System.Windows.Shapes.Path { Data = geo, Stroke = new SolidColorBrush(AccentC), StrokeThickness = 8, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
        }
        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var b = T(big, size * 0.24, true, 1); b.HorizontalAlignment = HorizontalAlignment.Center; sp.Children.Add(b);
        if (small != null) { var s2 = T(small, 11, false, 0.6); s2.HorizontalAlignment = HorizontalAlignment.Center; sp.Children.Add(s2); }
        g.Children.Add(sp); g.FlowDirection = FlowDirection.LeftToRight; return g;
    }
    protected FrameworkElement Spark(IList<long> vals, double w, double h)
    {
        var cv = new Canvas { Width = w, Height = h, FlowDirection = FlowDirection.LeftToRight, Margin = new Thickness(0, 8, 0, 4) };
        var ok = vals.Where(v => v >= 0).ToList(); if (vals.Count < 2) return cv;
        double max = Math.Max(20, ok.Count == 0 ? 20 : ok.Max() * 1.15);
        var pl = new Polyline { Stroke = new SolidColorBrush(AccentC), StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round };
        for (int i = 0; i < vals.Count; i++)
        {
            double x = w * i / (vals.Count - 1);
            if (vals[i] < 0) { cv.Children.Add(new Rectangle { Width = 3, Height = h, Fill = new SolidColorBrush(Color.FromArgb(0x70, Down.R, Down.G, Down.B)), Margin = new Thickness(Math.Max(0, x - 1.5), 0, 0, 0) }); continue; }
            pl.Points.Add(new Point(x, h - h * vals[i] / max));
        }
        cv.Children.Add(pl); return cv;
    }
    protected void SaveMine(Action<WCfg> change)
    {
        change(C); string k = Kind;
        WidgetHost.SaveQuiet(wc => { var w = wc.Get(k); if (w != null) change(w); });
    }
    protected System.Drawing.Rectangle ScreenBounds()
    {
        try { var h = new WindowInteropHelper(this).Handle; if (h != IntPtr.Zero) return System.Windows.Forms.Screen.FromHandle(h).Bounds; } catch { }
        return System.Windows.Forms.Screen.PrimaryScreen.Bounds;
    }
    public List<string> TextsForTest() { return OfficialShots.AllTexts(Card).ToList(); }
    public void BuildForTest() { Build(); }
}

// ---------------------------------------------------------------- 1. ping + network
class PingWidget : V14Card
{
    public readonly List<long> Hist = new List<long>(); public NetInfo Net = new NetInfo(); double down = -1, up = -1; long lastRx = -1, lastTx; DateTime lastAt; bool busy;
    public static string DefaultHost = "1.1.1.1";
    public string Host { get { return NetProbe.HostRx.IsMatch(C.host ?? "") ? C.host : DefaultHost; } }
    public PingWidget(WCfg c) : base("ping", c)
    {
        if (Demo) { Hist.AddRange(new long[] { 18, 21, 19, 24, 22, 20, 35, 23, 19, 18, 21, 20, 26, 22, 19, 18, 20, 23, 21, 19 }); Net = new NetInfo { Up = true, Kind = "wifi", Speed = 866000000 }; down = 2.4 * 1024 * 1024; up = 180 * 1024; return; }
        Every(3, Poll).Start(); Loaded += (s, e) => Poll();
    }
    public void PollNow() { var r = Probe(Host); Take(r); }
    Tuple<long, NetInfo> Probe(string host) { return Tuple.Create(NetProbe.Ping(host), NetProbe.Info()); }
    void Poll()
    {
        if (busy) return; busy = true; string h = Host;
        WNet.Async(Dispatcher, () => Probe(h), r => { busy = false; Take(r); }, ex => { busy = false; });
    }
    void Take(Tuple<long, NetInfo> r)
    {
        Hist.Add(r.Item1); while (Hist.Count > 30) Hist.RemoveAt(0);
        var n = r.Item2; var now = DateTime.UtcNow;
        if (lastRx >= 0 && n.Up && n.Rx >= lastRx && (now - lastAt).TotalSeconds > 0.5) { double s = (now - lastAt).TotalSeconds; down = (n.Rx - lastRx) / s; up = (n.Tx - lastTx) / s; }
        lastRx = n.Up ? n.Rx : -1; lastTx = n.Tx; lastAt = now; Net = n;
        Build();
    }
    protected override void Build()
    {
        var root = new StackPanel { Width = W };
        root.Children.Add(Head("\uE701", L.T("פינג ורשת")));
        long cur = Hist.Count == 0 ? -2 : Hist[Hist.Count - 1]; double avg; int loss; NetProbe.Stats(Hist, out avg, out loss);
        var big = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
        if (cur == -2) big.Children.Add(T(L.T("בודק…"), 22, true, 0.8));
        else if (cur < 0) { var t0 = T(L.T("אין תשובה"), 22, true, 1); t0.Foreground = new SolidColorBrush(Down); big.Children.Add(t0); }
        else
        {
            var t1 = T(cur.ToString(CultureInfo.InvariantCulture), 34, true, 1); t1.Foreground = new SolidColorBrush(cur < 60 ? Up : cur < 150 ? Color.FromRgb(0xFF, 0xC4, 0x2E) : Down); big.Children.Add(t1);
            var t2 = T("ms", 15, false, 0.6); t2.VerticalAlignment = VerticalAlignment.Bottom; t2.Margin = new Thickness(5, 0, 0, 7); big.Children.Add(t2);
        }
        root.Children.Add(big);
        root.Children.Add(T(string.Format(L.T("ממוצע {0} ms · אובדן {1}% · אל {2}"), Math.Round(avg), loss, Host), 12, false, 0.6));
        root.Children.Add(Spark(Hist, W, 40));
        var nr = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        nr.Children.Add(Icon(Net.Kind == "wifi" ? "\uE701" : Net.Kind == "ethernet" ? "\uE839" : "\uE968", 14, 0.8));
        string kind = !Net.Up ? L.T("אין חיבור לרשת") : Net.Kind == "wifi" ? "Wi-Fi" : Net.Kind == "ethernet" ? L.T("כבל רשת") : L.T("רשת");
        string link = NetProbe.Link(Net.Speed); var kt = T(kind + (Net.Up && link.Length > 0 ? " · " + link : ""), 12.5, true, 0.9); kt.Margin = new Thickness(7, 0, 0, 0); nr.Children.Add(kt);
        root.Children.Add(nr);
        if (Net.Up && down >= 0)
        {
            var sr = T("\u2193 " + NetProbe.Rate(down) + "    \u2191 " + NetProbe.Rate(up), 12.5, false, 0.75); sr.FlowDirection = FlowDirection.LeftToRight; sr.HorizontalAlignment = L.Flow == FlowDirection.RightToLeft ? HorizontalAlignment.Right : HorizontalAlignment.Left; sr.Margin = new Thickness(0, 4, 0, 0); root.Children.Add(sr);
        }
        Card.Child = root;
    }
}

// ---------------------------------------------------------------- 2. recent downloads
class DownloadsWidget : V14Card
{
    public List<FileItem> Items = new List<FileItem>(); bool busy;
    public string Dir { get { return DlFolder.Dir(); } }
    public DownloadsWidget(WCfg c) : base("downloads", c)
    {
        if (Demo) { var n = DateTime.Now; Items = new List<FileItem> { new FileItem { Name = "holiday-photos.zip", Size = 248000000, When = n.AddMinutes(-3) }, new FileItem { Name = "invoice-december.pdf", Size = 182000, When = n.AddMinutes(-42) }, new FileItem { Name = "SampleApp-Setup.exe", Size = 61500000, When = n.AddHours(-3) }, new FileItem { Name = "wallpaper-4k.png", Size = 9300000, When = n.AddDays(-1) }, new FileItem { Name = "podcast-episode-12.mp3", Size = 54000000, When = n.AddDays(-2) } }; return; }
        Every(5, Poll).Start(); Loaded += (s, e) => Poll();
    }
    public void LoadNow() { Items = DlFolder.Recent(Dir, Rows); Build(); }
    int Rows { get { return Math.Max(3, Math.Min(10, C.rows)); } }
    void Poll()
    {
        if (busy) return; busy = true; string d = Dir; int n = Rows;
        WNet.Async(Dispatcher, () => DlFolder.Recent(d, n), r => { busy = false; if (r.Count != Items.Count || r.Where((x, i) => x.Path != Items[i].Path || x.Size != Items[i].Size).Any()) { Items = r; Build(); } }, ex => { busy = false; });
    }
    protected override void Build()
    {
        var root = new StackPanel { Width = W };
        root.Children.Add(HeadRow("\uE896", L.T("הורדות אחרונות"), Demo ? null : IconBtn("\uE838", 13, () => DlFolder.OpenDir(Dir))));
        if (Items.Count == 0) root.Children.Add(Wrap(L.T("אין עדיין קבצים בתיקיית ההורדות."), 12.5, false, 0.6));
        var now = DateTime.Now;
        foreach (var f in Items)
        {
            var ff = f;
            var g = new Grid { Tag = "ia", Margin = new Thickness(0, 3, 0, 3), Background = Brushes.Transparent, Cursor = Cursors.Hand };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var ib = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(9), Background = Fg(0.1), Margin = new Thickness(0, 0, 10, 0), Child = Icon(DlFolder.Glyph(f.Name), 15, 0.9) };
            ((TextBlock)ib.Child).HorizontalAlignment = HorizontalAlignment.Center; ((TextBlock)ib.Child).VerticalAlignment = VerticalAlignment.Center; g.Children.Add(ib);
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(sp, 1);
            var nm = T(f.Name, 13, true, 0.95); nm.ToolTip = f.Name; sp.Children.Add(nm);
            sp.Children.Add(T(DlFolder.Size(f.Size) + " · " + Ago.Of(f.When, now), 11.5, false, 0.55));
            g.Children.Add(sp);
            g.ToolTip = L.T("הצג בתיקייה");
            g.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (!Demo) DlFolder.Reveal(ff.Path); };
            root.Children.Add(g);
        }
        Card.Child = root;
    }
}

// ---------------------------------------------------------------- 3. accessory battery
class BatteryWidget : V14Card
{
    public List<BattItem> Items; bool busy;
    public BatteryWidget(WCfg c) : base("battery", c)
    {
        if (Demo) { Items = new List<BattItem> { new BattItem { Name = "Wireless Headphones", Level = 72, Kind = "headset" }, new BattItem { Name = "Wireless Mouse", Level = 18, Kind = "mouse" }, new BattItem { Name = string.Format(L.T("שלט משחק {0}"), 1), Level = 65, Kind = "pad" } }; return; }
        Every(60, Poll).Start(); Loaded += (s, e) => Poll();
    }
    public void LoadNow() { Items = Batteries.Read(); Build(); }
    static bool SameBatt(List<BattItem> a, List<BattItem> b)
    {
        if (a == null || b == null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++) if (a[i].Name != b[i].Name || a[i].Level != b[i].Level || a[i].Kind != b[i].Kind) return false;
        return true;
    }
    void Poll()
    {
        if (busy) return; busy = true;
        WNet.Async(Dispatcher, () => Batteries.Read(), r => { busy = false; if (SameBatt(Items, r)) return; Items = r; Build(); }, ex => { busy = false; Items = Items ?? new List<BattItem>(); Build(); });
    }
    protected override void Build()
    {
        var root = new StackPanel { Width = W };
        root.Children.Add(Head("\uE83F", L.T("סוללת אביזרים")));
        if (Items == null) root.Children.Add(T(L.T("בודק…"), 12.5, false, 0.6));
        else if (Items.Count == 0)
        {
            root.Children.Add(Wrap(L.T("לא נמצאו מכשירים אלחוטיים שמדווחים על סוללה."), 13, true, 0.85));
            var h = Wrap(L.T("Windows מראה סוללה של מכשירי Bluetooth ושלטי Xbox שמדווחים עליה. עכברים ואוזניות עם מקלט USB משלהם בדרך כלל לא מדווחים."), 11.5, false, 0.55); h.Margin = new Thickness(0, 4, 0, 0); root.Children.Add(h);
        }
        else foreach (var b in Items)
        {
            var g = new Grid { Margin = new Thickness(0, 4, 0, 6) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var ic = Icon(Batteries.Glyph(b.Kind), 18, 0.9); ic.Margin = new Thickness(0, 2, 10, 0); ic.VerticalAlignment = VerticalAlignment.Top; g.Children.Add(ic);
            var sp = new StackPanel(); Grid.SetColumn(sp, 1);
            var nm = T(b.Name, 13, true, 0.95); nm.ToolTip = b.Name; sp.Children.Add(nm);
            Color col = b.Level <= 20 ? Down : b.Level <= 40 ? Color.FromRgb(0xFF, 0xC4, 0x2E) : Up;
            sp.Children.Add(Bar(b.Level / 100.0, col, W - 80)); g.Children.Add(sp);
            var pc = T(b.Level + "%", 13, true, b.Level <= 20 ? 1 : 0.85); if (b.Level <= 20) pc.Foreground = new SolidColorBrush(Down); pc.Margin = new Thickness(10, 0, 0, 0); pc.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(pc, 2); g.Children.Add(pc);
            root.Children.Add(g);
        }
        Card.Child = root;
    }
}

// ---------------------------------------------------------------- 4. screenshot + recording
class CaptureWidget : V14Card
{
    public List<FileItem> Recent = new List<FileItem>(); public string Status = ""; bool busy;
    public CaptureWidget(WCfg c) : base("capture", c)
    {
        if (Demo) { var n = DateTime.Now; Recent = new List<FileItem> { new FileItem { Name = "Screenshot 1.png", When = n.AddMinutes(-2) }, new FileItem { Name = "Screen Recording.mp4", When = n.AddHours(-1) }, new FileItem { Name = "Screenshot 2.png", When = n.AddDays(-1) } }; return; }
        Every(15, Poll).Start(); Loaded += (s, e) => Poll();
    }
    void Poll()
    {
        if (busy) return; busy = true;
        WNet.Async(Dispatcher, () => ScreenCap.Recent(3), r => { busy = false; if (!r.Select(x => x.Path).SequenceEqual(Recent.Select(x => x.Path))) { Recent = r; Build(); } }, ex => { busy = false; });
    }
    // the widget hides itself for a moment so it isn't in the picture
    public void Shot()
    {
        if (Demo) return;
        var b = ScreenBounds(); Opacity = 0;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
        t.Tick += (s, e) =>
        {
            t.Stop(); string f = null;
            try { f = ScreenCap.Take(b); } catch (Exception ex) { Crash.Log("capture-shot", ex); }
            Opacity = 1;
            Status = f != null ? string.Format(L.T("נשמר: {0}"), System.IO.Path.GetFileName(f)) : L.T("צילום המסך נכשל");
            Recent = ScreenCap.Recent(3); Build();
        };
        t.Start();
    }
    public void ShotNowForTest() { string f = ScreenCap.Take(ScreenBounds()); Status = f != null ? string.Format(L.T("נשמר: {0}"), System.IO.Path.GetFileName(f)) : L.T("צילום המסך נכשל"); Recent = ScreenCap.Recent(3); Build(); }
    protected override void Build()
    {
        var root = new StackPanel { Width = W };
        root.Children.Add(Head("\uE722", L.T("צילום מסך והקלטה")));
        var btns = new WrapPanel();
        btns.Children.Add(Pill(L.T("צלם מסך"), "\uE722", true, Shot));
        btns.Children.Add(Pill(L.T("בחר אזור"), "\uE7A8", false, () => { if (!Demo) ScreenCap.Snip(); }));
        btns.Children.Add(Pill(L.T("הקלט"), "\uE7C8", false, () => { if (!Demo) ScreenCap.Recorder(); }));
        root.Children.Add(btns);
        if (Status.Length > 0) { var st = Wrap(Status, 11.5, false, 0.7); st.Margin = new Thickness(0, 0, 0, 6); root.Children.Add(st); }
        var hint = Wrap(L.T("צלם מסך שומר את כל המסך בתיקיית התמונות > צילומי מסך. בחר אזור והקלט פותחים את כלי החיתוך של Windows."), 11, false, 0.5); hint.Margin = new Thickness(0, 0, 0, 8); root.Children.Add(hint);
        if (Recent.Count > 0)
        {
            root.Children.Add(T(L.T("אחרונים"), 12, true, 0.65));
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            foreach (var f in Recent)
            {
                var ff = f; bool vid = f.Name.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase);
                var tile = new Border { Tag = "ia", Width = 78, Height = 50, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 7, 0), Cursor = Cursors.Hand, ClipToBounds = true, ToolTip = f.Name + "\n" + Ago.Of(f.When, DateTime.Now) };
                ImageSource img = null;
                if (!vid && !Demo && File.Exists(f.Path)) { try { var bi = new BitmapImage(); bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.DecodePixelWidth = 160; bi.UriSource = new Uri(f.Path); bi.EndInit(); bi.Freeze(); img = bi; } catch { } }
                if (img != null) tile.Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill };
                else { tile.Background = new LinearGradientBrush(Color.FromArgb(0xCC, AccentC.R, AccentC.G, AccentC.B), Color.FromArgb(0x55, 0x30, 0x30, 0x40), 35); var gi = Icon(vid ? "\uE714" : "\uEB9F", 16, 0.95); gi.HorizontalAlignment = HorizontalAlignment.Center; gi.VerticalAlignment = VerticalAlignment.Center; tile.Child = gi; }
                tile.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (!Demo) ScreenCap.Open(ff.Path); };
                row.Children.Add(tile);
            }
            root.Children.Add(row);
        }
        Card.Child = root;
    }
}

// ---------------------------------------------------------------- 5. emergency alerts (official source for the user's country, or one they pick)
class AlertsWidget : V14Card
{
    public OrefAlert Active, Last; public AlertSource Source; public List<OrefAlert> Shown = new List<OrefAlert>();
    public int Elsewhere, More; public string State = "wait"; public DateTime Checked; bool busy, shownMine; string lastId = "", armedKey, shownMineKey = ""; DispatcherTimer pulse;
    public AlertsWidget(WCfg c) : base("alerts", c)
    {
        if (Demo)
        {
            State = "ok"; Checked = DateTime.Now; Source = AlertDir.Find("IL");
            Last = new OrefAlert { Title = "ירי רקטות וטילים", Areas = new List<string> { "Sample area" }, Seen = DateTime.Now.AddHours(-5) };
            return;
        }
        var guess = AlertDir.Resolve(c.alertSource, false);
        pulse = Every(guess == null ? 120 : guess.PollSec, Poll); pulse.Start(); Loaded += (s, e) => Poll();
    }
    public void PollNow()
    {
        string setting = C == null ? "auto" : C.alertSource;
        try { var src = AlertDir.Resolve(setting, true); Take(src, AlertDir.Load(src), null, setting); }
        catch (Exception ex) { Take(AlertDir.Resolve(setting, false), null, ex.Message, setting); }
    }
    void Poll()
    {
        if (Demo || busy) return; busy = true;
        string setting = C.alertSource;
        WNet.Async(Dispatcher, () => { var src = AlertDir.Resolve(setting, true); return new AlertLoad { Src = src, All = AlertDir.Load(src) }; },
            pack => { busy = false; Take(pack.Src, pack.All, null, setting); },
            ex => { busy = false; Take(AlertDir.Resolve(setting, false), null, ex.Message, setting); });
    }
    void Take(AlertSource src, List<OrefAlert> all, string err, string setting)
    {
        if (AlertDir.Canon(setting) != AlertDir.Canon(C == null ? null : C.alertSource)) { if (!Demo) Poll(); return; }
        armedKey = AlertDir.Canon(C.alertSource);
        Checked = DateTime.Now;
        string oldCode = Source == null ? "" : Source.Code;
        Source = src ?? AlertDir.Resolve(C.alertSource, false);
        if (pulse != null && Source != null && Source.PollSec > 0) pulse.Interval = TimeSpan.FromSeconds(Source.PollSec);
        if (err != null) { bool ch = State != "err"; State = "err"; if (ch) Build(); return; }
        var mine = Oref.Mine(C.areas);
        bool oref = Source != null && Source.Kind == "oref";
        var rel = AlertDir.Relevant(all, mine, oref);
        OrefAlert a = rel.Count > 0 ? rel[0] : null;
        int matches = AlertDir.CountMatch(all, mine);
        int elsewhere = 0;
        if (mine.Count > 0 && a == null) elsewhere = AlertDir.CountMatch(all, null);
        int more = (a == null || (mine.Count > 0 && !Oref.Match(a, mine))) ? 0 : Math.Max(0, matches - 1);
        string newState = a == null ? "ok" : "alert";
        string oldId = Active == null ? "" : Active.Id;
        string newId = a == null ? "" : a.Id;
        string newCode = Source == null ? "" : Source.Code;
        bool nowMe = a != null && (mine.Count == 0 || Oref.Match(a, mine));
        string mineKey = string.Join("|", mine.ToArray());
        bool changed = State != newState || oldId != newId || Shown.Count != rel.Count || Elsewhere != elsewhere || More != more || oldCode != newCode || nowMe != shownMine || mineKey != shownMineKey;
        Active = a; State = newState; Shown = rel; Elsewhere = elsewhere; More = more; shownMine = nowMe; shownMineKey = mineKey;
        if (a != null) { a.Seen = DateTime.Now; Last = a; }
        if (a != null && a.Id != lastId)
        {
            lastId = a.Id;
            bool inMine = mine.Count == 0 || Oref.Match(a, mine);
            bool loud = oref || a.Rank >= 4;
            if (!C.mute && inMine && loud) { try { System.Media.SystemSounds.Exclamation.Play(); } catch { } }
        }
        if (changed) Build();
    }
    public bool Mine(OrefAlert a) { return Oref.Match(a, Oref.Mine(C.areas)); }
    protected override void Build()
    {
        string key = AlertDir.Canon(C.alertSource);
        if (armedKey != null && armedKey != key)
        {
            Active = null; Shown = new List<OrefAlert>(); Elsewhere = 0; More = 0; State = "wait"; lastId = ""; Source = null; shownMine = false; shownMineKey = "";
            var guess = AlertDir.Resolve(C.alertSource, false);
            if (pulse != null && guess != null) pulse.Interval = TimeSpan.FromSeconds(guess.PollSec);
            armedKey = key;
            if (!Demo && !busy) Poll();
        }
        else if (armedKey == null) armedKey = key;
        var src = Source ?? AlertDir.Resolve(C.alertSource, false);
        bool oref = src != null && src.Kind == "oref";
        var root = new StackPanel { Width = W };
        root.Children.Add(Head("\uE7BA", L.T("התרעות חירום")));
        if (src != null) { var who = Wrap(src.Line(), 12.5, true, 0.9); who.Margin = new Thickness(0, 0, 0, 8); root.Children.Add(who); }
        var mine = Oref.Mine(C.areas);
        if (State == "alert" && Active != null)
        {
            bool me = mine.Count == 0 || Oref.Match(Active, mine);
            byte alpha = (byte)(me ? 0xE6 : 0x70);
            Color bg = oref || Active.Rank >= 4 ? Color.FromArgb(alpha, 0xD7, 0x26, 0x2E) : Active.Rank >= 3 ? Color.FromArgb(alpha, 0xE6, 0x7E, 0x22) : Color.FromArgb(alpha, 0xB8, 0x86, 0x0B);
            var box = new Border { CornerRadius = new CornerRadius(14), Padding = new Thickness(12), Background = new SolidColorBrush(bg) };
            var sp = new StackPanel();
            var tt = T(me ? L.T("התרעה באזור שלך") : L.T("התרעה פעילה"), 15, true, 1); tt.Foreground = Brushes.White; sp.Children.Add(tt);
            string title = Active.Title ?? "";
            if (title.Length > 0) { var t2 = new TextBlock { Text = title, Foreground = Brushes.White, FontSize = 13, TextWrapping = TextWrapping.Wrap, MaxWidth = W - 24 }; sp.Children.Add(t2); }
            var areas = Active.Areas ?? new List<string>();
            if (areas.Count > 0)
            {
                var ar = new TextBlock { Text = string.Join(", ", areas.Take(8)) + (areas.Count > 8 ? " " + string.Format(L.T("ועוד {0}"), areas.Count - 8) : ""), Foreground = new SolidColorBrush(Color.FromArgb(0xE0, 255, 255, 255)), FontSize = 12, TextWrapping = TextWrapping.Wrap, MaxWidth = W - 24, Margin = new Thickness(0, 4, 0, 0) };
                sp.Children.Add(ar);
            }
            if (!string.IsNullOrEmpty(Active.Desc)) sp.Children.Add(new TextBlock { Text = Active.Desc, Foreground = Brushes.White, FontSize = 12, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, MaxWidth = W - 24, Margin = new Thickness(0, 6, 0, 0) });
            if (More > 0) sp.Children.Add(new TextBlock { Text = string.Format(L.T("עוד {0} התרעות"), More), Foreground = Brushes.White, FontSize = 12, Margin = new Thickness(0, 6, 0, 0) });
            box.Child = sp; root.Children.Add(box);
        }
        else
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            bool ok = State == "ok";
            var dot = new Ellipse { Width = 12, Height = 12, Fill = new SolidColorBrush(ok ? Up : State == "err" ? Color.FromRgb(0xFF, 0xC4, 0x2E) : Color.FromArgb(0x80, 128, 128, 128)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            row.Children.Add(dot);
            string errText = oref ? L.T("אין חיבור לפיקוד העורף") : L.T("אין חיבור למקור ההתרעות");
            row.Children.Add(T(ok ? L.T("אין התרעות פעילות") : State == "err" ? errText : L.T("מתחבר…"), 15, true, 1));
            root.Children.Add(row);
            if (State == "err" && oref) { var e1 = Wrap(L.T("המידע של פיקוד העורף זמין רק מחיבור אינטרנט בישראל."), 11.5, false, 0.6); e1.Margin = new Thickness(0, 4, 0, 0); root.Children.Add(e1); }
            if (State == "ok" && Elsewhere > 0) { var el = Wrap(string.Format(L.T("יש {0} התרעות במקומות אחרים"), Elsewhere), 12, false, 0.7); el.Margin = new Thickness(0, 4, 0, 0); root.Children.Add(el); }
        }
        var info = Wrap((mine.Count > 0 ? string.Format(L.T("האזורים שלך: {0}"), string.Join(", ", mine.Take(4)) + (mine.Count > 4 ? "…" : "")) : L.T("כל הארץ")) + (Checked > DateTime.MinValue ? " · " + string.Format(L.T("עודכן {0}"), Checked.ToString("HH:mm:ss")) : ""), 11.5, false, 0.55);
        info.Margin = new Thickness(0, 8, 0, 0); root.Children.Add(info);
        if (Last != null && State != "alert")
        {
            var laAreas = Last.Areas ?? new List<string>();
            var la = Wrap(string.Format(L.T("התרעה אחרונה שנראתה: {0}"), Last.Seen.ToString("HH:mm") + (laAreas.Count > 0 ? " · " + string.Join(", ", laAreas.Take(3)) : "")), 11.5, false, 0.55);
            root.Children.Add(la);
        }
        string foot = oref ? L.T("מקור: פיקוד העורף (oref.org.il). לא מחליף את האפליקציה הרשמית ואת הצפירות.") : string.Format(L.T("מקור: {0}"), src == null ? "" : src.Line());
        var footEl = Wrap(foot, 10.5, false, 0.42); footEl.Margin = new Thickness(0, 6, 0, 0); root.Children.Add(footEl);
        Card.Child = root;
    }
}

// ---------------------------------------------------------------- 6. water tracker
class WaterWidget : V14Card
{
    public WaterWidget(WCfg c) : base("water", c)
    {
        if (Demo) { C.count = 5; C.day = HabitLog.Day(DateTime.Today); return; }
        Every(60, () => { if (C.day != HabitLog.Day(DateTime.Today) && C.count != 0) Build(); }).Start();
    }
    public int Today { get { return C.day == HabitLog.Day(DateTime.Today) ? C.count : 0; } }
    public void Add(int d)
    {
        int n = Math.Max(0, Math.Min(99, Today + d)); string day = HabitLog.Day(DateTime.Today);
        if (Demo) { C.count = n; C.day = day; Build(); return; }
        SaveMine(w => { w.count = n; w.day = day; }); Build();
    }
    protected override void Build()
    {
        int goal = Math.Max(1, C.goal), n = Today;
        var root = new StackPanel { Width = W };
        root.Children.Add(Head("\uEB42", L.T("מעקב מים")));
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(Ring(n / (double)goal, 96, n + "/" + goal, L.T("כוסות")));
        var right = new StackPanel { Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(Wrap(n >= goal ? L.T("הגעת ליעד היום!") : string.Format(L.T("עוד {0} כוסות ליעד"), goal - n), 14, true, 1));
        var b = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        b.Children.Add(Pill(L.T("כוס"), "\uE710", true, () => Add(1)));
        b.Children.Add(Pill("", "\uE738", false, () => Add(-1)));
        right.Children.Add(b);
        foreach (var x in right.Children.OfType<TextBlock>()) x.MaxWidth = W - 112;
        row.Children.Add(right); root.Children.Add(row);
        Card.Child = root;
    }
}

// ---------------------------------------------------------------- 7. word + quote of the day
class DailyWidget : V14Card
{
    DateTime shown;
    public DailyWidget(WCfg c) : base("daily", c) { if (!Demo) Every(60, () => { if (shown != DateTime.Today) Build(); }).Start(); }
    protected override void Build()
    {
        shown = DateTime.Today; string show = C.show == "word" || C.show == "quote" ? C.show : "both";
        var root = new StackPanel { Width = W };
        root.Children.Add(Head("\uE82D", L.T("מילה וציטוט יומי")));
        if (show != "quote")
        {
            var w = DailyText.Word(shown);
            root.Children.Add(T(L.T("מילה באנגלית"), 11.5, true, 0.55));
            var wt = T(w[0], 24, true, 1); wt.FlowDirection = FlowDirection.LeftToRight; wt.HorizontalAlignment = L.Flow == FlowDirection.RightToLeft ? HorizontalAlignment.Right : HorizontalAlignment.Left; root.Children.Add(wt);
            var d = Wrap(w[1] + " · " + w[2], 12.5, false, 0.75); d.FlowDirection = FlowDirection.LeftToRight; d.TextAlignment = L.Flow == FlowDirection.RightToLeft ? TextAlignment.Right : TextAlignment.Left; root.Children.Add(d);
        }
        if (show == "both") root.Children.Add(new Border { Height = 1, Background = Fg(0.12), Margin = new Thickness(0, 12, 0, 12) });
        if (show != "word")
        {
            var q = DailyText.Quote(shown);
            var qt = Wrap("\u201C" + q[0] + "\u201D", 14, false, 0.95); qt.FontStyle = FontStyles.Italic; qt.FlowDirection = FlowDirection.LeftToRight; qt.TextAlignment = L.Flow == FlowDirection.RightToLeft ? TextAlignment.Right : TextAlignment.Left; root.Children.Add(qt);
            var au = T("\u2014 " + q[1], 12, true, 0.6); au.FlowDirection = FlowDirection.LeftToRight; au.HorizontalAlignment = L.Flow == FlowDirection.RightToLeft ? HorizontalAlignment.Right : HorizontalAlignment.Left; au.Margin = new Thickness(0, 6, 0, 0); root.Children.Add(au);
        }
        Card.Child = root;
    }
}

// ---------------------------------------------------------------- 8. daily habits
class HabitsWidget : V14Card
{
    public HabitsWidget(WCfg c) : base("habits", c)
    {
        if (Demo) { var t = DateTime.Today; C.items = new List<string> { "Read 20 minutes", "Walk 5,000 steps", "Drink water", "No phone before bed" }; var lg = new List<string>(); for (int i = 1; i <= 6; i++) lg.Add("Read 20 minutes|" + HabitLog.Day(t.AddDays(-i))); lg.Add("Read 20 minutes|" + HabitLog.Day(t)); lg.Add("Drink water|" + HabitLog.Day(t)); lg.Add("Walk 5,000 steps|" + HabitLog.Day(t.AddDays(-1))); C.log = lg; return; }
        DateTime day = DateTime.Today; Every(60, () => { if (day != DateTime.Today) { day = DateTime.Today; Build(); } }).Start();
    }
    public void Toggle(string habit)
    {
        var nl = HabitLog.Toggle(C.log, habit, DateTime.Today);
        if (Demo) { C.log = nl; Build(); return; }
        SaveMine(w => w.log = nl); Build();
    }
    protected override void Build()
    {
        var items = C.items ?? new List<string>(); var today = DateTime.Today;
        int done = items.Count(h => HabitLog.Done(C.log, h, today));
        var root = new StackPanel { Width = W };
        root.Children.Add(HeadRow("\uE930", L.T("הרגלים יומיים"), items.Count > 0 ? (FrameworkElement)T(done + "/" + items.Count, 12.5, true, 0.7) : null));
        if (items.Count == 0)
        {
            root.Children.Add(Wrap(L.T("עוד לא הוספת הרגלים."), 13, true, 0.85));
            var p = Pill(L.T("הוסף הרגלים"), "\uE710", true, () => { if (!Demo) WidgetHost.OpenSettings(Kind); }); p.Margin = new Thickness(0, 8, 0, 0); p.HorizontalAlignment = HorizontalAlignment.Left; root.Children.Add(p);
        }
        foreach (var h in items)
        {
            string hh = h; bool on = HabitLog.Done(C.log, h, today); int streak = HabitLog.Streak(C.log, h, today);
            var g = new Grid { Tag = "ia", Margin = new Thickness(0, 3, 0, 3), Background = Brushes.Transparent, Cursor = Cursors.Hand };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var box = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Margin = new Thickness(0, 0, 10, 0), BorderThickness = new Thickness(on ? 0 : 2), BorderBrush = Fg(0.35), Background = on ? new SolidColorBrush(AccentC) : Brushes.Transparent };
            if (on) { var ck = new TextBlock { Text = "\uE73E", FontFamily = Glass.Face("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 12, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; box.Child = ck; }
            g.Children.Add(box);
            var nm = T(h, 13.5, false, on ? 0.6 : 0.95); nm.VerticalAlignment = VerticalAlignment.Center; if (on) nm.TextDecorations = TextDecorations.Strikethrough; Grid.SetColumn(nm, 1); g.Children.Add(nm);
            if (streak > 0) { var stv = T(string.Format(L.T("{0} ימים ברצף"), streak), 11.5, true, 0.6); stv.VerticalAlignment = VerticalAlignment.Center; stv.Margin = new Thickness(8, 0, 0, 0); Grid.SetColumn(stv, 2); g.Children.Add(stv); }
            g.MouseLeftButtonUp += (s, e) => { e.Handled = true; Toggle(hh); };
            root.Children.Add(g);
        }
        Card.Child = root;
    }
}

// ---------------------------------------------------------------- 9. radio
class RadioWidget : V14Card
{
    RadioSession session; public string State = "stop";   // stop | load | play | err
    int playGen;
    public static Action<string> TestPlay;   // selftest: never streams
    public RadioWidget(WCfg c) : base("radio", c) { if (Demo) { C.station = "Sample Radio FM"; C.stationUrl = "https://example.com/stream"; State = "play"; } }
    public bool HasStation { get { return RadioDir.OkUrl(C.stationUrl); } }
    public void PlayStop()
    {
        if (Demo) return;
        if (State == "play" || State == "load") { StopPlay(); Build(); return; }
        if (!HasStation) { WidgetHost.OpenSettings(Kind); return; }
        var t = TestPlay; if (t != null) { t(C.stationUrl); State = "play"; Build(); return; }
        Begin();
    }
    void Begin()
    {
        StopPlay();
        State = "load";
        int vol = C.volume; if (vol < 0) vol = 0; if (vol > 100) vol = 100;
        string url = C.stationUrl; int g = playGen;
        try
        {
            session = RadioSession.Start(url, vol, Dispatcher, st =>
            {
                if (g != playGen) return;
                State = st;
                try { Build(); } catch (Exception ex) { Crash.Log("radio", ex); }
            });
        }
        catch (Exception ex) { State = "err"; session = null; Crash.Log("radio", ex); }
        Build();
    }
    void StopPlay()
    {
        playGen++; State = "stop";
        var s = session; session = null;
        if (s != null) s.Stop();
    }
    public void Vol(int d)
    {
        int v = C.volume + d; if (v < 0) v = 0; if (v > 100) v = 100;
        if (session != null) session.SetVolume(v);
        if (Demo) { C.volume = v; Build(); return; }
        SaveMine(w => w.volume = v); Build();
    }
    protected override void OnStop() { StopPlay(); }
    protected override void Build()
    {
        if (State != "stop" && !Demo && TestPlay == null && session != null && session.Url != (C.stationUrl ?? "")) StopPlay();   // the station was changed in settings
        var root = new StackPanel { Width = W };
        root.Children.Add(Head("\uEC05", L.T("רדיו")));
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bool playing = State == "play" || State == "load";
        var btn = new Border { Tag = "ia", Width = 50, Height = 50, CornerRadius = new CornerRadius(25), Cursor = Cursors.Hand, Background = new SolidColorBrush(Color.FromArgb(0xDD, AccentC.R, AccentC.G, AccentC.B)), Margin = new Thickness(0, 0, 12, 0) };
        btn.Child = new TextBlock { Text = playing ? "\uE71A" : "\uE768", FontFamily = Glass.Face("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 20, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        btn.ToolTip = playing ? L.T("עצור") : L.T("נגן");
        btn.MouseLeftButtonUp += (s, e) => { e.Handled = true; PlayStop(); };
        row.Children.Add(btn);
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(sp, 1);
        sp.Children.Add(T(HasStation ? C.station : L.T("לא נבחרה תחנה"), 14.5, true, 1));
        string stt = !HasStation ? L.T("בוחרים תחנה בהגדרות הווידג'ט") : State == "play" ? L.T("מנגן עכשיו") : State == "load" ? L.T("מתחבר…") : State == "err" ? L.T("אי אפשר לנגן את התחנה הזאת") : L.T("עצור");
        var st = T(stt, 12, false, State == "err" ? 0.9 : 0.6); if (State == "err") st.Foreground = new SolidColorBrush(Down); sp.Children.Add(st);
        row.Children.Add(sp); root.Children.Add(row);
        var vol = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        vol.Children.Add(Pill("", "\uE738", false, () => Vol(-10)));
        var vt = T("\uE767", 14, false, 0.8); vt.FontFamily = Glass.Face("Segoe Fluent Icons, Segoe MDL2 Assets"); vt.VerticalAlignment = VerticalAlignment.Center; vt.Margin = new Thickness(4, 0, 6, 6); vol.Children.Add(vt);
        var vn = T(C.volume + "%", 12.5, true, 0.85); vn.VerticalAlignment = VerticalAlignment.Center; vn.Margin = new Thickness(0, 0, 10, 6); vn.FlowDirection = FlowDirection.LeftToRight; vol.Children.Add(vn);
        vol.Children.Add(Pill("", "\uE710", false, () => Vol(10)));
        root.Children.Add(vol);
        Card.Child = root;
    }
}

// ---------------------------------------------------------------- 10. news
class NewsWidget : V14Card
{
    public List<NewsItem> Items; public string Err = ""; bool busy; DateTime got;
    int loadGen; string loadedFeed, pendingFeed;
    public string Feed { get { return News.OkUrl(C.feed) ? C.feed : News.DefaultFeed(L.Code); } }
    public NewsWidget(WCfg c) : base("news", c)
    {
        if (Demo) { var n = DateTime.Now; Items = new List<NewsItem> { new NewsItem { Title = "Scientists find a new way to store solar energy for longer", When = n.AddMinutes(-12) }, new NewsItem { Title = "City opens its biggest public library to date", When = n.AddMinutes(-48) }, new NewsItem { Title = "Local team wins the national championship after 20 years", When = n.AddHours(-2) }, new NewsItem { Title = "New trains will connect the north and the south by 2028", When = n.AddHours(-4) } }; return; }
        Every(60, () => { if ((DateTime.UtcNow - got).TotalMinutes >= 15) Load(); }).Start(); Loaded += (s, e) => Load();
    }
    int Rows { get { return Math.Max(3, Math.Min(10, C.rows)); } }
    public void LoadNow() { try { Items = News.Parse(News.Get(Feed), Rows); Err = ""; loadedFeed = Feed; } catch (Exception ex) { Err = ex.Message; } Build(); }
    void Load()
    {
        string f = Feed; if (busy && pendingFeed == f) return;
        busy = true; pendingFeed = f; got = DateTime.UtcNow; int n = Rows; int gen = ++loadGen;
        WNet.Async(Dispatcher, () => News.Parse(News.Get(f), n), r => { if (gen != loadGen) return; busy = false; Items = r; Err = ""; loadedFeed = f; Build(); }, ex => { if (gen != loadGen) return; busy = false; Err = ex.Message; got = DateTime.UtcNow.AddMinutes(-10); Build(); });
    }
    public override void ApplyLanguage()
    {
        base.ApplyLanguage();
        if (Demo) return;
        string f = Feed;
        bool wrong = loadedFeed != null && loadedFeed != f;
        bool inflight = busy && pendingFeed != null && pendingFeed != f;
        if (wrong || inflight) Load();
    }
    public override void Refresh(WidgetsCfg all) { }
    protected override void Build()
    {
        var root = new StackPanel { Width = W + 40 };
        root.Children.Add(Head("\uE774", L.T("חדשות") + " · " + (Demo ? "Sample News" : News.NameOf(Feed))));
        if (Items == null && Err.Length == 0) root.Children.Add(T(L.T("טוען…"), 12.5, false, 0.6));
        else if (Items == null || Items.Count == 0) root.Children.Add(Wrap(Err.Length > 0 ? L.T("אי אפשר לטעון את החדשות כרגע.") : L.T("אין כותרות כרגע."), 12.5, false, 0.6));
        if (Items != null)
        {
            var now = DateTime.Now;
            foreach (var it in Items)
            {
                var ii = it;
                var sp = new StackPanel { Tag = "ia", Margin = new Thickness(0, 4, 0, 6), Background = Brushes.Transparent, Cursor = string.IsNullOrEmpty(it.Link) ? Cursors.Arrow : Cursors.Hand };
                var tt = T(it.Title, 13, true, 0.95); tt.TextWrapping = TextWrapping.Wrap; tt.TextTrimming = TextTrimming.CharacterEllipsis; tt.MaxHeight = 38; tt.MaxWidth = W + 40; tt.FlowDirection = IsRtl(it.Title) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight; tt.TextAlignment = TextAlignment.Left; sp.Children.Add(tt);
                if (it.When > DateTime.MinValue) { string ago; try { ago = Ago.Of(it.When, now); } catch { ago = ""; } if (ago.Length > 0) sp.Children.Add(T(ago, 11, false, 0.5)); }
                sp.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (!Demo) News.Open(ii.Link); };
                root.Children.Add(sp);
            }
        }
        Card.Child = root;
    }
    static bool IsRtl(string s) { foreach (var ch in s ?? "") { if (ch >= 0x0590 && ch <= 0x06FF) return true; if (char.IsLetter(ch)) return false; } return false; }
}

// ---------------------------------------------------------------- 11. cooking timers
class CookingWidget : V14Card
{
    public readonly List<CookRun> Runs = new List<CookRun>(); readonly DispatcherTimer tick;
    public static Action TestBeep;
    public CookingWidget(WCfg c) : base("cooking", c)
    {
        tick = Every(1, Tick);
        if (Demo) { var n = DateTime.Now; Runs.Add(new CookRun { Name = "פסטה", BuiltIn = true, End = n.AddSeconds(6 * 60 + 42), TotalSec = 600 }); Runs.Add(new CookRun { Name = "ביצה רכה", BuiltIn = true, End = n.AddSeconds(-5), TotalSec = 360, Done = true }); }
    }
    public void Start(CookPreset p)
    {
        if (Runs.Count >= 4) Runs.RemoveAt(0);
        Runs.Add(new CookRun { Name = p.Name ?? "", BuiltIn = p.BuiltIn, End = DateTime.Now.AddMinutes(p.Min), TotalSec = p.Min * 60 });
        if (!Demo) tick.Start(); Build();
    }
    public void Tick() { TickAt(DateTime.Now); }
    public void TickAt(DateTime now)
    {
        foreach (var r in Runs)
        {
            if (!r.Done && now >= r.End) { r.Done = true; r.Beeps = 0; }
            if (r.Done && r.Beeps < 6 && ((int)(now - r.End).TotalSeconds) % 10 == 0) { r.Beeps++; if (!C.mute) Beep(); }
        }
        if (Runs.Count == 0) tick.Stop();
        Build();
    }
    static void Beep() { var t = TestBeep; if (t != null) { t(); return; } try { System.Media.SystemSounds.Exclamation.Play(); } catch { } }
    public void Remove(CookRun r) { Runs.Remove(r); if (Runs.Count == 0) tick.Stop(); Build(); }
    static string RunName(CookRun r) { return r != null && r.BuiltIn ? L.T(r.Name) : (r == null ? "" : r.Name); }
    public void AddMinute(CookRun r) { if (r.Done) { r.Done = false; r.End = DateTime.Now.AddMinutes(1); r.TotalSec = 60; } else { r.End = r.End.AddMinutes(1); r.TotalSec += 60; } if (!Demo) tick.Start(); Build(); }
    protected override void Build()
    {
        var root = new StackPanel { Width = W };
        root.Children.Add(Head("\uEC32", L.T("טיימר לבישול")));
        var now = DateTime.Now;
        foreach (var r in Runs)
        {
            var rr = r; var left = r.End - now;
            var box = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 8, 6, 8), Margin = new Thickness(0, 0, 0, 8), Background = r.Done ? new SolidColorBrush(Color.FromArgb(0xD0, Down.R, Down.G, Down.B)) : Fg(0.08) };
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var sp = new StackPanel();
            var nm = T(RunName(r), 12.5, true, 0.85); if (r.Done) nm.Foreground = Brushes.White; sp.Children.Add(nm);
            var tm = T(r.Done ? L.T("מוכן!") : Cooking.Clock(left), 22, true, 1); if (r.Done) tm.Foreground = Brushes.White; tm.FlowDirection = FlowDirection.LeftToRight; tm.HorizontalAlignment = L.Flow == FlowDirection.RightToLeft ? HorizontalAlignment.Right : HorizontalAlignment.Left; sp.Children.Add(tm);
            if (!r.Done) sp.Children.Add(Bar(1 - left.TotalSeconds / Math.Max(1, r.TotalSec), AccentC, W - 110));
            g.Children.Add(sp);
            var bs = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(bs, 1);
            var p1 = Pill("+1", null, false, () => AddMinute(rr)); p1.ToolTip = L.T("עוד דקה"); p1.Margin = new Thickness(0, 0, 4, 0); bs.Children.Add(p1);
            var p2 = Pill("", "\uE711", false, () => Remove(rr)); p2.ToolTip = r.Done ? L.T("סגור") : L.T("בטל"); p2.Margin = new Thickness(0); bs.Children.Add(p2);
            g.Children.Add(bs); box.Child = g; root.Children.Add(box);
        }
        if (Runs.Count == 0) { var e0 = Wrap(L.T("בוחרים מה מבשלים, והטיימר מתחיל:"), 12, false, 0.6); e0.Margin = new Thickness(0, 0, 0, 6); root.Children.Add(e0); }
        var wp = new WrapPanel();
        foreach (var p in Cooking.Presets(C.items).Take(8)) { var pp = p; wp.Children.Add(Pill((p.BuiltIn ? L.T(p.Name) : p.Name) + " · " + p.Min + "'", null, false, () => Start(pp))); }
        root.Children.Add(wp);
        Card.Child = root;
    }
}

// ---------------------------------------------------------------- 12. Discord status
class DiscordWidget : V14Card
{
    public bool Open, Call; public DcServer Server; public string Err = ""; bool busy; DateTime got;
    public DiscordWidget(WCfg c) : base("discord", c)
    {
        if (Demo) { Open = true; Call = true; C.server = "123456789012345678"; Server = new DcServer { Name = "Sample Gaming Server", Online = 14, Members = new List<DcMember> { new DcMember { Name = "Alex", Status = "online", Game = "Space Raiders" }, new DcMember { Name = "Dana", Status = "idle" }, new DcMember { Name = "Noam", Status = "dnd", Game = "Night Racer" }, new DcMember { Name = "Maya", Status = "online" } } }; return; }
        Every(5, Poll).Start(); Loaded += (s, e) => Poll();
    }
    public void LoadNow() { Open = DiscordInfo.Running(); Call = Open && DiscordInfo.InCall(); string e2 = ""; Server = string.IsNullOrEmpty(C.server) ? null : DiscordInfo.Server(C.server, out e2); Err = e2; Build(); }
    void Poll()
    {
        if (busy) return; busy = true; string id = C.server ?? ""; bool fetch = id.Length > 0 && (DateTime.UtcNow - got).TotalSeconds >= 120; if (fetch) got = DateTime.UtcNow;
        WNet.Async(Dispatcher, () => { bool o = DiscordInfo.Running(); bool cl = o && DiscordInfo.InCall(); string e3 = ""; DcServer sv = fetch ? DiscordInfo.Server(id, out e3) : null; return Tuple.Create(o, cl, sv, e3, fetch); },
            r => { busy = false; bool ch = r.Item1 != Open || r.Item2 != Call || r.Item5; Open = r.Item1; Call = r.Item2; if (r.Item5) { Server = r.Item3; Err = r.Item4; } if (id.Length == 0) { Server = null; Err = ""; } if (ch) Build(); }, ex => { busy = false; });
    }
    Color StatusColor(string s) { return s == "online" ? Color.FromRgb(0x23, 0xA5, 0x5A) : s == "idle" ? Color.FromRgb(0xF0, 0xB2, 0x32) : s == "dnd" ? Color.FromRgb(0xF2, 0x3F, 0x43) : Color.FromRgb(0x80, 0x84, 0x8E); }
    protected override void Build()
    {
        var root = new StackPanel { Width = W };
        root.Children.Add(Head("\uE8F2", "Discord"));
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(new Ellipse { Width = 11, Height = 11, Fill = new SolidColorBrush(Open ? Color.FromRgb(0x58, 0x65, 0xF2) : Color.FromArgb(0x80, 128, 128, 128)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        row.Children.Add(T(Open ? L.T("Discord פתוח") : L.T("Discord סגור"), 14.5, true, 1)); root.Children.Add(row);
        if (Call) { var cr = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) }; cr.Children.Add(Icon("\uE720", 13, 0.8)); var ct = T(L.T("המיקרופון בשימוש: כנראה בשיחה קולית"), 12, false, 0.75); ct.Margin = new Thickness(6, 0, 0, 0); cr.Children.Add(ct); root.Children.Add(cr); }
        root.Children.Add(new Border { Height = 1, Background = Fg(0.12), Margin = new Thickness(0, 10, 0, 10) });
        if (string.IsNullOrEmpty(C.server)) root.Children.Add(Wrap(L.T("רוצה לראות מי מחובר בשרת? מוסיפים את מזהה השרת בהגדרות הווידג'ט."), 12, false, 0.6));
        else if (Server == null) root.Children.Add(Wrap(Err == "off" ? L.T("לשרת הזה אין ווידג'ט ציבורי. מנהל השרת מדליק אותו בהגדרות השרת > ווידג'ט.") : Err == "" ? L.T("טוען…") : L.T("אי אפשר לטעון את השרת כרגע."), 12, false, 0.6));
        else
        {
            var hg = new Grid(); hg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); hg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            hg.Children.Add(T(Server.Name, 13, true, 0.95));
            var on = T(string.Format(L.T("{0} מחוברים"), Server.Online), 12, true, 0.65); Grid.SetColumn(on, 1); on.Margin = new Thickness(8, 0, 0, 0); hg.Children.Add(on);
            root.Children.Add(hg);
            foreach (var m in Server.Members.Take(6))
            {
                var mr = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
                mr.Children.Add(new Ellipse { Width = 9, Height = 9, Fill = new SolidColorBrush(StatusColor(m.Status)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
                mr.Children.Add(T(m.Name, 12.5, true, 0.9));
                if (m.Game.Length > 0) { var gt = T(" · " + string.Format(L.T("משחק ב-{0}"), m.Game), 12, false, 0.6); gt.MaxWidth = W - 90; mr.Children.Add(gt); }
                root.Children.Add(mr);
            }
        }
        Card.Child = root;
    }
}
