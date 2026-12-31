using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using ComIDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

// keeps our desktop-layer windows from ever being raised above apps (clicks, activation): only PlaceAbove may change their z-order
static class ZGuard
{
    public static bool Placing;
    [StructLayout(LayoutKind.Sequential)] struct WPOS { public IntPtr hwnd, after; public int x, y, cx, cy; public uint flags; }
    public static void Attach(Window w)
    {
        var h = new WindowInteropHelper(w).Handle; var src = HwndSource.FromHwnd(h); if (src == null) return;
        src.AddHook((IntPtr hh, int msg, IntPtr wp, IntPtr lp, ref bool handled) =>
        {
            if (msg == 0x21) { handled = true; return (IntPtr)3; }   // WM_MOUSEACTIVATE -> MA_NOACTIVATE: clicking our desktop windows never activates/raises them
            if (msg == 0x46 && !Placing)
            {
                var p = (WPOS)Marshal.PtrToStructure(lp, typeof(WPOS)); p.flags |= 0x4; Marshal.StructureToPtr(p, lp, false);
            }
            return IntPtr.Zero;
        });
    }
}

// ---------------------------------------------------------------- a desktop item rendered as a host widget (takeover mode)
class DeskWidget : Window
{
    public DeskItem Item; readonly DeskHost dh;
    readonly System.Windows.Controls.Image img; readonly TextBlock lbl, arrow; readonly Border hover, glowB, selB; readonly Grid grid, iconHost; readonly StackPanel col;
    readonly ScaleTransform sc = new ScaleTransform(1, 1); readonly TranslateTransform lift = new TranslateTransform(); readonly TranslateTransform slide = new TranslateTransform();
    public double CurL, CurT; public bool HasPos;
    bool down, dragging, glowOn; Native.POINT sp; IDropTargetCom dt; bool dtEntered; int dtEff;

    public DeskWidget(DeskHost dh, DeskItem it)
    {
        this.dh = dh; Item = it;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize;
        ShowActivated = false; Topmost = false; AllowDrop = true; Title = it.Name; UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        var acc = Gfx.Parse(dh.Host.Settings.accent);
        grid = new Grid { Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) };
        hover = new Border { CornerRadius = new CornerRadius(6), Margin = new Thickness(1), Opacity = 0, IsHitTestVisible = false,
            Background = new SolidColorBrush(Color.FromArgb(0x2A, 255, 255, 255)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x48, 255, 255, 255)), BorderThickness = new Thickness(1) };
        glowB = new Border { CornerRadius = new CornerRadius(10), Margin = new Thickness(2), Opacity = 0, IsHitTestVisible = false, BorderThickness = new Thickness(2),
            BorderBrush = new SolidColorBrush(acc), Background = new SolidColorBrush(Color.FromArgb(0x44, acc.R, acc.G, acc.B)), Effect = new DropShadowEffect { Color = acc, BlurRadius = 20, ShadowDepth = 0, Opacity = 0.9 } };
        // rubber-band / Ctrl+click selection: clear accent glass
        selB = new Border { CornerRadius = new CornerRadius(7), Margin = new Thickness(1), Opacity = 0, IsHitTestVisible = false, BorderThickness = new Thickness(1.2),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0xC0, acc.R, acc.G, acc.B)),
            Background = new LinearGradientBrush(Color.FromArgb(0x5A, acc.R, acc.G, acc.B), Color.FromArgb(0x30, acc.R, acc.G, acc.B), 90) };
        grid.Children.Add(hover); grid.Children.Add(selB); grid.Children.Add(glowB);
        col = new StackPanel { VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false };
        iconHost = new Grid { HorizontalAlignment = HorizontalAlignment.Center, RenderTransformOrigin = new Point(0.5, 0.5) };
        var tg = new TransformGroup(); tg.Children.Add(sc); tg.Children.Add(lift); iconHost.RenderTransform = tg;
        img = new System.Windows.Controls.Image { Stretch = Stretch.Uniform, Effect = new DropShadowEffect { BlurRadius = 8, ShadowDepth = 2, Direction = 270, Opacity = 0.4 } };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        iconHost.Children.Add(img);
        arrow = new TextBlock { Text = "\u2197", Foreground = new SolidColorBrush(Color.FromRgb(0x1F, 0x6F, 0xE0)), FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
            Background = Brushes.White, Padding = new Thickness(2, 0, 2, 0), Visibility = it.IsLnk ? Visibility.Visible : Visibility.Collapsed, IsHitTestVisible = false, FontFamily = Glass.Face("Segoe UI Symbol") };
        iconHost.Children.Add(arrow);
        lbl = new TextBlock { Foreground = Theme.TextBrush, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, Text = it.Name };
        col.Children.Add(iconHost); col.Children.Add(lbl); grid.Children.Add(col);
        Motion.Cache(img);
        var wrap = new Grid { RenderTransform = slide }; wrap.Children.Add(grid); Content = wrap;
        ApplyMetrics(); LoadIcon();
        SourceInitialized += (s, e) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            int ex = Native.GetWindowLong(h, -20); Native.SetWindowLong(h, -20, ex | 0x80 | 0x08000000);
            Native.SoftRender(this);
            ZGuard.Attach(this);
        };
        MouseEnter += (s, e) => { if (!dragging && !dh.Banding) Hov(true); };
        MouseLeave += (s, e) => { down = false; Hov(false); };
        MouseLeftButtonDown += (s, e) => { down = true; Native.GetCursorPos(out sp); To(sc, 0.92, 60); DesktopSurface.Warm(); };
        MouseMove += (s, e) =>
        {
            if (!down || e.LeftButton != MouseButtonState.Pressed) return;
            Native.POINT p; Native.GetCursorPos(out p);
            if (Math.Abs(p.x - sp.x) > 6 || Math.Abs(p.y - sp.y) > 6) { down = false; StartDrag(); }
        };
        MouseLeftButtonUp += (s, e) =>
        {
            if (!down) return; down = false; To(sc, 1.0, 100);
            if (DeskSel.CtrlDown()) { dh.ToggleSel(this); return; }   // Ctrl+click: in / out of the selection
            dh.ClearSel(); Launch();                                   // a plain click opens right away, like before
        };
        MouseRightButtonUp += (s, e) => { e.Handled = true; down = false; dh.ItemMenu(this); };
        DragEnter += OnDragOver; DragOver += OnDragOver; DragLeave += (s, e) => ReleaseTarget();
        Drop += OnDrop;
        MouseWheel += (s, e) => { if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) { e.Handled = true; dh.Zoom(e.Delta); } };
    }
    bool sel;
    public bool Selected
    {
        get { return sel; }
        set { if (sel == value) return; sel = value; Motion.To(selB, UIElement.OpacityProperty, value ? 1 : 0, value ? 90 : 150, Motion.Out); }
    }
    public Rect CellRect { get { return new Rect(CurL, CurT, Metrics.M.CellW, Metrics.M.CellH); } }
    public void LoadIcon()
    {
        int px = 48; try { px = Math.Max(16, (int)Math.Ceiling(Metrics.M.Icon * Math.Max(1, Glass.Dpi()))); } catch { }
        img.Source = Item.Special ? Native.GetIcon(Item.Parse, px) : IconCache.Get(Item.Path, px);
    }
    public void SetName(string n) { Item.Name = n; lbl.Text = n; Title = n; }
    public void ApplyMetrics()
    {
        var m = Metrics.M;
        Width = m.CellW; Height = m.CellH;
        iconHost.Width = m.Icon; iconHost.Height = m.Icon; img.Width = m.Icon; img.Height = m.Icon;
        arrow.FontSize = Math.Max(8, m.Icon * 0.26);
        col.Margin = new Thickness(0, m.IconTop, 0, 0);
        lbl.FontFamily = Glass.Face(m.Face); lbl.FontSize = m.FontSize; lbl.FontWeight = m.Bold ? FontWeights.Bold : FontWeights.Normal;
        lbl.MaxWidth = Math.Max(30, m.CellW - 6); lbl.MaxHeight = m.FontSize * 1.4 * 2 + 2; lbl.Margin = new Thickness(0, 5, 0, 0);
        lbl.Foreground = Theme.TextBrush;
        lbl.Effect = m.Shadow ? new DropShadowEffect { BlurRadius = 3, ShadowDepth = 1, Direction = 315, Opacity = 0.95, Color = Theme.Day ? Colors.White : Colors.Black } : null;
        Apply();
    }
    public void Apply() { Native.MoveTo(this, CurL, CurT); }
    public void SetPos(double l, double t) { CurL = l; CurT = t; HasPos = true; Apply(); }

    static void To(ScaleTransform s, double v, int ms)
    {
        Motion.To(s, ScaleTransform.ScaleXProperty, v, ms, Motion.Out);
        Motion.To(s, ScaleTransform.ScaleYProperty, v, ms, Motion.Out);
    }
    void Hov(bool on)
    {
        Widget.DeskHov(dh.Host.Settings, on, hover, sc, lift);
    }
    void Glow(bool on)
    {
        if (glowOn == on) return; glowOn = on;
        Motion.To(glowB, UIElement.OpacityProperty, on ? 1 : 0, 160, Motion.Out);
    }
    public void SmoothTo(double l, double t)
    {
        double dx = CurL - l, dy = CurT - t;
        CurL = l; CurT = t; HasPos = true;
        BeginAnimation(LeftProperty, null); BeginAnimation(TopProperty, null);
        Native.MoveTo(this, l, t);
        slide.BeginAnimation(TranslateTransform.XProperty, null); slide.BeginAnimation(TranslateTransform.YProperty, null);
        slide.X = dx; slide.Y = dy;
        Motion.To(slide, TranslateTransform.XProperty, 0, 280, Motion.Out);
        Motion.To(slide, TranslateTransform.YProperty, 0, 280, Motion.Out);
    }

    public void Launch()
    {
        try { ShellOps.OpenPath(Item.Special ? Item.Parse : Item.Path, Item.Special); }
        catch (Exception ex) { Dlg.Info(null, L.T("לא ניתן לפתוח"), Item.Name + "\n" + ex.Message); }
    }

    // ---- drag (reposition on the desktop, or drop on folder widgets / Explorer)
    void StartDrag()
    {
        var group = dh.DragGroup(this);   // this item first; the whole selection when this item is part of a multi-selection
        var grpF = dh.DragGroupFolders(this);   // selected app folders travel with the group on the desktop (they are never put in the file list, so nothing can nest them)
        var d = new DataObject();
        var sc2 = new StringCollection(); foreach (var g in group) if (!g.Item.Special) sc2.Add(g.Item.Path);
        if (sc2.Count > 0) d.SetFileDropList(sc2);
        d.SetData("DeskPodsDeskItem", Item.Key);
        if (group.Count + grpF.Count > 1) d.SetData(DeskSel.GroupFmt, DeskSel.Pack(group.Select(g => g.Item.Key).Concat(grpF.Select(f => DeskSel.FKey(f.Cfg.id)))));
        dragging = true; Hov(false); To(sc, 1.0, 60); foreach (var g in group) g.Opacity = 0.35; foreach (var f in grpF) f.SetGroupOpacity(0.35);
        var ghost = new DragGhost(img.Source, Math.Max(64, Metrics.M.Icon * 1.35)); ghost.ShowCount(group.Count + grpF.Count);
        GiveFeedbackEventHandler gf = (s2, e2) => { if (!ghost.Shown) return; ghost.SetEffect(e2.Effects); e2.UseDefaultCursors = false; Mouse.SetCursor(Cursors.None); e2.Handled = true; };
        GiveFeedback += gf; ghost.Begin();
        DesktopSurface.Catch(true);
        DeskDropPreview.Begin(grpF, group, "icon drag", false);
        try { DragDrop.DoDragDrop(this, d, sc2.Count == 0 ? DragDropEffects.Move : (DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link)); }
        finally { DeskDropPreview.End(true); DesktopSurface.Catch(false); GiveFeedback -= gf; ghost.End(); }
        dragging = false; foreach (var g in group) { try { g.Opacity = 1; } catch { } } foreach (var f in grpF) { try { f.SetGroupOpacity(1); } catch { } }
        dh.DragFinished();
    }
    static POINTL Cur() { Native.POINT p; Native.GetCursorPos(out p); return new POINTL { x = p.x, y = p.y }; }
    void ReleaseTarget()
    {
        Glow(false);
        if (dt != null && dtEntered) { try { dt.DragLeave(); } catch { } }
        dtEntered = false; dt = null; dtEff = 0;
    }
    void OnDragOver(object s, DragEventArgs e)
    {
        e.Handled = true;
        bool own = e.Data.GetDataPresent("DeskPodsDeskItem");
        if (own && (string)e.Data.GetData("DeskPodsDeskItem") == Item.Key) { e.Effects = DragDropEffects.None; return; }
        if (own && DeskSel.Blocked(Item.Key, DeskSel.GroupOf(e.Data))) { e.Effects = DragDropEffects.None; ReleaseTarget(); return; }   // never into a folder that is itself being dragged
        int eff = 0; var com = e.Data as ComIDataObject;
        if (com != null)
        {
            if (dt == null) dt = ShellOps.DropTargetFor(Item.Special ? Item.Parse : Item.Path);
            if (dt != null)
            {
                eff = (int)e.AllowedEffects;
                try { int hr = dtEntered ? dt.DragOver((int)e.KeyStates, Cur(), ref eff) : dt.DragEnter(com, (int)e.KeyStates, Cur(), ref eff); if (hr == 0) dtEntered = true; else eff = 0; }
                catch { eff = 0; dtEntered = false; }
            }
        }
        dtEff = eff; Glow(eff != 0);
        e.Effects = eff != 0 ? (DragDropEffects)eff : (own ? DragDropEffects.Move : DragDropEffects.None);
    }
    void OnDrop(object s, DragEventArgs e)
    {
        e.Handled = true; Glow(false);
        bool own = e.Data.GetDataPresent("DeskPodsDeskItem");
        if (dt != null && dtEntered && dtEff != 0)
        {
            int eff = dtEff; var com = e.Data as ComIDataObject;
            try { dt.Drop(com, (int)e.KeyStates, Cur(), ref eff); } catch { }
            dtEntered = false; dt = null; e.Effects = (DragDropEffects)eff; dh.DragFinished(); return;
        }
        ReleaseTarget();
        if (own) { e.Effects = DragDropEffects.Move; dh.RepositionFromDrop((string)e.Data.GetData("DeskPodsDeskItem"), DeskSel.GroupOf(e.Data)); }
    }
}

