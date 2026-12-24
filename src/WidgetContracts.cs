using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

public class WCfg
{
    public string id { get; set; }        // pins: own id
    public bool on { get; set; }
    public bool added { get; set; }       // v0.13 in My widgets. A fresh install adds the default set; an existing widgets.json keeps the user's own choices
    public string style { get; set; }     // glass | light | dark | accent | clear
    public int opacity { get; set; }      // 20 - 100 %
    public int scale { get; set; }        // 70 - 160 %
    public string orient { get; set; }    // v | h
    public bool placed { get; set; }      // x / y were set (drag or preset)
    public int x { get; set; }            // physical pixels, top-left
    public int y { get; set; }
    public bool locked { get; set; }      // position locked: no dragging
    public string anchor { get; set; }    // tl | tr | bl | br | c  (+ "2" suffix = second screen)
    public int anchorStamp { get; set; }  // bumped by Settings: the host moves the widget to the anchor once
    public string design { get; set; }    // clock: digital | analog | minimal | ring
    public bool seconds { get; set; }
    public bool h24 { get; set; }
    public int rows { get; set; }         // stocks: rows shown on the desktop widget
    public string city { get; set; }      // weather
    public double lat { get; set; }
    public double lon { get; set; }
    public bool autoLoc { get; set; }
    public string units { get; set; }     // c | f
    public string sym { get; set; }       // pin: the symbol
    public string text { get; set; }      // note
    public string color { get; set; }     // v0.13.1 note color ("" = the widget style)
    public int minutes { get; set; }      // timer: length (or Pomodoro work time)
    public bool pomodoro { get; set; }
    public int breakMin { get; set; }
    public bool hebrew { get; set; }      // calendar: Hebrew dates too
    public string period { get; set; }    // listening summary: week | month | all
    public bool week { get; set; }        // calendar: this week only (compact)
    public string metrics { get; set; }   // PC performance: cpu,gpu,ram,disk,temp
    public List<string> cities { get; set; } // v0.13.2 world clocks: city ids in order (null = the default set)
    public string holidays { get; set; }  // v0.14.0 calendar: shown groups "jewish,christian,islamic,intl,mine" (null = Holidays.DefaultGroups)
    public List<string> holidayOff { get; set; } // calendar: holidays the user hid one by one
    public List<MyDay> myDays { get; set; }   // calendar: the user's own days (birthdays, anniversaries...)
    public string parts { get; set; }     // v0.14.0 Steam widget: shown parts "cont,time,ach,friends,sales" (null = all)
    public string host { get; set; }      // v0.14.0 ping: the address pinged ("" = 1.1.1.1)
    public int goal { get; set; }         // water: glasses a day
    public int count { get; set; }        // water: glasses on "day"
    public string day { get; set; }       // water: yyyy-MM-dd of "count"
    public List<string> items { get; set; }  // habits: the habits / cooking: "name | minutes" (null = the built-in ones)
    public List<string> log { get; set; }    // habits: "habit|yyyy-MM-dd" done
    public string areas { get; set; }     // alerts: the user's areas, comma separated ("" = the whole country)
    public string alertSource { get; set; } // alerts: "auto", an ISO country, or "GLOBAL" (null / missing = auto, so older widgets.json files stay on auto)
    public bool mute { get; set; }        // alerts / cooking: no sound
    public string show { get; set; }      // word + quote: both | word | quote
    public string station { get; set; }   // radio: station name
    public string stationUrl { get; set; } // radio: stream address (http / https)
    public int volume { get; set; }       // radio: 0 - 100
    public string feed { get; set; }      // news: RSS / Atom address (null = by app language)
    public string server { get; set; }    // Discord: a server id for its public widget ("" = none)
    public WCfg()
    {
        id = ""; style = "glass"; opacity = 82; scale = 100; orient = "v"; anchor = "tr"; design = "digital"; h24 = true; rows = 5;
        city = ""; autoLoc = true; units = "c"; sym = ""; text = ""; minutes = 25; breakMin = 5; hebrew = true; metrics = "cpu,gpu,ram,disk,temp"; goal = 8; volume = 60; show = "both"; host = ""; areas = ""; server = "";
    }
    public WCfg Clone() { return (WCfg)MemberwiseClone(); }
}

