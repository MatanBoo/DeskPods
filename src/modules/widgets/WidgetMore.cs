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
    public static string Gb(double v) { return v.ToString(v >= 100 ? "0" : "0.0", WCulture.Get()) + " " + L.T("GB"); }   // v0.13.4 local number format + unit (ГБ, Go, ...)
}

class PerfWidget : DeskCard
{
    // metrics: cpu, gpu, ram, disk, temp (comma list in WCfg.metrics)
    public static readonly string[] All = { "cpu", "gpu", "ram", "disk", "temp" };
    public static HashSet<string> On(WCfg c) { return new HashSet<string>((c.metrics ?? "").Split(',').Select(x => x.Trim()).Where(x => All.Contains(x))); }
    readonly DispatcherTimer t; Action upd; bool gpuWanted;
    public PerfWidget(WCfg c) : base("perf", c)
    {
        t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
        t.Tick += (s, e) => { if (upd != null) upd(); };
        t.Start(); PerfInfo.Cpu();
    }
    public override void Stop() { t.Stop(); if (gpuWanted) { GpuInfo.Want(false); gpuWanted = false; } }
    FrameworkElement Bar(string label, out TextBlock val, out Border fill, out TextBlock temp)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 10), Width = 210 };
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var l = T(label, 13, true, 0.85); g.Children.Add(l);
        temp = T("", 11, true, 0.55); temp.Margin = new Thickness(6, 1, 0, 0); temp.VerticalAlignment = VerticalAlignment.Center; temp.FlowDirection = FlowDirection.LeftToRight; Grid.SetColumn(temp, 1); g.Children.Add(temp);
        val = T("", 13, false, 0.7); val.FlowDirection = FlowDirection.LeftToRight; Grid.SetColumn(val, 2); g.Children.Add(val);
        sp.Children.Add(g);
        var track = new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = Fg(0.15) };
        fill = new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(AccentC), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
        var gg = new Grid { Margin = new Thickness(0, 5, 0, 0) }; gg.Children.Add(track); gg.Children.Add(fill);
        sp.Children.Add(gg); return sp;
    }
    void DemoBars(Action<FrameworkElement> add, HashSet<string> on)
    {
        TextBlock v, tp; Border f;
        Action<string, string, double, string> bar = (l, val, pct, t) => { var b = Bar(l, out v, out f, out tp); v.Text = val; f.Width = 210 * pct / 100; tp.Text = t; add(b); };
        bar(L.T("מעבד"), "23%", 23, on.Contains("temp") ? "" : "");
        bar(L.T("כרטיס מסך"), "41% · " + PerfInfo.Gb(3.2) + " / " + PerfInfo.Gb(8.0), 41, "58°C");
        bar(L.T("זיכרון"), PerfInfo.Gb(9.6) + " / " + PerfInfo.Gb(32.0), 30, "");
        bar(L.T("דיסק") + " C:", string.Format(L.T("{0} פנויים"), PerfInfo.Gb(312)), 66, "");
        bar(L.T("דיסק") + " D:", string.Format(L.T("{0} פנויים"), 1.2.ToString("0.0", WCulture.Get()) + " " + L.T("TB")), 40, "");
    }
    public static string Deg(double c) { return double.IsNaN(c) ? "" : Math.Round(c) + "\u00B0C"; }
    protected override void Build()
    {
        bool h = C.orient == "h"; var on = On(C);
        bool wantGpu = on.Contains("gpu");
        if (wantGpu != gpuWanted) { GpuInfo.Want(wantGpu); gpuWanted = wantGpu; }
        var panel = new WrapPanel { Orientation = h ? Orientation.Horizontal : Orientation.Vertical };
        var steps = new List<Action>();
        Action<FrameworkElement> add = b => { if (h) b.Margin = new Thickness(0, 0, 14, 10); panel.Children.Add(b); };
        TextBlock v, tp; Border f;
        if (Demo) { DemoBars(add, on); Card.Child = panel; upd = null; return; }   // --officialshots: made-up numbers, never this PC's
        if (on.Contains("cpu")) { var b = Bar(L.T("מעבד"), out v, out f, out tp); add(b); var vv = v; var ff = f; steps.Add(() => { double c = PerfInfo.Cpu(); vv.Text = Math.Round(c) + "%"; ff.Width = 210 * c / 100; }); }
        if (wantGpu)
        {
            var b = Bar(L.T("כרטיס מסך"), out v, out f, out tp); add(b); var vv = v; var ff = f; var tt = tp; bool showT = on.Contains("temp");
            steps.Add(() =>
            {
                if (!GpuInfo.Has) { vv.Text = "…"; return; }
                string m = double.IsNaN(GpuInfo.MemUsedMb) ? "" : " · " + PerfInfo.Gb(GpuInfo.MemUsedMb / 1024) + (double.IsNaN(GpuInfo.MemTotalMb) ? "" : " / " + PerfInfo.Gb(GpuInfo.MemTotalMb / 1024));
                vv.Text = Math.Round(GpuInfo.Usage) + "%" + m; ff.Width = 210 * Math.Max(0, Math.Min(100, GpuInfo.Usage)) / 100;
                tt.Text = showT ? Deg(GpuInfo.Temp) : "";
            });
        }
        if (on.Contains("ram")) { var b = Bar(L.T("זיכרון"), out v, out f, out tp); add(b); var vv = v; var ff = f; steps.Add(() => { double u, tot, p; PerfInfo.Mem(out u, out tot, out p); vv.Text = PerfInfo.Gb(u) + " / " + PerfInfo.Gb(tot); ff.Width = 210 * p / 100; }); }
        if (on.Contains("disk"))
            foreach (var d in PerfInfo.Disks().Take(3))
            {
                var b = Bar(L.T("דיסק") + " " + d.Name.TrimEnd('\\'), out v, out f, out tp); add(b); var dd = d; var vv = v; var ff = f;
                steps.Add(() => { try { double total = dd.TotalSize, free = dd.AvailableFreeSpace; vv.Text = string.Format(L.T("{0} פנויים"), PerfInfo.Gb(free / 1073741824.0)); ff.Width = 210 * (total - free) / Math.Max(1, total); } catch { } });
            }
        if (panel.Children.Count == 0) panel.Children.Add(T(L.T("לא נבחרו מדדים. בחר מה להציג בהגדרות הווידג'ט."), 13, false, 0.6));
        Card.Child = panel;
        upd = () => { foreach (var s in steps) { try { s(); } catch { } } };
        upd();
    }
}