// ---------------------------------------------------------------- invisible, input-catching surface over the whole desktop (takeover mode)
class DesktopSurface : Window
{
    readonly DeskHost dh; IDropTargetCom dt; bool entered; int eff0;
    public static DesktopSurface Current;
    // the surface only catches input while we run our own drag-and-drop (so a drop on the bare desktop repositions / lands like before);
    // the rest of the time it is WS_EX_TRANSPARENT and every click on the empty desktop goes straight to Windows
    public static void Catch(bool on)
    {
        try
        {
            var s = Current; if (s == null) return;
            var h = new WindowInteropHelper(s).Handle; if (h == IntPtr.Zero) return;
            if (on && s.parked) { s.parked = false; s.Fit(); }      // full size only while our own drag runs
            else if (!on && !s.parked) { s.parked = true; s.Fit(); }   // otherwise 1x1: no full-screen buffers kept in memory
            int ex = Native.GetWindowLong(h, -20);
            int nx = on ? (ex & ~0x20) : (ex | 0x20);
            if (nx != ex) Native.SetWindowLong(h, -20, nx);
        }
        catch { }
    }
    // mouse pressed on an icon / app / folder: grow to full size now (still click-through), so the one big first render happens before
    // the drag starts instead of on its first frames; parked again shortly after when no drag took it
    public static void Warm()
    {
        try
        {
            var s = Current; if (s == null || !s.parked) return;
            s.parked = false; s.Fit();
            var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            t.Tick += (o, e) => { if (Catching) return; t.Stop(); try { if (!s.parked) { s.parked = true; s.Fit(); } } catch { } };
            t.Start();
        }
        catch { }
    }
    public static bool Catching { get { try { var s = Current; if (s == null) return false; var h = new WindowInteropHelper(s).Handle; return h != IntPtr.Zero && (Native.GetWindowLong(h, -20) & 0x20) == 0; } catch { return false; } } }
    public DesktopSurface(DeskHost dh)
    {
        PreviewTextInput += (s, e) => { var fw = FolderWindow.Visible; if (fw != null && fw.ForwardText(e.Text)) e.Handled = true; };
        this.dh = dh;
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = false; AllowDrop = true;
        AllowsTransparency = true; Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)); WindowStartupLocation = WindowStartupLocation.Manual;
        Left = SystemParameters.VirtualScreenLeft; Top = SystemParameters.VirtualScreenTop; Width = 1; Height = 1;   // parked until a drag needs it (see Catch)
        SourceInitialized += (s, e) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            int ex = Native.GetWindowLong(h, -20); Native.SetWindowLong(h, -20, ex | 0x20 | 0x80 | 0x08000000);   // TRANSPARENT | TOOLWINDOW | NOACTIVATE: the bare desktop stays Explorer's own (clicks, selection, focus); see Catch()
            Current = this;
            // RAM: an invisible, click-through window needs no GPU surfaces; software rendering keeps a single small buffer
            try { var src = HwndSource.FromHwnd(h); if (src != null && src.CompositionTarget != null) src.CompositionTarget.RenderMode = RenderMode.SoftwareOnly; } catch { }
            ZGuard.Attach(this); Fit();
            HwndSource.FromHwnd(h).AddHook((IntPtr hh, int msg, IntPtr wp, IntPtr lp, ref bool hd) => { if (msg == 0x47 && !fitting && !Fits()) dh.Refit(); return IntPtr.Zero; });
        };
        MouseRightButtonUp += (s, e) => { e.Handled = true; dh.DesktopMenu(); };
        MouseWheel += (s, e) => { if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) { e.Handled = true; dh.Zoom(e.Delta); } };
        DragEnter += OnOver; DragOver += OnOver; DragLeave += (s, e) => Release();
        Drop += OnDrop;
    }
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    // exact fit to the whole virtual screen (all monitors) in physical pixels; re-run on every display change
    bool fitting; public bool parked = true;
    public bool Fits()
    {
        if (parked) return true;
        RECTW r; var h = new WindowInteropHelper(this).Handle; if (h == IntPtr.Zero || !GetWindowRect(h, out r)) return true;
        return r.l == GetSystemMetrics(76) && r.t == GetSystemMetrics(77) && r.r - r.l == GetSystemMetrics(78) && r.b - r.t == GetSystemMetrics(79);
    }
    [StructLayout(LayoutKind.Sequential)] struct RECTW { public int l, t, r, b; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECTW r);
    public void Fit()
    {
        fitting = true; try { FitCore(); } finally { fitting = false; }
    }
    void FitCore()
    {
        int x = GetSystemMetrics(76), y = GetSystemMetrics(77), w = GetSystemMetrics(78), hh = GetSystemMetrics(79); double s = Glass.Dpi();
        if (parked) { w = 1; hh = 1; }
        Left = x / s; Top = y / s; Width = w / s; Height = hh / s;
        var h = new WindowInteropHelper(this).Handle;
        if (h != IntPtr.Zero) Native.SetWindowPos(h, IntPtr.Zero, x, y, w, hh, 0x4 | 0x10 | 0x200);
    }
    void Release() { if (dt != null && entered) { try { dt.DragLeave(); } catch { } } entered = false; dt = null; eff0 = 0; }
    static POINTL Cur() { Native.POINT p; Native.GetCursorPos(out p); return new POINTL { x = p.x, y = p.y }; }
    void OnOver(object s, DragEventArgs e)
    {
        e.Handled = true; DeskDropPreview.LastOverDesk = Stopwatch.GetTimestamp();
        if (e.Data.GetDataPresent("DeskPodsDeskItem")) { e.Effects = DragDropEffects.Move; return; }
        var com = e.Data as ComIDataObject; int eff = 0;
        if (com != null)
        {
            if (dt == null) dt = ShellOps.DesktopDropTarget();
            if (dt != null)
            {
                eff = (int)e.AllowedEffects;
                try { int hr = entered ? dt.DragOver((int)e.KeyStates, Cur(), ref eff) : dt.DragEnter(com, (int)e.KeyStates, Cur(), ref eff); if (hr == 0) entered = true; else eff = 0; }
                catch { eff = 0; entered = false; }
            }
        }
        eff0 = eff; e.Effects = (DragDropEffects)eff;
    }
    void OnDrop(object s, DragEventArgs e)
    {
        e.Handled = true;
        if (e.Data.GetDataPresent("DeskPodsDeskItem")) { e.Effects = DragDropEffects.Move; dh.RepositionFromDrop((string)e.Data.GetData("DeskPodsDeskItem"), DeskSel.GroupOf(e.Data)); return; }
        if (dt != null && entered && eff0 != 0)
        {
            int eff = eff0; var com = e.Data as ComIDataObject;
            dh.NoteDropPos();
            try { dt.Drop(com, (int)e.KeyStates, Cur(), ref eff); } catch { }
            e.Effects = (DragDropEffects)eff; entered = false; dt = null; return;
        }
        Release();
    }
}

