using System.Diagnostics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// ---------------------------------------------------------------- shared glass helpers
static class Glass
{
    public static bool Offscreen;
    public static readonly FontFamily Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
    public static readonly FontFamily Ui = new FontFamily("Segoe UI");
    static readonly Dictionary<string, FontFamily> faces = new Dictionary<string, FontFamily>(StringComparer.Ordinal);
    // one FontFamily per face for the life of the process. Constructing one per tile / per glyph walks the font list again.
    public static FontFamily Face(string name)
    {
        if (string.IsNullOrEmpty(name) || name == "Segoe UI") return Ui;
        if (name == "Segoe Fluent Icons, Segoe MDL2 Assets") return Icons;
        FontFamily f; lock (faces) { if (faces.TryGetValue(name, out f)) return f; f = new FontFamily(name); faces[name] = f; return f; }
    }
    public static readonly Color Red = Color.FromRgb(0xFF, 0x45, 0x3A);
    public static double Dpi() { using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96.0; }
    public static BitmapSource Capture(int x, int y, int w, int h)
    {
        try
        {
            using (var bmp = new System.Drawing.Bitmap(Math.Max(1, w), Math.Max(1, h)))
            {
                using (var g = System.Drawing.Graphics.FromImage(bmp)) g.CopyFromScreen(x, y, 0, 0, new System.Drawing.Size(bmp.Width, bmp.Height));
                return Gfx.ToSource(bmp);
            }
        }
        catch { return null; }
    }
    public static IEasingFunction Spring() { return Motion.Spring; }
    public static IEasingFunction Smooth() { return Motion.Out; }
    public static void To(IAnimatable t, DependencyProperty p, double dest, int ms, IEasingFunction e) { Motion.To(t, p, dest, ms, e); }
    public static void From(IAnimatable t, DependencyProperty p, double from, double dest, int ms, IEasingFunction e) { Motion.From(t, p, from, dest, ms, e); }
    // rounded frosted-glass panel; snap = screen snapshot (DIP offset sx,sy relative to the panel, size sw x sh) that gets blurred behind the tint
    public static Grid Frost(double w, double h, double r, BitmapSource snap, double sx, double sy, double sw, double sh)
    {
        var outer = new Grid { Width = w, Height = h };
        outer.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(r), Background = new SolidColorBrush(Color.FromArgb(0x50, 0, 0, 0)),
            Effect = new DropShadowEffect { BlurRadius = 36, ShadowDepth = 12, Direction = 270, Opacity = 0.55, Color = Colors.Black }
        });
        var inner = new Grid { Clip = new RectangleGeometry(new Rect(0, 0, w, h), r, r) };
        if (snap != null)
        {
            var cv = new Canvas();
            var im = new System.Windows.Controls.Image
            {
                Source = snap, Width = sw, Height = sh, Stretch = Stretch.Fill,
                Effect = new BlurEffect { Radius = 24, KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Quality }
            };
            Canvas.SetLeft(im, sx); Canvas.SetTop(im, sy); cv.Children.Add(im); inner.Children.Add(cv);
        }
        byte a1 = snap != null ? (byte)0xC4 : (byte)0xF4, a2 = snap != null ? (byte)0xD2 : (byte)0xF8;
        inner.Children.Add(new Border { Background = new LinearGradientBrush(Color.FromArgb(a1, Theme.FrostTop.R, Theme.FrostTop.G, Theme.FrostTop.B), Color.FromArgb(a2, Theme.FrostBot.R, Theme.FrostBot.G, Theme.FrostBot.B), 90) });
        inner.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(r), BorderThickness = new Thickness(1.2), IsHitTestVisible = false,
            BorderBrush = new LinearGradientBrush(Theme.Day ? Color.FromArgb(0x58, 0x1C, 0x1C, 0x22) : Color.FromArgb(0x58, 255, 255, 255), Theme.Day ? Color.FromArgb(0x16, 0x1C, 0x1C, 0x22) : Color.FromArgb(0x16, 255, 255, 255), 90)
        });
        outer.Children.Add(inner);
        return outer;
    }
}