public class WidgetsCfg
{
    public int version { get; set; }
    public WCfg stocks { get; set; }
    public WCfg music { get; set; }
    public WCfg clock { get; set; }
    public WCfg weather { get; set; }
    public WCfg perf { get; set; }
    public WCfg note { get; set; }
    public WCfg timer { get; set; }
    public WCfg calendar { get; set; }
    public WCfg listen { get; set; }      // v0.12.4 listening summary
    public WCfg worldclock { get; set; }  // v0.13.2 world clocks (cities chosen by the user)
    public WCfg cammic { get; set; }      // v0.14.0 camera + microphone (mute the mic, see what uses the camera / mic)
    public WCfg steam { get; set; }       // v0.14.0 large Steam widget
    public WCfg ping { get; set; }
    public WCfg downloads { get; set; }
    public WCfg battery { get; set; }
    public WCfg capture { get; set; }
    public WCfg alerts { get; set; }
    public WCfg water { get; set; }
    public WCfg daily { get; set; }
    public WCfg habits { get; set; }
    public WCfg radio { get; set; }
    public WCfg news { get; set; }
    public WCfg cooking { get; set; }
    public WCfg discord { get; set; }
    public List<WCfg> community { get; set; }   // v0.13 installed community widgets (id = package id)
    public string storeUrl { get; set; }        // v0.13 community catalog (https, or a local file for testing)
    public bool communityWarnSkip { get; set; } // v0.13 "don't show this warning again"
    public List<string> watch { get; set; }     // stocks / ETFs / crypto / currencies (Yahoo symbols), unlimited
    public List<string> compare { get; set; }   // symbols drawn together on the big chart
    public string range { get; set; }           // 1d 5d 1mo 6mo ytd 1y 5y 10y max
    public List<WCfg> pins { get; set; }        // symbols pinned to the desktop as their own mini widget
    public List<WCfg> notes { get; set; }       // v0.13.1 more notes besides the first one ("note:<id>")
    public string storeFilter { get; set; }     // v0.13.1 store: all | official | community
    public string storeSort { get; set; }       // v0.13.1 store: stars | updated | name | random
    public string storeView { get; set; }     // v0.13.1 store: grid (large cards) | list
    public List<string> storeChips { get; set; }   // v0.13.1 store: recommended / developer / verified
    public WidgetsCfg()
    {
        version = 2;   // v2: widgets are added from the store (older files: whatever was on stays added)
        stocks = new WCfg { anchor = "tr" }; music = new WCfg { anchor = "br", orient = "h" }; clock = new WCfg { anchor = "tl" }; weather = new WCfg { anchor = "bl" };
        perf = new WCfg { anchor = "tr" }; note = new WCfg { anchor = "tl" }; timer = new WCfg { anchor = "c" }; calendar = new WCfg { anchor = "tr" }; listen = new WCfg { anchor = "bl", period = "week" }; worldclock = new WCfg { anchor = "tl" }; cammic = new WCfg { anchor = "br" }; steam = new WCfg { anchor = "tl" };
        ping = new WCfg { anchor = "tr" }; downloads = new WCfg { anchor = "br" }; battery = new WCfg { anchor = "tr" }; capture = new WCfg { anchor = "br" }; alerts = new WCfg { anchor = "tr" }; water = new WCfg { anchor = "bl" }; daily = new WCfg { anchor = "tl" }; habits = new WCfg { anchor = "tl" }; radio = new WCfg { anchor = "br" }; news = new WCfg { anchor = "tl" }; cooking = new WCfg { anchor = "c" }; discord = new WCfg { anchor = "tr" };
        community = new List<WCfg>(); storeUrl = "https://raw.githubusercontent.com/MatanBoo/DeskPods-Widgets/main/index.json";
        watch = new List<string> { "^GSPC", "AAPL", "TSLA", "BTC-USD", "ETH-USD", "USDILS=X" };
        compare = new List<string>(); range = "1mo"; pins = new List<WCfg>(); notes = new List<WCfg>(); storeFilter = "official"; storeSort = "stars"; storeView = "grid"; storeChips = new List<string>();
    }
    public WCfg Get(string kind)
    {
        switch (kind) { case "stocks": return stocks; case "music": return music; case "clock": return clock; case "weather": return weather; case "perf": return perf; case "note": return note; case "timer": return timer; case "calendar": return calendar; case "listen": return listen; case "worldclock": return worldclock; case "cammic": return cammic; case "steam": return steam; case "ping": return ping; case "downloads": return downloads; case "battery": return battery; case "capture": return capture; case "alerts": return alerts; case "water": return water; case "daily": return daily; case "habits": return habits; case "radio": return radio; case "news": return news; case "cooking": return cooking; case "discord": return discord; }
        if (kind != null && kind.StartsWith("pin:")) { string id = kind.Substring(4); return pins.FirstOrDefault(p => p.id == id); }
        if (kind != null && kind.StartsWith("note:") && notes != null) { string id = kind.Substring(5); return notes.FirstOrDefault(p => p.id == id); }
        if (kind != null && kind.StartsWith("cw:") && community != null) { string id = kind.Substring(3); return community.FirstOrDefault(p => p.id == id); }
        return null;
    }
    public void Set(string kind, WCfg w)
    {
        switch (kind)
        {
            case "stocks": stocks = w; return; case "music": music = w; return; case "clock": clock = w; return; case "weather": weather = w; return;
            case "perf": perf = w; return; case "note": note = w; return; case "timer": timer = w; return; case "calendar": calendar = w; return;
            case "listen": listen = w; return; case "worldclock": worldclock = w; return; case "cammic": cammic = w; return; case "steam": steam = w; return;
            case "ping": ping = w; return; case "downloads": downloads = w; return; case "battery": battery = w; return; case "capture": capture = w; return;
            case "alerts": alerts = w; return; case "water": water = w; return; case "daily": daily = w; return; case "habits": habits = w; return;
            case "radio": radio = w; return; case "news": news = w; return; case "cooking": cooking = w; return; case "discord": discord = w; return;
        }
    }
}

