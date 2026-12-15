using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

// v0.12.2: more desktop widgets — PC performance, sticky note, timer / Pomodoro, Hebrew + Gregorian calendar. All OFF by default.

static class PerfInfo
{
    [StructLayout(LayoutKind.Sequential)] struct FT { public uint lo, hi; public ulong V { get { return ((ulong)hi << 32) | lo; } } }
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out FT idle, out FT kernel, out FT user);
    [StructLayout(LayoutKind.Sequential)] class MEMSTAT { public uint len = 64, load; public ulong total, avail, tpf, apf, tv, av, ave; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] MEMSTAT m);
    static ulong pi, pk, pu; static bool have;
    // CPU use since the last call, 0-100 (the first call gives 0)
    public static double Cpu()
    {
        FT i, k, u; if (!GetSystemTimes(out i, out k, out u)) return 0;
        double r = 0;
        if (have) { double di = i.V - pi, dt = (k.V - pk) + (u.V - pu); r = dt <= 0 ? 0 : Math.Max(0, Math.Min(100, (dt - di) * 100.0 / dt)); }
        pi = i.V; pk = k.V; pu = u.V; have = true; return r;
    }
    public static void Mem(out double usedGb, out double totalGb, out double pct)
    {
        var m = new MEMSTAT(); usedGb = totalGb = pct = 0;
        if (!GlobalMemoryStatusEx(m)) return;
        totalGb = m.total / 1073741824.0; usedGb = (m.total - m.avail) / 1073741824.0; pct = m.load;
    }
    public static List<DriveInfo> Disks() { try { return DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady).ToList(); } catch { return new List<DriveInfo>(); } }
    public static string Gb(double v) { return v.ToString(v >= 100 ? "0" : "0.0", CultureInfo.InvariantCulture) + " GB"; }
}

class PerfWidget : DeskCard
{
    readonly DispatcherTimer t; Action upd;
    public PerfWidget(WCfg c) : base("perf", c)
    {
        t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
        t.Tick += (s, e) => { if (upd != null) upd(); };
        t.Start(); PerfInfo.Cpu();
    }
    public override void Stop() { t.Stop(); }
    FrameworkElement Bar(string label, out TextBlock val, out Border fill)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 10), Width = 210 };
        var g = new Grid(); var l = T(label, 13, true, 0.85); g.Children.Add(l);
        val = T("", 13, false, 0.7); val.HorizontalAlignment = HorizontalAlignment.Right; val.FlowDirection = FlowDirection.LeftToRight; g.Children.Add(val);
        sp.Children.Add(g);
        var track = new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = Fg(0.15), Margin = new Thickness(0, 5, 0, 0) };
        fill = new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(AccentC), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
        var gg = new Grid(); gg.Children.Add(track); gg.Children.Add(fill); gg.Margin = new Thickness(0, 5, 0, 0); track.Margin = new Thickness(0);
        sp.Children.Add(gg); return sp;
    }
    protected override void Build()
    {
        bool h = C.orient == "h";
        var panel = new WrapPanel { Orientation = h ? Orientation.Horizontal : Orientation.Vertical };
        TextBlock cv, mv; Border cf, mf;
        var cpu = Bar(L.T("מעבד"), out cv, out cf); var mem = Bar(L.T("זיכרון"), out mv, out mf);
        if (h) { cpu.Margin = new Thickness(0, 0, 14, 10); mem.Margin = new Thickness(0, 0, 14, 10); }
        panel.Children.Add(cpu); panel.Children.Add(mem);
        var disks = PerfInfo.Disks().Take(3).ToList(); var dv = new List<TextBlock>(); var df = new List<Border>();
        foreach (var d in disks) { TextBlock v; Border f; var b = Bar(L.T("דיסק") + " " + d.Name.TrimEnd('\\'), out v, out f); if (h) b.Margin = new Thickness(0, 0, 14, 10); panel.Children.Add(b); dv.Add(v); df.Add(f); }
        Card.Child = panel;
        upd = () =>
        {
            double c = PerfInfo.Cpu(); cv.Text = Math.Round(c) + "%"; cf.Width = 210 * c / 100;
            double u, tot, p; PerfInfo.Mem(out u, out tot, out p); mv.Text = PerfInfo.Gb(u) + " / " + PerfInfo.Gb(tot); mf.Width = 210 * p / 100;
            for (int i = 0; i < disks.Count; i++)
            {
                try { double total = disks[i].TotalSize, free = disks[i].AvailableFreeSpace; dv[i].Text = string.Format(L.T("{0} פנויים"), PerfInfo.Gb(free / 1073741824.0)); df[i].Width = 210 * (total - free) / Math.Max(1, total); } catch { }
            }
        };
        upd();
    }
}

