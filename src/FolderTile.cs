using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Linq;
using ComIDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

// Closed desktop folder tiles used to be full WPF AllowsTransparency windows, each with its own
// HwndTarget and composition surface. They are now WS_EX_LAYERED HWNDs painted with UpdateLayeredWindow.
// One shared scratch RTB / DIB is reused for every blit and dropped after UpdateLayeredWindow, so a
// closed tile holds no persistent GDI objects, pixel buffers, or WPF D3D surface. FolderWindow still opens on click.
static class TilePainter
{
    static HwndSource src;
    static Canvas root;
    static DispatcherTimer pump;
    static readonly HashSet<Widget> live = new HashSet<Widget>();

    public static void Ensure()
    {
        if (src != null) return;
        var p = new HwndSourceParameters("DeskPodsTilePainter")
        {
            Width = 8,
            Height = 8,
            PositionX = -32000,
            PositionY = -32000,
            WindowStyle = unchecked((int)0x80000000),
            ExtendedWindowStyle = 0x80 | 0x08000000 | 0x20 | 0x80000,
            UsesPerPixelOpacity = true
        };
        src = new HwndSource(p);
        try { if (src.CompositionTarget != null) src.CompositionTarget.RenderMode = RenderMode.SoftwareOnly; } catch { }
        root = new Canvas { Width = 8, Height = 8, Background = Brushes.Transparent };
        src.RootVisual = root;
        pump = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        pump.Tick += (s, e) => Tick();
    }

    public static void Attach(Widget w, FrameworkElement vis)
    {
        if (w == null || vis == null) return;
        Ensure();
        try
        {
            if (vis.Parent == null) root.Children.Add(vis);
            live.Add(w);
            if (pump != null && !pump.IsEnabled) pump.Start();
        }
        catch { }
    }

    public static void Detach(Widget w, FrameworkElement vis)
    {
        live.Remove(w);
        try { if (vis != null && vis.Parent == root) root.Children.Remove(vis); } catch { }
        if (live.Count == 0 && pump != null) pump.Stop();
    }

    static void Tick()
    {
        bool any = false;
        foreach (var w in new List<Widget>(live))
        {
            if (w == null || !w.IsVisible) continue;
            w.Paint();
            if (w.Animating) any = true;
            else { Detach(w, w.VisualRoot); w.ReleaseIdleLook(); }
        }
        if (!any && pump != null) pump.Stop();
    }

    static RenderTargetBitmap scratchRtb;
    static int scratchW, scratchH;
    static byte[] scratchBits;
    static IntPtr scratchDc, scratchDib, scratchOld, scratchScreen;
    static int dibW, dibH;

    public static bool Render(FrameworkElement vis, double dipW, double dipH, double dpi, out int pw, out int ph, out byte[] bits, out int stride)
    {
        pw = ph = stride = 0; bits = null;
        if (vis == null) return false;
        pw = Math.Max(1, (int)Math.Round(dipW * dpi));
        ph = Math.Max(1, (int)Math.Round(dipH * dpi));
        vis.Measure(new Size(dipW, dipH));
        vis.Arrange(new Rect(0, 0, dipW, dipH));
        vis.UpdateLayout();
        // Recreate the shared RTB each paint: RenderTargetBitmap has no Clear(), and a leftover
        // surface from the previous tile would otherwise show through transparent pixels.
        scratchRtb = new RenderTargetBitmap(pw, ph, 96.0 * dpi, 96.0 * dpi, PixelFormats.Pbgra32);
        scratchW = pw; scratchH = ph;
        // RenderTargetBitmap.Render(vis) applies parent offsets once the tile visual is attached to the
        // animation HwndSource. Detach for the paint so the bitmap stays put, then put the visual back.
        // A VisualBrush of this detached tree can come out fully transparent on real Windows 11 DWM.
        var hostPanel = vis.Parent as Panel;
        int hostIndex = hostPanel != null ? hostPanel.Children.IndexOf(vis) : -1;
        if (hostPanel != null && hostIndex >= 0) hostPanel.Children.Remove(vis);
        try
        {
            vis.Measure(new Size(dipW, dipH));
            vis.Arrange(new Rect(0, 0, dipW, dipH));
            vis.UpdateLayout();
            scratchRtb.Render(vis);
        }
        finally
        {
            if (hostPanel != null && hostIndex >= 0 && vis.Parent == null)
                hostPanel.Children.Insert(Math.Min(hostIndex, hostPanel.Children.Count), vis);
        }
        stride = pw * 4;
        int need = stride * ph;
        if (scratchBits == null || scratchBits.Length < need) scratchBits = new byte[need];
        scratchRtb.CopyPixels(scratchBits, stride, 0);
        bits = scratchBits;
        return true;
    }