// ---------------------------------------------------------------- drag visual: the real icon follows the cursor
class DragGhost : Window
{
    readonly ScaleTransform sc = new ScaleTransform(1, 1);
    readonly RotateTransform rot = new RotateTransform(0);
    readonly Border badge; readonly TextBlock badgeTb;
    readonly double dpi; double ang, gx, gy; Native.POINT last; readonly long t0 = Stopwatch.GetTimestamp(); long lastTs; bool ended, hooked;
    readonly Grid holder;
    readonly Color accent;
    readonly bool tilt, show, settle; readonly double tau;
    public bool Shown { get { return show; } }

    public DragGhost(ImageSource icon, double size)
    {
        var cs = Store.LoadSettings(); show = cs.dragGhost && !GameMode.Lite; tilt = cs.dragTilt; settle = cs.dragSettle; tau = Fx.Tau(cs);
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; Topmost = true;
        ShowActivated = false; ResizeMode = ResizeMode.NoResize; IsHitTestVisible = false;
        dpi = Glass.Dpi(); accent = Gfx.Parse(Store.LoadSettings().accent);
        double box = size + 100; Width = box; Height = box;
        holder = new Grid { Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(0.5, 0.5), IsHitTestVisible = false };
        var tg = new TransformGroup(); tg.Children.Add(sc); tg.Children.Add(rot); holder.RenderTransform = tg;
        var img = new System.Windows.Controls.Image
        {
            Source = icon, Stretch = Stretch.Uniform,
            Effect = tilt ? new DropShadowEffect { BlurRadius = 30, ShadowDepth = 16, Direction = 270, Opacity = 0.6 } : null
        };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        holder.Children.Add(img);
        badgeTb = new TextBlock { Foreground = Brushes.White, FontFamily = Glass.Ui, FontSize = 17, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        badge = new Border
        {
            Width = 30, Height = 30, CornerRadius = new CornerRadius(15), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, -10, -10, 0), Opacity = 0, Child = badgeTb, IsHitTestVisible = false,
            Effect = new DropShadowEffect { BlurRadius = 10, ShadowDepth = 2, Opacity = 0.6 }
        };
        holder.Children.Add(badge);
        Content = new Grid { Children = { holder }, IsHitTestVisible = false };
        SourceInitialized += (s, e) =>
        {
            var h = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            int ex = Native.GetWindowLong(h, -20); Native.SetWindowLong(h, -20, ex | 0x20 | 0x80 | 0x08000000);   // TRANSPARENT | TOOLWINDOW | NOACTIVATE
        };
        Motion.Cache(holder);
        Closed += (s, e) => Unhook();
    }
    // position: on the vsync pump (every displayed frame); tilt / wobble: on WPF's own frames
    IntPtr hwnd; Action mover; double pgx, pgy; long pTs;
    void Hook()
    {
        if (hooked) return; hooked = true; Motion.Pace(true); CompositionTarget.Rendering += OnRender;
        hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle; pgx = gx; pgy = gy; pTs = 0;
        double w2 = Width / 2, h2 = Height / 2;
        mover = () =>
        {
            if (ended || hwnd == IntPtr.Zero) return;
            Native.POINT p; Native.GetCursorPos(out p); long now = Stopwatch.GetTimestamp();
            double dt = pTs == 0 ? 0.007 : Math.Min(0.05, (now - pTs) / (double)Stopwatch.Frequency); pTs = now;
            double k = 1 - Math.Exp(-dt / tau);
            pgx += (p.x / dpi - w2 - pgx) * k; pgy += (p.y / dpi - h2 - pgy) * k;
            VsyncPump.SetWindowPos(hwnd, IntPtr.Zero, (int)Math.Round(pgx * dpi), (int)Math.Round(pgy * dpi), 0, 0, VsyncPump.MoveFlags);
        };
        VsyncPump.Add(mover);
    }
    void Unhook() { if (hooked) { hooked = false; CompositionTarget.Rendering -= OnRender; Motion.Pace(false); if (mover != null) { VsyncPump.Remove(mover); mover = null; } } }
    long lastR;
    void OnRender(object s, EventArgs e)
    {
        long n = Stopwatch.GetTimestamp();
        lastR = n; Tick();
    }
    void Tick()
    {
        Native.POINT p; Native.GetCursorPos(out p);
        long now = Stopwatch.GetTimestamp();
        double dt = lastTs == 0 ? 0.016 : Math.Min(0.05, (now - lastTs) / (double)Stopwatch.Frequency);
        lastTs = now;
        double tx = p.x / dpi - Width / 2, ty = p.y / dpi - Height / 2;
        // tight time-based follow (~16ms lag) so 60Hz and 144Hz feel the same
        double k = 1 - Math.Exp(-dt / tau);
        gx += (tx - gx) * k; gy += (ty - gy) * k;   // (the window itself is moved by the vsync pump)
        double vx = (p.x - last.x) / dpi / Math.Max(dt, 0.001) * 0.016; last = p;
        double target = Math.Max(-12, Math.Min(12, vx * 1.1));
        ang += (target - ang) * (1 - Math.Exp(-dt / 0.05));
        double age = (now - t0) / (double)Stopwatch.Frequency;
        double wob = 0.9 * Math.Sin(age * 9) * Math.Exp(-age * 2.8);
        rot.Angle = tilt ? ang + wob : 0;
    }
    public void Begin()
    {
        Native.GetCursorPos(out last); lastTs = 0;
        gx = last.x / dpi - Width / 2; gy = last.y / dpi - Height / 2;
        if (!show) return;   // "רוח רפאים" off: the normal Windows drag cursor only
        Native.MoveTo(this, gx, gy); Opacity = 0; Show();
        Motion.From(this, OpacityProperty, 0, 0.97, 90, Motion.Out);
        Motion.From(sc, ScaleTransform.ScaleXProperty, 0.82, 1.14, 380, settle ? Motion.Spring : Motion.Out);
        Motion.From(sc, ScaleTransform.ScaleYProperty, 0.82, 1.14, 380, settle ? Motion.Spring : Motion.Out);
        Hook();
    }
    // multi-select drag: an accent pill with the number of dragged items (bottom-left of the icon)
    public void ShowCount(int n)
    {
        if (n < 2) return;
        holder.Children.Add(new Border
        {
            MinWidth = 28, Height = 26, CornerRadius = new CornerRadius(13), Padding = new Thickness(7, 0, 7, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(-10, 0, 0, -8), IsHitTestVisible = false, Background = new SolidColorBrush(accent), BorderBrush = new SolidColorBrush(Color.FromArgb(0x90, 255, 255, 255)), BorderThickness = new Thickness(1.2),
            Effect = new DropShadowEffect { BlurRadius = 10, ShadowDepth = 2, Opacity = 0.6 },
            Child = new TextBlock { Text = n.ToString(), Foreground = Brushes.White, FontFamily = Glass.Ui, FontSize = 14, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        });
    }
    public void SetEffect(DragDropEffects e)
    {
        if (ended) return;
        if (e == DragDropEffects.None) { badgeTb.Text = "\u2715"; badge.Background = new SolidColorBrush(Glass.Red); Glass.To(badge, OpacityProperty, 1, 120, null); }
        else if ((e & DragDropEffects.Copy) != 0 && (e & DragDropEffects.Move) == 0) { badgeTb.Text = "+"; badge.Background = new SolidColorBrush(accent); Glass.To(badge, OpacityProperty, 1, 120, null); }
        else Glass.To(badge, OpacityProperty, 0, 120, null);
    }
    public void End()
    {
        if (ended) return; ended = true; Unhook();
        if (!show) { try { Close(); } catch { } return; }
        Glass.To(sc, ScaleTransform.ScaleXProperty, 0.7, 140, Glass.Smooth()); Glass.To(sc, ScaleTransform.ScaleYProperty, 0.7, 140, Glass.Smooth());
        var a = Motion.P(new DoubleAnimation(0, TimeSpan.FromMilliseconds(120))); a.Completed += (s, e) => { try { Close(); } catch { } };
        BeginAnimation(OpacityProperty, a);
    }
}

// ---------------------------------------------------------------- custom context menu (iOS dark glass)
public class MItem
{
    public string Text, Glyph; public Action Act; public bool Danger, Disabled, Sep; public List<MItem> Sub;
    public MItem() { }
    public MItem(string text, string glyph, Action act) { Text = text; Glyph = glyph; Act = act; }
    public static MItem Separator() { return new MItem { Sep = true }; }
}

class MenuWindow : Window
{
    const double MW = 272, IH = 42, PV = 8, SEPH = 13, SW = 226, R = 18, SHD = 30;
    readonly List<MItem> items; readonly Action closed; readonly Color accent; readonly double dpi = Glass.Dpi();
    readonly Canvas cv = new Canvas();
    bool closing; Grid mainP, subP; MItem subFor; Action<bool> ownerSet; bool subOnLeft;
    readonly List<MItem> flat = new List<MItem>(); readonly List<Action<bool>> flatSet = new List<Action<bool>>(); int kb = -1;
    readonly ScaleTransform subScale = new ScaleTransform(1, 1);

    public static MenuWindow Open(List<MItem> items, Action onClosed)
    {
        var m = new MenuWindow(items, onClosed); m.openedAt = Environment.TickCount; Live.Add(m); m.Closed += (s, e) => Live.Remove(m); m.Display(); return m;
    }
    // every open menu, so a press anywhere else (desktop, taskbar, another app, another monitor) can dismiss it - see DeskMouse
    public static readonly List<MenuWindow> Live = new List<MenuWindow>();
    int openedAt;
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RW r);
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct RW { public int l, t, r, b; }
    public static void CloseOutside(int x, int y, int tick)
    {
        foreach (var m in Live.ToArray())
        {
            try
            {
                if (m.closing || unchecked(tick - m.openedAt) < 0) continue;       // opened after this press
                var h = new System.Windows.Interop.WindowInteropHelper(m).Handle; RW r;
                if (h == IntPtr.Zero || !GetWindowRect(h, out r)) continue;
                if (x >= r.l && x < r.r && y >= r.t && y < r.b && m.HitPanel(x, y, r)) continue;
                m.CloseMenu(null);
            }
            catch { }
        }
    }
    // inside the window rect but outside the visible panels (shadow margin) counts as outside
    bool HitPanel(int x, int y, RW r)
    {
        try
        {
            var p = new Point((x - r.l) / dpi, (y - r.t) / dpi);
            foreach (var g in new[] { mainP, subP })
            {
                if (g == null || g.Visibility != Visibility.Visible) continue;
                double l = Canvas.GetLeft(g), t = Canvas.GetTop(g);
                if (p.X >= l && p.X < l + g.Width && p.Y >= t && p.Y < t + g.Height) return true;
            }
            return false;
        }
        catch { return true; }
    }
    MenuWindow(List<MItem> items, Action closed)
    {
        this.items = items; this.closed = closed; accent = Gfx.Parse(Store.LoadSettings().accent);
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; Topmost = true;
        ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.Manual; UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        Content = cv;
        Deactivated += (s, e) => CloseMenu(null);
        PreviewKeyDown += OnKey;
    }
    static double H(List<MItem> l) { double h = 2 * PV; foreach (var i in l) h += i.Sep ? SEPH : IH; return h; }

    void Display()
    {
        Native.POINT cp; Native.GetCursorPos(out cp);
        var scr = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(cp.x, cp.y)); var b = scr.WorkingArea;
        double sl = b.Left / dpi, stp = b.Top / dpi, sr = b.Right / dpi, sb = b.Bottom / dpi, cx = cp.x / dpi, cy = cp.y / dpi;
        double mh = H(items);
        double mx = cx; if (mx + MW > sr - 8) mx = cx - MW; mx = Math.Max(sl + 8, mx);
        double my = cy; if (my + mh > sb - 8) my = cy - mh; my = Math.Max(stp + 8, my);
        MItem so = items.FirstOrDefault(i => i.Sub != null);
        double sh = 0, sx = mx, sy = my;
        if (so != null)
        {
            sh = H(so.Sub); double rel = 0;
            foreach (var i in items) { if (i == so) break; rel += i.Sep ? SEPH : IH; }
            subOnLeft = mx - SW + 8 >= sl + 8;
            sx = subOnLeft ? mx - SW + 8 : mx + MW - 8; sy = my + rel;
            if (sy + sh > sb - 8) sy = sb - 8 - sh; sy = Math.Max(stp + 8, sy);
        }
        double x0 = Math.Min(mx, sx) - SHD, x1 = Math.Max(mx + MW, so != null ? sx + SW : 0) + SHD;
        double y0 = Math.Min(my, sy) - SHD + 8, y1 = Math.Max(my + mh, so != null ? sy + sh : 0) + SHD + 12;
        Left = x0; Top = y0; Width = x1 - x0; Height = y1 - y0;
        int pad = 40;
        int cxp = (int)Math.Floor(x0 * dpi) - pad, cyp = (int)Math.Floor(y0 * dpi) - pad, cwp = (int)Math.Ceiling((x1 - x0) * dpi) + 2 * pad, chp = (int)Math.Ceiling((y1 - y0) * dpi) + 2 * pad;
        var snap = Glass.Capture(cxp, cyp, cwp, chp);
        double snapX = cxp / dpi, snapY = cyp / dpi, snapW = cwp / dpi, snapH = chp / dpi;

        mainP = BuildPanel(items, MW, mh, snap, snapX - mx, snapY - my, snapW, snapH, true);
        Canvas.SetLeft(mainP, mx - x0); Canvas.SetTop(mainP, my - y0); cv.Children.Add(mainP);
        mainP.RenderTransformOrigin = new Point(0.5, 0); var ms = new ScaleTransform(0.88, 0.88); mainP.RenderTransform = ms; mainP.Opacity = 0;
        if (so != null)
        {
            subP = BuildPanel(so.Sub, SW, sh, snap, snapX - sx, snapY - sy, snapW, snapH, false);
            Canvas.SetLeft(subP, sx - x0); Canvas.SetTop(subP, sy - y0); cv.Children.Add(subP);
            subP.Visibility = Visibility.Collapsed; subP.Opacity = 0;
            subP.RenderTransformOrigin = new Point(subOnLeft ? 1 : 0, 0.2); subP.RenderTransform = subScale;
        }
        if (Glass.Offscreen) { ShowActivated = false; Show(); } else { Show(); Activate(); }
        Glass.From(ms, ScaleTransform.ScaleXProperty, 0.88, 1, 380, Glass.Spring()); Glass.From(ms, ScaleTransform.ScaleYProperty, 0.88, 1, 380, Glass.Spring());
        mainP.BeginAnimation(OpacityProperty, Motion.P(new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120))));
    }

    Grid BuildPanel(List<MItem> list, double w, double h, BitmapSource snap, double sx, double sy, double sw, double sh, bool isMain)
    {
        var p = Glass.Frost(w, h, R, snap, sx, sy, sw, sh);
        var sp = new StackPanel { Margin = new Thickness(0, PV, 0, PV), FlowDirection = L.Flow };
        foreach (var it in list)
        {
            Action<bool> set;
            var row = MakeRow(it, isMain, out set);
            sp.Children.Add(row);
            if (isMain && !it.Sep && !it.Disabled) { flat.Add(it); flatSet.Add(set); }
        }
        p.Children.Add(sp);
        return p;
    }

    FrameworkElement MakeRow(MItem it, bool isMain, out Action<bool> setHot)
    {
        if (it.Sep) { setHot = on => { }; return new Border { Height = 1, Margin = new Thickness(18, 6, 18, 6), Background = new SolidColorBrush(Color.FromArgb(0x28, 255, 255, 255)) }; }
        Color tint = it.Danger ? Glass.Red : accent;
        var host = new Grid { Height = IH, Margin = new Thickness(6, 0, 6, 0), Background = Brushes.Transparent, Cursor = it.Disabled ? Cursors.Arrow : Cursors.Hand };
        var hs = new ScaleTransform(0.94, 0.94);
        var halo = new Border
        {
            CornerRadius = new CornerRadius(11), Opacity = 0, IsHitTestVisible = false, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = hs,
            Background = new LinearGradientBrush(Color.FromArgb(0x84, tint.R, tint.G, tint.B), Color.FromArgb(0x3E, tint.R, tint.G, tint.B), 90),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x50, 255, 255, 255)), BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect { Color = tint, BlurRadius = 18, ShadowDepth = 0, Opacity = 0.55 }
        };
        host.Children.Add(halo);
        var g = new Grid { Margin = new Thickness(12, 0, 12, 0), IsHitTestVisible = false };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Brush fg = new SolidColorBrush(it.Danger ? Glass.Red : Theme.Text);
        var gl = new TextBlock { Text = it.Glyph ?? "", FontFamily = Glass.Icons, FontSize = 17, Foreground = fg, Opacity = 0.92, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        var tx = new TextBlock { Text = it.Text, FontFamily = Glass.Ui, FontSize = 14.5, Foreground = fg, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(4, 0, 0, 0) };
        Grid.SetColumn(tx, 1); g.Children.Add(gl); g.Children.Add(tx);
        if (it.Sub != null)
        {
            var ch = new TextBlock { Text = subOnLeft ? "\uE76B" : "\uE76C", FontFamily = Glass.Icons, FontSize = 12, Foreground = Theme.TextBrush, Opacity = 0.6, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(ch, 2); g.Children.Add(ch);
        }
        host.Children.Add(g);
        if (it.Disabled) g.Opacity = 0.38;
        var sm = Glass.Smooth(); var sp = Glass.Spring();
        Action<bool> set = on =>
        {
            Glass.To(halo, OpacityProperty, on ? 1 : 0, on ? 150 : 220, sm);
            Glass.To(hs, ScaleTransform.ScaleXProperty, on ? 1 : 0.94, on ? 300 : 200, on ? sp : sm);
            Glass.To(hs, ScaleTransform.ScaleYProperty, on ? 1 : 0.94, on ? 300 : 200, on ? sp : sm);
        };
        setHot = set;
        if (!it.Disabled)
        {
            host.MouseEnter += (s, e) =>
            {
                int fi = flat.IndexOf(it); if (isMain && kb >= 0 && kb != fi && kb < flatSet.Count) flatSet[kb](false);
                if (isMain) kb = fi;
                set(true);
                if (isMain) { if (it.Sub != null) ShowSub(it, set); else HideSub(); }
            };
            host.MouseLeave += (s, e) => { if (subFor != it) set(false); };
            host.MouseLeftButtonDown += (s, e) => { Glass.To(hs, ScaleTransform.ScaleXProperty, 0.96, 60, sm); Glass.To(hs, ScaleTransform.ScaleYProperty, 0.96, 60, sm); };
            host.MouseLeftButtonUp += (s, e) => { e.Handled = true; Pick(it, set); };
        }
        return host;
    }

    public void OpenFirstSub() { var it = items.FirstOrDefault(i => i.Sub != null); int ix = it == null ? -1 : flat.IndexOf(it); if (ix >= 0) { flatSet[ix](true); ShowSub(it, flatSet[ix]); } }
    void ShowSub(MItem it, Action<bool> set)
    {
        if (subP == null) return;
        if (subFor == it) return;
        subFor = it; ownerSet = set;
        subP.Visibility = Visibility.Visible;
        Glass.From(subScale, ScaleTransform.ScaleXProperty, 0.9, 1, 320, Glass.Spring()); Glass.From(subScale, ScaleTransform.ScaleYProperty, 0.9, 1, 320, Glass.Spring());
        subP.BeginAnimation(OpacityProperty, Motion.P(new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120))));
    }
    void HideSub()
    {
        if (subP == null || subFor == null) return;
        subFor = null; if (ownerSet != null) { ownerSet(false); ownerSet = null; }
        var a = Motion.P(new DoubleAnimation(0, TimeSpan.FromMilliseconds(90))); a.Completed += (s, e) => { if (subFor == null) subP.Visibility = Visibility.Collapsed; };
        subP.BeginAnimation(OpacityProperty, a);
    }
    void Pick(MItem it, Action<bool> set)
    {
        if (it.Disabled) return;
        if (it.Sub != null) { ShowSub(it, set); return; }
        CloseMenu(it.Act);
    }
    void OnKey(object s, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { e.Handled = true; CloseMenu(null); return; }
        if (flat.Count == 0) return;
        if (e.Key == Key.Down || e.Key == Key.Up)
        {
            e.Handled = true; if (kb >= 0) flatSet[kb](false);
            kb = kb < 0 ? (e.Key == Key.Down ? 0 : flat.Count - 1) : (kb + (e.Key == Key.Down ? 1 : -1) + flat.Count) % flat.Count;
            flatSet[kb](true);
            if (flat[kb].Sub != null) ShowSub(flat[kb], flatSet[kb]); else HideSub();
        }
        else if (e.Key == Key.Enter && kb >= 0) { e.Handled = true; Pick(flat[kb], flatSet[kb]); }
    }
    void CloseMenu(Action after)
    {
        if (closing) return; closing = true;
        var a = Motion.P(new DoubleAnimation(0, TimeSpan.FromMilliseconds(90)));
        a.Completed += (s, e) =>
        {
            try { Close(); } catch { }
            if (closed != null) closed();
            if (after != null) Dispatcher.BeginInvoke(DispatcherPriority.Background, after);
        };
        BeginAnimation(OpacityProperty, a);
    }
}