class NoteWidget : DeskCard
{
    public NoteWidget(WCfg c) : base("note", c) { }
    protected override void OnBodyClick() { }
    protected override void Build()
    {
        string txt = string.IsNullOrWhiteSpace(C.text) ? L.T("פתק ריק. לחיצה כפולה כדי לכתוב בו.") : C.text;
        var tb = T(txt, 15, false, string.IsNullOrWhiteSpace(C.text) ? 0.55 : 0.95);
        tb.TextWrapping = TextWrapping.Wrap; tb.TextTrimming = TextTrimming.None; tb.MaxWidth = C.orient == "h" ? 380 : 240; tb.MinWidth = 160;
        var sp = new StackPanel();
        var hd = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        hd.Children.Add(Icon("\uE70B", 14, 0.7)); var ht = T(L.T("פתק"), 12.5, true, 0.7); ht.Margin = new Thickness(6, 0, 0, 0); hd.Children.Add(ht);
        sp.Children.Add(hd); sp.Children.Add(tb);
        Card.Child = sp;
        MouseDoubleClick -= Edit; MouseDoubleClick += Edit;
    }
    void Edit(object s, System.Windows.Input.MouseButtonEventArgs e) { WidgetHost.OpenSettings(Kind); }
}

// pure timer logic (tested): running / paused, remaining time, Pomodoro phases
class TimerState
{
    public int WorkMin = 25, BreakMin = 5; public bool Pomodoro;
    public bool Running, OnBreak; public TimeSpan Left; DateTime endsAt;
    public TimerState(int minutes, bool pomodoro, int breakMin) { WorkMin = Math.Max(1, minutes); Pomodoro = pomodoro; BreakMin = Math.Max(1, breakMin); Reset(); }
    public TimeSpan Length { get { return TimeSpan.FromMinutes(OnBreak ? BreakMin : WorkMin); } }
    public void Reset() { Running = false; OnBreak = false; Left = TimeSpan.FromMinutes(WorkMin); }
    public void Start(DateTime now) { if (Running) return; endsAt = now + Left; Running = true; }
    public void Pause(DateTime now) { if (!Running) return; Left = Max0(endsAt - now); Running = false; }
    public void Add(TimeSpan d, DateTime now) { if (Running) endsAt += d; else Left += d; }
    static TimeSpan Max0(TimeSpan t) { return t < TimeSpan.Zero ? TimeSpan.Zero : t; }
    // advance to now; true when a phase just ended
    public bool Tick(DateTime now)
    {
        if (!Running) return false;
        Left = Max0(endsAt - now);
        if (Left > TimeSpan.Zero) return false;
        if (Pomodoro) { OnBreak = !OnBreak; Left = Length; endsAt = now + Left; }
        else Running = false;
        return true;
    }
    public static string Fmt(TimeSpan t) { int s = (int)Math.Ceiling(t.TotalSeconds); return (s >= 3600 ? (s / 3600) + ":" + ((s / 60) % 60).ToString("00") : (s / 60).ToString()) + ":" + (s % 60).ToString("00"); }
}