    // One DC + DIB for every tile blit. UpdateLayeredWindow copies the pixels, so the scratch can be reused immediately.
    public static bool Blit(IntPtr hwnd, int x, int y, int pw, int ph, byte[] bits, int stride, byte alpha)
    {
        if (hwnd == IntPtr.Zero || bits == null || pw < 1 || ph < 1) return false;
        EnsureDib(pw, ph);
        if (scratchDc == IntPtr.Zero || scratchDib == IntPtr.Zero || scratchBitsPtr == IntPtr.Zero) return false;
        int copy = Math.Min(bits.Length, Math.Max(0, stride) * ph);
        if (copy > 0) Marshal.Copy(bits, 0, scratchBitsPtr, copy);
        var srcPt = new POINT { x = 0, y = 0 };
        var blend = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = alpha, AlphaFormat = 1 };
        // Always pass pptDst and psize. A layered HWND created at its final rect has not committed a
        // surface yet, and UpdateLayeredWindow with NULL size leaves that surface empty on Windows 11 DWM.
        // When the HWND is already at this rect, reuse the current rect so a click repaint cannot nudge it.
        Native.RECT cur;
        int dx = x, dy = y, dw = pw, dh = ph;
        if (Native.GetWindowRect(hwnd, out cur) && cur.l == x && cur.t == y && (cur.r - cur.l) == pw && (cur.b - cur.t) == ph)
        {
            dx = cur.l; dy = cur.t; dw = cur.r - cur.l; dh = cur.b - cur.t;
        }
        var dst = new POINT { x = dx, y = dy };
        var size = new SIZE { cx = dw, cy = dh };
        bool ok = UpdateLayeredWindow(hwnd, scratchScreen, ref dst, ref size, scratchDc, ref srcPt, 0, ref blend, 2);
        if (!ok)
        {
            dst = new POINT { x = x, y = y };
            size = new SIZE { cx = pw, cy = ph };
            ok = UpdateLayeredWindow(hwnd, scratchScreen, ref dst, ref size, scratchDc, ref srcPt, 0, ref blend, 2);
        }
        LastBlitOk = ok;
        LastVisiblePixels = CountVisible(bits, stride, ph);
        if (!ok) Crash.Note("folder-tile UpdateLayeredWindow failed err=" + Marshal.GetLastWin32Error());
        scratchRtb = null;   // DWM holds the copied surface; do not keep the paint RTB resident
        return ok;
    }

    public static bool LastBlitOk;
    public static int LastVisiblePixels;
    static int CountVisible(byte[] bits, int stride, int ph)
    {
        if (bits == null || stride < 4 || ph < 1) return 0;
        int n = 0, rows = Math.Min(ph, bits.Length / stride);
        for (int y = 0; y < rows; y++)
        {
            int row = y * stride;
            for (int x = 3; x < stride; x += 4) if (bits[row + x] > 0) n++;
        }
        return n;
    }

    public static void DropPaintRtb() { scratchRtb = null; }

    static IntPtr scratchBitsPtr;
    static void EnsureDib(int pw, int ph)
    {
        if (scratchDc != IntPtr.Zero && scratchDib != IntPtr.Zero && dibW == pw && dibH == ph) return;
        ReleaseDib();
        scratchScreen = GetDC(IntPtr.Zero);
        scratchDc = CreateCompatibleDC(scratchScreen);
        var hdr = new BITMAPINFOHEADER();
        hdr.biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER));
        hdr.biWidth = pw; hdr.biHeight = -ph; hdr.biPlanes = 1; hdr.biBitCount = 32; hdr.biCompression = 0;
        scratchDib = CreateDIBSection(scratchDc, ref hdr, 0, out scratchBitsPtr, IntPtr.Zero, 0);
        if (scratchDib != IntPtr.Zero) scratchOld = SelectObject(scratchDc, scratchDib);
        dibW = pw; dibH = ph;
    }

    public static void ReleaseScratch()
    {
        scratchRtb = null; scratchBits = null; scratchW = scratchH = 0;
        ReleaseDib();
    }

    static void ReleaseDib()
    {
        if (scratchDc != IntPtr.Zero && scratchOld != IntPtr.Zero) SelectObject(scratchDc, scratchOld);
        if (scratchDib != IntPtr.Zero) DeleteObject(scratchDib);
        if (scratchDc != IntPtr.Zero) DeleteDC(scratchDc);
        if (scratchScreen != IntPtr.Zero) ReleaseDC(IntPtr.Zero, scratchScreen);
        scratchDc = scratchDib = scratchOld = scratchScreen = scratchBitsPtr = IntPtr.Zero;
        dibW = dibH = 0;
    }

    [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential)] struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
    [StructLayout(LayoutKind.Sequential)] struct BITMAPINFOHEADER
    {
        public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
    }
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT dst, ref SIZE size, IntPtr hdcSrc, ref POINT src, int key, ref BLENDFUNCTION blend, int flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER hdr, uint usage, out IntPtr bits, IntPtr section, uint offset);
}