// ---------------------------------------------------------------- custom dialog (replaces MessageBox)
class DialogWindow : Window
{
    public int Result = -1; public string Text; TextBox input;
    public Func<int, bool> Validate; public IInputElement FocusOnLoad;   // v0.11: keep the dialog open when Validate says no; focus a custom field
    const double PW = 400, R = 24, SHD = 32;
    bool closing; readonly int primary; readonly Border panelHost; readonly ScaleTransform ps = new ScaleTransform(1, 1);

    public DialogWindow(Window owner, string title, string msg, string[] btns, int primary, int danger, string inputInit = null, FrameworkElement extra = null)
    {
        this.primary = primary;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.Manual; UseLayoutRounding = true;
        Topmost = owner == null || owner.Topmost;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        if (owner != null && owner.IsVisible) { try { Owner = owner; } catch { } }
        var accent = Gfx.Parse(Store.LoadSettings().accent);
        double dpi = Glass.Dpi();

        var content = new StackPanel { Width = PW, Margin = new Thickness(0), FlowDirection = L.Flow };
        var inner = new StackPanel { Margin = new Thickness(26, 26, 26, 22) };
        inner.Children.Add(new TextBlock { Text = title, Foreground = Theme.TextBrush, FontFamily = Glass.Ui, FontSize = 21, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        inner.Children.Add(new TextBlock { Text = msg, Foreground = Theme.TextMutedBrush, FontFamily = Glass.Ui, FontSize = 14.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 24), LineHeight = 21 });
        if (inputInit != null)
        {
            input = new TextBox { Text = inputInit, FlowDirection = L.Flow, Margin = new Thickness(0, -10, 0, 22) };
            input.Resources = UI.Dict();
            input.PreviewKeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; Finish(0); } };
            inner.Children.Add(input);
        }
        if (extra != null) inner.Children.Add(extra);
        var grid = new Grid();
        for (int i = 0; i < btns.Length; i++) grid.ColumnDefinitions.Add(new ColumnDefinition());
        for (int i = 0; i < btns.Length; i++)
        {
            int idx = i;
            Color fill = i == danger ? Glass.Red : (i == primary ? accent : Color.FromRgb(255, 255, 255));
            bool solid = i == danger || i == primary;
            var sc = new ScaleTransform(1, 1);
            var b = new Border
            {
                Height = 44, CornerRadius = new CornerRadius(14), Margin = new Thickness(i == 0 ? 0 : 5, 0, i == btns.Length - 1 ? 0 : 5, 0), Cursor = Cursors.Hand,
                RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = sc,
                Background = solid ? (Brush)new LinearGradientBrush(Color.FromArgb(0xFF, fill.R, fill.G, fill.B), Color.FromArgb(0xD8, fill.R, fill.G, fill.B), 90) : new SolidColorBrush(Theme.Day ? Color.FromArgb(0x22, 0x1C, 0x1C, 0x22) : Color.FromArgb(0x26, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Theme.Day ? Color.FromArgb(solid ? (byte)0x50 : (byte)0x30, 0x1C, 0x1C, 0x22) : Color.FromArgb(solid ? (byte)0x50 : (byte)0x30, 255, 255, 255)), BorderThickness = new Thickness(1),
                Child = new TextBlock { Text = btns[i], Foreground = solid ? Brushes.White : Theme.TextBrush, FontFamily = Glass.Ui, FontSize = 15, FontWeight = solid ? FontWeights.SemiBold : FontWeights.Normal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            if (solid) b.Effect = new DropShadowEffect { Color = fill, BlurRadius = 16, ShadowDepth = 0, Opacity = 0.35 };
            b.MouseEnter += (s, e) => { Glass.To(sc, ScaleTransform.ScaleXProperty, 1.05, 280, Glass.Spring()); Glass.To(sc, ScaleTransform.ScaleYProperty, 1.05, 280, Glass.Spring()); };
            b.MouseLeave += (s, e) => { Glass.To(sc, ScaleTransform.ScaleXProperty, 1, 180, Glass.Smooth()); Glass.To(sc, ScaleTransform.ScaleYProperty, 1, 180, Glass.Smooth()); };
            b.MouseLeftButtonDown += (s, e) => { Glass.To(sc, ScaleTransform.ScaleXProperty, 0.95, 60, Glass.Smooth()); Glass.To(sc, ScaleTransform.ScaleYProperty, 0.95, 60, Glass.Smooth()); };
            b.MouseLeftButtonUp += (s, e) => Finish(idx);
            Grid.SetColumn(b, i); grid.Children.Add(b);
        }
        inner.Children.Add(grid);
        content.Children.Add(inner);
        content.Measure(new Size(PW, double.PositiveInfinity));
        double ph = content.DesiredSize.Height;
        Width = PW + 2 * SHD; Height = ph + 2 * SHD + 14;

        Native.POINT cp; Native.GetCursorPos(out cp);
        var scr = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(cp.x, cp.y)); var wa = scr.WorkingArea;
        double cx, cy;
        if (owner != null && owner.IsVisible && owner.WindowState == WindowState.Normal && owner.ActualWidth < wa.Width / dpi - 40) { cx = owner.Left + owner.ActualWidth / 2; cy = owner.Top + owner.ActualHeight / 2; }
        else { cx = (wa.Left + wa.Width / 2.0) / dpi; cy = (wa.Top + wa.Height / 2.0) / dpi; }
        Left = cx - Width / 2; Top = cy - Height / 2 - 20;
        int pad = 40;
        int cxp = (int)Math.Floor((Left + SHD) * dpi) - pad, cyp = (int)Math.Floor((Top + SHD) * dpi) - pad, cwp = (int)Math.Ceiling(PW * dpi) + 2 * pad, chp = (int)Math.Ceiling(ph * dpi) + 2 * pad;
        var snap = Glass.Capture(cxp, cyp, cwp, chp);
        var frost = Glass.Frost(PW, ph, R, snap, cxp / dpi - (Left + SHD), cyp / dpi - (Top + SHD), cwp / dpi, chp / dpi);
        frost.Children.Add(content);
        panelHost = new Border { Child = frost, Margin = new Thickness(SHD, SHD, SHD, SHD + 14), RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = ps, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        Content = new Grid { Children = { panelHost } };
        PreviewKeyDown += (s, e) =>
        {
            if (e.Key == Key.Escape) { e.Handled = true; Finish(-1); }
            else if (e.Key == Key.Enter && this.primary >= 0) { e.Handled = true; Finish(this.primary); }
        };
        Loaded += (s, e) =>
        {
            try { if (!Glass.Offscreen) { Activate(); Focus(); } if (FocusOnLoad != null) { FocusOnLoad.Focus(); Keyboard.Focus(FocusOnLoad); } else if (input != null) { input.Focus(); input.SelectAll(); } } catch { }
            Glass.From(ps, ScaleTransform.ScaleXProperty, 0.88, 1, 400, Glass.Spring()); Glass.From(ps, ScaleTransform.ScaleYProperty, 0.88, 1, 400, Glass.Spring());
            panelHost.BeginAnimation(OpacityProperty, Motion.P(new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(130))));
        };
    }
    void Finish(int r)
    {
        if (closing) return;
        if (r >= 0 && Validate != null) { bool ok; try { ok = Validate(r); } catch { ok = false; } if (!ok) return; }
        closing = true; Result = r; if (input != null) Text = input.Text;
        var a = Motion.P(new DoubleAnimation(0, TimeSpan.FromMilliseconds(90))); a.Completed += (s, e) => { try { Close(); } catch { } };
        BeginAnimation(OpacityProperty, a);
    }
}

static class Dlg
{
    // returns the clicked button index (0 = first/rightmost), or -1 when dismissed with Esc
    public static int Show(Window owner, string title, string msg, string[] btns, int primary, int danger)
    {
        var d = new DialogWindow(owner, title, msg, btns, primary, danger);
        d.ShowDialog();
        return d.Result;
    }
    public static string Prompt(Window owner, string title, string msg, string initial)
    {
        var d = new DialogWindow(owner, title, msg, new[] { L.T("אישור"), L.T("ביטול") }, 0, -1, initial ?? "");
        d.ShowDialog();
        return d.Result == 0 ? d.Text : null;
    }
    public static void Info(Window owner, string title, string msg) { Show(owner, title, msg, new[] { L.T("אישור") }, 0, -1); }
    public static bool Confirm(Window owner, string title, string msg, string ok, string cancel, bool danger)
    {
        return Show(owner, title, msg, new[] { ok, cancel }, danger ? -1 : 0, danger ? 0 : -1) == 0;
    }
}