// ---------------------------------------------------------------- the blue landing frame for EVERY drag on the desktop (icons, apps dragged out of a folder, folders)
// Driven by the compositor clock: every rendered frame (144 per second on a 144 Hz screen) it reads the cursor, picks the cell from the
// snapshot taken at drag start and moves the frame with one native window move. No throttling, no debounce, no WPF layout.
static class DeskDropPreview
{
    public static long LastOverDesk;   // last DragOver on the bare desktop (an OLE drag over another target hides the frame)
    static SnapPreview win; static IntPtr hwnd; static DragSnap snap; static bool always, hidden, vis, nestHold; static Func<Native.POINT> cursor; static string what;
    public static bool AllowInactiveForTest;
    public static bool NestHold { get { return nestHold; } }
    public static IntPtr Hwnd { get { return hwnd; } }
    public static bool PreviewVisible { get { return vis && !nestHold && hwnd != IntPtr.Zero; } }
    static double dpi, cw, ch; static Action mover;
    static readonly List<double> gaps = new List<double>(); static long lastTs; static int moves; static readonly object gl = new object();
    public static bool Active { get { return win != null; } }
    public static void Begin(IEnumerable<Widget> skipW, IEnumerable<DeskWidget> skipD, string label, bool alwaysShow, Func<Native.POINT> cur = null, bool hide = false)
    {
        End(false);
        try
        {
            var dh = DeskHost.Instance; if (dh == null || (!dh.Active && !AllowInactiveForTest) || (!AllowInactiveForTest && !dh.Host.Settings.snapPreview && cur == null)) return;
            if (!AllowInactiveForTest && GameMode.Lite && cur == null) return;   // Game Mode lite: no landing frame (the drop still snaps to the grid)
            var m = Metrics.M; cw = m.CellW; ch = m.CellH; dpi = Glass.Dpi();
            Func<Rect, Point> pick = AllowInactiveForTest && !dh.Active
                ? (Func<Rect, Point>)(want => new Point(want.X, want.Y))
                : dh.SnapPickerFor(skipW, skipD);   // grid + occupied cells: one snapshot at drag start, read-only afterwards
            snap = new DragSnap((x, y) => { var p = pick(new Rect(x, y, cw, ch)); return new[] { p.X, p.Y }; });
            win = new SnapPreview(Gfx.Parse(dh.Host.Settings.accent)); win.Width = cw; win.Height = ch; win.Left = -20000;
            always = alwaysShow; hidden = hide; nestHold = false; cursor = cur; what = label; lock (gl) { gaps.Clear(); lastTs = 0; moves = 0; } vis = false;
            if (hide) win.Opacity = 0;
            win.Show(); hwnd = new WindowInteropHelper(win).Handle;
            var myWin = win; mover = () => Frame(myWin); VsyncPump.Add(mover);
        }
        catch (Exception ex) { Crash.Log("DeskDropPreview", ex); End(false); }
    }
    // runs on the vsync pump thread, once per displayed frame
    static void Frame(SnapPreview mine)
    {
        if (mine != win || snap == null) return;
        long now = Stopwatch.GetTimestamp();
        lock (gl) { if (lastTs != 0) gaps.Add((now - lastTs) * 1000.0 / Stopwatch.Frequency); lastTs = now; }
        Native.POINT p; var c = cursor; if (c != null) p = c(); else Native.GetCursorPos(out p);
        bool show = !nestHold && (always || (now - LastOverDesk) * 1000.0 / Stopwatch.Frequency < 250);
        double[] t; bool moved = snap.Update(p.x / dpi - cw / 2, p.y / dpi - ch / 2, out t);
        if (moved) lock (gl) moves++;
        if (t == null) return;
        if (show != vis || moved)
        {
            vis = show;
            if (show) VsyncPump.SetWindowPos(hwnd, IntPtr.Zero, (int)Math.Round(t[0] * dpi), (int)Math.Round(t[1] * dpi), 0, 0, VsyncPump.MoveFlags);
            else VsyncPump.SetWindowPos(hwnd, IntPtr.Zero, -30000, -30000, 0, 0, VsyncPump.MoveFlags);
        }
    }
    public static string Stats()
    {
        lock (gl)
        {
            if (gaps.Count < 3) return what + ": frames=" + gaps.Count;
            var o = gaps.OrderBy(x => x).ToList(); double med = o[o.Count / 2], p95 = o[Math.Min(o.Count - 1, (int)(o.Count * 0.95))];
            return string.Format("{0}: frame updates={1} median={2:0.0}ms (~{3:0}/s) p95={4:0.0}ms max={5:0.0}ms cell moves={6} (moved on the same refresh the cursor enters a new cell)", what, gaps.Count, med, 1000 / med, p95, o[o.Count - 1], moves);
        }
    }
    // Hide the landing frame while a dragged folder is over a valid nest target, then let it resume on empty desktop.
    public static void SetNestHold(bool on)
    {
        nestHold = on;
        if (hwnd == IntPtr.Zero) return;
        if (on)
        {
            vis = false;
            try { VsyncPump.SetWindowPos(hwnd, IntPtr.Zero, -30000, -30000, 0, 0, VsyncPump.MoveFlags); } catch { }
        }
    }
    public static void End(bool log)
    {
        nestHold = false;
        if (mover != null) { VsyncPump.Remove(mover); mover = null; }
        if (win == null) return;
        int n; lock (gl) n = gaps.Count;
        if (log && n > 10) MemProbe.Note(Stats());
        var w = win; win = null; snap = null; cursor = null; hwnd = IntPtr.Zero;
        try { w.Close(); } catch { }
    }
}

// grid-cell landing frame window
class SnapPreview : Window
{
    public SnapPreview(Color acc)
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = true; ResizeMode = ResizeMode.NoResize; IsHitTestVisible = false;
        Width = 100; Height = 100; Left = -20000; Top = 0;
        Content = new Border { CornerRadius = new CornerRadius(12), Margin = new Thickness(3), BorderThickness = new Thickness(2), BorderBrush = new SolidColorBrush(Color.FromArgb(0xB0, acc.R, acc.G, acc.B)), Background = new SolidColorBrush(Color.FromArgb(0x26, acc.R, acc.G, acc.B)) };
        SourceInitialized += (s, e) => { var h = new WindowInteropHelper(this).Handle; Native.SetWindowLong(h, -20, Native.GetWindowLong(h, -20) | 0x20 | 0x80 | 0x08000000); };
    }
}

// ---------------------------------------------------------------- rubber-band rectangle: a small click-through glass window that is only shown while a band is drawn
class BandWindow : Window
{
    public BandWindow(Color acc)
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = false; ResizeMode = ResizeMode.NoResize;
        IsHitTestVisible = false; Focusable = false; WindowStartupLocation = WindowStartupLocation.Manual; Width = 1; Height = 1; Left = -20000; Top = 0;
        var inner = new Border { CornerRadius = new CornerRadius(3), Margin = new Thickness(1.2), BorderThickness = new Thickness(1), IsHitTestVisible = false,
            BorderBrush = new LinearGradientBrush(Color.FromArgb(0x50, 255, 255, 255), Color.FromArgb(0x10, 255, 255, 255), 90) };
        Content = new Border
        {
            CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1.2), IsHitTestVisible = false, Child = inner,
            BorderBrush = new SolidColorBrush(Color.FromArgb(0xE0, acc.R, acc.G, acc.B)),
            Background = new LinearGradientBrush(Color.FromArgb(0x48, acc.R, acc.G, acc.B), Color.FromArgb(0x26, acc.R, acc.G, acc.B), 90)
        };
        SourceInitialized += (s, e) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            Native.SetWindowLong(h, -20, Native.GetWindowLong(h, -20) | 0x20 | 0x80 | 0x08000000);   // TRANSPARENT | TOOLWINDOW | NOACTIVATE: never takes a click or focus
            ZGuard.Attach(this);
        };
    }
    public IntPtr Hwnd { get { return new WindowInteropHelper(this).Handle; } }
    public bool ClickThrough { get { var h = Hwnd; if (h == IntPtr.Zero) return false; int ex = Native.GetWindowLong(h, -20); return (ex & 0x20) != 0 && (ex & 0x08000000) != 0; } }
    // physical px (hook coordinates), any monitor
    public void SetPx(int x, int y, int w, int h, double s)
    {
        w = Math.Max(1, w); h = Math.Max(1, h); if (s <= 0) s = 1;
        Width = w / s; Height = h / s; Left = x / s; Top = y / s;
        var hw = Hwnd; if (hw != IntPtr.Zero) Native.SetWindowPos(hw, IntPtr.Zero, x, y, w, h, 0x4 | 0x10 | 0x200);
    }
}

// ---------------------------------------------------------------- multi-select logic (pure: selftested without touching the screen or real files)
class DeskSel
{
    public const string GroupFmt = "DeskPodsDeskItems";
    public const string FolderPrefix = "af:";   // selection key of an app-folder widget (desktop item keys are paths, never start with this)
    public static string FKey(string id) { return FolderPrefix + id; }
    public static bool IsFolderKey(string k) { return k != null && k.StartsWith(FolderPrefix, StringComparison.Ordinal); }
    public static string FolderIdOf(string k) { return IsFolderKey(k) ? k.Substring(FolderPrefix.Length) : null; }
    readonly HashSet<string> keys = new HashSet<string>();
    public int Count { get { return keys.Count; } }
    public bool Contains(string k) { return k != null && keys.Contains(k); }
    public void Add(string k) { if (k != null) keys.Add(k); }
    public void Clear() { keys.Clear(); }
    public bool Toggle(string k) { if (k == null) return false; if (keys.Remove(k)) return false; keys.Add(k); return true; }
    public void Set(IEnumerable<string> ks) { keys.Clear(); foreach (var k in ks) if (k != null) keys.Add(k); }
    public bool Retain(IEnumerable<string> alive) { var a = new HashSet<string>(alive); return keys.RemoveWhere(k => !a.Contains(k)) > 0; }
    public List<string> Keys { get { return keys.ToList(); } }
    public static HashSet<string> Union(IEnumerable<string> a, IEnumerable<string> b) { var r = new HashSet<string>(a); r.UnionWith(b); return r; }

    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    public static bool CtrlDown() { return (GetAsyncKeyState(0x11) & 0x8000) != 0; }
    public static bool LeftDown() { return (GetAsyncKeyState(0x01) & 0x8000) != 0; }

    public static Rect Norm(Point a, Point b) { return new Rect(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)); }
    // a press only becomes a band after this many px (so a simple click on the desktop stays a click)
    public const int Threshold = 5;
    public static bool Past(int x0, int y0, int x1, int y1, int th) { return Math.Abs(x1 - x0) > th || Math.Abs(y1 - y0) > th; }
    // the part of a desktop cell that counts as "the icon" (cells are spacing boxes: their outer padding does not select)
    public static Rect HitBox(Rect cell) { double ix = Math.Min(4, cell.Width / 4), iy = Math.Min(4, cell.Height / 4); return new Rect(cell.Left + ix, cell.Top + iy, Math.Max(0, cell.Width - 2 * ix), Math.Max(0, cell.Height - 2 * iy)); }
    public static List<string> Hit(Rect band, IEnumerable<KeyValuePair<string, Rect>> cells)
    {
        var r = new List<string>();
        foreach (var kv in cells) { var i = Rect.Intersect(band, HitBox(kv.Value)); if (!i.IsEmpty && (i.Width > 0 || i.Height > 0)) r.Add(kv.Key); }
        return r;
    }
    // group move: the anchor goes to the wanted cell, every other member keeps its offset from the anchor; each snaps to the nearest free cell (no overlaps)
    public static Dictionary<string, Point> GroupMove(DGrid g, List<string> order, Dictionary<string, Rect> cur, Point anchorWant, List<Rect> occ)
    {
        var res = new Dictionary<string, Point>(); if (order.Count == 0) return res;
        var o = new List<Rect>(occ); Rect a = cur[order[0]]; double dx = anchorWant.X - a.Left, dy = anchorWant.Y - a.Top;
        foreach (var k in order)
        {
            Rect r; if (!cur.TryGetValue(k, out r) || res.ContainsKey(k)) continue;
            Point p = g.Pick(new Rect(r.Left + dx, r.Top + dy, r.Width, r.Height), o);
            res[k] = p; o.Add(new Rect(p.X, p.Y, r.Width, r.Height));
        }
        return res;
    }
    public static bool Blocked(string targetKey, ICollection<string> group) { return targetKey != null && group != null && group.Contains(targetKey); }
    // what may really move into a target folder: no special items, never the target itself, never a folder that contains the target
    public static List<string> MovablePaths(IEnumerable<DeskItem> items, string targetDir)
    {
        var r = new List<string>(); string t = string.IsNullOrEmpty(targetDir) ? null : targetDir.TrimEnd('\\') + "\\";
        foreach (var it in items)
        {
            if (it == null || it.Special || string.IsNullOrEmpty(it.Path)) continue;
            string p = it.Path.TrimEnd('\\') + "\\";
            if (t != null && t.StartsWith(p, StringComparison.OrdinalIgnoreCase)) continue;
            r.Add(it.Path);
        }
        return r;
    }
    public static string Pack(IEnumerable<string> ks) { return string.Join("\n", ks.ToArray()); }
    public static List<string> Unpack(string s) { return string.IsNullOrEmpty(s) ? new List<string>() : s.Split('\n').Where(x => x.Length > 0).ToList(); }
    public static List<string> GroupOf(IDataObject d)
    {
        try { if (d != null && d.GetDataPresent(GroupFmt)) return Unpack(d.GetData(GroupFmt) as string); } catch { }
        return new List<string>();
    }
    // split a selection into what goes to the Recycle Bin (regular desktop files/shortcuts) and what is only "removed" safely (app folders: contents back to the desktop)
    public static void SplitDelete(IEnumerable<string> keys, Func<string, DeskItem> itemOf, out List<string> recycle, out List<string> appFolders)
    {
        recycle = new List<string>(); appFolders = new List<string>();
        foreach (var k in keys)
        {
            if (IsFolderKey(k)) { appFolders.Add(k); continue; }
            var it = itemOf(k); if (it != null && !it.Special && !string.IsNullOrEmpty(it.Path)) recycle.Add(k);
        }
    }
    // regular items of a dragged group that may go into a target app folder: app folders (af:) are skipped, the anchor item counts too
    public static List<string> GroupItemKeys(string anchor, IEnumerable<string> group)
    {
        var r = new List<string>(); if (anchor != null && !IsFolderKey(anchor)) r.Add(anchor);
        foreach (var k in group) if (!IsFolderKey(k) && !r.Contains(k)) r.Add(k);
        return r;
    }
    // new user-facing strings (selftest: translated in every language, {0} kept)
    public static readonly string[] LangKeys = { "{0} פריטים נבחרו", "העבר {0} פריטים לתיקייה", "העבר {0} פריטים לסל המיחזור", "להעביר {0} פריטים לסל המיחזור?\nאפשר לשחזר אותם משם.", "בטל בחירה", "חלק מהפריטים לא הועברו לסל המיחזור:",
        "מחק {0} פריטים", "למחוק את {0} הפריטים שנבחרו?", "קבצים וקיצורים יועברו לסל המיחזור.",
        "תיקיות אפליקציות ({0}) יוסרו, וכל הקבצים והקיצורים שבתוכן יחזרו לשולחן העבודה - שום דבר לא נמחק." };
}

