using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

// ---------------------------------------------------------------- smooth mouse-wheel scrolling inside an open folder (every folder, not only Games)
// The wheel works anywhere over the folder card (also between icons), glides to the target instead of jumping, and a slim bar shows
// that there is more below / above (faint while idle, brighter while scrolling). A folder that fits on screen ignores the wheel as before.
class SmoothScroll
{
    public readonly ScrollViewer Viewer;
    public readonly Border Bar;
    readonly FrameworkElement overlay;
    double target, cur; bool animating;
    DispatcherTimer idle; bool hooked; TimeSpan lastRt, lastApplied;
    public double Step = 110;   // pixels per wheel notch (about one row of icons)
    public double Target { get { return target; } }
    public bool Animating { get { return animating; } }
    public bool Scrollable { get { return Viewer.ScrollableHeight > 0.5; } }

    public static SmoothScroll Attach(UIElement area, ScrollViewer sv, Panel overlay) { return new SmoothScroll(area, sv, overlay); }
    SmoothScroll(UIElement area, ScrollViewer sv, Panel ov)
    {
        Viewer = sv; overlay = ov;
        Bar = new Border { Width = 5, CornerRadius = new CornerRadius(2.5), Background = new SolidColorBrush(Color.FromArgb(0xB0, 255, 255, 255)), HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Opacity = 0, Tag = "folder-scrollbar", Height = 0 };
        ov.Children.Add(Bar);
        area.PreviewMouseWheel += (s, e) => { if (Wheel(e.Delta)) e.Handled = true; };
        sv.ScrollChanged += (s, e) => UpdateBar(animating);
        ov.SizeChanged += (s, e) => UpdateBar(false);
        sv.Loaded += (s, e) => UpdateBar(false);
    }
    // returns true when the wheel was used (the folder scrolls)
    public bool Wheel(int delta)
    {
        if (!Scrollable) return false;
        ScrollBy(-delta / 120.0 * Step);
        return true;
    }
    public void ScrollBy(double d)
    {
        double from = animating ? target : Viewer.VerticalOffset;
        if (!animating) cur = Viewer.VerticalOffset;
        target = Math.Max(0, Math.Min(Viewer.ScrollableHeight, from + d));
        if (Math.Abs(target - cur) < 0.5) return;
        if (!animating) { animating = true; lastRt = TimeSpan.Zero; lastApplied = TimeSpan.Zero; }
        Hook();
        UpdateBar(true);
    }
    // v0.10: driven by the composition clock (one step per frame the screen really shows, 144 Hz on a 144 Hz monitor), time-based easing.
    // The content is drawn from a GPU cache while gliding, so a frame is only a move of a texture (no re-render of the tiles).
    void Hook()
    {
        if (hooked) return; hooked = true;
        var c = Viewer.Content as UIElement; if (c != null && c.CacheMode == null) { Motion.Cache(c); cached = true; }
        Motion.Pace(true); CompositionTarget.Rendering += OnRender;
    }
    bool cached;
    void Unhook()
    {
        if (!hooked) return; hooked = false; CompositionTarget.Rendering -= OnRender; Motion.Pace(false);
        var c = Viewer.Content as UIElement; if (c != null && cached) { c.CacheMode = null; cached = false; }
    }
    void OnRender(object s, EventArgs e)
    {
        var re = e as RenderingEventArgs; TimeSpan rt = re != null ? re.RenderingTime : TimeSpan.FromTicks(DateTime.UtcNow.Ticks);
        if (rt == lastRt) return;   // several Rendering calls for one frame
        if (lastApplied != TimeSpan.Zero && (rt - lastApplied).TotalSeconds < Motion.FrameGap() * 0.85) { lastRt = rt; return; }   // the chosen refresh rate (Settings) caps every animation
        double dt = lastApplied == TimeSpan.Zero ? Motion.FrameGap() : (rt - lastApplied).TotalSeconds;
        lastRt = rt; lastApplied = rt;
        Frame(Math.Max(0.001, Math.Min(0.05, dt)));
    }
    public int Frames;
    void Frame(double dt)
    {
        Frames++;
        target = Math.Max(0, Math.Min(Viewer.ScrollableHeight, target));   // the range can change while gliding (search, rescan): never past the last row
        cur = Ease(cur, target, dt);
        if (Math.Abs(target - cur) < 0.5) { cur = target; animating = false; Unhook(); }
        Viewer.ScrollToVerticalOffset(cur);
        if (!animating) UpdateBar(false);
    }
    // pure: one time-based easing step (same feel at 60, 144 or 240 Hz)
    public static double Ease(double cur, double target, double dt) { return cur + (target - cur) * (1 - Math.Exp(-dt * 15)); }
    public void UpdateBar(bool active)
    {
        try
        {
            if (!Scrollable || Viewer.ViewportHeight <= 0 || overlay.ActualHeight <= 0) { Bar.BeginAnimation(UIElement.OpacityProperty, null); Bar.Opacity = 0; return; }
            const double m = 14;
            double track = Math.Max(10, overlay.ActualHeight - 2 * m);
            double h = Math.Max(30, track * Viewer.ViewportHeight / Math.Max(1, Viewer.ExtentHeight));
            double frac = Viewer.ScrollableHeight > 0 ? Math.Max(0, Math.Min(1, Viewer.VerticalOffset / Viewer.ScrollableHeight)) : 0;
            Bar.Height = h; Bar.Margin = new Thickness(0, m + (track - h) * frac, 6, 0);
            double want = active ? 0.9 : 0.38;
            if (Math.Abs(Bar.Opacity - want) > 0.01) Bar.BeginAnimation(UIElement.OpacityProperty, Motion.P(new DoubleAnimation(want, TimeSpan.FromMilliseconds(active ? 120 : 380))));
            if (active)
            {
                if (idle == null) { idle = new DispatcherTimer(DispatcherPriority.Background, Viewer.Dispatcher) { Interval = TimeSpan.FromMilliseconds(900) }; idle.Tick += (s, e) => { idle.Stop(); if (!animating) UpdateBar(false); }; }
                idle.Stop(); idle.Start();
            }
        }
        catch { }
    }
    public void Stop() { Unhook(); if (idle != null) idle.Stop(); animating = false; }
}

// ---------------------------------------------------------------- an opened folder gets the keyboard right away (typing starts the search with the very first letter)
static class FocusHelp
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr pid);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool attach);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SetFocus(IntPtr h);
    public static bool IsForeground(IntPtr h) { return h != IntPtr.Zero && GetForegroundWindow() == h; }
    // only called when the user just opened a folder: join the foreground window's input queue for a moment so Windows lets us take the focus
    public static bool Take(IntPtr h)
    {
        if (h == IntPtr.Zero) return false;
        IntPtr fg = GetForegroundWindow(); if (fg == h) return true;
        uint ft = fg == IntPtr.Zero ? 0 : GetWindowThreadProcessId(fg, IntPtr.Zero), me = GetCurrentThreadId();
        bool att = ft != 0 && ft != me && AttachThreadInput(me, ft, true);
        try { BringWindowToTop(h); SetForegroundWindow(h); SetFocus(h); }
        finally { if (att) AttachThreadInput(me, ft, false); }
        return GetForegroundWindow() == h;
    }
}