// ---------------------------------------------------------------- closed folder tile: layered HWND, WPF visual tree rendered on demand
class Widget
{
    public FolderCfg Cfg; readonly HostApp host;
    readonly System.Windows.Controls.Image img; readonly TextBlock lbl; readonly Border hover, dropHalo, selB; readonly Grid grid;
    readonly ScaleTransform sc = new ScaleTransform(1, 1); readonly TranslateTransform lift = new TranslateTransform(); readonly TranslateTransform slide = new TranslateTransform();
    bool down, moved, glow, ctrlDown, tracking; Native.POINT sp; double sl, sTop; double dpi = 1; public double curL, curT;
    public static double WW = 108, WH = 124; StackPanel stp;
    readonly TextBlock badgeTb; readonly StackPanel nameRow;
    public TextBlock BadgeLabel { get { return badgeTb; } }
    string lookKey;
    readonly Grid wrap;
    public FrameworkElement VisualRoot { get { return wrap; } }
    IntPtr hwnd; bool shown; double opacity = 1; DateTime animUntil = DateTime.MinValue;
    public IntPtr Hwnd { get { return hwnd; } }
    public bool IsVisible { get { return shown && hwnd != IntPtr.Zero && IsWindowVisible(hwnd); } }
    public Visibility Visibility
    {
        get { return IsVisible ? Visibility.Visible : Visibility.Hidden; }
        set
        {
            if (value == Visibility.Visible) { if (!IsVisible) Show(); }
            else if (hwnd != IntPtr.Zero) ShowWindow(hwnd, 0);
        }
    }
    public bool ShowActivated;
    public double Left { get { return curL; } set { SetPos(value, curT); } }
    public double Top { get { return curT; } set { SetPos(curL, value); } }
    public double Width { get; set; }
    public double Height { get; set; }
    public double Opacity
    {
        get { return opacity; }
        set { opacity = Math.Max(0, Math.Min(1, value)); Paint(); }
    }
    public bool Animating { get { return DateTime.UtcNow < animUntil; } }

    static string LookKey(FolderCfg c, string accent)
    {
        if (c == null) return "";
        var sb = new System.Text.StringBuilder();
        sb.Append(c.name).Append('|').Append(c.tint).Append('|').Append(c.badge).Append('|').Append(c.locked).Append('|').Append(accent ?? "");
        if (c.apps != null)
        {
            int n = 0;
            foreach (var a in c.apps)
            {
                if (a == null) continue;
                sb.Append('|').Append(a.path).Append('|').Append(a.icon);
                if (RecycleBin.IsShortcut(a.path)) sb.Append('|').Append(RecycleBin.Count() > 0 ? "full" : "empty");
                if (++n >= 9) break;
            }
        }
        return sb.ToString();
    }
    void ApplyBadge(FolderCfg c)
    {
        string b = FolderLook.NormBadge(c == null ? "" : c.badge);
        badgeTb.Text = b; badgeTb.Visibility = b.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        var col = FolderLook.HasTint(c) ? FolderLook.TintOr(c, Colors.White) : Colors.White;
        badgeTb.Foreground = new SolidColorBrush(FolderLook.HasTint(c) ? FolderLook.Mix(col, Colors.White, 0.25) : Colors.White);
    }
    static int TilePx()
    {
        try { return Math.Max(32, (int)Math.Ceiling(Metrics.M.Icon * Math.Max(1, Glass.Dpi()))); } catch { return 72; }
    }