// GPU usage / memory / temperature without admin rights: nvidia-smi when an NVIDIA driver is installed (one short query every few
// seconds, on a pool thread), otherwise the Windows "GPU Engine" / "GPU Adapter Memory" performance counters (no temperature then).
static class GpuInfo
{
    public static volatile bool Has; public static double Usage = double.NaN, MemUsedMb = double.NaN, MemTotalMb = double.NaN, Temp = double.NaN; public static string Name = "", Source = "";
    static System.Threading.Timer timer; static int users, busy; static string smi;
    static List<System.Diagnostics.PerformanceCounter> eng; static List<System.Diagnostics.PerformanceCounter> mem; static DateTime engAt = DateTime.MinValue;
    public static void Want(bool on)
    {
        lock (typeof(GpuInfo))
        {
            users = Math.Max(0, users + (on ? 1 : -1));
            if (users > 0 && timer == null) timer = new System.Threading.Timer(_ => Poll(), null, 0, 3000);
            if (users == 0 && timer != null) { timer.Dispose(); timer = null; }
        }
    }
    public static string SmiPath()
    {
        if (smi != null) return smi;
        foreach (var p in new[] { System.IO.Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe"), System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "NVIDIA Corporation\\NVSMI\\nvidia-smi.exe") })
            if (File.Exists(p)) return smi = p;
        return smi = "";
    }
    // "NVIDIA GeForce RTX 5060, 2, 1336, 8151, 52.22"
    public static bool ParseSmi(string line, out string name, out double use, out double used, out double total, out double temp)
    {
        name = ""; use = used = total = temp = double.NaN;
        var p = (line ?? "").Split(','); if (p.Length < 5) return false;
        Func<string, double> num = s => { double v; return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : double.NaN; };
        name = p[0].Trim(); use = num(p[1]); used = num(p[2]); total = num(p[3]); temp = num(p[4]);
        return !double.IsNaN(use);
    }
    static void DropCounters()
    {
        var e = eng; var m = mem; eng = null; mem = null;
        if (e != null) foreach (var c in e) { try { c.Dispose(); } catch { } }
        if (m != null) foreach (var c in m) { try { c.Dispose(); } catch { } }
    }
    public static void Poll()
    {
        if (System.Threading.Interlocked.Exchange(ref busy, 1) == 1) return;
        try
        {
            if (SmiPath() != "")
            {
                var psi = new System.Diagnostics.ProcessStartInfo(SmiPath(), "--query-gpu=name,utilization.gpu,memory.used,memory.total,temperature.gpu --format=csv,noheader,nounits")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using (var pr = System.Diagnostics.Process.Start(psi))
                {
                    pr.PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal;
                    try { pr.BeginErrorReadLine(); } catch { }   // unread stderr fills the pipe and stalls ReadLine
                    string o = null; var done = new System.Threading.ManualResetEvent(false);
                    System.Threading.ThreadPool.QueueUserWorkItem(_ => { try { o = pr.StandardOutput.ReadLine(); } catch { } finally { try { done.Set(); } catch { } } });
                    bool got = done.WaitOne(4000);
                    if (!got || !pr.WaitForExit(3000)) { try { if (!pr.HasExited) pr.Kill(); } catch { } if (!got) done.WaitOne(1000); }
                    done.Dispose();
                    string n; double u, mu, mt, t;
                    if (got && ParseSmi(o, out n, out u, out mu, out mt, out t)) { Name = n; Usage = u; MemUsedMb = mu; MemTotalMb = mt; Temp = t; Has = true; Source = "nvidia-smi"; return; }
                }
            }
            // any GPU: Windows performance counters (usage of the 3D engines, dedicated memory in use)
            if (eng == null || (DateTime.UtcNow - engAt).TotalSeconds > 30)
            {
                DropCounters();
                var cat = new System.Diagnostics.PerformanceCounterCategory("GPU Engine");
                eng = cat.GetInstanceNames().Where(i => i.EndsWith("engtype_3D")).Select(i => new System.Diagnostics.PerformanceCounter("GPU Engine", "Utilization Percentage", i, true)).ToList();
                var mc = new System.Diagnostics.PerformanceCounterCategory("GPU Adapter Memory");
                mem = mc.GetInstanceNames().Select(i => new System.Diagnostics.PerformanceCounter("GPU Adapter Memory", "Dedicated Usage", i, true)).ToList();
                engAt = DateTime.UtcNow; foreach (var c in eng) { try { c.NextValue(); } catch { } }
                return;
            }
            double sum = 0; foreach (var c in eng) { try { sum += c.NextValue(); } catch { } }
            double mx = 0; foreach (var c in mem) { try { mx = Math.Max(mx, c.NextValue()); } catch { } }
            Usage = Math.Min(100, sum); MemUsedMb = mx / 1048576.0; MemTotalMb = double.NaN; Temp = double.NaN; Has = true; Source = "counters";
        }
        catch { }
        finally { System.Threading.Interlocked.Exchange(ref busy, 0); }
    }
}

class NoteWidget : DeskCard
{
    // v0.13.1 notes: double-click writes / edits right inside the note; as many notes as you like ("note" + "note:<id>")
    public const int MaxNotes = 30;
    // v0.13.1 note colors ("" = the widget's own style)
    public static readonly string[] Colors = { "", "yellow", "orange", "pink", "purple", "blue", "green", "gray" };
    public static readonly string[] ColorNames = { "רגיל", "צהוב", "כתום", "ורוד", "סגול", "כחול", "ירוק", "אפור" };
    public static Color ColorOf(string c)
    {
        switch (c)
        {
            case "yellow": return Color.FromRgb(0xB8, 0x86, 0x0B); case "orange": return Color.FromRgb(0xD3, 0x54, 0x00); case "pink": return Color.FromRgb(0xC2, 0x18, 0x5B);
            case "purple": return Color.FromRgb(0x6A, 0x1B, 0x9A); case "blue": return Color.FromRgb(0x15, 0x65, 0xC0); case "green": return Color.FromRgb(0x2E, 0x7D, 0x32); case "gray": return Color.FromRgb(0x45, 0x4A, 0x52);
        }
        return Color.FromRgb(0x30, 0x30, 0x38);
    }
    void Tint()
    {
        if (string.IsNullOrEmpty(C.color)) { Look(Card, C, AccentC); return; }
        var k = ColorOf(C.color); byte a = (byte)Math.Round(255 * Math.Max(60, C.opacity) / 100.0);
        Card.Background = new LinearGradientBrush(Color.FromArgb(a, k.R, k.G, k.B), Color.FromArgb(a, (byte)(k.R * 0.8), (byte)(k.G * 0.8), (byte)(k.B * 0.8)), 90);
        Card.BorderBrush = new SolidColorBrush(Color.FromArgb(0x40, 255, 255, 255));
    }
    void SetColor(string c)
    {
        if (Array.IndexOf(Colors, c) < 0) return; C.color = c; string k = Kind;
        WidgetHost.SaveQuiet(x => { var w = x.Get(k); if (w != null) w.color = c; });
        Tint(); if (!editing) Build(); else if (box != null) box.Foreground = Fg(0.95);
    }
    FrameworkElement Swatches()
    {
        var wp = new WrapPanel { Margin = new Thickness(0, 8, 0, 0), Tag = "note-colors" };
        for (int i = 0; i < Colors.Length; i++)
        {
            string c = Colors[i]; bool sel = (C.color ?? "") == c;
            var dot = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 6, 0), Cursor = System.Windows.Input.Cursors.Hand, Tag = "ia",
                Background = c == "" ? (Brush)new LinearGradientBrush(System.Windows.Media.Colors.White, Color.FromRgb(0x30, 0x30, 0x38), 45) : new SolidColorBrush(ColorOf(c)),
                BorderBrush = new SolidColorBrush(sel ? System.Windows.Media.Colors.White : Color.FromArgb(0x55, 255, 255, 255)), BorderThickness = new Thickness(sel ? 2.5 : 1), ToolTip = L.T(ColorNames[i]) };
            dot.MouseLeftButtonUp += (s, e) => { e.Handled = true; SetColor(c); if (editing && sw != null) { var p = sw.Parent as Panel; if (p != null) { int ix = p.Children.IndexOf(sw); p.Children.RemoveAt(ix); sw = Swatches(); p.Children.Insert(ix, sw); } } };
            wp.Children.Add(dot);
        }
        return wp;
    }
    FrameworkElement sw;
    bool editing, langRefresh; TextBox box; System.Windows.Threading.DispatcherTimer deb;
    public NoteWidget(WCfg c) : this("note", c) { }
    public NoteWidget(string kind, WCfg c) : base(kind, c) { MouseDoubleClick += (s, e) => { if (!editing) { e.Handled = true; BeginEdit(); } }; }
    public bool Editing { get { return editing; } }
    protected override void OnBodyClick() { }
    public override void Stop() { if (editing) EndEdit(true); }
    protected override void AddMenu(List<MItem> items)
    {
        items.Add(new MItem(L.T("ערוך פתק"), "\uE70F", BeginEdit));
        items.Add(new MItem(L.T("פתק חדש"), "\uE710", () => NewNear(this)));
        items.Add(new MItem(L.T("צבע הפתק"), "\uE790", BeginEdit));
        items.Add(new MItem(L.T("מחק פתק"), "\uE74D", () => DeleteAsk(Kind, C.text)));
    }
    public override void ApplyLanguage()
    {
        FlowDirection = L.Flow;
        langRefresh = true;
        try { Build(); }
        catch (Exception ex) { Crash.Log("widget-lang " + Kind, ex); }
        finally { langRefresh = false; }
    }
    protected override void Build()
    {
        if (editing) { if (langRefresh) RefreshEditing(); return; }   // a save while typing must not throw away the text box
        string txt = string.IsNullOrWhiteSpace(C.text) ? L.T("פתק ריק. לחיצה כפולה כדי לכתוב בו.") : C.text;
        var tb = T(txt, 15, false, string.IsNullOrWhiteSpace(C.text) ? 0.55 : 0.95);
        tb.TextWrapping = TextWrapping.Wrap; tb.TextTrimming = TextTrimming.None; tb.MaxWidth = C.orient == "h" ? 380 : 240; tb.MinWidth = 160; tb.Tag = "note-view";
        var sp = new StackPanel();
        sp.Children.Add(Head());
        sp.Children.Add(tb);
        Card.Child = sp; Tint();
    }
    FrameworkElement Head()
    {
        var g = new Grid { Margin = new Thickness(0, -4, -6, 6) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var hd = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        hd.Children.Add(Icon("", 14, 0.7)); var ht = T(L.T("פתק"), 12.5, true, 0.7); ht.Margin = new Thickness(6, 0, 0, 0); hd.Children.Add(ht);
        g.Children.Add(hd);
        var plus = IconBtn("", 10, () => NewNear(this)); plus.ToolTip = L.T("פתק חדש"); plus.Tag = "ia"; plus.Name = "notePlus"; Grid.SetColumn(plus, 1); g.Children.Add(plus);
        return g;
    }
    // language changed while the note is open for typing: new header, hint and direction, same box and text
    void RefreshEditing()
    {
        if (box == null) return;
        int caret = box.CaretIndex, selStart = box.SelectionStart, selLen = box.SelectionLength;
        bool focused = box.IsKeyboardFocused;
        string keep = box.Text ?? "";
        var parent = box.Parent as Panel; if (parent != null) parent.Children.Remove(box);
        box.FlowDirection = L.Flow; box.Foreground = Fg(0.95); box.CaretBrush = Fg(0.95); box.Background = Fg(0.08);
        if (box.Text != keep) box.Text = keep;
        var hint = T(L.T("Esc או לחיצה מחוץ לפתק כדי לסיים. נשמר לבד."), 11, false, 0.5); hint.Margin = new Thickness(0, 6, 0, 0); hint.TextWrapping = TextWrapping.Wrap; hint.MaxWidth = 260;
        sw = Swatches();
        var sp = new StackPanel(); sp.Children.Add(Head()); sp.Children.Add(box); sp.Children.Add(sw); sp.Children.Add(hint); Card.Child = sp; Tint();
        int n = box.Text == null ? 0 : box.Text.Length;
        box.SelectionStart = Math.Min(selStart, n); box.SelectionLength = Math.Min(selLen, Math.Max(0, n - box.SelectionStart)); box.CaretIndex = Math.Min(caret, n);
        if (focused) { try { box.Focus(); } catch { } }
    }
    // inline editing: the window may take the keyboard only while editing (otherwise it never steals focus)
    public void BeginEdit()
    {
        if (editing) return; editing = true;
        box = new TextBox { Text = C.text ?? "", AcceptsReturn = true, AcceptsTab = false, TextWrapping = TextWrapping.Wrap, MaxLength = 4000, FontSize = 15, MinWidth = 200, MinHeight = 70,
            MaxWidth = C.orient == "h" ? 380 : 260, MaxHeight = 420, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Background = Fg(0.08), Foreground = Fg(0.95), CaretBrush = Fg(0.95),
            BorderThickness = new Thickness(0), Padding = new Thickness(6), FlowDirection = L.Flow, Tag = "ia" };
        var hint = T(L.T("Esc או לחיצה מחוץ לפתק כדי לסיים. נשמר לבד."), 11, false, 0.5); hint.Margin = new Thickness(0, 6, 0, 0); hint.TextWrapping = TextWrapping.Wrap; hint.MaxWidth = 260;
        sw = Swatches();
        var sp = new StackPanel(); sp.Children.Add(Head()); sp.Children.Add(box); sp.Children.Add(sw); sp.Children.Add(hint); Card.Child = sp; Tint();
        deb = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        deb.Tick += (s, e) => { deb.Stop(); SaveText(box.Text); };
        box.TextChanged += (s, e) => { deb.Stop(); deb.Start(); };
        box.PreviewKeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape || (e.Key == System.Windows.Input.Key.Enter && (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) != 0)) { e.Handled = true; EndEdit(true); } };
        box.LostKeyboardFocus += (s, e) => { if (editing && !langRefresh && !IsActive) EndEdit(true); };
        Deactivated += OnDeact;
        if (!NoPlace)
        {
            try { var h = new System.Windows.Interop.WindowInteropHelper(this).Handle; int ex = Native.GetWindowLong(h, -20); Native.SetWindowLong(h, -20, ex & ~0x08000000); } catch { }
            try { Activate(); } catch { }
        }
        box.Focus(); System.Windows.Input.Keyboard.Focus(box); box.CaretIndex = box.Text.Length;
    }
    void OnDeact(object s, EventArgs e) { if (editing) EndEdit(true); }
    public void EndEdit(bool save)
    {
        if (!editing) return;
        Deactivated -= OnDeact; if (deb != null) deb.Stop();
        string v = box != null ? box.Text : C.text;
        editing = false; box = null;
        if (!NoPlace) { try { var h = new System.Windows.Interop.WindowInteropHelper(this).Handle; int ex = Native.GetWindowLong(h, -20); Native.SetWindowLong(h, -20, ex | 0x08000000); } catch { } }
        if (save) { C.text = v; SaveText(v); }
        Build();
        if (!NoPlace) { try { WidgetHost.PlaceZ(); } catch { } }
    }
    public static string Clean(string v) { v = v ?? ""; return v.Length > 4000 ? v.Substring(0, 4000) : v; }
    void SaveText(string v) { v = Clean(v); string k = Kind; WidgetHost.SaveQuiet(c => { var w = c.Get(k); if (w != null) w.text = v; }); }
    // a new empty note a little below / beside this one, in the same style
    public static void NewNear(DeskCard from)
    {
        int x = 0, y = 0; bool have = false;
        if (from != null) { var p = from.ScreenPos(); if (p != null) { x = p.Item1 + 40; y = p.Item2 + 40; have = true; } }
        var src = from != null ? from.C : null;
        WidgetHost.Save(c => Add(c, src, have, x, y));
    }
    // pure (tested): adds a note to the config; returns its kind or null when there are too many
    public static string Add(WidgetsCfg c, WCfg like, bool placed, int x, int y)
    {
        if (c.notes.Count + 1 >= MaxNotes) return null;
        var n = new WCfg { id = Guid.NewGuid().ToString("N").Substring(0, 8), on = true, added = true, text = "" };
        WidgetStore.FixOne(n);
        if (like != null) { n.style = like.style; n.opacity = like.opacity; n.scale = like.scale; n.orient = like.orient; n.anchor = like.anchor; }
        n.placed = placed; n.x = x; n.y = y;
        if (!placed && like != null && like.placed) { int step = 40 * (c.notes.Count + 1); n.placed = true; n.x = like.x + step; n.y = like.y + step; }   // cascade from the first note
        c.notes.Add(n); c.note.added = true;
        return "note:" + n.id;
    }
    // pure (tested): deleting the first note clears it (and hides it when others are left); deleting another removes it
    public static void Delete(WidgetsCfg c, string kind)
    {
        if (kind != null && kind.StartsWith("note:")) { string id = kind.Substring(5); c.notes.RemoveAll(n => n.id == id); }
        else { c.note.text = ""; if (c.notes.Count > 0) c.note.on = false; }
    }
    public static void DeleteAsk(string kind, string text)
    {
        if (!string.IsNullOrWhiteSpace(text) && Dlg.Show(null, L.T("למחוק את הפתק?"), L.T("הטקסט שבפתק יימחק."), new[] { L.T("מחק"), L.T("ביטול") }, 1, 0) != 0) return;
        WidgetHost.Save(c => Delete(c, kind));
    }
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
    public TimerState State { get { return st; } }
    TextBlock big, phase; System.Windows.Shapes.Path arc; Border playBtn;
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
    public static List<DateTime> WeekCells(DateTime day, DayOfWeek first)
    {
        var s = day.Date.AddDays(-(((int)day.DayOfWeek - (int)first + 7) % 7)); return Enumerable.Range(0, 7).Select(i => s.AddDays(i)).ToList();
    }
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
    public List<CalEvent> Events = new List<CalEvent>();   // v0.14.0 the holidays / own days of the shown month or week (self-test)
    public void ShowForTest(DateTime d) { shown = d; Build(); }
    protected override void Build()
    {
        builtFor = DateTime.Today; var ci = WCulture.Get(); var today = DateTime.Today;
        DayOfWeek first = L.Code == "he" || L.Code == "ar" ? DayOfWeek.Sunday : ci.DateTimeFormat.FirstDayOfWeek;
        var sp = new StackPanel();
        var hd = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        hd.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); hd.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); hd.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = T(shown.ToString("MMMM yyyy", ci), 16, true, 1); title.VerticalAlignment = VerticalAlignment.Center; hd.Children.Add(title);
        var prev = IconBtn(L.Flow == FlowDirection.RightToLeft ? "\uE76C" : "\uE76B", 12, () => { shown = C.week ? shown.AddDays(-7) : shown.AddMonths(-1); Build(); }); Grid.SetColumn(prev, 1); hd.Children.Add(prev);
        var next = IconBtn(L.Flow == FlowDirection.RightToLeft ? "\uE76B" : "\uE76C", 12, () => { shown = C.week ? shown.AddDays(7) : shown.AddMonths(1); Build(); }); Grid.SetColumn(next, 2); hd.Children.Add(next);
        sp.Children.Add(hd);
        if (C.hebrew) { var hb = T(CalInfo.Hebrew(today), 13, false, 0.75); hb.FlowDirection = FlowDirection.RightToLeft; hb.HorizontalAlignment = L.Flow == FlowDirection.RightToLeft ? HorizontalAlignment.Left : HorizontalAlignment.Right; hb.Margin = new Thickness(0, 0, 0, 8); sp.Children.Add(hb); }
        var grid = new UniformGrid { Columns = 7 };
        for (int i = 0; i < 7; i++) { var dn = T(ci.DateTimeFormat.GetShortestDayName((DayOfWeek)(((int)first + i) % 7)), 11.5, true, 0.5); dn.HorizontalAlignment = HorizontalAlignment.Center; grid.Children.Add(dn); }
        var days = C.week ? CalInfo.WeekCells(shown, first) : CalInfo.MonthCells(shown.Year, shown.Month, first);
        List<CalEvent> evs; try { evs = Holidays.Between(days[0], days[days.Count - 1], C); } catch { evs = new List<CalEvent>(); }   // v0.14.0 holidays + my days
        var byDay = evs.GroupBy(e => e.Date).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var d in days)
        {
            bool isToday = d == today, other = !C.week && d.Month != shown.Month;
            var cell = new Border { Width = 34, Height = C.hebrew ? 38 : 30, CornerRadius = new CornerRadius(10), Margin = new Thickness(1), Background = isToday ? new SolidColorBrush(AccentC) : Brushes.Transparent };
            var cs = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var n = T(d.Day.ToString(), 13, isToday, other ? 0.3 : 0.95); n.HorizontalAlignment = HorizontalAlignment.Center; if (isToday) n.Foreground = Brushes.White; cs.Children.Add(n);
            if (C.hebrew) { var hn = T(CalInfo.HebrewDay(d), 9, false, other ? 0.2 : 0.5); hn.HorizontalAlignment = HorizontalAlignment.Center; if (isToday) hn.Foreground = Brushes.White; cs.Children.Add(hn); }
            List<CalEvent> de;
            if (byDay.TryGetValue(d, out de))
            {   // a small dot in the corner of a day with a holiday / own day; its names on hover
                var cg = new Grid(); cg.Children.Add(cs);
                var dot = new System.Windows.Shapes.Ellipse { Width = 5, Height = 5, Fill = isToday ? Brushes.White : (Brush)new SolidColorBrush(de.Any(e => e.Group == "mine") ? Color.FromRgb(0xFF, 0xC8, 0x3D) : AccentC),
                    HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 3, 4, 0), Opacity = other ? 0.4 : 1, Tag = "cal-dot" };
                cg.Children.Add(dot); cell.Child = cg; cell.ToolTip = string.Join("\n", de.Select(e => (e.Group == "mine" ? "\u2605 " : "") + e.Name));
            }
            else cell.Child = cs;
            grid.Children.Add(cell);
        }
        sp.Children.Add(grid);
        Events = evs.Where(e => C.week || (e.Date.Year == shown.Year && e.Date.Month == shown.Month)).ToList();
        if (Events.Count > 0)
        {   // the list under the month / week: date + name (own days with a star)
            var lst = new StackPanel { Margin = new Thickness(4, 8, 4, 0), Tag = "cal-events", MaxWidth = 7 * 36 };
            foreach (var e in Events.Take(5))
            {
                var tb = T(e.Date.ToString("d MMM", ci) + "  \u00B7  " + (e.Group == "mine" ? "\u2605 " : "") + e.Name, 12, false, 0.85);
                tb.TextTrimming = TextTrimming.CharacterEllipsis; tb.Margin = new Thickness(0, 1, 0, 1); if (L.IsRtl) { tb.FlowDirection = FlowDirection.RightToLeft; tb.TextAlignment = TextAlignment.Left; } lst.Children.Add(tb);   // Hebrew / Arabic: right-to-left so the date and name read in order
            }
            if (Events.Count > 5) lst.Children.Add(T(string.Format(L.T("+{0} נוספים"), Events.Count - 5), 11.5, false, 0.55));
            sp.Children.Add(lst);
        }
        Card.Child = sp;
    }
}