class TimerWidget : DeskCard
{
    readonly DispatcherTimer t; TimerState st; string cfgKey = "";
    TextBlock big, phase; Border ringHost; System.Windows.Shapes.Path arc; Border playBtn;
    public TimerWidget(WCfg c) : base("timer", c)
    {
        t = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(250) };
        t.Tick += (s, e) => Update();
    }
    public override void Stop() { t.Stop(); }
    protected override void Build()
    {
        string key = C.minutes + "|" + C.pomodoro + "|" + C.breakMin;
        if (st == null || key != cfgKey) { st = new TimerState(C.minutes, C.pomodoro, C.breakMin); cfgKey = key; }
        const double S = 150;
        var cv = new Canvas { Width = S, Height = S, FlowDirection = FlowDirection.LeftToRight };
        cv.Children.Add(new Ellipse { Width = S, Height = S, Stroke = Fg(0.15), StrokeThickness = 7 });
        arc = new System.Windows.Shapes.Path { Stroke = new SolidColorBrush(AccentC), StrokeThickness = 7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        cv.Children.Add(arc);
        big = T("", 34, false, 1); big.FlowDirection = FlowDirection.LeftToRight; big.FontWeight = FontWeights.Light;
        phase = T("", 12.5, true, 0.65);
        var mid = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        big.HorizontalAlignment = HorizontalAlignment.Center; phase.HorizontalAlignment = HorizontalAlignment.Center;
        mid.Children.Add(big); mid.Children.Add(phase);
        var ring = new Grid { Width = S, Height = S }; ring.Children.Add(cv); ring.Children.Add(mid);
        var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
        playBtn = IconBtn("\uE768", 18, () => { if (st.Running) st.Pause(DateTime.Now); else st.Start(DateTime.Now); Update(); });
        btns.Children.Add(IconBtn("\uE72C", 16, () => { st.Reset(); Update(); }));
        btns.Children.Add(playBtn);
        btns.Children.Add(IconBtn("\uE710", 16, () => { st.Add(TimeSpan.FromMinutes(1), DateTime.Now); Update(); }));
        var sp = new StackPanel { Orientation = C.orient == "h" ? Orientation.Horizontal : Orientation.Vertical };
        if (C.orient == "h") { btns.Orientation = Orientation.Vertical; btns.Margin = new Thickness(10, 0, 0, 0); btns.VerticalAlignment = VerticalAlignment.Center; }
        sp.Children.Add(ring); sp.Children.Add(btns);
        Card.Child = sp; Update();
    }
    void Update()
    {
        if (st == null || big == null) return;
        if (st.Tick(DateTime.Now)) { try { SystemSounds.Asterisk.Play(); } catch { } Card.BeginAnimation(OpacityProperty, Motion.P(new System.Windows.Media.Animation.DoubleAnimation(0.4, 1, TimeSpan.FromMilliseconds(600)) { AutoReverse = false })); }
        if (st.Running) { if (!t.IsEnabled) t.Start(); } else t.Stop();
        big.Text = TimerState.Fmt(st.Left);
        phase.Text = st.Pomodoro ? (st.OnBreak ? L.T("הפסקה") : L.T("עבודה")) : (st.Running ? L.T("טיימר") : (st.Left == st.Length ? L.T("מוכן") : L.T("מושהה")));
        ((TextBlock)playBtn.Child).Text = st.Running ? "\uE769" : "\uE768";
        double frac = st.Length.TotalSeconds <= 0 ? 0 : Math.Max(0, Math.Min(1, st.Left.TotalSeconds / st.Length.TotalSeconds));
        const double S = 150, r = S / 2 - 3.5;
        if (frac >= 0.9999) { arc.Data = new EllipseGeometry(new Point(S / 2, S / 2), r, r); return; }
        double a = frac * 2 * Math.PI; var p0 = new Point(S / 2, S / 2 - r); var p1 = new Point(S / 2 + r * Math.Sin(a), S / 2 - r * Math.Cos(a));
        var pf = new PathFigure { StartPoint = p0, IsClosed = false }; pf.Segments.Add(new ArcSegment(p1, new Size(r, r), 0, frac > 0.5, SweepDirection.Clockwise, true));
        var pg = new PathGeometry(); pg.Figures.Add(pf); arc.Data = pg;
    }
}