    public Widget(HostApp host, FolderCfg cfg, int index)
    {
        this.host = host; Cfg = cfg;
        Width = WW; Height = WH;
        using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96.0;
        var acc = Gfx.Parse(host.Settings.accent);
        grid = new Grid { Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) };
        hover = new Border { CornerRadius = new CornerRadius(8), Margin = new Thickness(2), Opacity = 0, IsHitTestVisible = false,
            Background = new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x40, 255, 255, 255)), BorderThickness = new Thickness(1) };
        dropHalo = new Border { CornerRadius = new CornerRadius(16), Margin = new Thickness(5), Opacity = 0, IsHitTestVisible = false,
            Background = new SolidColorBrush(Color.FromArgb(0x55, acc.R, acc.G, acc.B)), BorderBrush = new SolidColorBrush(acc), BorderThickness = new Thickness(2),
            Effect = new DropShadowEffect { Color = acc, BlurRadius = 26, ShadowDepth = 0, Opacity = 0.95 } };
        var accS = Gfx.Parse(host.Settings.accent);
        selB = new Border { CornerRadius = new CornerRadius(7), Margin = new Thickness(1), Opacity = 0, IsHitTestVisible = false, BorderThickness = new Thickness(1.2),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0xC0, accS.R, accS.G, accS.B)),
            Background = new LinearGradientBrush(Color.FromArgb(0x5A, accS.R, accS.G, accS.B), Color.FromArgb(0x30, accS.R, accS.G, accS.B), 90) };
        grid.Children.Add(hover); grid.Children.Add(selB); grid.Children.Add(dropHalo);
        var st = stp = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 8, 0, 0), IsHitTestVisible = false };
        var tg = new TransformGroup(); tg.Children.Add(sc); tg.Children.Add(lift);
        img = new System.Windows.Controls.Image { Width = 72, Height = 72, HorizontalAlignment = HorizontalAlignment.Center, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = tg,
            Effect = new DropShadowEffect { BlurRadius = 10, ShadowDepth = 3, Direction = 270, Opacity = 0.45 } };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        lbl = new TextBlock { Foreground = Brushes.White, FontFamily = Glass.Face("Segoe UI"), FontSize = 12.5, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
            MaxHeight = 36, Margin = new Thickness(4, 6, 4, 0), TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center,
            Effect = new DropShadowEffect { BlurRadius = 5, ShadowDepth = 1, Direction = 270, Opacity = 0.95 } };
        badgeTb = new TextBlock { FontFamily = FolderLook.Symbols, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 5, 5, 0), Visibility = Visibility.Collapsed, Tag = "widget-badge" };
        TextOptions.SetTextRenderingMode(badgeTb, TextRenderingMode.Grayscale);
        nameRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, FlowDirection = L.Flow };
        nameRow.Children.Add(badgeTb); nameRow.Children.Add(lbl);
        st.Children.Add(img); st.Children.Add(nameRow); grid.Children.Add(st);
        wrap = new Grid { Width = WW, Height = WH, RenderTransform = slide }; wrap.Children.Add(grid);
        TextOptions.SetTextFormattingMode(wrap, TextFormattingMode.Display);
        Refresh(cfg); ApplyMetrics();

        if (cfg.hasPos) { curL = cfg.px; curT = cfg.py; }
        else
        {
            var wa = SystemParameters.WorkArea; int perCol = Math.Max(1, (int)((wa.Height - 24) / (WH + 8)));
            curL = wa.Left + 24 + (index / perCol) * (WW + 8); curT = wa.Top + 24 + (index % perCol) * (WH + 8);
        }
    }

    public void Show()
    {
        if (hwnd == IntPtr.Zero) CreateHwnd();
        if (hwnd == IntPtr.Zero) return;
        shown = true;
        ShowWindow(hwnd, 8);   // SW_SHOWNA
        Apply();
        Paint();
        try { host.Desk.PlaceAll(); } catch { }
    }
    public void Close()
    {
        shown = false;
        TilePainter.Detach(this, wrap);
        if (hwnd != IntPtr.Zero)
        {
            try { RevokeDragDrop(hwnd); } catch { }
            map.Remove(hwnd);
            try { DestroyWindow(hwnd); } catch { }
            hwnd = IntPtr.Zero;
        }
        ReleaseVisuals();
        if (map.Count == 0) TilePainter.ReleaseScratch();
    }
    void ReleaseVisuals()
    {
        try { img.Source = null; } catch { }
        try { img.Effect = null; lbl.Effect = null; dropHalo.Effect = null; } catch { }
        lookKey = null;
    }
    internal void ReleaseIdleLook()
    {
        if (Animating) return;
        try { img.Source = null; } catch { }
    }

    void KickAnim(int ms)
    {
        animUntil = DateTime.UtcNow.AddMilliseconds(Math.Max(80, ms) + 40);
        TilePainter.Attach(this, wrap);
        Paint();
    }
    void Zoom(double to, int ms)
    {
        KickAnim(ms);
        Motion.To(sc, ScaleTransform.ScaleXProperty, to, ms, Motion.Out);
        Motion.To(sc, ScaleTransform.ScaleYProperty, to, ms, Motion.Out);
    }
    void Hov(bool on)
    {
        KickAnim(420);
        DeskHov(host.Settings, on, hover, sc, lift);
    }
    public static void DeskHov(Settings s, bool on, UIElement hover, ScaleTransform sc, TranslateTransform lift)
    {
        string style = Fx.Hover(s, false);
        double gi = style == "off" ? 0.35 : 0.35 + 0.65 * Fx.Glow(s);
        Motion.To(hover, UIElement.OpacityProperty, on ? gi : 0, Fx.HMs(s, on ? 140 : 180), Motion.Out);
        if (style == "off") { Motion.To(sc, ScaleTransform.ScaleXProperty, 1, 120, Motion.Out); Motion.To(sc, ScaleTransform.ScaleYProperty, 1, 120, Motion.Out); return; }
        double g = Fx.Grow(s, style);
        if (style == "bounce")
        {
            Motion.To(sc, ScaleTransform.ScaleXProperty, on ? g : 1, Fx.HMs(s, on ? 380 : 220), on ? Motion.Spring : Motion.Out);
            Motion.To(sc, ScaleTransform.ScaleYProperty, on ? g : 1, Fx.HMs(s, on ? 380 : 220), on ? Motion.Spring : Motion.Out);
            Motion.To(lift, TranslateTransform.YProperty, on ? -4 * (g - 1) / 0.12 : 0, Fx.HMs(s, 240), Motion.Out);
        }
        else
        {
            Motion.To(sc, ScaleTransform.ScaleXProperty, on ? g : 1, Fx.HMs(s, on ? 220 : 180), Motion.Out);
            Motion.To(sc, ScaleTransform.ScaleYProperty, on ? g : 1, Fx.HMs(s, on ? 220 : 180), Motion.Out);
        }
    }
    void Glow(bool on)
    {
        if (glow == on) return; glow = on;
        KickAnim(400);
        Motion.To(dropHalo, UIElement.OpacityProperty, on ? 1 : 0, 160, Motion.Out);
        if (on) { Motion.To(sc, ScaleTransform.ScaleXProperty, 1.12, 380, Motion.Spring); Motion.To(sc, ScaleTransform.ScaleYProperty, 1.12, 380, Motion.Spring); }
        else Zoom(1.0, 180);
    }
    bool CanDrop(IDataObject data)
    {
        if (data == null) return false;
        bool ok = (Items.HasItem(data) || Items.HasFiles(data)) && !GamesHost.IsGames(Cfg);
        if (Items.HasItem(data)) { string sid; Items.ParseItem(data, out sid); if (sid == Cfg.id) ok = false; }
        return ok;
    }
    bool selOn;
    public bool Selected
    {
        get { return selOn; }
        set { if (selOn == value) return; selOn = value; KickAnim(160); Motion.To(selB, UIElement.OpacityProperty, value ? 1 : 0, value ? 90 : 150, Motion.Out); }
    }
    public void Refresh(FolderCfg c)
    {
        Cfg = c; lbl.Text = c.name;
        string key = LookKey(c, host.Settings.accent);
        if (key != lookKey || img.Source == null)
        {
            lookKey = key;
            img.Source = FolderLook.Render(TilePx(), FolderLook.IconsForTile(c), c, host.Settings.accent);
        }
        ApplyBadge(c);
        Paint();
    }
    void EnsureLook()
    {
        if (img.Source != null || Cfg == null) return;
        img.Source = FolderLook.Render(TilePx(), FolderLook.IconsForTile(Cfg), Cfg, host.Settings.accent);
    }
    void Apply()
    {
        if (hwnd == IntPtr.Zero) return;
        Native.SetWindowPos(hwnd, IntPtr.Zero, (int)Math.Round(curL * dpi), (int)Math.Round(curT * dpi), 0, 0, 0x1 | 0x4 | 0x10 | 0x200);
    }
    DragGhost ghost;
    Rect WantRect()
    {
        Native.POINT p; Native.GetCursorPos(out p);
        return new Rect(p.x / dpi - Width / 2, p.y / dpi - Height / 2, Width, Height);
    }
    void BeginFolderDrag()
    {
        try
        {
            host.Desk.ReadLv();
            EnsureLook();
            ghost = new DragGhost(img.Source, Math.Max(72, Math.Min(120, Metrics.M.Icon * 1.35)));
            grpW = host.Desk.FolderDragGroup(this); grpD = host.Desk.FolderDragItems(this);
            ghost.ShowCount(1 + grpW.Count + grpD.Count);
            ghost.Begin(); ghost.SetEffect(DragDropEffects.Move);
            Opacity = 0.35; foreach (var g in grpW) g.Opacity = 0.35; foreach (var g in grpD) g.Opacity = 0.35;
            var pick = host.Desk.SnapPicker(this); snap = new DragSnap((x, y) => { var pt = pick(new Rect(x, y, Width, Height)); return new[] { pt.X, pt.Y }; });
            DeskDropPreview.Begin(new[] { this }.Concat(grpW), grpD, "folder drag", true);
        }
        catch { }
    }
    DragSnap snap;
    List<Widget> grpW = new List<Widget>(); List<DeskWidget> grpD = new List<DeskWidget>();
    public void SetGroupOpacity(double o) { Opacity = o; }
    void EndFolderDrag()
    {
        if (ghost == null) { Opacity = 1; return; }
        Rect want = WantRect();
        try { ghost.End(); } catch { }
        ghost = null;
        DeskDropPreview.End(true);
        snap = null;
        Opacity = 1; foreach (var g in grpW) g.Opacity = 1; foreach (var g in grpD) g.Opacity = 1;
        if (grpW.Count + grpD.Count > 0)
        {
            host.Desk.EndFolderGroupDrag(this, want, grpW, grpD);
            grpW = new List<Widget>(); grpD = new List<DeskWidget>();
            return;
        }
        if (host.TryNestDraggedFolder(this, want)) return;
        Point t = host.Desk.PickFor(this, want, true);
        SetPos(t.X, t.Y); Cfg.hasPos = true; Cfg.px = t.X; Cfg.py = t.Y; try { Store.SaveJson(Cfg); } catch { }
        if (host.Settings.dragSettle)
        {
            KickAnim(420);
            Motion.From(sc, ScaleTransform.ScaleXProperty, 1.16, 1, 400, Motion.Spring);
            Motion.From(sc, ScaleTransform.ScaleYProperty, 1.16, 1, 400, Motion.Spring);
        }
    }
    public void SetPos(double l, double t) { curL = l; curT = t; Apply(); }
    public Point CenterPx() { double d = Glass.Dpi(); return new Point(curL + Width * d / 2, curT + Height * d / 2); }
    public void SmoothTo(double l, double t)
    {
        double dx = curL - l, dy = curT - t;
        curL = l; curT = t;
        Apply();
        slide.BeginAnimation(TranslateTransform.XProperty, null); slide.BeginAnimation(TranslateTransform.YProperty, null);
        slide.X = dx; slide.Y = dy;
        KickAnim(300);
        Motion.To(slide, TranslateTransform.XProperty, 0, 280, Motion.Out);
        Motion.To(slide, TranslateTransform.YProperty, 0, 280, Motion.Out);
    }
    public void ApplyMetrics()
    {
        var m = Metrics.M; Width = m.CellW; Height = m.CellH;
        wrap.Width = Width; wrap.Height = Height;
        img.Width = m.Icon; img.Height = m.Icon; stp.Margin = new Thickness(0, m.IconTop, 0, 0);
        lbl.FontFamily = Glass.Face(m.Face); lbl.FontSize = m.FontSize; lbl.FontWeight = m.Bold ? FontWeights.Bold : FontWeights.Normal;
        badgeTb.FontSize = Math.Max(9, m.FontSize);
        lbl.MaxWidth = Math.Max(30, m.CellW - 6 - (badgeTb.Visibility == Visibility.Visible ? m.FontSize + 6 : 0)); lbl.MaxHeight = m.FontSize * 1.4 * 2 + 2; lbl.Margin = new Thickness(0, 5, 0, 0);
        lbl.Effect = m.Shadow ? new DropShadowEffect { BlurRadius = 3, ShadowDepth = 1, Direction = 315, Opacity = 0.95, Color = Colors.Black } : null;
        hover.CornerRadius = new CornerRadius(6); hover.Margin = new Thickness(1);
        if (hwnd != IntPtr.Zero)
        {
            int pw = Math.Max(1, (int)Math.Round(Width * dpi)), ph = Math.Max(1, (int)Math.Round(Height * dpi));
            Native.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, pw, ph, 0x2 | 0x4 | 0x10);
        }
        Apply();
        Paint();
    }
    public void Flash()
    {
        var acc = Gfx.Parse(host.Settings.accent);
        var badge = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = new SolidColorBrush(acc), HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 4, 8, 0), IsHitTestVisible = false, RenderTransformOrigin = new Point(0.5, 0.5),
            Effect = new DropShadowEffect { Color = acc, BlurRadius = 14, ShadowDepth = 0, Opacity = 0.9 },
            Child = new TextBlock { Text = "＋", Foreground = Brushes.White, FontSize = 17, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        var s2 = new ScaleTransform(0.1, 0.1); badge.RenderTransform = s2; grid.Children.Add(badge);
        KickAnim(1400);
        var sp2 = new ElasticEase { Oscillations = 1, Springiness = 4, EasingMode = EasingMode.EaseOut };
        s2.BeginAnimation(ScaleTransform.ScaleXProperty, Motion.P(new DoubleAnimation(0.1, 1, TimeSpan.FromMilliseconds(450)) { EasingFunction = sp2 }));
        s2.BeginAnimation(ScaleTransform.ScaleYProperty, Motion.P(new DoubleAnimation(0.1, 1, TimeSpan.FromMilliseconds(450)) { EasingFunction = sp2 }));
        var fade = Motion.P(new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(350)) { BeginTime = TimeSpan.FromMilliseconds(1000) });
        fade.Completed += (a, b) => { try { grid.Children.Remove(badge); } catch { } Paint(); };
        badge.BeginAnimation(UIElement.OpacityProperty, fade);
    }

    public void Paint()
    {
        if (hwnd == IntPtr.Zero || !shown) return;
        try
        {
            EnsureLook();
            int pw, ph, stride; byte[] bits;
            if (!TilePainter.Render(wrap, Width, Height, dpi, out pw, out ph, out bits, out stride)) return;
            bool blitOk = TilePainter.Blit(hwnd, (int)Math.Round(curL * dpi), (int)Math.Round(curT * dpi), pw, ph, bits, stride, (byte)Math.Round(opacity * 255));
            if (!blitOk) Crash.Note("folder-tile blit failed");
            if (blitOk && !Animating) img.Source = null;   // DWM holds the tile pixels; keep the look only while a hover/press animation is painting
            TilePainter.DropPaintRtb();
        }
        catch (Exception ex) { Crash.Log("folder-tile paint", ex); }
    }

    // ---- HWND
    static readonly Dictionary<IntPtr, Widget> map = new Dictionary<IntPtr, Widget>();
    static WndProc proc; static bool registered; static TileDropTarget dropSink;
    delegate IntPtr WndProc(IntPtr h, int msg, IntPtr wp, IntPtr lp);

    void CreateHwnd()
    {
        EnsureClass();
        int pw = Math.Max(1, (int)Math.Round(Width * dpi)), ph = Math.Max(1, (int)Math.Round(Height * dpi));
        hwnd = CreateWindowEx(0x80000 | 0x80 | 0x08000000, "DeskPodsFolderTile", Cfg != null ? Cfg.name : "folder",
            unchecked((int)0x80000000), (int)Math.Round(curL * dpi), (int)Math.Round(curT * dpi), pw, ph,
            IntPtr.Zero, IntPtr.Zero, GetModuleHandle(null), IntPtr.Zero);
        if (hwnd == IntPtr.Zero) return;
        map[hwnd] = this;
        try
        {
            dropSink = dropSink ?? new TileDropTarget();
            int hr = RegisterDragDrop(hwnd, dropSink);
            if (hr == unchecked((int)0x800401F0)) { OleInitialize(IntPtr.Zero); RegisterDragDrop(hwnd, dropSink); }
        }
        catch { }
    }
    static void EnsureClass()
    {
        if (registered) return;
        proc = StaticProc;
        var wc = new WNDCLASSEX();
        wc.cbSize = Marshal.SizeOf(typeof(WNDCLASSEX));
        wc.lpfnWndProc = Marshal.GetFunctionPointerForDelegate(proc);
        wc.hInstance = GetModuleHandle(null);
        wc.lpszClassName = "DeskPodsFolderTile";
        wc.hCursor = LoadCursor(IntPtr.Zero, 32512);
        RegisterClassEx(ref wc);
        registered = true;
    }
    static IntPtr StaticProc(IntPtr h, int msg, IntPtr wp, IntPtr lp)
    {
        Widget w; if (!map.TryGetValue(h, out w) || w == null) return DefWindowProc(h, msg, wp, lp);
        return w.HandleMsg(h, msg, wp, lp);
    }
    IntPtr HandleMsg(IntPtr h, int msg, IntPtr wp, IntPtr lp)
    {
        if (msg == 0x21) return (IntPtr)3;   // WM_MOUSEACTIVATE -> MA_NOACTIVATE
        if (msg == 0x46 && !ZGuard.Placing)
        {
            var p = (WPOS)Marshal.PtrToStructure(lp, typeof(WPOS)); p.flags |= 0x4; Marshal.StructureToPtr(p, lp, false);
        }
        if (msg == 0x2A2) { tracking = false; if (!down) Hov(false); return IntPtr.Zero; }   // WM_MOUSELEAVE
        if (msg == 0x200)
        {
            if (!tracking)
            {
                var tm = new TRACKMOUSEEVENT { cb = Marshal.SizeOf(typeof(TRACKMOUSEEVENT)), flags = 2, hwnd = h, hover = 0 };
                TrackMouseEvent(ref tm); tracking = true;
                if (!down && !host.Desk.Banding) Hov(true);
            }
            if (down)
            {
                Native.POINT p; Native.GetCursorPos(out p);
                double dx = (p.x - sp.x) / dpi, dy = (p.y - sp.y) / dpi;
                // A click often jitters 1-2 px. Do not move or start a drag until the pointer clears the threshold.
                if (!ctrlDown && !moved && (Math.Abs(dx) > 5 || Math.Abs(dy) > 5)) { moved = true; Zoom(1.0, 60); FolderWindow.DropPrefetch(); BeginFolderDrag(); }
            }
            return IntPtr.Zero;
        }
        if (msg == 0x201)
        {
            down = true; moved = false; ctrlDown = DeskSel.CtrlDown(); Native.GetCursorPos(out sp); sl = curL; sTop = curT; SetCapture(h);
            if (!ctrlDown) { FolderWindow.PrefetchBackdrop(); DesktopSurface.Warm(); }
            Zoom(0.93, 70);
            return IntPtr.Zero;
        }
        if (msg == 0x202)
        {
            if (!down) return IntPtr.Zero;
            down = false; ReleaseCapture(); Zoom(1.0, 120);
            if (ctrlDown) { ctrlDown = false; if (!moved) host.Desk.ToggleFolderSel(this); }
            else if (!moved) { host.Desk.ClearSel(); host.Open(Cfg.id); }
            else EndFolderDrag();
            return IntPtr.Zero;
        }
        if (msg == 0x205)
        {
            if (!down) { if (!host.Desk.FolderSelMenu(this)) host.WidgetMenu(this); }
            return IntPtr.Zero;
        }
        if (msg == 0x20A)
        {
            int delta = (short)((wp.ToInt64() >> 16) & 0xFFFF);
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) host.Desk.Zoom(delta);
            return IntPtr.Zero;
        }
        if (msg == 0x102)
        {
            try
            {
                var fw = FolderWindow.Visible;
                if (fw != null) fw.ForwardText(char.ConvertFromUtf32((int)wp.ToInt64() & 0xFFFF));
            }
            catch { }
            return IntPtr.Zero;
        }
        if (msg == 0x215)   // WM_CAPTURECHANGED
        {
            if (ghost != null) { down = false; EndFolderDrag(); }
            return IntPtr.Zero;
        }
        return DefWindowProc(h, msg, wp, lp);
    }

    internal void DragOverData(IDataObject data, ref int effect)
    {
        bool ok = CanDrop(data);
        Glow(ok);
        effect = ok ? (Items.HasItem(data) ? 2 : 1) : 0;   // DROPEFFECT_MOVE / COPY / NONE
    }
    internal void DragLeaveData() { Glow(false); }
    internal void DropData(IDataObject data, ref int effect)
    {
        Glow(false);
        var efx = host.DropOnData(this, data);
        effect = efx == DragDropEffects.Move ? 2 : efx == DragDropEffects.Copy ? 1 : 0;
    }

    [StructLayout(LayoutKind.Sequential)] struct WPOS { public IntPtr hwnd, after; public int x, y, cx, cy; public uint flags; }
    [StructLayout(LayoutKind.Sequential)] struct TRACKMOUSEEVENT { public int cb, flags; public IntPtr hwnd; public int hover; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WNDCLASSEX
    {
        public int cbSize, style; public IntPtr lpfnWndProc; public int cbClsExtra, cbWndExtra;
        public IntPtr hInstance, hIcon, hCursor, hbrBackground; public string lpszMenuName, lpszClassName; public IntPtr hIconSm;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClassEx(ref WNDCLASSEX wc);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex, string cls, string title, int style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern IntPtr DefWindowProc(IntPtr h, int msg, IntPtr wp, IntPtr lp);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr SetCapture(IntPtr h);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT t);
    [DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr inst, int id);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
    [DllImport("ole32.dll")] static extern int RegisterDragDrop(IntPtr hwnd, IDropTargetCom dt);
    [DllImport("ole32.dll")] static extern int RevokeDragDrop(IntPtr hwnd);
    [DllImport("ole32.dll")] static extern int OleInitialize(IntPtr reserved);
}