// ---------------------------------------------------------------- event-driven registry change notification
class RegWatch
{
    IntPtr key; readonly ManualResetEvent ev = new ManualResetEvent(false); readonly Action cb; readonly Dispatcher disp; RegisteredWaitHandle rw; bool dead;
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegOpenKeyEx(UIntPtr hKey, string sub, int opt, int sam, out IntPtr res);
    [DllImport("advapi32.dll")] static extern int RegNotifyChangeKeyValue(IntPtr key, bool subtree, uint filter, IntPtr hEvent, bool async);
    [DllImport("advapi32.dll")] static extern int RegCloseKey(IntPtr key);
    public RegWatch(string subKey, Action onChange, Dispatcher d)
    {
        cb = onChange; disp = d;
        if (RegOpenKeyEx((UIntPtr)0x80000001u, subKey, 0, 0x10, out key) != 0) { key = IntPtr.Zero; return; }
        Arm();
    }
    void Arm()
    {
        if (dead || key == IntPtr.Zero) return;
        ev.Reset();
        RegNotifyChangeKeyValue(key, false, 0x1 | 0x4, ev.SafeWaitHandle.DangerousGetHandle(), true);   // registered from the UI thread, which stays alive
        rw = ThreadPool.RegisterWaitForSingleObject(ev, (st, to) => disp.BeginInvoke(new Action(() => { if (dead) return; try { cb(); } catch { } Arm(); })), null, -1, true);
    }
    public void Dispose() { dead = true; try { if (rw != null) rw.Unregister(null); } catch { } if (key != IntPtr.Zero) { RegCloseKey(key); key = IntPtr.Zero; } }
}

// ---------------------------------------------------------------- everything that lives on the desktop besides the folder widgets
class DeskHost
{
    public readonly HostApp Host; public bool Active;
    DesktopSurface surface; readonly Dictionary<string, DeskWidget> items = new Dictionary<string, DeskWidget>();
    List<LvItem> lv = new List<LvItem>(); FileSystemWatcher f1, f2, sf; DispatcherTimer syncT, metT, setT;
    readonly Dictionary<string, double[]> saved = new Dictionary<string, double[]>();
    static JavaScriptSerializer js = new JavaScriptSerializer();
    string lastSize; int lastCustom;
    Point? dropPos; DateTime dropAt = DateTime.MinValue;
    RegWatch rw1, rw2; HwndSource msgSrc;
    // rubber-band multi-select
    readonly DeskSel sel = new DeskSel(); BandWindow band; bool banding, downOn, bandCtrl, delBusy; int downX, downY; double bandScale = 1; HashSet<string> bandBase = new HashSet<string>();
    public bool Banding { get { return banding; } }
    static string SaveFile { get { return System.IO.Path.Combine(Store.Dir, "takeover.json"); } }

    public static DeskHost Instance;
    public DeskHost(HostApp h) { Host = h; Instance = this; }

