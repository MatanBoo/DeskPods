using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

// ======================================================================= Music (Windows media session: any player that shows in the Windows volume flyout) + master volume

static class MediaCtl
{
    static object mgr;   // GlobalSystemMediaTransportControlsSessionManager (kept as object so a Windows without it never loads the type)
    public static bool Broken;
    static T W<T>(Windows.Foundation.IAsyncOperation<T> op, int ms) { return W(op, ms, true); }
    static T W<T>(Windows.Foundation.IAsyncOperation<T> op, int ms, bool close)
    {
        try
        {
            var t0 = Environment.TickCount;
            while (op.Status == Windows.Foundation.AsyncStatus.Started) { System.Threading.Thread.Sleep(4); if (Environment.TickCount - t0 > ms) throw new TimeoutException(); }
            if (op.Status != Windows.Foundation.AsyncStatus.Completed) throw new InvalidOperationException("media " + op.Status);
            return op.GetResults();
        }
        finally { if (close) try { ((Windows.Foundation.IAsyncInfo)op).Close(); } catch { } }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static Windows.Media.Control.GlobalSystemMediaTransportControlsSession Session()
    {
        if (mgr == null) mgr = W(Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager.RequestAsync(), 4000, false);
        return ((Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager)mgr).GetCurrentSession();
    }
    // pool thread
    public static MediaSnap Poll(string lastKey)
    {
        var r = new MediaSnap();
        if (Broken) return r;
        try { PollCore(r, lastKey); }
        catch (TypeLoadException) { Broken = true; }
        catch (FileNotFoundException) { Broken = true; }
        catch (Exception) { mgr = null; }
        return r;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void PollCore(MediaSnap r, string lastKey)
    {
        var s = Session(); if (s == null) return;
        var p = W(s.TryGetMediaPropertiesAsync(), 3000);
        try
        {
            r.Has = true; r.App = s.SourceAppUserModelId ?? "";
            r.Title = p.Title ?? ""; r.Artist = p.Artist ?? ""; r.Album = p.AlbumTitle ?? "";
            r.Key = r.App + "|" + r.Title + "|" + r.Artist + "|" + r.Album + "|" + (p.Thumbnail != null);
            var pi = s.GetPlaybackInfo(); r.Playing = pi != null && pi.PlaybackStatus == Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            if (r.Key != lastKey)
            {
                r.ArtChanged = true;
                if (p.Thumbnail != null)
                {
                    Windows.Storage.Streams.IRandomAccessStreamWithContentType st = null;
                    Windows.Storage.Streams.DataReader dr = null;
                    try
                    {
                        st = W(p.Thumbnail.OpenReadAsync(), 3000);
                        ulong size = st.Size; if (size > 0 && size < 8 * 1024 * 1024)
                        {
                            dr = new Windows.Storage.Streams.DataReader(st); uint n = W(dr.LoadAsync((uint)size), 3000);
                            var b = new byte[n]; dr.ReadBytes(b); r.Art = b;
                        }
                    }
                    catch { }
                    finally
                    {
                        if (dr != null) try { dr.Dispose(); } catch { }
                        if (st != null) try { st.Dispose(); } catch { }
                    }
                }
            }
        }
        finally { var dp = p as IDisposable; if (dp != null) try { dp.Dispose(); } catch { } }
    }
    // 0 = previous, 1 = play/pause, 2 = next (pool thread)
    public static void Cmd(int c)
    {
        if (Broken) return;
        try { CmdCore(c); } catch { mgr = null; }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void CmdCore(int c)
    {
        var s = Session(); if (s == null) return;
        if (c == 0) W(s.TrySkipPreviousAsync(), 3000); else if (c == 2) W(s.TrySkipNextAsync(), 3000); else W(s.TryTogglePlayPauseAsync(), 3000);
    }
}

static class MasterVolume
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCo { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator { [PreserveSig] int EnumAudioEndpoints(int f, int m, out IntPtr c); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr p); [PreserveSig] int UnregisterControlChangeNotify(IntPtr p); [PreserveSig] int GetChannelCount(out uint c);
        [PreserveSig] int SetMasterVolumeLevel(float l, ref Guid ctx); [PreserveSig] int SetMasterVolumeLevelScalar(float l, ref Guid ctx);
        [PreserveSig] int GetMasterVolumeLevel(out float l); [PreserveSig] int GetMasterVolumeLevelScalar(out float l);
        [PreserveSig] int SetChannelVolumeLevel(uint ch, float l, ref Guid ctx); [PreserveSig] int SetChannelVolumeLevelScalar(uint ch, float l, ref Guid ctx);
        [PreserveSig] int GetChannelVolumeLevel(uint ch, out float l); [PreserveSig] int GetChannelVolumeLevelScalar(uint ch, out float l);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid ctx); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
    static IMMDeviceEnumerator en;
    static IMMDevice dev;
    static IAudioEndpointVolume ep; static DateTime epAt;
    static void ReleaseEp()
    {
        if (ep != null) { try { Marshal.ReleaseComObject(ep); } catch { } ep = null; }
        if (dev != null) { try { Marshal.ReleaseComObject(dev); } catch { } dev = null; }
    }
    static IAudioEndpointVolume Ep()
    {
        if (ep != null && (DateTime.UtcNow - epAt).TotalSeconds < 20) return ep;   // re-read now and then: the default device may change
        try
        {
            ReleaseEp();
            if (en == null) en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
            if (en.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return null;
            var iid = typeof(IAudioEndpointVolume).GUID; object o;
            if (dev.Activate(ref iid, 23, IntPtr.Zero, out o) != 0) return null;
            ep = (IAudioEndpointVolume)o; epAt = DateTime.UtcNow; return ep;
        }
        catch { ReleaseEp(); en = null; return null; }
    }
    public static double Get() { try { var e = Ep(); float v; if (e != null && e.GetMasterVolumeLevelScalar(out v) == 0) return v; } catch { ep = null; } return double.NaN; }
    public static bool Muted() { try { var e = Ep(); bool m; if (e != null && e.GetMute(out m) == 0) return m; } catch { ep = null; } return false; }
    public static void Set(double v) { try { var e = Ep(); var g = Guid.Empty; if (e != null) { e.SetMasterVolumeLevelScalar((float)Math.Max(0, Math.Min(1, v)), ref g); if (v > 0 && Muted()) e.SetMute(false, ref g); } } catch { ep = null; } }
    public static void ToggleMute() { try { var e = Ep(); var g = Guid.Empty; if (e != null) e.SetMute(!Muted(), ref g); } catch { ep = null; } }
}

class MusicWidget : DeskCard
{
    readonly DispatcherTimer t; MediaSnap snap = new MediaSnap(); string lastKey = ""; BitmapSource art; bool busy, dragVol; int tick;
    TextBlock title, sub, playIc, volIc; Border artB; Border volFill, volKnob; double volW = 150;
    public MusicWidget(WCfg c) : base("music", c)
    {
        t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(1200) };
        t.Tick += (s, e) => { if (DeskCard.Quiet) return; PollNow(); }; t.Start();
        Loaded += (s, e) => PollNow();
    }
    public static MediaSnap DemoSnap;   // --officialshots
    public override void Stop() { t.Stop(); ListenLog.Finish(); }
    void PollNow()
    {
        if (DemoSnap != null) { snap = DemoSnap; Show(); return; }
        tick++; if ((GameMode.Lite || DeskCard.Quiet) && tick % 5 != 0) return;
        if (busy) return; busy = true; string lk = lastKey;
        WNet.Async(Dispatcher, () => MediaCtl.Poll(lk), s =>
        {
            busy = false;
            if (s.ArtChanged) { lastKey = s.Key; art = Decode(s.Art); }
            snap = s; Show(); UpdateVol();
            ListenLog.Feed(s, DateTime.Now);   // v0.12.4 listening summary (local only)
        }, ex => { busy = false; });
    }
    static BitmapSource Decode(byte[] b)
    {
        if (b == null || b.Length == 0) return null;
        try { var bi = new BitmapImage(); bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.DecodePixelWidth = 300; using (var ms = new MemoryStream(b)) { bi.StreamSource = ms; bi.EndInit(); } bi.Freeze(); return bi; } catch { return null; }
    }
    void Cmd(int c)
    {
        if (c == 1) { snap.Playing = !snap.Playing; Show(); }
        WNet.Async(Dispatcher, () => { MediaCtl.Cmd(c); return 0; }, r => { System.Threading.Thread.Sleep(0); PollSoon(); }, ex => { });
    }
    void PollSoon() { var d = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) }; d.Tick += (s, e) => { d.Stop(); PollNow(); }; d.Start(); }
    protected override void Build()
    {
        bool v = C.orient == "v"; double A = v ? 220 : 84;
        artB = new Border { Width = A, Height = A, CornerRadius = new CornerRadius(v ? 18 : 14), Background = Fg(0.08), ClipToBounds = true };
        title = T("", v ? 16 : 15, true, 1); title.TextWrapping = TextWrapping.NoWrap; title.MaxWidth = v ? 220 : 210;
        sub = T("", 12, false, 0.6); sub.TextWrapping = TextWrapping.NoWrap; sub.MaxWidth = v ? 220 : 210;
        var ctl = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-6, 6, 0, 0), FlowDirection = FlowDirection.LeftToRight, HorizontalAlignment = v ? HorizontalAlignment.Center : HorizontalAlignment.Left };
        ctl.Children.Add(IconBtn("\uE892", 14, () => Cmd(0)));
        var pb = IconBtn("\uE768", 18, () => Cmd(1)); playIc = (TextBlock)pb.Child; pb.Background = Fg(0.12); pb.MouseLeave += (s, e) => pb.Background = Fg(0.12); ctl.Children.Add(pb);
        ctl.Children.Add(IconBtn("\uE893", 14, () => Cmd(2)));
        var vol = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0), FlowDirection = FlowDirection.LeftToRight, HorizontalAlignment = v ? HorizontalAlignment.Center : HorizontalAlignment.Left };
        var vb = IconBtn("\uE767", 12, () => { MasterVolume.ToggleMute(); UpdateVol(); }); vb.Width = vb.Height = 28; volIc = (TextBlock)vb.Child; vol.Children.Add(vb);
        vol.Children.Add(VolSlider());
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = v ? new Thickness(0, 12, 0, 0) : new Thickness(14, 0, 0, 0), Width = v ? 220 : 210 };
        if (v) { title.HorizontalAlignment = HorizontalAlignment.Center; sub.HorizontalAlignment = HorizontalAlignment.Center; }
        text.Children.Add(title); text.Children.Add(sub); text.Children.Add(ctl); text.Children.Add(vol);
        var root = new StackPanel { Orientation = v ? Orientation.Vertical : Orientation.Horizontal };
        root.Children.Add(artB); root.Children.Add(text);
        Card.Child = root;
        Show(); UpdateVol();
    }
    FrameworkElement VolSlider()
    {
        var host = new Grid { Width = volW + 16, Height = 26, Background = Brushes.Transparent, Tag = "ia", Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center };
        var track = new Border { Height = 4, CornerRadius = new CornerRadius(2), Background = Fg(0.22), Margin = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        volFill = new Border { Height = 4, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(C.style == "accent" ? Colors.White : AccentC), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        volKnob = new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(7), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        host.Children.Add(track); host.Children.Add(volFill); host.Children.Add(volKnob);
        Action<Point> set = p => { double f = Math.Max(0, Math.Min(1, (p.X - 8) / volW)); MasterVolume.Set(f); PaintVol(f); };
        host.MouseLeftButtonDown += (s, e) => { e.Handled = true; dragVol = true; host.CaptureMouse(); set(e.GetPosition(host)); };
        host.MouseMove += (s, e) => { if (dragVol) set(e.GetPosition(host)); };
        host.MouseLeftButtonUp += (s, e) => { e.Handled = true; dragVol = false; host.ReleaseMouseCapture(); };
        host.MouseWheel += (s, e) => { double v = MasterVolume.Get(); if (double.IsNaN(v)) return; v = Math.Max(0, Math.Min(1, v + (e.Delta > 0 ? 0.04 : -0.04))); MasterVolume.Set(v); PaintVol(v); e.Handled = true; };
        return host;
    }
    void PaintVol(double f)
    {
        if (volFill == null) return;
        volFill.Width = Math.Max(0.1, f * volW); volKnob.Margin = new Thickness(8 + f * volW - 7, 0, 0, 0);
        volFill.ToolTip = volKnob.ToolTip = Math.Round(f * 100) + "%";
    }
    void UpdateVol()
    {
        if (dragVol || volFill == null) return;
        double v = MasterVolume.Get(); if (double.IsNaN(v)) v = 0;
        PaintVol(v);
        bool m = MasterVolume.Muted(); volIc.Text = m ? "\uE74F" : v < 0.01 ? "\uE992" : v < 0.34 ? "\uE993" : v < 0.67 ? "\uE994" : "\uE995";
    }
    void Show()
    {
        if (title == null) return;
        if (!snap.Has || (snap.Title == "" && snap.Artist == "")) { title.Text = MediaCtl.Broken ? L.T("לא נתמך בגרסת Windows הזו") : L.T("שום דבר לא מתנגן"); sub.Text = L.T("הפעל מוזיקה בכל נגן"); }
        else { title.Text = snap.Title; sub.Text = string.Join(" · ", new[] { snap.Artist, snap.Album }.Where(x => !string.IsNullOrEmpty(x))); }
        playIc.Text = snap.Playing ? "\uE769" : "\uE768";
        if (art != null)
        {
            var im = artB.Child as Image;
            if (im == null || im.Source != art) artB.Child = new Image { Source = art, Stretch = Stretch.UniformToFill };
        }
        else if (!(artB.Child is TextBlock)) { var ic = Icon("\uE8D6", artB.Width * 0.38, 0.5); ic.HorizontalAlignment = HorizontalAlignment.Center; ic.VerticalAlignment = VerticalAlignment.Center; artB.Child = ic; }
    }
}

// ======================================================================= Clock (digital / analog / minimal / ring)
class ClockWidget : DeskCard
{
    readonly DispatcherTimer t; Action upd;
    public ClockWidget(WCfg c) : base("clock", c)
    {
        t = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromSeconds(1) };
        t.Tick += (s, e) => { if (DeskCard.Quiet) return; if (upd != null) upd(); Retime(); };
        t.Start();
    }
    public override void Stop() { t.Stop(); }
    void Retime()
    {
        bool fast = C.seconds;
        var now = DateTime.Now;
        t.Interval = fast ? TimeSpan.FromMilliseconds(1000 - now.Millisecond + 5) : TimeSpan.FromMilliseconds((60 - now.Second) * 1000 - now.Millisecond + 20);
    }
    string TimeStr(DateTime d) { return d.ToString(C.h24 ? "HH:mm" : "h:mm", CultureInfo.InvariantCulture); }
    protected override void Build()
    {
        var ci = WCulture.Get(); bool h = C.orient == "h";
        FrameworkElement el;
        switch (C.design)
        {
            case "analog": el = Analog(150); break;
            case "ring": el = Ring(150); break;
            case "minimal":
                {
                    var tt = T("", 68, false, 1); tt.FontWeight = FontWeights.Thin; tt.FlowDirection = FlowDirection.LeftToRight;
                    var dd = T("", 13, true, 0.7);
                    var sp = new StackPanel { Orientation = h ? Orientation.Horizontal : Orientation.Vertical }; dd.VerticalAlignment = VerticalAlignment.Center; dd.Margin = h ? new Thickness(14, 0, 0, 0) : new Thickness(4, -6, 0, 0);
                    sp.Children.Add(tt); sp.Children.Add(dd); el = sp;
                    upd = () => { var n = DateTime.Now; tt.Text = TimeStr(n) + (C.seconds ? ":" + n.ToString("ss") : ""); dd.Text = n.ToString("dddd", ci).ToUpper(ci); };
                    break;
                }
            default:
                {
                    var tt = T("", 54, false, 1); tt.FontWeight = FontWeights.Light; tt.FlowDirection = FlowDirection.LeftToRight;
                    var ss = T("", 20, false, 0.6); ss.FlowDirection = FlowDirection.LeftToRight; ss.VerticalAlignment = VerticalAlignment.Bottom; ss.Margin = new Thickness(4, 0, 0, 12);
                    var ap = T("", 16, true, 0.7); ap.VerticalAlignment = VerticalAlignment.Bottom; ap.Margin = new Thickness(6, 0, 0, 13);
                    var row = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight }; row.Children.Add(tt); row.Children.Add(ss); row.Children.Add(ap);
                    var dd = T("", 14, false, 0.72);
                    var sp = new StackPanel { Orientation = h ? Orientation.Horizontal : Orientation.Vertical }; dd.VerticalAlignment = VerticalAlignment.Center; dd.Margin = h ? new Thickness(16, 0, 0, 0) : new Thickness(4, -4, 0, 0);
                    sp.Children.Add(row); sp.Children.Add(dd); el = sp;
                    upd = () => { var n = DateTime.Now; tt.Text = TimeStr(n); ss.Text = C.seconds ? n.ToString("ss") : ""; ap.Text = C.h24 ? "" : n.ToString("tt", CultureInfo.GetCultureInfo("en-US")); dd.Text = n.ToString("dddd, d MMMM", ci); };
                    break;
                }
        }
        Card.Child = el; if (upd != null) upd(); Retime();
    }
    FrameworkElement Analog(double S)
    {
        var cv = new Canvas { Width = S, Height = S, FlowDirection = FlowDirection.LeftToRight };
        cv.Children.Add(new Ellipse { Width = S, Height = S, Fill = Fg(0.06), Stroke = Fg(0.25), StrokeThickness = 1.5 });
        for (int i = 0; i < 60; i++)
        {
            double a = i * Math.PI / 30, r1 = S / 2 - 6, r0 = r1 - (i % 5 == 0 ? 10 : 4);
            cv.Children.Add(new Line { X1 = S / 2 + r0 * Math.Sin(a), Y1 = S / 2 - r0 * Math.Cos(a), X2 = S / 2 + r1 * Math.Sin(a), Y2 = S / 2 - r1 * Math.Cos(a), Stroke = Fg(i % 5 == 0 ? 0.85 : 0.3), StrokeThickness = i % 5 == 0 ? 2.2 : 1, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
        }
        Func<double, double, Line> hand = (len, th) => new Line { X1 = S / 2, Y1 = S / 2, Stroke = Fg(1), StrokeThickness = th, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        var hh = hand(S * 0.25, 4.5); var mm = hand(S * 0.36, 3); var sc = new Line { X1 = S / 2, Y1 = S / 2, Stroke = new SolidColorBrush(AccentC), StrokeThickness = 1.6, StrokeEndLineCap = PenLineCap.Round };
        cv.Children.Add(hh); cv.Children.Add(mm); if (C.seconds) cv.Children.Add(sc);
        var dot = new Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(C.seconds ? AccentC : Colors.White) }; Canvas.SetLeft(dot, S / 2 - 4); Canvas.SetTop(dot, S / 2 - 4); cv.Children.Add(dot);
        var dd = T("", 13, true, 0.75);
        upd = () =>
        {
            var n = DateTime.Now; double hA = ((n.Hour % 12) + n.Minute / 60.0) * Math.PI / 6, mA = (n.Minute + n.Second / 60.0) * Math.PI / 30, sA = n.Second * Math.PI / 30;
            hh.X2 = S / 2 + S * 0.25 * Math.Sin(hA); hh.Y2 = S / 2 - S * 0.25 * Math.Cos(hA);
            mm.X2 = S / 2 + S * 0.36 * Math.Sin(mA); mm.Y2 = S / 2 - S * 0.36 * Math.Cos(mA);
            sc.X2 = S / 2 + S * 0.41 * Math.Sin(sA); sc.Y2 = S / 2 - S * 0.41 * Math.Cos(sA);
            dd.Text = n.ToString("ddd d MMM", WCulture.Get());
        };
        return Wrap(cv, dd);
    }
    FrameworkElement Ring(double S)
    {
        var g = new Grid { Width = S, Height = S, FlowDirection = FlowDirection.LeftToRight };
        g.Children.Add(new Ellipse { Stroke = Fg(0.14), StrokeThickness = 7 });
        var arc = new System.Windows.Shapes.Path { Stroke = new SolidColorBrush(AccentC), StrokeThickness = 7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        g.Children.Add(arc);
        var tt = T("", 34, false, 1); tt.FontWeight = FontWeights.Light; tt.HorizontalAlignment = HorizontalAlignment.Center; tt.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(tt);
        var dd = T("", 13, true, 0.75);
        upd = () =>
        {
            var n = DateTime.Now; double f = C.seconds ? (n.Second + 1) / 60.0 : (n.Minute + 1) / 60.0;
            double r = S / 2 - 3.5, a = Math.Min(0.9999, f) * 2 * Math.PI;
            var pf = new PathFigure { StartPoint = new Point(S / 2, S / 2 - r) };
            pf.Segments.Add(new ArcSegment(new Point(S / 2 + r * Math.Sin(a), S / 2 - r * Math.Cos(a)), new Size(r, r), 0, a > Math.PI, SweepDirection.Clockwise, true));
            var pg = new PathGeometry(); pg.Figures.Add(pf); arc.Data = pg;
            tt.Text = TimeStr(n); dd.Text = n.ToString("ddd d MMM", WCulture.Get());
        };
        return Wrap(g, dd);
    }
    FrameworkElement Wrap(FrameworkElement face, TextBlock date)
    {
        bool h = C.orient == "h";
        var sp = new StackPanel { Orientation = h ? Orientation.Horizontal : Orientation.Vertical };
        date.HorizontalAlignment = h ? HorizontalAlignment.Left : HorizontalAlignment.Center; date.VerticalAlignment = VerticalAlignment.Center;
        date.Margin = h ? new Thickness(16, 0, 0, 0) : new Thickness(0, 10, 0, 0);
        sp.Children.Add(face); sp.Children.Add(date); return sp;
    }
}

// ======================================================================= Weather (Open-Meteo, no key; city from Settings or a rough location from the internet address, never the Windows location service)

static class Weather
{
    // pool thread
    public static WxData Load(WCfg c)
    {
        double lat = c.lat, lon = c.lon; string city = c.city;
        if (c.autoLoc || (lat == 0 && lon == 0)) { var g = IpLocate(); if (g != null) { lat = g.Lat; lon = g.Lon; city = g.Name; } }
        if (lat == 0 && lon == 0) throw new InvalidDataException("no location");   // never show the weather of "0,0" (the middle of the ocean)
        string url = "https://api.open-meteo.com/v1/forecast?latitude=" + lat.ToString("0.####", CultureInfo.InvariantCulture) + "&longitude=" + lon.ToString("0.####", CultureInfo.InvariantCulture) +
            "&current=temperature_2m,apparent_temperature,relative_humidity_2m,weather_code,is_day,wind_speed_10m&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=6" +
            (c.units == "f" ? "&temperature_unit=fahrenheit&wind_speed_unit=mph" : "");
        WxData d;
        try { d = Parse(WNet.Get(url, 10000)); }
        catch (Exception ex) { Crash.Note("[weather] open-meteo failed (" + ex.Message + "), using MET Norway"); d = LoadMet(lat, lon, c.units == "f"); }
        d.City = city ?? ""; return d;
    }

    // ---- v0.12.1: second free source (MET Norway, no key). Used when Open-Meteo refuses (e.g. "429 too many requests" on a shared VPN address).
    public static WxData LoadMet(double lat, double lon, bool fahrenheit)
    {
        string url = "https://api.met.no/weatherapi/locationforecast/2.0/compact?lat=" + lat.ToString("0.####", CultureInfo.InvariantCulture) + "&lon=" + lon.ToString("0.####", CultureInfo.InvariantCulture);
        string ua = WNet.UserAgent; WNet.UserAgent = "DeskPods-Widgets/0.12 github.com/MatanBoo";
        try { return ParseMet(WNet.Get(url, 10000), lon, fahrenheit, DateTime.UtcNow); } finally { WNet.UserAgent = ua; }
    }
    public static int MetCode(string sym, out bool day)
    {
        sym = (sym ?? "").ToLowerInvariant(); day = !sym.EndsWith("_night");
        int u = sym.IndexOf('_'); string s = u > 0 ? sym.Substring(0, u) : sym;
        if (s.Contains("thunder")) return 95;
        if (s == "clearsky") return 0; if (s == "fair") return 1; if (s == "partlycloudy") return 2; if (s == "cloudy") return 3; if (s == "fog") return 45;
        if (s.Contains("sleet")) return 66;
        if (s.Contains("snowshowers")) return 85;
        if (s.Contains("snow")) return s.StartsWith("light") ? 71 : s.StartsWith("heavy") ? 75 : 73;
        if (s.Contains("rainshowers")) return s.StartsWith("light") ? 80 : s.StartsWith("heavy") ? 82 : 81;
        if (s.Contains("rain")) return s.StartsWith("light") ? 61 : s.StartsWith("heavy") ? 65 : 63;
        return 3;
    }
    public static WxData ParseMet(string json, double lon, bool fahrenheit, DateTime nowUtc)
    {
        Func<double, double> T = c => fahrenheit ? c * 9 / 5 + 32 : c;
        var ts = WJ.Arr(WJ.At(WJ.Parse(json), "properties", "timeseries"));
        if (ts.Length == 0) throw new InvalidDataException("no weather");
        double off = Math.Round(lon / 15.0);   // local time, near enough for "which day"
        var d = new WxData { Got = DateTime.Now };
        object first = ts[0];
        foreach (var e in ts) { DateTime t; if (DateTime.TryParse(WJ.Str(WJ.At(e, "time")), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out t) && t <= nowUtc) first = e; else break; }
        var det = WJ.At(first, "data", "instant", "details");
        d.Temp = T(WJ.Num(WJ.At(det, "air_temperature"), double.NaN)); d.Feels = d.Temp; d.Hum = WJ.Num(WJ.At(det, "relative_humidity"), double.NaN);
        d.Wind = WJ.Num(WJ.At(det, "wind_speed"), double.NaN) * (fahrenheit ? 2.23694 : 3.6);
        bool day; d.Code = MetCode(WJ.Str(WJ.At(first, "data", "next_1_hours", "summary", "symbol_code")) ?? WJ.Str(WJ.At(first, "data", "next_6_hours", "summary", "symbol_code")), out day); d.Day = day;
        var days = new SortedDictionary<DateTime, WxDay>(); var best = new Dictionary<DateTime, double>();
        foreach (var e in ts)
        {
            DateTime t; if (!DateTime.TryParse(WJ.Str(WJ.At(e, "time")), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out t)) continue;
            var lt = t.AddHours(off); var key = lt.Date; double v = T(WJ.Num(WJ.At(e, "data", "instant", "details", "air_temperature"), double.NaN)); if (double.IsNaN(v)) continue;
            WxDay wd; if (!days.TryGetValue(key, out wd)) { if (days.Count >= 6) break; wd = new WxDay { Date = key, Max = v, Min = v, Code = 3 }; days[key] = wd; best[key] = 99; }
            wd.Max = Math.Max(wd.Max, v); wd.Min = Math.Min(wd.Min, v);
            string sym = WJ.Str(WJ.At(e, "data", "next_6_hours", "summary", "symbol_code")) ?? WJ.Str(WJ.At(e, "data", "next_1_hours", "summary", "symbol_code"));
            double dist = Math.Abs(lt.Hour - 12); bool dd;
            if (sym != null && dist < best[key]) { best[key] = dist; wd.Code = MetCode(sym, out dd); }
        }
        d.Days = days.Values.ToList();
        if (double.IsNaN(d.Temp)) throw new InvalidDataException("no weather");
        return d;
    }
    public static WxData Parse(string json)
    {
        var o = WJ.Parse(json); var d = new WxData { Got = DateTime.Now };
        d.Temp = WJ.Num(WJ.At(o, "current", "temperature_2m"), double.NaN); d.Feels = WJ.Num(WJ.At(o, "current", "apparent_temperature"), double.NaN);
        d.Hum = WJ.Num(WJ.At(o, "current", "relative_humidity_2m"), double.NaN); d.Wind = WJ.Num(WJ.At(o, "current", "wind_speed_10m"), double.NaN);
        d.Code = (int)WJ.Num(WJ.At(o, "current", "weather_code"), 0); d.Day = WJ.Num(WJ.At(o, "current", "is_day"), 1) > 0;
        var t = WJ.Arr(WJ.At(o, "daily", "time")); var cd = WJ.Arr(WJ.At(o, "daily", "weather_code")); var mx = WJ.Arr(WJ.At(o, "daily", "temperature_2m_max")); var mn = WJ.Arr(WJ.At(o, "daily", "temperature_2m_min"));
        for (int i = 0; i < t.Length && i < cd.Length && i < mx.Length && i < mn.Length; i++)
        {
            DateTime dt; if (!DateTime.TryParseExact(WJ.Str(t[i]), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) continue;
            d.Days.Add(new WxDay { Date = dt, Code = (int)WJ.Num(cd[i], 0), Max = WJ.Num(mx[i], double.NaN), Min = WJ.Num(mn[i], double.NaN) });
        }
        if (double.IsNaN(d.Temp)) throw new InvalidDataException("no weather");
        return d;
    }
    static GeoHit ipCache; static DateTime ipAt = DateTime.MinValue;
    // rough location from the internet address only (no Windows location prompt); several free sources, the answer is kept for 3 hours
    public static GeoHit IpLocate()
    {
        if (ipCache != null && (DateTime.UtcNow - ipAt).TotalHours < 3) return ipCache;
        var tries = new List<Func<GeoHit>>
        {
            () => { var o = WJ.Parse(WNet.Get("https://ipwho.is/", 6000)); if (!(WJ.At(o, "success") is bool && (bool)WJ.At(o, "success"))) return null; return new GeoHit { Name = WJ.Str(WJ.At(o, "city")), Country = WJ.Str(WJ.At(o, "country")), Code = WJ.Str(WJ.At(o, "country_code")), Lat = WJ.Num(WJ.At(o, "latitude"), 0), Lon = WJ.Num(WJ.At(o, "longitude"), 0) }; },
            () => { var o = WJ.Parse(WNet.Get("https://ipinfo.io/json", 6000)); var ll = (WJ.Str(WJ.At(o, "loc")) ?? "").Split(','); if (ll.Length != 2) return null; return new GeoHit { Name = WJ.Str(WJ.At(o, "city")), Country = WJ.Str(WJ.At(o, "country")), Code = WJ.Str(WJ.At(o, "country")), Lat = double.Parse(ll[0], CultureInfo.InvariantCulture), Lon = double.Parse(ll[1], CultureInfo.InvariantCulture) }; },
            () => { var o = WJ.Parse(WNet.Get("https://get.geojs.io/v1/ip/geo.json", 6000)); return new GeoHit { Name = WJ.Str(WJ.At(o, "city")), Country = WJ.Str(WJ.At(o, "country")), Code = WJ.Str(WJ.At(o, "country_code")), Lat = WJ.Num(WJ.At(o, "latitude"), 0), Lon = WJ.Num(WJ.At(o, "longitude"), 0) }; },
            () => { var o = WJ.Parse(WNet.Get("https://freeipapi.com/api/json", 6000)); return new GeoHit { Name = WJ.Str(WJ.At(o, "cityName")), Country = WJ.Str(WJ.At(o, "countryName")), Code = WJ.Str(WJ.At(o, "countryCode")), Lat = WJ.Num(WJ.At(o, "latitude"), 0), Lon = WJ.Num(WJ.At(o, "longitude"), 0) }; },
        };
        foreach (var t in tries)
        {
            try { var g = t(); if (g != null && !(g.Lat == 0 && g.Lon == 0)) { ipCache = g; ipAt = DateTime.UtcNow; return g; } } catch { }
        }
        return null;
    }
    public static List<GeoHit> Geocode(string name)
    {
        string lang = L.Code == "zh" ? "zh" : (L.Code ?? "en");
        string city, country; SplitPlace(name, out city, out country);
        var all = ParseGeo(WNet.Get("https://geocoding-api.open-meteo.com/v1/search?count=30&format=json&language=" + lang + "&name=" + WNet.Q(city), 8000));
        return FilterCountry(all, country).Take(12).ToList();
    }
    // "Paris, France" / "פריז, צרפת": the part after the comma picks the country (or region) among same-named cities
    public static void SplitPlace(string text, out string city, out string country)
    {
        text = (text ?? "").Replace('，', ',').Replace('،', ',').Trim(); int i = text.IndexOf(',');
        city = i < 0 ? text : text.Substring(0, i).Trim(); country = i < 0 ? "" : text.Substring(i + 1).Trim();
    }
    public static List<GeoHit> FilterCountry(List<GeoHit> all, string country)
    {
        if (string.IsNullOrEmpty(country)) return all;
        var f = all.Where(g => (g.Country ?? "").IndexOf(country, StringComparison.OrdinalIgnoreCase) >= 0 || (g.Admin ?? "").IndexOf(country, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        return f.Count > 0 ? f : all;
    }
    public static List<GeoHit> ParseGeo(string json)
    {
        return WJ.Arr(WJ.At(WJ.Parse(json), "results")).Select(r => new GeoHit { Name = WJ.Str(WJ.At(r, "name")), Admin = WJ.Str(WJ.At(r, "admin1")), Country = WJ.Str(WJ.At(r, "country")), Lat = WJ.Num(WJ.At(r, "latitude"), 0), Lon = WJ.Num(WJ.At(r, "longitude"), 0) }).Where(g => !string.IsNullOrEmpty(g.Name)).ToList();
    }
    public static string Text(int code)
    {
        if (code == 0) return L.T("בהיר");
        if (code == 1) return L.T("בהיר ברובו");
        if (code == 2) return L.T("מעונן חלקית");
        if (code == 3) return L.T("מעונן");
        if (code == 45 || code == 48) return L.T("ערפל");
        if (code >= 51 && code <= 57) return L.T("טפטוף");
        if (code >= 61 && code <= 67) return L.T("גשם");
        if (code >= 71 && code <= 77) return L.T("שלג");
        if (code >= 80 && code <= 82) return L.T("ממטרים");
        if (code == 85 || code == 86) return L.T("ממטרי שלג");
        if (code >= 95) return L.T("סופת רעמים");
        return "";
    }
    // simple vector icons (never emoji, so they look the same everywhere)
    public static FrameworkElement Icon(int code, bool day, double S)
    {
        var cv = new Canvas { Width = S, Height = S, IsHitTestVisible = false, FlowDirection = FlowDirection.LeftToRight };
        var sunC = Color.FromRgb(0xFF, 0xC8, 0x3D); var cloudC = Color.FromRgb(0xE8, 0xEC, 0xF2); var darkCloud = Color.FromRgb(0x9A, 0xA3, 0xB2);
        Action<double, double, double> sun = (cx, cy, r) =>
        {
            if (!day)
            {
                var moon = Geometry.Combine(new EllipseGeometry(new Point(cx, cy), r, r), new EllipseGeometry(new Point(cx + r * 0.55, cy - r * 0.35), r * 0.85, r * 0.85), GeometryCombineMode.Exclude, null);
                cv.Children.Add(new System.Windows.Shapes.Path { Data = moon, Fill = new SolidColorBrush(Color.FromRgb(0xF2, 0xE6, 0xB8)) }); return;
            }
            for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; cv.Children.Add(new Line { X1 = cx + r * 1.3 * Math.Cos(a), Y1 = cy + r * 1.3 * Math.Sin(a), X2 = cx + r * 1.65 * Math.Cos(a), Y2 = cy + r * 1.65 * Math.Sin(a), Stroke = new SolidColorBrush(sunC), StrokeThickness = Math.Max(1.2, S / 22), StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }); }
            var e = new Ellipse { Width = r * 2, Height = r * 2, Fill = new SolidColorBrush(sunC) }; Canvas.SetLeft(e, cx - r); Canvas.SetTop(e, cy - r); cv.Children.Add(e);
        };
        Action<double, double, double, Color> cloud = (x, y, w, c) =>
        {
            var g = new GeometryGroup { FillRule = FillRule.Nonzero };
            g.Children.Add(new EllipseGeometry(new Point(x + w * 0.3, y + w * 0.32), w * 0.22, w * 0.2));
            g.Children.Add(new EllipseGeometry(new Point(x + w * 0.55, y + w * 0.22), w * 0.26, w * 0.24));
            g.Children.Add(new EllipseGeometry(new Point(x + w * 0.78, y + w * 0.35), w * 0.2, w * 0.17));
            g.Children.Add(new RectangleGeometry(new Rect(x + w * 0.12, y + w * 0.3, w * 0.8, w * 0.22), w * 0.11, w * 0.11));
            cv.Children.Add(new System.Windows.Shapes.Path { Data = g.GetFlattenedPathGeometry(), Fill = new SolidColorBrush(c) });
        };
        Action<Color, int> drops = (c, kind) =>
        {
            for (int i = 0; i < 3; i++)
            {
                double x = S * (0.3 + i * 0.2), y = S * 0.7;
                if (kind == 0) cv.Children.Add(new Line { X1 = x, Y1 = y, X2 = x - S * 0.05, Y2 = y + S * 0.16, Stroke = new SolidColorBrush(c), StrokeThickness = Math.Max(1.4, S / 18), StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
                else { var e = new Ellipse { Width = S * 0.09, Height = S * 0.09, Fill = new SolidColorBrush(c) }; Canvas.SetLeft(e, x - S * 0.045); Canvas.SetTop(e, y + S * 0.05); cv.Children.Add(e); }
            }
        };
        var rainC = Color.FromRgb(0x5A, 0xB4, 0xFF);
        if (code == 0) sun(S / 2, S / 2, S * 0.2);
        else if (code == 1 || code == 2) { sun(S * 0.38, S * 0.36, S * 0.16); cloud(S * 0.2, S * 0.34, S * 0.75, cloudC); }
        else if (code == 3) cloud(S * 0.05, S * 0.18, S * 0.9, cloudC);
        else if (code == 45 || code == 48) { for (int i = 0; i < 3; i++) cv.Children.Add(new Line { X1 = S * (0.15 + i * 0.05), X2 = S * (0.85 - i * 0.05), Y1 = S * (0.35 + i * 0.16), Y2 = S * (0.35 + i * 0.16), Stroke = new SolidColorBrush(darkCloud), StrokeThickness = Math.Max(2, S / 12), StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }); }
        else if (code >= 71 && code <= 77 || code == 85 || code == 86) { cloud(S * 0.05, S * 0.08, S * 0.9, cloudC); drops(Colors.White, 1); }
        else if (code >= 95) { cloud(S * 0.05, S * 0.08, S * 0.9, darkCloud); cv.Children.Add(new Polygon { Points = new PointCollection { new Point(S * 0.52, S * 0.55), new Point(S * 0.38, S * 0.78), new Point(S * 0.5, S * 0.78), new Point(S * 0.42, S * 0.98), new Point(S * 0.64, S * 0.7), new Point(S * 0.52, S * 0.7), new Point(S * 0.6, S * 0.55) }, Fill = new SolidColorBrush(sunC) }); }
        else if (code >= 51) { cloud(S * 0.05, S * 0.08, S * 0.9, code >= 61 ? darkCloud : cloudC); drops(rainC, 0); }
        else cloud(S * 0.05, S * 0.18, S * 0.9, cloudC);
        return cv;
    }
}

class WeatherWidget : DeskCard
{
    readonly DispatcherTimer t; WxData data; bool failed, busy; string loadedFor = "";
    public WeatherWidget(WCfg c) : base("weather", c)
    {
        t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(20) };
        t.Tick += (s, e) => { if (DeskCard.Quiet) return; Fetch(); }; t.Start();
        Loaded += (s, e) => Fetch();
    }
    public override void Stop() { t.Stop(); }
    string Key { get { return C.autoLoc + "|" + C.lat + "|" + C.lon + "|" + C.units; } }
    public static WxData DemoData;   // --officialshots
    void Fetch()
    {
        if (DemoData != null) { data = DemoData; failed = false; loadedFor = Key; Build(); return; }
        if (busy) return; if ((GameMode.Lite || DeskCard.Quiet) && data != null) return;
        busy = true; var c = C.Clone(); string k = Key;
        WNet.Async(Dispatcher, () => Weather.Load(c), d => { busy = false; data = d; failed = false; loadedFor = k; t.Interval = TimeSpan.FromMinutes(20); Build(); },
            ex => { busy = false; failed = data == null; t.Interval = TimeSpan.FromMinutes(3); Build(); });
    }
    protected override void Build()
    {
        if (IsLoaded && Key != loadedFor && !busy) { Fetch(); }
        bool h = C.orient == "h"; var ci = WCulture.Get(); string u = "\u00B0";
        var root = new StackPanel { Orientation = h ? Orientation.Horizontal : Orientation.Vertical };
        var cur = new StackPanel { MinWidth = 200 };
        var top = new StackPanel { Orientation = Orientation.Horizontal };
        var pin = Icon("\uE707", 12, 0.6); pin.VerticalAlignment = VerticalAlignment.Center; pin.Margin = new Thickness(0, 0, 6, 0); top.Children.Add(pin);
        top.Children.Add(T(data == null ? (failed ? L.T("אין חיבור לנתוני מזג האוויר") : L.T("טוען…")) : (string.IsNullOrEmpty(data.City) ? (string.IsNullOrEmpty(C.city) ? L.T("המיקום שלי") : C.city) : (C.autoLoc ? data.City : (string.IsNullOrEmpty(C.city) ? data.City : C.city))), 13, true, 0.75));
        cur.Children.Add(top);
        if (data != null)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            row.Children.Add(Weather.Icon(data.Code, data.Day, 58));
            var tt = T(Math.Round(data.Temp) + u, 48, false, 1); tt.FontWeight = FontWeights.Light; tt.Margin = new Thickness(10, -6, 0, 0); tt.FlowDirection = FlowDirection.LeftToRight; row.Children.Add(tt);
            cur.Children.Add(row);
            var d0 = data.Days.FirstOrDefault();
            cur.Children.Add(T(Weather.Text(data.Code) + (d0 != null ? "  ·  " + Math.Round(d0.Max) + u + " / " + Math.Round(d0.Min) + u : ""), 13.5, true, 0.9));
            var det = T(L.T("מרגיש כמו") + " " + Math.Round(data.Feels) + u + "  ·  " + L.T("לחות") + " " + Math.Round(data.Hum) + "%  ·  " + L.T("רוח") + " " + Math.Round(data.Wind) + (C.units == "f" ? " mph" : " " + L.T("קמ\"ש")), 11.5, false, 0.6);
            det.Margin = new Thickness(0, 3, 0, 0); cur.Children.Add(det);
        }
        root.Children.Add(cur);
        if (data != null && data.Days.Count > 1)
        {
            var days = new StackPanel { Orientation = Orientation.Horizontal, Margin = h ? new Thickness(18, 0, 0, 0) : new Thickness(0, 12, 0, 0) };
            foreach (var d in data.Days.Skip(1).Take(5))
            {
                var c = new StackPanel { Width = 48, Margin = new Thickness(0, 0, 4, 0) };
                var dn = T(d.Date.ToString("ddd", ci), 12, true, 0.75); dn.HorizontalAlignment = HorizontalAlignment.Center; c.Children.Add(dn);
                var ic = Weather.Icon(d.Code, true, 28); ic.HorizontalAlignment = HorizontalAlignment.Center; ic.Margin = new Thickness(0, 4, 0, 4); c.Children.Add(ic);
                var mx = T(Math.Round(d.Max) + u, 12.5, true, 1); mx.HorizontalAlignment = HorizontalAlignment.Center; c.Children.Add(mx);
                var mn = T(Math.Round(d.Min) + u, 11.5, false, 0.55); mn.HorizontalAlignment = HorizontalAlignment.Center; c.Children.Add(mn);
                days.Children.Add(c);
            }
            root.Children.Add(days);
        }
        Card.Child = root;
    }
}