// ---------------------------------------------------------------- the base desktop widget window: frosted glass card, styles, drag, z-order
public abstract class DeskCard : Window
{
    public string Kind;              // stocks | music | clock | weather | pin:<id>
    public WCfg C;
    protected readonly Border Card = new Border();
    protected readonly ScaleTransform Zoom = new ScaleTransform(1, 1);
    protected Color AccentC = Color.FromRgb(0x0A, 0x84, 0xFF);
    bool down, dragging; Native.POINT sp; int wx0, wy0; int appliedStamp = -1;
    Action onLang;
    public static bool NoPlace;      // selftest: never touch the real desktop z-order
    public static bool Demo;         // --officialshots: demo data only, nothing live
    public static volatile bool Quiet;   // desktop covered or Game Mode: skip visual refreshes

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] public struct RECT { public int l, t, r, b; }

    protected DeskCard(string kind, WCfg c)
    {
        Kind = kind; C = c;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize;
        ShowActivated = false; Topmost = false; SizeToContent = SizeToContent.WidthAndHeight; UseLayoutRounding = true; Title = "DeskPods widget";
        FontFamily = Glass.Face("Segoe UI");
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        try { var hs = HostApp.Current; if (hs != null) AccentC = Gfx.Parse(hs.Settings.accent); else AccentC = Gfx.Parse(Store.LoadSettings().accent); } catch { }
        Card.LayoutTransform = Zoom; Card.Margin = new Thickness(14); Card.SnapsToDevicePixels = true;
        Content = Card;
        SourceInitialized += (s, e) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            int ex = Native.GetWindowLong(h, -20); Native.SetWindowLong(h, -20, ex | 0x80 | 0x08000000);   // TOOLWINDOW | NOACTIVATE
            Native.SoftRender(this);
            ZGuard.Attach(this);
        };
        Loaded += (s, e) => { Place(true); };
        PreviewMouseLeftButtonDown += (s, e) =>
        {
            if (IsInteractive(e.OriginalSource as DependencyObject)) return;
            down = true; dragging = false; Native.GetCursorPos(out sp);
            RECT r; GetWindowRect(new WindowInteropHelper(this).Handle, out r); wx0 = r.l; wy0 = r.t;
            CaptureMouse();
        };
        PreviewMouseMove += (s, e) =>
        {
            if (!down) return;
            Native.POINT p; Native.GetCursorPos(out p);
            if (!dragging && (Math.Abs(p.x - sp.x) > 5 || Math.Abs(p.y - sp.y) > 5)) { if (C.locked) { down = false; ReleaseMouseCapture(); return; } dragging = true; Card.Opacity = 0.92; }
            if (dragging) MoveTo(wx0 + p.x - sp.x, wy0 + p.y - sp.y);
        };
        PreviewMouseLeftButtonUp += (s, e) =>
        {
            if (!down) return; down = false; ReleaseMouseCapture();
            if (dragging)
            {
                dragging = false; Card.Opacity = 1; e.Handled = true;
                RECT r; GetWindowRect(new WindowInteropHelper(this).Handle, out r);
                int nx = r.l, ny = r.t; string k = Kind;
                C.placed = true; C.x = nx; C.y = ny;
                WidgetHost.SaveQuiet(wc => { var w = wc.Get(k); if (w != null) { w.placed = true; w.x = nx; w.y = ny; } });
            }
            else OnBodyClick();
        };
        MouseRightButtonUp += (s, e) => { e.Handled = true; ShowMenu(); };
        onLang = () =>
        {
            try
            {
                if (Dispatcher == null || Dispatcher.HasShutdownStarted) return;
                if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(ApplyLanguage)); return; }
                ApplyLanguage();
            }
            catch (Exception ex) { Crash.Log("widget-lang", ex); }
        };
        L.Changed += onLang;
        Closed += (s, e) => { L.Changed -= onLang; };
    }
    static bool IsInteractive(DependencyObject d)
    {
        while (d != null)
        {
            var fe = d as FrameworkElement; if (fe != null && (fe.Tag as string) == "ia") return true;
            if (d is DeskCard) return false;
            d = (d is Visual || d is System.Windows.Media.Media3D.Visual3D) ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
        }
        return false;
    }
    protected virtual void OnBodyClick() { }
    protected virtual void AddMenu(List<MItem> items) { }
    void ShowMenu()
    {
        var items = new List<MItem>();
        AddMenu(items);
        items.Add(new MItem(L.T("הגדרות הווידג'ט"), "\uE713", () => WidgetHost.OpenSettings(Kind)));
        items.Add(new MItem(C.locked ? L.T("בטל נעילת מיקום") : L.T("נעל מיקום"), C.locked ? "\uE785" : "\uE72E", () => { string k = Kind; bool v = !C.locked; C.locked = v; WidgetHost.SaveQuiet(c => { var w = c.Get(k); if (w != null) w.locked = v; }); }));
        items.Add(MItem.Separator());
        if (!Kind.StartsWith("note:")) items.Add(new MItem(Kind.StartsWith("pin:") ? L.T("בטל הצמדה") : L.T("הסתר ווידג'ט"), "\uE711", () => WidgetHost.TurnOff(Kind)) { Danger = true });
        try { MenuWindow.Open(items, null); } catch (Exception ex) { Crash.Log("widget-menu", ex); }
    }

    // ---- look
    protected Brush Fg(double a)
    {
        var c = C.style == "light" && string.IsNullOrEmpty(C.color) ? Color.FromRgb(0x1A, 0x1A, 0x22) : Colors.White;
        return new SolidColorBrush(Color.FromArgb((byte)Math.Round(255 * Math.Max(0, Math.Min(1, a))), c.R, c.G, c.B));
    }
    protected Color Up { get { return C.style == "light" ? Color.FromRgb(0x14, 0x9A, 0x3C) : Color.FromRgb(0x34, 0xD3, 0x6A); } }
    protected Color Down { get { return C.style == "light" ? Color.FromRgb(0xD7, 0x26, 0x2E) : Color.FromRgb(0xFF, 0x5A, 0x5F); } }
    protected TextBlock T(string s, double size, bool bold, double a)
    {
        var t = new TextBlock { Text = s, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Foreground = Fg(a), TextTrimming = TextTrimming.CharacterEllipsis };
        if (C.style == "clear") t.Effect = new DropShadowEffect { BlurRadius = 6, ShadowDepth = 1, Opacity = 0.75, Color = Colors.Black };
        return t;
    }
    protected TextBlock Icon(string glyph, double size, double a)
    {
        var t = T(glyph, size, false, a); t.FontFamily = Glass.Face("Segoe Fluent Icons, Segoe MDL2 Assets"); t.TextTrimming = TextTrimming.None; return t;
    }
    protected Border IconBtn(string glyph, double size, Action click)
    {
        var b = new Border { Tag = "ia", Width = size + 18, Height = size + 18, CornerRadius = new CornerRadius((size + 18) / 2), Background = Brushes.Transparent, Cursor = Cursors.Hand };
        var ic = Icon(glyph, size, 0.95); ic.HorizontalAlignment = HorizontalAlignment.Center; ic.VerticalAlignment = VerticalAlignment.Center; b.Child = ic;
        b.MouseEnter += (s, e) => b.Background = Fg(0.14);
        b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
        b.MouseLeftButtonUp += (s, e) => { e.Handled = true; try { click(); } catch (Exception ex) { Crash.Log("widget-btn", ex); } };
        return b;
    }
    public static void Look(Border card, WCfg c, Color accent)
    {
        byte a = (byte)Math.Round(255 * c.opacity / 100.0);
        card.CornerRadius = new CornerRadius(22); card.Padding = new Thickness(16);
        card.BorderThickness = new Thickness(1);
        switch (c.style)
        {
            case "light":
                card.Background = new LinearGradientBrush(Color.FromArgb(a, 0xF7, 0xF7, 0xFA), Color.FromArgb(a, 0xE2, 0xE3, 0xEA), 90);
                card.BorderBrush = new SolidColorBrush(Color.FromArgb(0x70, 255, 255, 255)); break;
            case "dark":
                card.Background = new SolidColorBrush(Color.FromArgb(a, 0x10, 0x10, 0x14));
                card.BorderBrush = new SolidColorBrush(Color.FromArgb(0x18, 255, 255, 255)); break;
            case "accent":
                card.Background = new LinearGradientBrush(Color.FromArgb(a, (byte)(accent.R * 0.75), (byte)(accent.G * 0.75), (byte)(accent.B * 0.75)), Color.FromArgb(a, (byte)(accent.R * 0.35), (byte)(accent.G * 0.35), (byte)(accent.B * 0.35)), 90);
                card.BorderBrush = new SolidColorBrush(Color.FromArgb(0x40, 255, 255, 255)); break;
            case "clear":
                card.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
                card.BorderBrush = Brushes.Transparent; break;
            default:   // frosted glass
                card.Background = new LinearGradientBrush(Color.FromArgb(a, 0x34, 0x35, 0x40), Color.FromArgb(a, 0x18, 0x18, 0x1F), 90);
                card.BorderBrush = new SolidColorBrush(Color.FromArgb(0x38, 255, 255, 255)); break;
        }
        card.Effect = c.style == "clear" ? null : new DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Direction = 270, Opacity = 0.35, Color = Colors.Black };
    }
    // (re)build the look + content from C
    public void Apply(WCfg c)
    {
        C = c;
        Look(Card, C, AccentC);
        Zoom.ScaleX = Zoom.ScaleY = C.scale / 100.0;
        FlowDirection = L.Flow;
        Build();
        if (IsLoaded) Place(false);
    }
    // language switch: rebuild the words and the reading direction, and leave the window where it is
    public virtual void ApplyLanguage()
    {
        FlowDirection = L.Flow;
        try { Build(); }
        catch (Exception ex) { Crash.Log("widget-lang " + Kind, ex); }
    }
    protected abstract void Build();
    // the window's top-left in physical pixels (null before it has a window)
    public Tuple<int, int> ScreenPos() { try { var h = new WindowInteropHelper(this).Handle; RECT r; if (h != IntPtr.Zero && GetWindowRect(h, out r)) return Tuple.Create(r.l, r.t); } catch { } return null; }
    public virtual void Stop() { }
    public virtual void Refresh(WidgetsCfg all) { }

    // ---- position (physical pixels). first show / preset / screen gone: use the anchor corner
    public void Place(bool first)
    {
        if (NoPlace) return;
        var h = new WindowInteropHelper(this).Handle; if (h == IntPtr.Zero) return;
        UpdateLayout();
        RECT r; GetWindowRect(h, out r); int w = r.r - r.l, hh = r.b - r.t;
        bool stampChanged = appliedStamp != C.anchorStamp; appliedStamp = C.anchorStamp;
        int x = C.x, y = C.y;
        if (!C.placed || (stampChanged && !first) || !OnScreen(x, y, w, hh))
        {
            var p = AnchorPos(C.anchor, w, hh, Kind); x = p.X; y = p.Y;
        }
        if (x != r.l || y != r.t) MoveTo(x, y);
        if (first) WidgetHost.PlaceZ();
    }
    void MoveTo(int x, int y)
    {
        var h = new WindowInteropHelper(this).Handle; if (h == IntPtr.Zero) return;
        ZGuard.Placing = true;
        try { Native.SetWindowPos(h, IntPtr.Zero, x, y, 0, 0, 0x1 | 0x4 | 0x10 | 0x200); } finally { ZGuard.Placing = false; }
    }
    static bool OnScreen(int x, int y, int w, int h)
    {
        foreach (var s in System.Windows.Forms.Screen.AllScreens)
        {
            var b = s.Bounds; int cx = x + w / 2, cy = y + Math.Min(h, 60) / 2;
            if (cx >= b.Left && cx < b.Right && cy >= b.Top && cy < b.Bottom) return true;
        }
        return false;
    }
    public static System.Drawing.Point AnchorPos(string anchor, int w, int h, string kind)
    {
        var scr = System.Windows.Forms.Screen.PrimaryScreen;
        string a = anchor ?? "tr";
        if (a.EndsWith("2")) { var other = System.Windows.Forms.Screen.AllScreens.FirstOrDefault(s => !s.Primary); if (other != null) scr = other; a = a.Substring(0, a.Length - 1); }
        var wa = scr.WorkingArea; int m = 28;
        int x = a.EndsWith("l") ? wa.Left + m : a == "c" ? wa.Left + (wa.Width - w) / 2 : wa.Right - w - m;
        int y = a.StartsWith("t") ? wa.Top + m : a == "c" ? wa.Top + (wa.Height - h) / 2 : wa.Bottom - h - m;
        return new System.Drawing.Point(x, y);
    }
}