[ComVisible(true)]
class TileDropTarget : IDropTargetCom
{
    ComIDataObject last;
    static Widget Hit()
    {
        Native.POINT p; Native.GetCursorPos(out p);
        var host = HostApp.Current; if (host == null) return null;
        foreach (var w in host.Widgets)
        {
            if (w == null || !w.IsVisible || w.Hwnd == IntPtr.Zero) continue;
            Native.RECT r; if (!Native.GetWindowRect(w.Hwnd, out r)) continue;
            if (p.x >= r.l && p.x < r.r && p.y >= r.t && p.y < r.b) return w;
        }
        return null;
    }
    static IDataObject Wrap(ComIDataObject d)
    {
        try { return new DataObject(d); } catch { return null; }
    }
    public int DragEnter(ComIDataObject d, int keyState, POINTL pt, ref int effect)
    {
        last = d;
        var w = Hit(); var data = Wrap(d);
        if (w == null || data == null) { effect = 0; return 0; }
        w.DragOverData(data, ref effect); return 0;
    }
    public int DragOver(int keyState, POINTL pt, ref int effect)
    {
        var w = Hit(); var data = Wrap(last);
        if (w == null || data == null) { effect = 0; return 0; }
        w.DragOverData(data, ref effect); return 0;
    }
    public int DragLeave()
    {
        last = null;
        var host = HostApp.Current; if (host != null) foreach (var w in host.Widgets) w.DragLeaveData();
        return 0;
    }
    public int Drop(ComIDataObject d, int keyState, POINTL pt, ref int effect)
    {
        var w = Hit(); var data = Wrap(d);
        if (w == null || data == null) { effect = 0; return 0; }
        last = null;
        w.DropData(data, ref effect); return 0;
    }
}