    DispatcherTimer dispT, dispF;
    // something (Windows, a monitor waking/sleeping, a display change) moved our desktop layer: re-fit everything soon
    public void Refit() { if (dispF != null) { dispF.Stop(); dispF.Start(); } }
    [DllImport("user32.dll")] static extern IntPtr RegisterPowerSettingNotification(IntPtr h, ref Guid g, int f);
    // the Recycle Bin tile shows the live empty / full icon (a cheap read-only check every 15 s; resting in Game Mode)
    DispatcherTimer binT; long binLast = -2; bool binInF;
    void BinTick()
    {
        if (!Active || GameMode.Active || IdlePower.Covered) return;
        bool inF = RecycleBin.InAnyFolder(); if (inF != binInF) { binInF = inF; try { Sync(); Reflow(false); PlaceAll(); } catch { } }   // taken out of its folder: back on the desktop
        DeskWidget w; if (!items.TryGetValue(RecycleBin.Parse.ToLowerInvariant(), out w)) return;
        long n = RecycleBin.Count(); bool full = n > 0, wasFull = binLast > 0;
        if (binLast != -2 && full == wasFull) { binLast = n; return; }
        binLast = n; try { w.LoadIcon(); } catch { }
    }
    public void Init()
    {
        DeskItems.ForceRecycle = true; binInF = RecycleBin.InAnyFolder();
        binT = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(15) }; binT.Tick += (s0, e0) => BinTick(); binT.Start();
        RememberPos = (rp, x, y) => { try { saved[rp.ToLowerInvariant()] = new[] { x, y }; SaveSaved(); } catch { } };
        Metrics.Refresh(Host.Settings); ApplyStatic(); lastSize = Host.Settings.widgetSize; lastCustom = Host.Settings.widgetCustom;
        var d = Host.App.Dispatcher;
        metT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) }; metT.Tick += (s, e) => { metT.Stop(); ApplyMetrics(false); };
        setT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; setT.Tick += (s, e) => { setT.Stop(); ApplySettings(); };
        Action poke = () => { metT.Stop(); metT.Start(); };
        // monitors appear/disappear/wake in several steps: refit once more after things settle
        dispT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2500) }; dispT.Tick += (s, e) => { dispT.Stop(); ApplyMetrics(true); };
        dispF = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; dispF.Tick += (s, e) => { dispF.Stop(); ApplyMetrics(true); };
        EnsureHook();
        DeskMouse.DesktopRightClick = () => { if (Active) DesktopMenu(); };
        DeskMouse.DeskLeftDown = (x, y) => { if (Active) BandDown(x, y); };
        DeskMouse.DeskLeftMove = (x, y) => { if (Active) BandMove(x, y); };
        DeskMouse.DeskLeftUp = (x, y) => { if (Active) BandUp(x, y); };
        DeskMouse.DeskKey = a => { if (Active) KeyAct(a); };
        rw1 = new RegWatch(@"Software\Microsoft\Windows\Shell\Bags\1\Desktop", poke, d);
        rw2 = new RegWatch(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", poke, d);
        var p = new HwndSourceParameters("MFDeskMsg") { WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80, Width = 0, Height = 0, PositionX = -32000, PositionY = -32000 };
        msgSrc = new HwndSource(p);
        msgSrc.AddHook((IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled) =>
        {
            if (msg == 0x1A) { poke(); try { DayNight.OnSettingChange(); } catch { } }
            else if (msg == 0x7E || msg == 0x2E0 || msg == 0x218) { Motion.Refresh(); Refit(); dispT.Stop(); dispT.Start(); }
            else if (msg == 0xFF) { if (RawTrigger(l)) poke(); }
            return IntPtr.Zero;
        });
        RegisterRaw(msgSrc.Handle);
        try { var gd = new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47"); RegisterPowerSettingNotification(msgSrc.Handle, ref gd, 0); } catch { }   // GUID_CONSOLE_DISPLAY_STATE: monitor off/on
        sf = new FileSystemWatcher(Store.Dir, "settings.json") { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName, EnableRaisingEvents = true };
        FileSystemEventHandler sh = (s, e) => d.BeginInvoke(new Action(() => { setT.Stop(); setT.Start(); }));
        sf.Changed += sh; sf.Created += sh; sf.Renamed += (s, e) => sh(s, null);   // v0.13.5 settings are saved by replacing the file
        // safety: whatever way the host ends, Explorer's desktop icons come back
        HardExit.OnExit(() => { try { ListenLog.Finish(); } catch { } if (!(Crash.Fatal && Take.GuardAlive())) Take.Restore(); });   // v0.12.3: also on the clean (hard) exit   // a crash with a live guard: the guard restarts the host, no need to flash the icons
        Host.App.SessionEnding += (s, e) => Take.Restore();
    }
    // live (no polling): Explorer announces desktop ListView object create/destroy/reorder whenever icon size or layout changes (View menu, Ctrl+wheel)
    IntPtr exHook, exLv; uint exPid; Native.WinEventDelegate exProc;
    // Explorer does not announce Ctrl+wheel / View-menu size changes, so listen (event-driven, background raw-input sink) for the inputs that cause them: Ctrl+wheel and mouse-button releases
    [StructLayout(LayoutKind.Sequential)] struct RAWINPUTDEVICE { public ushort page, usage; public uint flags; public IntPtr target; }
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] d, uint n, uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h, uint cmd, byte[] data, ref uint size, uint hdr);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    static void RegisterRaw(IntPtr h)
    {
        try { RegisterRawInputDevices(new[] { new RAWINPUTDEVICE { page = 1, usage = 2, flags = 0x100, target = h } }, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE))); } catch { }
    }
    static readonly byte[] rawBuf = new byte[64];
    static bool RawTrigger(IntPtr hRaw)
    {
        try
        {
            uint sz = 64;
            if (GetRawInputData(hRaw, 0x10000003, rawBuf, ref sz, 24) == 0xFFFFFFFF) return false;
            ushort bf = BitConverter.ToUInt16(rawBuf, 28);
            if ((bf & 0x400) != 0) return (GetAsyncKeyState(0x11) & 0x8000) != 0;   // wheel with Ctrl
            return (bf & (0x2 | 0x8 | 0x20)) != 0;                                  // a button was released (menu choices)
        }
        catch { return false; }
    }
    public void EnsureHook()
    {
        try
        {
            IntPtr dv = LvReader.DefView(); if (dv == IntPtr.Zero) return;
            uint pid; Native.GetWindowThreadProcessId(dv, out pid);
            IntPtr lvh = Native.FindWindowEx(dv, IntPtr.Zero, "SysListView32", null);
            exLv = lvh;
            if (exHook != IntPtr.Zero && pid == exPid) return;
            if (exHook != IntPtr.Zero) Native.UnhookWinEvent(exHook);
            exPid = pid;
            exProc = (hk, ev, hw, io, ic, th, tm) => { if (hw == exLv) { metT.Stop(); metT.Start(); } };
            exHook = Native.SetWinEventHook(0x8000, 0x8005, IntPtr.Zero, exProc, pid, 0, 0);
        }
        catch { }
    }
    // Ctrl+wheel over our icons: same behaviour as Explorer, and it persists
    public void Zoom(int delta)
    {
        try
        {
            var st = Store.LoadSettings(); bool match = string.IsNullOrEmpty(st.widgetSize) || st.widgetSize == "match";
            double cur = Metrics.M.Icon;
            if (match)
            {
                int px = (int)Math.Round(cur * Metrics.M.Scale); px = Math.Max(16, Math.Min(256, px + (delta > 0 ? 16 : -16)));
                if (ExplorerView.SetIconSize(px)) { metT.Stop(); metT.Start(); return; }
            }
            st.widgetSize = "custom"; st.widgetCustom = (int)Math.Max(24, Math.Min(160, Math.Round(cur) + (delta > 0 ? 8 : -8)));
            Store.SaveSettings(st);
        }
        catch { }
    }
    static void ApplyStatic() { Widget.WW = Metrics.M.CellW; Widget.WH = Metrics.M.CellH; }
    public IEnumerable<Window> Wins { get { var l = new List<Window>(); if (surface != null) l.Add(surface); l.AddRange(items.Values.Cast<Window>()); return l; } }
    public void SetVisible(bool v) { foreach (var w in Wins) w.Visibility = v ? Visibility.Visible : Visibility.Hidden; }

    // ---- z-order: surface just above the desktop, every widget just above the surface, all under real apps
    public static void PlaceAbove(IntPtr h, IntPtr b)
    {
        IntPtr after = new IntPtr(-2);
        if (b != IntPtr.Zero)
        {
            IntPtr prev = Native.GetWindow(b, 3);
            while (prev != IntPtr.Zero && prev != h && (Native.GetWindowLong(prev, -20) & 0x8) != 0) prev = Native.GetWindow(prev, 3);
            if (prev == h) return;
            if (prev != IntPtr.Zero) after = prev;
        }
        ZGuard.Placing = true;
        try { Native.SetWindowPos(h, after, 0, 0, 0, 0, 0x1 | 0x2 | 0x10); } finally { ZGuard.Placing = false; }
    }
    public bool IsOurs(IntPtr h)
    {
        foreach (var w in Wins) if (new WindowInteropHelper(w).Handle == h) return true;
        foreach (var w in Host.Widgets) if (w.Hwnd == h) return true;
        if (WidgetHost.IsOurs(h)) return true;
        return false;
    }
    public void PlaceAll()
    {
        try
        {
            IntPtr b = Native.DesktopLayer();
            if (surface != null) { var sh = new WindowInteropHelper(surface).Handle; if (sh != IntPtr.Zero) { PlaceAbove(sh, b); b = sh; } }
            foreach (var w in Host.Widgets) { var h = w.Hwnd; if (h != IntPtr.Zero) PlaceAbove(h, b); }
            foreach (var w in WidgetHost.Windows) { var h = new WindowInteropHelper(w).Handle; if (h != IntPtr.Zero) PlaceAbove(h, b); }
            foreach (var w in items.Values) { var h = new WindowInteropHelper(w).Handle; if (h != IntPtr.Zero) PlaceAbove(h, b); }
        }
        catch { }
    }

    // ---- grid / occupancy
    public void ReadLv()
    {
        double cx, cy; bool rtl; List<LvItem> l;
        if (LvReader.Read(out cx, out cy, out rtl, out l)) lv = l;
    }
    DGrid Grid() { return DGrid.Build(Metrics.M, lv); }
    List<Rect> Occupied()
    {
        var occ = new List<Rect>();
        if (!Active) foreach (var l in lv) occ.Add(l.Cell);
        return occ;
    }
    class Mov { public Func<Rect> Get; public Action<Point> Set, Temp; public bool Fresh; }
    // snap every widget onto the desktop grid, nobody overlaps anybody (or a native icon)
    public void Reflow(bool readLv)
    {
        try
        {
            if (readLv) ReadLv();
            var g = Grid(); var m = Metrics.M; var movs = new List<Mov>();
            foreach (var w in Host.Widgets.ToList())
            {
                var ww = w; bool fresh = !ww.Cfg.hasPos;
                movs.Add(new Mov { Fresh = fresh, Get = () => ww.Cfg.hasPos ? new Rect(ww.Cfg.px, ww.Cfg.py, m.CellW, m.CellH) : new Rect(ww.curL, ww.curT, m.CellW, m.CellH), Temp = p => ww.SetPos(p.X, p.Y), Set = p => { ww.SetPos(p.X, p.Y); if (!ww.Cfg.hasPos || Math.Abs(ww.Cfg.px - p.X) > 0.5 || Math.Abs(ww.Cfg.py - p.Y) > 0.5) { ww.Cfg.hasPos = true; ww.Cfg.px = p.X; ww.Cfg.py = p.Y; try { Store.SaveJson(ww.Cfg); } catch { } } } });
            }
            foreach (var d in items.Values.ToList())
            {
                var dd = d; movs.Add(new Mov { Fresh = !dd.HasPos, Get = () => { double[] sv; return saved.TryGetValue(dd.Item.Key, out sv) ? new Rect(sv[0], sv[1], m.CellW, m.CellH) : new Rect(dd.CurL, dd.CurT, m.CellW, m.CellH); }, Temp = p => dd.SetPos(p.X, p.Y), Set = p => { dd.SetPos(p.X, p.Y); saved[dd.Item.Key] = new[] { p.X, p.Y }; } });
            }
            var occ = Occupied();
            foreach (var mv in movs.OrderBy(x => x.Fresh ? 1 : 0))
            {
                // an item whose saved spot is on a monitor that is gone right now (asleep/unplugged) is parked temporarily; its saved spot is kept so it returns with the monitor
                // the saved spot is the user's: exact when free (no re-snapping = no drift), otherwise shown nearby for now WITHOUT overwriting it
                Rect o = mv.Get(); bool lost = !mv.Fresh && g.MonitorStrict(o) < 0;
                bool free = !mv.Fresh && LayoutRestore.Free(o.Left, o.Top, m.CellW, m.CellH, occ.Select(r => new[] { r.Left, r.Top, r.Width, r.Height }));
                var dec = LayoutRestore.Decide(mv.Fresh, lost, free);
                Point p = dec == LayoutRestore.Decision.NewSpot ? g.FirstFree(occ) : dec == LayoutRestore.Decision.Exact ? new Point(o.Left, o.Top) : g.Pick(o, occ);
                if (LayoutRestore.Persist(dec)) mv.Set(p); else mv.Temp(p); occ.Add(new Rect(p.X, p.Y, m.CellW, m.CellH));
            }
            SaveSaved();
        }
        catch { }
    }
    // a folder is deleted: its items (just moved back to the Desktop) land as one tidy block where the folder was, snapped to the desktop
    // grid, nearest free cells, in the folder's order, never on another icon or DeskPods folder. Takeover: DeskPods' own desktop places
    // them from these saved spots; otherwise Explorer's view is told each spot (IFolderView::SelectAndPositionItems). Files are only moved.
    public void PlaceRestored(FolderCfg f, List<string> paths)
    {
        if (f == null || paths == null || paths.Count == 0) return;
        try
        {
            ReadLv(); var g = Grid(); var m = Metrics.M; var occ = Occupied(); Widget fw = null;
            foreach (var o in Host.Widgets) { if (o.Cfg.id == f.id) { fw = o; continue; } occ.Add(new Rect(o.curL, o.curT, m.CellW, m.CellH)); }
            foreach (var d in items.Values) if (d.HasPos) occ.Add(new Rect(d.CurL, d.CurT, m.CellW, m.CellH));
            double ox = fw != null ? fw.curL : f.px, oy = fw != null ? fw.curT : f.py;
            var home = new Rect(ox, oy, m.CellW, m.CellH); int mi = g.MonitorOf(home); Rect wa = mi >= 0 && mi < g.Work.Count ? g.Work[mi] : new Rect(ox, oy, 1e6, 1e6);
            var want = RestorePlan.Wanted(paths.Count, ox, oy, m.CellW, m.CellH, wa.Left, wa.Top, wa.Right, wa.Bottom);
            double s = Glass.Dpi();
            for (int i = 0; i < paths.Count; i++)
            {
                var p = g.Pick(new Rect(want[i][0], want[i][1], m.CellW, m.CellH), occ);
                occ.Add(new Rect(p.X, p.Y, m.CellW, m.CellH));
                if (Active) saved[paths[i].ToLowerInvariant()] = new[] { p.X, p.Y };
                else DropPlace.At(paths[i], new Native.POINT { x = (int)Math.Round(p.X + m.CellW / 2), y = (int)Math.Round(p.Y + m.CellH / 4) });
            }
            if (Active) SaveSaved();
        }
        catch (Exception ex) { Crash.Log("PlaceRestored", ex); }
    }
    // v0.10 "All folders": arrange the folder icons on the desktop in the given order (first free grid cells, saved like a drag, so they stay),
    // or only align them (each to its nearest free grid cell). Desktop icons are never moved.
    public void ArrangeFolders(List<string> ids, bool alignOnly)
    {
        try
        {
            ReadLv(); var g = Grid(); var m = Metrics.M; var occ = Occupied();
            foreach (var d in items.Values) if (d.HasPos) occ.Add(new Rect(d.CurL, d.CurT, m.CellW, m.CellH));
            var ws = Host.Widgets.ToList();
            var ordered = ids != null ? ids.Select(id => ws.FirstOrDefault(w => w.Cfg.id == id)).Where(w => w != null).ToList() : new List<Widget>();
            foreach (var w in ws) if (!ordered.Contains(w)) ordered.Add(w);
            foreach (var w in ordered)
            {
                Point p = alignOnly ? g.Pick(new Rect(w.curL, w.curT, m.CellW, m.CellH), occ) : g.FirstFree(occ);
                occ.Add(new Rect(p.X, p.Y, m.CellW, m.CellH));
                w.SmoothTo(p.X, p.Y);
                w.Cfg.hasPos = true; w.Cfg.px = p.X; w.Cfg.py = p.Y; try { Store.SaveJson(w.Cfg); } catch { }
            }
            PlaceAll();
        }
        catch (Exception ex) { Crash.Log("ArrangeFolders", ex); }
    }
    // drag start: one snapshot of the grid and of every other item's cell; the returned picker is cheap enough for every mouse move
    public Func<Rect, Point> SnapPickerFor(IEnumerable<Widget> skipW, IEnumerable<DeskWidget> skipD)
    {
        var sw = new HashSet<Widget>(skipW ?? new Widget[0]); var sd = new HashSet<DeskWidget>(skipD ?? new DeskWidget[0]);
        var g = Grid(); var m = Metrics.M; var occ = Occupied();
        foreach (var o in Host.Widgets) if (!sw.Contains(o)) occ.Add(new Rect(o.curL, o.curT, m.CellW, m.CellH));
        foreach (var d in items.Values) if (!sd.Contains(d) && d.HasPos) occ.Add(new Rect(d.CurL, d.CurT, m.CellW, m.CellH));
        return want => g.Pick(want, occ);
    }
    public Func<Rect, Point> SnapPicker(Widget w)
    {
        var g = Grid(); var m = Metrics.M; var occ = Occupied();
        foreach (var o in Host.Widgets) if (o != w) occ.Add(new Rect(o.curL, o.curT, m.CellW, m.CellH));
        foreach (var d in items.Values) occ.Add(new Rect(d.CurL, d.CurT, m.CellW, m.CellH));
        return want => g.Pick(want, occ);
    }
    public Point PickFor(Widget w, Rect want, bool refresh)
    {
        if (refresh) ReadLv();
        var g = Grid(); var m = Metrics.M; var occ = Occupied();
        foreach (var o in Host.Widgets) if (o != w) occ.Add(new Rect(o.curL, o.curT, m.CellW, m.CellH));
        foreach (var d in items.Values) occ.Add(new Rect(d.CurL, d.CurT, m.CellW, m.CellH));
        return g.Pick(want, occ);
    }
    public void ApplyMetrics(bool force)
    {
        bool ch = Metrics.Refresh(Host.Settings);
        if (!ch && !force) return;
        ApplyStatic(); EnsureHook();
        foreach (var w in Host.Widgets) w.ApplyMetrics();
        foreach (var d in items.Values) d.ApplyMetrics();
        if (surface != null) surface.Fit(); Reflow(!Active);
        PlaceAll();
    }
    void ApplySettings()
    {
        var ns = Store.LoadSettings(); Host.Settings = ns; Motion.Apply(ns);
        try { GlideHost.ApplyFromSettings(); } catch { }
        bool sizeCh = ns.widgetSize != lastSize || ns.widgetCustom != lastCustom; lastSize = ns.widgetSize; lastCustom = ns.widgetCustom;
        bool want = ns.hostMode && ns.takeover;
        if (want && !Active) Enable(); else if (!want && Active) Disable();
        if (sizeCh) ApplyMetrics(true);
        try { DayNight.SettingsChanged(); } catch { }
        try { AutoFile.SettingsChanged(); } catch { }
        try { RefreshTheme(); } catch { }
    }

    public void RefreshTheme()
    {
        try { foreach (var d in items.Values) { try { d.ApplyMetrics(); } catch { } } } catch { }
        try { foreach (var w in Host.Widgets) { try { w.Refresh(w.Cfg); } catch { } } } catch { }
    }

    public static bool DesktopReady()
    {
        try { return Native.FindWindow("Shell_TrayWnd", null) != IntPtr.Zero && LvReader.DefView() != IntPtr.Zero; } catch { return false; }
    }
    // wait for Explorer's desktop after login (the Run entry can start us before DefView exists), then apply takeover with the saved settings
    public void EnableWhenReady()
    {
        if (Active) return;
        if (DesktopReady()) { Enable(); return; }
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; int n = 0;
        t.Tick += (s, e) =>
        {
            n++;
            if (DesktopReady() || n >= 40) { t.Stop(); if (!Active) Enable(); }
        };
        t.Start();
    }
    // ---- takeover on / off
    void LoadSaved()
    {
        saved.Clear();
        try { if (File.Exists(SaveFile)) { var d = js.Deserialize<Dictionary<string, double[]>>(File.ReadAllText(SaveFile)); if (d != null) { double[] sg; bool ok = d.TryGetValue("__sig", out sg) && sg.Length == 3 && sg.SequenceEqual(Sig()); if (ok) foreach (var kv in d) if (kv.Key != "__sig" && kv.Value != null && kv.Value.Length == 2) saved[kv.Key] = kv.Value; } } } catch { }
    }
    double[] Sig() { return new[] { Math.Round(Metrics.M.CellW), Math.Round(Metrics.M.CellH), Math.Round(Metrics.M.Icon) }; }
    void SaveSaved() { if (!Active) return; try { var d = new Dictionary<string, double[]>(saved); d["__sig"] = Sig(); Store.WriteAtomic(SaveFile, js.Serialize(d)); }   /* v0.13.6 one-step save: the desktop icon layout survives a crash mid-save */ catch { } }
    public void Enable()
    {
        if (Active) return;
        try
        {
            var list = DeskItems.Enumerate(); ReadLv(); LoadSaved();
            var byName = new Dictionary<string, Rect>(); foreach (var l in lv) if (!byName.ContainsKey(l.Name)) byName[l.Name] = l.Cell;
            surface = new DesktopSurface(this);
            Active = true;
            foreach (var it in list)
            {
                var w = new DeskWidget(this, it); items[it.Key] = w;
                double[] sp;
                if (saved.TryGetValue(it.Key, out sp)) { w.CurL = sp[0]; w.CurT = sp[1]; w.HasPos = true; }
                else if (byName.ContainsKey(it.Name)) { var c = byName[it.Name]; w.CurL = c.Left; w.CurT = c.Top; w.HasPos = true; }
            }
            Reflow(false);
            surface.Show();
            foreach (var w in items.Values) { w.Apply(); w.Show(); }
            PlaceAll();
            if (Take.Hide()) Take.StartGuard(); else { File.AppendAllText(System.IO.Path.Combine(Store.Dir, "takeover.log"), DateTime.Now + " hide failed: " + Take.LastError + Environment.NewLine); Disable(); return; }
            StartWatchers();
            PlaceAll();
            DeskMouse.DesktopMenuOn = true;
            // after login Explorer, the taskbar and the monitors keep settling for a while: lay out again from the saved spots (nothing is re-saved)
            foreach (var sec in new[] { 4, 15, 40 })
            {
                var st2 = new DispatcherTimer { Interval = TimeSpan.FromSeconds(sec) };
                st2.Tick += (s, e) => { st2.Stop(); try { if (Active) { ReadLv(); Reflow(false); PlaceAll(); } } catch { } };
                st2.Start();
            }
        }
        catch (Exception ex) { try { File.AppendAllText(System.IO.Path.Combine(Store.Dir, "takeover.log"), DateTime.Now + " enable: " + ex + Environment.NewLine); } catch { } Disable(); }
    }
    // Game Mode: the Desktop folder watchers rest while a game runs; waking up syncs once
    public void PauseWatchers(bool on)
    {
        foreach (var w in new[] { f1, f2 }) { try { if (w != null) w.EnableRaisingEvents = !on; } catch { } }
        if (!on && Active) { try { Sync(); } catch { } }
    }
    public void Disable()
    {
        StopWatchers();
        BandCancel(); sel.Clear(); DeskMouse.SelActive = false;
        if (band != null) { try { band.Close(); } catch { } band = null; }
        foreach (var w in items.Values) { try { w.Close(); } catch { } }
        items.Clear();
        DeskMouse.DesktopMenuOn = false;
        if (surface != null) { try { surface.Close(); } catch { } if (DesktopSurface.Current == surface) DesktopSurface.Current = null; surface = null; }
        Active = false;
        Take.Restore();
        var vt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) }; vt.Tick += (s, e) => { vt.Stop(); if (!Active) Take.Restore(); }; vt.Start();
        ReadLv(); Reflow(false); PlaceAll();
        Native.Trim();
    }
    void StartWatchers()
    {
        var d = Host.App.Dispatcher;
        syncT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; syncT.Tick += (s, e) => { syncT.Stop(); Sync(); };
        Action poke = () => d.BeginInvoke(new Action(() => { syncT.Stop(); syncT.Start(); }));
        var dirs = new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) };
        FileSystemWatcher[] fw = new FileSystemWatcher[2];
        for (int i = 0; i < 2; i++)
        {
            if (!Directory.Exists(dirs[i])) continue;
            var f = new FileSystemWatcher(dirs[i]) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Attributes, IncludeSubdirectories = false, EnableRaisingEvents = true };
            f.Created += (s, e) => poke(); f.Deleted += (s, e) => poke(); f.Changed += (s, e) => poke();
            f.Renamed += (s, e) => d.BeginInvoke(new Action(() =>
            {
                DeskWidget o; string ok = e.OldFullPath.ToLowerInvariant();
                if (items.TryGetValue(ok, out o)) saved[e.FullPath.ToLowerInvariant()] = new[] { o.CurL, o.CurT };
                syncT.Stop(); syncT.Start();
            }));
            fw[i] = f;
        }
        f1 = fw[0]; f2 = fw[1];
    }
    void StopWatchers()
    {
        if (syncT != null) syncT.Stop();
        if (f1 != null) { f1.EnableRaisingEvents = false; f1.Dispose(); f1 = null; }
        if (f2 != null) { f2.EnableRaisingEvents = false; f2.Dispose(); f2 = null; }
    }
    public void NoteDropPos() { Native.POINT p; Native.GetCursorPos(out p); dropPos = new Point(p.x, p.y); dropAt = DateTime.Now; }
    public void Sync()
    {
        if (!Active) return;
        try
        {
            var list = DeskItems.Enumerate(); var keys = new HashSet<string>(list.Select(x => x.Key));
            foreach (var k in items.Keys.ToList()) if (!keys.Contains(k)) { try { items[k].Close(); } catch { } items.Remove(k); saved.Remove(k); }
            sel.Retain(items.Keys.Concat(Host.Widgets.Select(x => DeskSel.FKey(x.Cfg.id)))); ApplySel();   // also refreshes the highlight on app folders (widgets come and go)
            var g = Grid(); var m = Metrics.M; bool added = false;
            foreach (var it in list)
            {
                DeskWidget ex;
                if (items.TryGetValue(it.Key, out ex)) { if (ex.Item.Name != it.Name) ex.SetName(it.Name); continue; }
                var w = new DeskWidget(this, it); items[it.Key] = w; added = true;
                var occ = new List<Rect>();
                foreach (var o in Host.Widgets) occ.Add(new Rect(o.curL, o.curT, m.CellW, m.CellH));
                foreach (var o in items.Values) if (o != w && o.HasPos) occ.Add(new Rect(o.CurL, o.CurT, m.CellW, m.CellH));
                Point p; double[] sp;
                if (saved.TryGetValue(it.Key, out sp)) p = g.Pick(new Rect(sp[0], sp[1], m.CellW, m.CellH), occ);
                else if (dropPos.HasValue && (DateTime.Now - dropAt).TotalSeconds < 10) { var dp = dropPos.Value; p = g.Pick(new Rect(dp.X - m.CellW / 2, dp.Y - m.CellH / 2, m.CellW, m.CellH), occ); dropPos = null; }
                else p = g.FirstFree(occ);
                w.SetPos(p.X, p.Y); saved[it.Key] = new[] { p.X, p.Y };
                w.Show();
            }
            if (added) { SaveSaved(); PlaceAll(); }
        }
        catch { }
    }
    public void DragFinished() { Host.App.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { syncT.Stop(); syncT.Start(); })); }
    public void RepositionFromDrop(string key, List<string> group)
    {
        DeskWidget w; if (!items.TryGetValue(key, out w)) return;
        Native.POINT cp; Native.GetCursorPos(out cp); var m = Metrics.M;
        MoveGroupTo(key, group ?? new List<string>(), new Rect(cp.x - m.CellW / 2, cp.y - m.CellH / 2, m.CellW, m.CellH), false);
    }

    // ---- rubber-band multi-select (physical px from the mouse hook; nothing is ever consumed or injected)
    void ApplySel()
    {
        foreach (var kv in items) kv.Value.Selected = sel.Contains(kv.Key);
        foreach (var fw in Host.Widgets) fw.Selected = sel.Contains(DeskSel.FKey(fw.Cfg.id));
        DeskMouse.SelActive = sel.Count > 0;
    }
    public void ClearSel() { if (sel.Count == 0) return; sel.Clear(); ApplySel(); }
    List<DeskWidget> SelectedWidgets()
    {
        return sel.Keys.Where(k => items.ContainsKey(k)).Select(k => items[k]).OrderBy(x => x.CurL).ThenBy(x => x.CurT).ToList();
    }
    Widget FolderOf(string key) { return DeskSel.IsFolderKey(key) ? Host.Widgets.FirstOrDefault(x => DeskSel.FKey(x.Cfg.id) == key) : null; }
    List<Widget> SelectedFolders()
    {
        return sel.Keys.Select(FolderOf).Where(x => x != null).OrderBy(x => x.curL).ThenBy(x => x.curT).ToList();
    }
    Rect CellOf(string key)
    {
        var m = Metrics.M; DeskWidget d; if (items.TryGetValue(key, out d)) return d.CellRect;
        var f = FolderOf(key); return f != null ? new Rect(f.curL, f.curT, m.CellW, m.CellH) : Rect.Empty;
    }
    bool Alive(string key) { return items.ContainsKey(key) || FolderOf(key) != null; }
    // place one member of a moved group (desktop icon or app folder); the anchor lands at once, the others glide
    void PlaceMember(string key, Point p, bool anchor)
    {
        DeskWidget d;
        if (items.TryGetValue(key, out d)) { if (anchor) d.SetPos(p.X, p.Y); else d.SmoothTo(p.X, p.Y); saved[key] = new[] { p.X, p.Y }; return; }
        var f = FolderOf(key); if (f == null) return;
        if (anchor) f.SetPos(p.X, p.Y); else f.SmoothTo(p.X, p.Y);
        f.Cfg.hasPos = true; f.Cfg.px = p.X; f.Cfg.py = p.Y; try { Store.SaveJson(f.Cfg); } catch { }
    }
    // move a group (icons + app folders) so that the anchor lands on the wanted cell; relative offsets kept, snapped to free grid cells, no overlaps, both monitors
    void MoveGroupTo(string anchor, List<string> members, Rect anchorWant, bool refresh)
    {
        if (refresh) ReadLv();
        var g = Grid(); var m = Metrics.M; var occ = Occupied();
        var order = new List<string> { anchor }; foreach (var k in members) if (k != anchor && Alive(k) && !order.Contains(k)) order.Add(k);
        var inGroup = new HashSet<string>(order);
        foreach (var o in Host.Widgets) if (!inGroup.Contains(DeskSel.FKey(o.Cfg.id))) occ.Add(new Rect(o.curL, o.curT, m.CellW, m.CellH));
        foreach (var o in items.Values) if (!inGroup.Contains(o.Item.Key)) occ.Add(new Rect(o.CurL, o.CurT, m.CellW, m.CellH));
        var cur = new Dictionary<string, Rect>(); foreach (var k in order) cur[k] = CellOf(k);
        var res = DeskSel.GroupMove(g, order, cur, new Point(anchorWant.X, anchorWant.Y), occ);
        foreach (var kv in res) PlaceMember(kv.Key, kv.Value, kv.Key == anchor);
        SaveSaved();
    }
    // ---- app-folder widgets in the selection
    public void ToggleFolderSel(Widget w)
    {
        if (!Active) { Host.Open(w.Cfg.id); return; }   // no desktop selection outside takeover: behave like a normal click
        sel.Toggle(DeskSel.FKey(w.Cfg.id)); ApplySel();
        if (sel.Count > 0) FocusDesktop();
    }
    public bool FolderSelMenu(Widget w)
    {
        string k = DeskSel.FKey(w.Cfg.id);
        if (sel.Count > 1 && sel.Contains(k)) { SelectionMenu(); return true; }
        if (sel.Count > 0 && !sel.Contains(k)) ClearSel();
        return false;
    }
    bool FolderInMultiSel(Widget w) { return sel.Count > 1 && sel.Contains(DeskSel.FKey(w.Cfg.id)); }
    public List<Widget> FolderDragGroup(Widget w)
    {
        if (FolderInMultiSel(w)) { var l = SelectedFolders(); l.Remove(w); return l; }
        if (sel.Count > 0 && !sel.Contains(DeskSel.FKey(w.Cfg.id))) ClearSel();
        return new List<Widget>();
    }
    public List<DeskWidget> FolderDragItems(Widget w) { return FolderInMultiSel(w) ? SelectedWidgets() : new List<DeskWidget>(); }
    public List<Widget> DragGroupFolders(DeskWidget w)
    {
        return sel.Contains(w.Item.Key) && sel.Count > 1 ? SelectedFolders() : new List<Widget>();
    }
    // a dragged app folder released over another app folder: only possible for a group; returns that target (not part of the group) or null
    Widget FolderUnder(Widget dragged, List<Widget> grpW, Rect want)
    {
        var c = new Point(want.Left + want.Width / 2, want.Top + want.Height / 2);
        foreach (var o in Host.Widgets)
        {
            if (o == dragged || grpW.Contains(o)) continue;
            if (new Rect(o.curL, o.curT, Metrics.M.CellW, Metrics.M.CellH).Contains(c)) return o;
        }
        return null;
    }
    // move regular desktop items into an app folder (app folders are never moved into a folder)
    int MoveItemsInto(FolderCfg f, IEnumerable<DeskWidget> its)
    {
        int nb = BinInto(f, its.Where(x => x != null).Select(x => x.Item));
        var paths = DeskSel.MovablePaths(its.Where(x => x != null).Select(x => x.Item), f.dir);
        if (!string.IsNullOrEmpty(f.dir)) paths = paths.Where(p => !string.Equals(p.TrimEnd('\\'), f.dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)).ToList();
        if (paths.Count == 0) return nb;
        var added = Items.AddPaths(f, paths);   // refuses app folders / the folder itself
        if (added.Count > 0) { try { Store.Regenerate(f); } catch { } Host.FolderChanged(f); }
        return added.Count + nb;
    }
    // v0.13.2: the Recycle Bin tile dropped on a folder becomes a real shortcut inside it (and leaves the desktop); nothing is moved or deleted
    int BinInto(FolderCfg f, IEnumerable<DeskItem> its)
    {
        if (!its.Any(x => x != null && x.Special && string.Equals(x.Path, RecycleBin.Clsid, StringComparison.OrdinalIgnoreCase))) return 0;
        if (!RecycleBin.AddToFolder(f)) return 0;
        binInF = true; var nf = Store.Load(f.id) ?? f; try { Store.Regenerate(nf); } catch { } Host.FolderChanged(nf);
        return 1;
    }
    public int DropGroupOnFolder(FolderCfg f, string anchor, List<string> group)
    {
        var its = DeskSel.GroupItemKeys(anchor, group).Select(k => { DeskWidget d; return items.TryGetValue(k, out d) ? d : null; }).Where(x => x != null);
        int n = MoveItemsInto(f, its);
        foreach (var k in group ?? new List<string>())
        {
            if (!DeskSel.IsFolderKey(k)) continue;
            string id = DeskSel.FolderIdOf(k);
            var moving = Store.Load(id);
            if (moving != null && Nest.MoveInto(moving, f)) n++;
        }
        if (anchor != null && DeskSel.IsFolderKey(anchor))
        {
            var moving = Store.Load(DeskSel.FolderIdOf(anchor));
            if (moving != null && Nest.MoveInto(moving, f)) n++;
        }
        ClearSel(); Sync();
        return n;
    }
    public void EndFolderGroupDrag(Widget anchor, Rect want, List<Widget> grpW, List<DeskWidget> grpD)
    {
        try
        {
            ReadLv();
            var target = FolderUnder(anchor, grpW, want);
            if (target != null)
            {   // dropped on another app folder: regular items move in, and dragged app folders nest when that cannot cycle
                int n = MoveItemsInto(target.Cfg, grpD);
                foreach (var fw in grpW.Concat(new[] { anchor }))
                {
                    if (fw == null || fw.Cfg == null || fw == target) continue;
                    if (Nest.MoveInto(fw.Cfg, target.Cfg)) n++;
                }
                if (n > 0) { target.Flash(); try { Host.ReloadNow(); } catch { } }
                ClearSel(); Sync();
                return;
            }
            var members = grpW.Select(x => DeskSel.FKey(x.Cfg.id)).Concat(grpD.Select(x => x.Item.Key)).ToList();
            MoveGroupTo(DeskSel.FKey(anchor.Cfg.id), members, want, false);
        }
        catch (Exception ex) { try { Crash.Log("folder group drag", ex); } catch { } }
    }
    public void ToggleSel(DeskWidget w)
    {
        sel.Toggle(w.Item.Key); ApplySel();
        if (sel.Count > 0) FocusDesktop();   // like clicking a desktop icon in Windows: Esc / Delete now reach the desktop (and so this selection)
    }
    // the desktop gets keyboard focus the way a click on it would (we are handling that very click, so Windows allows it); never touches other apps' windows
    static void FocusDesktop()
    {
        try { IntPtr pm = Native.FindWindow("Progman", null); if (pm != IntPtr.Zero) Native.SetForegroundWindow(pm); } catch { }
    }
    // the group a drag carries: the whole selection when the pressed icon is part of it, otherwise just that icon (and the old selection is dropped)
    public List<DeskWidget> DragGroup(DeskWidget w)
    {
        if (sel.Contains(w.Item.Key) && sel.Count > 1) { var l = SelectedWidgets(); l.Remove(w); l.Insert(0, w); return l; }
        if (sel.Count > 0 && !sel.Contains(w.Item.Key)) ClearSel();
        return new List<DeskWidget> { w };
    }
    void BandDown(int x, int y)
    {
        downOn = true; downX = x; downY = y; bandCtrl = DeskSel.CtrlDown();
        bandBase = bandCtrl ? new HashSet<string>(sel.Keys) : new HashSet<string>();
    }
    void BandMove(int x, int y)
    {
        if (!downOn) return;
        if (!banding)
        {
            if (!DeskSel.Past(downX, downY, x, y, DeskSel.Threshold)) return;
            if (!DeskSel.LeftDown()) { downOn = false; return; }
            banding = true; bandScale = Glass.Dpi();
            if (!bandCtrl) ClearSel();
            if (band == null) band = new BandWindow(Gfx.Parse(Host.Settings.accent));
            if (!band.IsVisible) band.Show();   // still parked off-screen (-20000) until it sits in the desktop layer
            PlaceBand();
        }
        var r = DeskSel.Norm(new Point(downX, downY), new Point(x, y)); double s = bandScale;
        band.SetPx((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, s);
        var cells = items.Select(kv => new KeyValuePair<string, Rect>(kv.Key, new Rect(kv.Value.CurL * s, kv.Value.CurT * s, Metrics.M.CellW * s, Metrics.M.CellH * s)))
            .Concat(Host.Widgets.Select(fw => new KeyValuePair<string, Rect>(DeskSel.FKey(fw.Cfg.id), new Rect(fw.curL * s, fw.curT * s, Metrics.M.CellW * s, Metrics.M.CellH * s)))).ToList();   // app folders too
        var want = DeskSel.Union(bandBase, DeskSel.Hit(r, cells));
        if (want.Count != sel.Count || want.Any(k => !sel.Contains(k))) { sel.Set(want); ApplySel(); }
    }
    void BandUp(int x, int y)
    {
        if (!downOn) return;
        if (banding) { BandMove(x, y); downOn = false; BandCancel(); return; }
        downOn = false;
        if (!bandCtrl) ClearSel();   // a plain click on the empty desktop clears the selection
    }
    void BandCancel()
    {
        downOn = false; if (!banding) return; banding = false;
        if (band != null) { try { band.SetPx(-20000, 0, 1, 1, bandScale); band.Hide(); } catch { } }
    }
    // just above the highest of our desktop-layer windows: over the icons, still under every app
    void PlaceBand()
    {
        try
        {
            IntPtr bh = band.Hwnd; if (bh == IntPtr.Zero || surface == null) return;
            IntPtr top = new WindowInteropHelper(surface).Handle; if (top == IntPtr.Zero) return;
            for (int i = 0; i < 600; i++) { IntPtr p = Native.GetWindow(top, 3); if (p == IntPtr.Zero || p == bh || !IsOurs(p)) break; top = p; }
            PlaceAbove(bh, top);
        }
        catch { }
    }
    void KeyAct(int a)
    {
        if (a == 1) { BandCancel(); ClearSel(); }
        else if (a == 2 && !banding) RecycleSelection();
    }
    DeskItem ItemOf(string k) { DeskWidget d; return items.TryGetValue(k, out d) ? d.Item : null; }
    // Delete / menu on the selection: regular items go to the Recycle Bin (undoable, never permanent); app folders are removed the safe way
    // (everything inside goes back to the desktop, nothing is deleted) - exactly like their own "delete folder" action
    void RecycleSelection()
    {
        if (delBusy) return;
        List<string> rec, afs; DeskSel.SplitDelete(sel.Keys, ItemOf, out rec, out afs);
        var folders = afs.Select(FolderOf).Where(x => x != null).ToList();
        if (rec.Count == 0 && folders.Count == 0) return;
        if (folders.Count == 0 && rec.Count == 1) { ClearSel(); DeleteItem(items[rec[0]].Item); return; }   // same confirmation as the single-item menu
        if (folders.Count == 1 && rec.Count == 0)
        {   // same confirmation as the single app-folder menu
            delBusy = true;
            try
            {
                var f = folders[0].Cfg;
                int r1 = Dlg.Show(null, L.T("מחיקת תיקייה"), FolderWindow.DeleteText(f.name), new[] { L.T("מחק"), L.T("ביטול") }, -1, 0);
                if (r1 != 0) return;
                Host.DeleteFolderQuiet(f); ClearSel(); Host.ReloadNow(); Sync();
            }
            finally { delBusy = false; }
            return;
        }
        delBusy = true;
        try
        {
            string msg;
            if (folders.Count == 0)
            {
                int r = Dlg.Show(null, L.T("העברה לסל המיחזור"), string.Format(L.T("להעביר {0} פריטים לסל המיחזור?\nאפשר לשחזר אותם משם."), rec.Count), new[] { L.T("העבר לסל המיחזור"), L.T("ביטול") }, -1, 0);
                if (r != 0) return;
            }
            else
            {
                msg = string.Format(L.T("למחוק את {0} הפריטים שנבחרו?"), rec.Count + folders.Count);
                if (rec.Count > 0) msg += "\n" + L.T("קבצים וקיצורים יועברו לסל המיחזור.");
                msg += "\n" + string.Format(L.T("תיקיות אפליקציות ({0}) יימחקו יחד עם קיצורי הדרך שבתוכן (לסל המיחזור). קבצים אמיתיים שבתוכן לא יימחקו ויחזרו לשולחן העבודה."), folders.Count);
                int r = Dlg.Show(null, L.T("מחיקת תיקייה"), msg, new[] { L.T("מחק"), L.T("ביטול") }, -1, 0);
                if (r != 0) return;
            }
            if (rec.Count > 0)
            {
                string err = ShellOps.RecycleMany(rec.Select(k => items[k].Item.Path));   // one undoable Recycle Bin operation, never a permanent delete
                if (!string.IsNullOrEmpty(err)) Dlg.Info(null, L.T("המחיקה נכשלה"), L.T("חלק מהפריטים לא הועברו לסל המיחזור:") + " (" + err + ")");
            }
            foreach (var fw in folders) Host.DeleteFolderQuiet(fw.Cfg);
            ClearSel();
            if (folders.Count > 0) Host.ReloadNow();
            Sync();
        }
        finally { delBusy = false; }
    }
    void MoveSelectionToFolder(string folderId)
    {
        var f = Store.Load(folderId); if (f == null) return;
        BinInto(f, SelectedWidgets().Select(g => g.Item));
        var paths = DeskSel.MovablePaths(SelectedWidgets().Select(g => g.Item), f.dir);   // selected app folders are not part of this action
        var added = Items.AddPaths(f, paths);   // also refuses app folders / the folder itself (no nesting)
        if (added.Count > 0) { try { Store.Regenerate(f); } catch { } Host.FolderChanged(f); }
        ClearSel(); Sync();
    }
    void SelectionMenu()
    {
        var group = SelectedWidgets(); var folders = SelectedFolders();
        int n = group.Count(g => !g.Item.Special); var list = new List<MItem>();
        list.Add(new MItem(string.Format(L.T("{0} פריטים נבחרו"), group.Count + folders.Count), "\uE73A", null) { Disabled = true });
        list.Add(MItem.Separator());
        if (n > 0)
        {   // only regular items can be moved into a folder; hidden when the selection is app folders only
            var selIds = new HashSet<string>(folders.Select(x => x.Cfg.id));
            var mv = new MItem(string.Format(L.T("העבר {0} פריטים לתיקייה"), n), "\uE8DE", null) { Sub = new List<MItem>() };
            var all = Store.LoadAll().Where(x => !selIds.Contains(x.id)).ToList();   // a selected app folder is not offered as a target
            foreach (var f in all) { var tf = f; mv.Sub.Add(new MItem(tf.name, "\uE8B7", () => MoveSelectionToFolder(tf.id))); }
            if (all.Count == 0) mv.Sub.Add(new MItem(L.T("אין תיקיות"), "\uE8B7", null) { Disabled = true });
            list.Add(mv);
        }
        if (folders.Count == 0)
            list.Add(new MItem(string.Format(L.T("העבר {0} פריטים לסל המיחזור"), n), "\uE74D", () => RecycleSelection()) { Danger = true, Disabled = n == 0 });
        else
            list.Add(new MItem(string.Format(L.T("מחק {0} פריטים"), n + folders.Count), "\uE74D", () => RecycleSelection()) { Danger = true });
        list.Add(MItem.Separator());
        list.Add(new MItem(L.T("בטל בחירה"), "\uE8E6", () => ClearSel()));
        MenuWindow.Open(list, null);
    }

    // ---- menus
    public void ItemMenu(DeskWidget w)
    {
        if (sel.Count > 1 && sel.Contains(w.Item.Key)) { SelectionMenu(); return; }   // right-click on a multi-selection: one menu for all of it
        if (sel.Count > 0 && !sel.Contains(w.Item.Key)) ClearSel();
        var it = w.Item; var list = new List<MItem>();
        list.Add(new MItem(L.T("פתח"), "\uE8A7", () => w.Launch()));
        if (!it.Special)
        {
            list.Add(new MItem(L.T("שנה שם"), "\uE8AC", () => RenameItem(w)));
            list.Add(new MItem(L.T("מחק"), "\uE74D", () => DeleteItem(it)) { Danger = true });
            var mv = new MItem(L.T("העבר לתיקייה"), "\uE8DE", null) { Sub = new List<MItem>() };
            var all = Store.LoadAll();
            foreach (var f in all) { var tf = f; mv.Sub.Add(new MItem(tf.name, "\uE8B7", () => MoveToFolder(it, tf.id))); }
            if (all.Count == 0) mv.Sub.Add(new MItem(L.T("אין תיקיות"), "\uE8B7", null) { Disabled = true });
            list.Add(mv);
            list.Add(new MItem(L.T("פתח מיקום קובץ"), "\uE838", () => { try { Process.Start("explorer.exe", "/select,\"" + it.Path + "\""); } catch { } }));
            if (it.Dir && string.Equals(System.IO.Path.GetDirectoryName(it.Path), RealFolders.DeskDir, StringComparison.OrdinalIgnoreCase))
                list.Add(new MItem(L.T("הפוך לתיקיית אפליקציות"), "\uE8F4", () => ConvertToApp(w)));
        }
        list.Add(new MItem(L.T("מאפיינים"), "\uE946", () => ShellOps.Properties(it.Special ? it.Parse : it.Path)));
        list.Add(MItem.Separator());
        list.Add(new MItem(L.T("אפשרויות Windows נוספות"), "\uE712", () => ShellOps.ShowNative(it.Special ? it.Parse : it.Path, false)));
        MenuWindow.Open(list, null);
    }
    public void DesktopMenu()
    {
        ClearSel();
        Native.POINT cp; Native.GetCursorPos(out cp);
        var list = new List<MItem>();
        list.Add(Ipc.CreatorItem(null));
        list.Add(MItem.Separator());
        list.Add(new MItem(RecycleBin.Label(RecycleBin.Count(), L.T), "\uE74D", () => RecycleBin.Open()));   // opens it; DeskPods never empties it
        list.Add(new MItem(L.T("רענן"), "\uE72C", () => RefreshAll()));
        list.Add(new MItem(L.T("תיקיית אפליקציות חדשה"), "\uE8F4", () => NewFolderAt(new Point(cp.x, cp.y))));
        list.Add(new MItem(L.T("תיקיית Windows חדשה"), "\uE8B7", () => NewWinFolderAt(new Point(cp.x, cp.y), true)));
        list.Add(new MItem(L.T("תיקייה נעולה חדשה"), LockedVault.LockGlyph, () => NewLockedAt(new Point(cp.x, cp.y))));
        list.Add(new MItem(L.T("הגדרות תצוגה"), "\uE7F4", () => { try { Process.Start(new ProcessStartInfo("ms-settings:display") { UseShellExecute = true }); } catch { } }));
        list.Add(new MItem(L.T("התאמה אישית"), "\uE771", () => { try { Process.Start(new ProcessStartInfo("ms-settings:personalization") { UseShellExecute = true }); } catch { } }));
        list.Add(MItem.Separator());
        list.Add(new MItem(L.T("אפשרויות Windows נוספות"), "\uE712", () => ShellOps.ShowNative(null, true)));
        MenuWindow.Open(list, null);
    }
    public static Action<string, double, double> RememberPos;
    void ConvertToApp(DeskWidget w)
    {
        try
        {
            var c = RealFolders.Convert(w.Item.Path, w.CurL, w.CurT, w.HasPos); if (c == null) return;
            Store.Regenerate(c, true);
            Host.ReloadNow(); Sync(); Reflow(false); PlaceAll();
        }
        catch (Exception ex) { Dlg.Info(null, L.T("תיקיית אפליקציות"), ex.Message); }
    }
    void RefreshAll()
    {
        foreach (var w in items.Values) { try { IconCache.Forget(w.Item.Path); w.LoadIcon(); } catch { } }
        Sync(); Reflow(false); PlaceAll();
    }
    void NewFolderAt(Point where)
    {
        try
        {
            var all = Store.LoadAll(); string bn = L.T("תיקייה חדשה"), nm = bn; int i = 2;
            while (all.Any(f => f.name == nm)) nm = bn + " " + (i++);
            var c = new FolderCfg { id = Guid.NewGuid().ToString("N").Substring(0, 8), name = nm, hasPos = true, px = where.X - Metrics.M.CellW / 2, py = where.Y - Metrics.M.CellH / 2 };
            Store.Regenerate(c);
            Host.ReloadNow(); Reflow(false);
            Host.Open(c.id, true);
        }
        catch (Exception ex) { Dlg.Info(null, L.T("תיקייה חדשה"), ex.Message); }
    }
    void NewLockedAt(Point where)
    {
        try
        {
            var c = LockedUi.Create(null, true, where.X - Metrics.M.CellW / 2, where.Y - Metrics.M.CellH / 2);
            if (c == null) return;
            Host.ReloadNow(); Reflow(false);
            Host.Open(c.id);
        }
        catch (Exception ex) { Dlg.Info(null, L.T("תיקייה נעולה חדשה"), ex.Message); }
    }
    // a regular Windows (file-system) folder in the user's Desktop, placed where the menu was opened, then named right away
    public static string UniqueDesktopFolder()
    {
        string desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), bn = L.T("תיקייה חדשה"), nm = bn; int i = 2;
        while (Directory.Exists(System.IO.Path.Combine(desk, nm)) || File.Exists(System.IO.Path.Combine(desk, nm))) nm = bn + " (" + (i++) + ")";
        return System.IO.Path.Combine(desk, nm);
    }
    public string NewWinFolderAt(Point where, bool rename)
    {
        string p = null;
        try
        {
            p = UniqueDesktopFolder();
            dropPos = where; dropAt = DateTime.Now;
            Directory.CreateDirectory(p);
            if (Active)
            {
                Sync(); Reflow(false); PlaceAll();
                DeskWidget w;
                if (rename && items.TryGetValue(p.ToLowerInvariant(), out w)) Host.App.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => RenameItem(w)));
            }
        }
        catch (Exception ex) { Dlg.Info(null, L.T("תיקיית Windows חדשה"), ex.Message); }
        return p;
    }
    void MoveToFolder(DeskItem it, string folderId)
    {
        var f = Store.Load(folderId); if (f == null) return;
        var added = Items.AddPaths(f, new[] { it.Path });
        if (added.Count > 0) { try { Store.Regenerate(f); } catch { } Host.FolderChanged(f); }
        Sync();
    }
    void DeleteItem(DeskItem it)
    {
        int r = Dlg.Show(null, L.T("העברה לסל המיחזור"), L.T("להעביר את \"") + it.Name + L.T("\" לסל המיחזור?\nאפשר לשחזר אותו משם."), new[] { L.T("העבר לסל המיחזור"), L.T("ביטול") }, -1, 0);
        if (r != 0) return;
        string err = ShellOps.Recycle(it.Path);
        if (!string.IsNullOrEmpty(err)) Dlg.Info(null, L.T("המחיקה נכשלה"), L.T("לא ניתן להעביר את הפריט לסל המיחזור (") + err + ").");
        Sync();
    }
    void RenameItem(DeskWidget w)
    {
        var it = w.Item; string dir = System.IO.Path.GetDirectoryName(it.Path), ext = it.IsLnk ? System.IO.Path.GetExtension(it.Path) : "";
        string cur = it.IsLnk ? System.IO.Path.GetFileNameWithoutExtension(it.Path) : System.IO.Path.GetFileName(it.Path);
        string nn = Dlg.Prompt(null, L.T("שנה שם"), L.T("שם חדש עבור \"") + it.Name + "\":", cur);
        if (nn == null) return; nn = nn.Trim();
        if (nn.Length == 0 || nn == cur) return;
        if (nn.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0) { Dlg.Info(null, L.T("שנה שם"), L.T("השם מכיל תווים לא חוקיים.")); return; }
        string np = System.IO.Path.Combine(dir, nn + ext);
        if (File.Exists(np) || Directory.Exists(np)) { Dlg.Info(null, L.T("שנה שם"), L.T("כבר קיים פריט בשם הזה.")); return; }
        try
        {
            saved[np.ToLowerInvariant()] = new[] { w.CurL, w.CurT };
            if (it.Dir) Directory.Move(it.Path, np); else File.Move(it.Path, np);
        }
        catch (Exception ex) { Dlg.Info(null, L.T("שנה שם"), ex.Message); }
        Sync();
    }
}