static class CalInfo
{
    // 42 cells (6 weeks) starting on the week's first day
    public static List<DateTime> MonthCells(int year, int month, DayOfWeek first)
    {
        var d1 = new DateTime(year, month, 1); int back = ((int)d1.DayOfWeek - (int)first + 7) % 7;
        var s = d1.AddDays(-back); return Enumerable.Range(0, 42).Select(i => s.AddDays(i)).ToList();
    }
    static CultureInfo heb;
    public static string Hebrew(DateTime d)
    {
        if (heb == null) { heb = (CultureInfo)CultureInfo.GetCultureInfo("he-IL").Clone(); heb.DateTimeFormat.Calendar = new HebrewCalendar(); }
        return d.ToString("d MMMM yyyy", heb);
    }
    public static string HebrewDay(DateTime d)
    {
        if (heb == null) Hebrew(d);
        return d.ToString("%d", heb);
    }
}

class CalendarWidget : DeskCard
{
    readonly DispatcherTimer t; DateTime shown = DateTime.Today; DateTime builtFor;
    public CalendarWidget(WCfg c) : base("calendar", c)
    {
        t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(1) };
        t.Tick += (s, e) => { if (DateTime.Today != builtFor) { shown = DateTime.Today; Build(); } };
        t.Start();
    }
    public override void Stop() { t.Stop(); }
    protected override void Build()
    {
        builtFor = DateTime.Today; var ci = WCulture.Get(); var today = DateTime.Today;
        DayOfWeek first = L.Code == "he" || L.Code == "ar" ? DayOfWeek.Sunday : ci.DateTimeFormat.FirstDayOfWeek;
        var sp = new StackPanel();
        var hd = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        hd.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); hd.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); hd.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = T(shown.ToString("MMMM yyyy", ci), 16, true, 1); title.VerticalAlignment = VerticalAlignment.Center; hd.Children.Add(title);
        var prev = IconBtn(L.Flow == FlowDirection.RightToLeft ? "\uE76C" : "\uE76B", 12, () => { shown = shown.AddMonths(-1); Build(); }); Grid.SetColumn(prev, 1); hd.Children.Add(prev);
        var next = IconBtn(L.Flow == FlowDirection.RightToLeft ? "\uE76B" : "\uE76C", 12, () => { shown = shown.AddMonths(1); Build(); }); Grid.SetColumn(next, 2); hd.Children.Add(next);
        sp.Children.Add(hd);
        if (C.hebrew) { var hb = T(CalInfo.Hebrew(today), 13, false, 0.75); hb.FlowDirection = FlowDirection.RightToLeft; hb.HorizontalAlignment = L.Flow == FlowDirection.RightToLeft ? HorizontalAlignment.Left : HorizontalAlignment.Right; hb.Margin = new Thickness(0, 0, 0, 8); sp.Children.Add(hb); }
        var grid = new UniformGrid { Columns = 7 };
        for (int i = 0; i < 7; i++) { var dn = T(ci.DateTimeFormat.GetShortestDayName((DayOfWeek)(((int)first + i) % 7)), 11.5, true, 0.5); dn.HorizontalAlignment = HorizontalAlignment.Center; grid.Children.Add(dn); }
        foreach (var d in CalInfo.MonthCells(shown.Year, shown.Month, first))
        {
            bool isToday = d == today, other = d.Month != shown.Month;
            var cell = new Border { Width = 34, Height = C.hebrew ? 38 : 30, CornerRadius = new CornerRadius(10), Margin = new Thickness(1), Background = isToday ? new SolidColorBrush(AccentC) : Brushes.Transparent };
            var cs = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var n = T(d.Day.ToString(), 13, isToday, other ? 0.3 : 0.95); n.HorizontalAlignment = HorizontalAlignment.Center; if (isToday) n.Foreground = Brushes.White; cs.Children.Add(n);
            if (C.hebrew) { var hn = T(CalInfo.HebrewDay(d), 9, false, other ? 0.2 : 0.5); hn.HorizontalAlignment = HorizontalAlignment.Center; if (isToday) hn.Foreground = Brushes.White; cs.Children.Add(hn); }
            cell.Child = cs; grid.Children.Add(cell);
        }
        sp.Children.Add(grid);
        Card.Child = sp;
    }
}
