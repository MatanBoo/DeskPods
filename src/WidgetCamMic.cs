using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

// v0.13.8 camera + microphone widget: mute / unmute the default microphone with a click, and show which apps use the microphone
// or the camera right now. It only READS: the mute state (Core Audio) and Windows' own privacy records
// (HKCU / HKLM ...\CapabilityAccessManager\ConsentStore\microphone | webcam). It never opens the camera or the microphone.
// The camera itself is turned off in Windows' privacy settings (the widget opens them); no admin rights, no UAC.

static class MicMute
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCo { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator { [PreserveSig] int EnumAudioEndpoints(int f, int m, out IntPtr c); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        [PreserveSig] int OpenPropertyStore(int access, out IntPtr store);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out int state);
    }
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
    // selftest: a made-up microphone (the real one is never muted by a test)
    public static Func<bool?> TestGet; public static Action<bool> TestSet;
    static IMMDeviceEnumerator en;

    // the default capture device (and the default communications one, when it is another device)
    static List<IAudioEndpointVolume> Eps()
    {
        var r = new List<IAudioEndpointVolume>(); var ids = new HashSet<string>();
        if (en == null) en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
        foreach (int role in new[] { 0, 2 })   // eConsole, eCommunications
        {
            IMMDevice d = null;
            try
            {
                if (en.GetDefaultAudioEndpoint(1, role, out d) != 0 || d == null) continue;   // 1 = eCapture
                string id = null; try { d.GetId(out id); } catch { }
                if (id != null && !ids.Add(id)) continue;
                var iid = typeof(IAudioEndpointVolume).GUID; object o;
                if (d.Activate(ref iid, 23, IntPtr.Zero, out o) == 0 && o != null) r.Add((IAudioEndpointVolume)o);
            }
            catch { }
            finally { if (d != null) try { Marshal.ReleaseComObject(d); } catch { } }
        }
        return r;
    }
    static void Free(List<IAudioEndpointVolume> l) { foreach (var e in l) try { Marshal.ReleaseComObject(e); } catch { } }
    // true = muted, false = on, null = no microphone
    public static bool? Muted()
    {
        if (TestGet != null) return TestGet();
        List<IAudioEndpointVolume> l = null;
        try { l = Eps(); bool m; if (l.Count > 0 && l[0].GetMute(out m) == 0) return m; }
        catch { en = null; }
        finally { if (l != null) Free(l); }
        return null;
    }
    public static bool Set(bool mute)
    {
        if (TestSet != null) { TestSet(mute); return true; }
        bool ok = false; List<IAudioEndpointVolume> l = null;
        try { l = Eps(); var g = Guid.Empty; foreach (var e in l) if (e.SetMute(mute, ref g) == 0) ok = true; }
        catch { en = null; }
        finally { if (l != null) Free(l); }
        return ok;
    }
}

public class UseEntry { public string Key; public bool Packaged; public long Start, Stop; }

static class PrivacyUse
{
    public const string BasePath = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore";
    public static string BaseOverride;                       // selftest: a temporary HKCU key with made-up records
    public static Func<string, List<string>> TestUse;        // selftest / screenshots: "microphone" | "webcam" -> app names
    static readonly Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder sb, ref int size);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

    // every record of one capability: packaged apps, and desktop apps under NonPackaged ("C:#Program Files#App#app.exe")
    public static List<UseEntry> Read(string cap)
    {
        var r = new List<UseEntry>();
        var roots = BaseOverride != null ? new[] { Registry.CurrentUser } : new[] { Registry.CurrentUser, Registry.LocalMachine };
        string bp = (BaseOverride ?? BasePath) + "\\" + cap;
        foreach (var root in roots)
        {
            try
            {
                using (var k = root.OpenSubKey(bp))
                {
                    if (k == null) continue;
                    foreach (var n in k.GetSubKeyNames())
                    {
                        if (n == "NonPackaged") { using (var np = k.OpenSubKey(n)) if (np != null) foreach (var e in np.GetSubKeyNames()) Add(r, np, e, false); }
                        else Add(r, k, n, true);
                    }
                }
            }
            catch { }
        }
        return r;
    }
    static void Add(List<UseEntry> r, RegistryKey parent, string name, bool packaged)
    {
        try { using (var k = parent.OpenSubKey(name)) { if (k == null) return; r.Add(new UseEntry { Key = name, Packaged = packaged, Start = Q(k.GetValue("LastUsedTimeStart")), Stop = Q(k.GetValue("LastUsedTimeStop")) }); } }
        catch { }
    }
    static long Q(object o) { if (o is long) return (long)o; if (o is int) return (int)o; return 0; }

    // in use right now = started and not stopped yet, started after Windows started (older records can be left open by a crash),
    // and for desktop apps: that program is still running
    public static List<string> InUse(IEnumerable<UseEntry> l, DateTime bootUtc, Func<string, bool> running)
    {
        var r = new List<string>();
        foreach (var e in l)
        {
            if (e == null || e.Start <= 0 || e.Stop != 0) continue;
            DateTime st; try { st = DateTime.FromFileTimeUtc(e.Start); } catch { continue; }
            if (st < bootUtc.AddMinutes(-1)) continue;
            string nm;
            if (e.Packaged) nm = PackagedName(e.Key);
            else { string path = (e.Key ?? "").Replace('#', '\\'); if (running != null && !running(path)) continue; nm = ExeName(path); }
            if (!string.IsNullOrEmpty(nm) && !r.Contains(nm)) r.Add(nm);
        }
        return r;
    }
    // "Microsoft.WindowsCamera_8wekyb3d8bbwe" -> "WindowsCamera"
    public static string PackagedName(string family)
    {
        string s = family ?? ""; int u = s.IndexOf('_'); if (u > 0) s = s.Substring(0, u);
        int d = s.LastIndexOf('.'); if (d >= 0 && d < s.Length - 1) s = s.Substring(d + 1);
        return s;
    }
    // "C:\...\Discord.exe" -> its product description ("Discord"), else the file name
    public static string ExeName(string path)
    {
        string d;
        lock (names) if (names.TryGetValue(path ?? "", out d)) return d;
        d = null;
        try { if (File.Exists(path)) d = (FileVersionInfo.GetVersionInfo(path).FileDescription ?? "").Trim(); } catch { }
        if (string.IsNullOrEmpty(d) || d.Length > 40) { try { d = System.IO.Path.GetFileNameWithoutExtension(path); } catch { d = path; } }
        lock (names) names[path ?? ""] = d;
        return d;
    }
    public static DateTime BootUtc() { try { return DateTime.UtcNow - TimeSpan.FromMilliseconds(GetTickCount64()); } catch { return DateTime.MinValue; } }
    public static bool Running(string path)
    {
        string n; try { n = System.IO.Path.GetFileNameWithoutExtension(path); } catch { return false; }
        if (string.IsNullOrEmpty(n)) return false;
        Process[] ps; try { ps = Process.GetProcessesByName(n); } catch { return false; }
        bool found = false;
        foreach (var p in ps)
        {
            try
            {
                if (found) continue;
                IntPtr h = OpenProcess(0x1000, false, p.Id);   // PROCESS_QUERY_LIMITED_INFORMATION
                if (h == IntPtr.Zero) { found = true; continue; }   // can't see its path: the name matches, count it
                try { var sb = new StringBuilder(1024); int sz = sb.Capacity; if (!QueryFullProcessImageName(h, 0, sb, ref sz) || string.Equals(sb.ToString(0, sz), path, StringComparison.OrdinalIgnoreCase)) found = true; }
                finally { CloseHandle(h); }
            }
            catch { }
            finally { p.Dispose(); }
        }
        return found;
    }
    public static List<string> Now(string cap)
    {
        var t = TestUse; if (t != null) return t(cap) ?? new List<string>();
        try { return InUse(Read(cap), BootUtc(), Running); } catch { return new List<string>(); }
    }
    public static void OpenSettings(string cap)
    {
        try { Process.Start(new ProcessStartInfo(cap == "webcam" ? "ms-settings:privacy-webcam" : "ms-settings:privacy-microphone") { UseShellExecute = true }); } catch (Exception ex) { Crash.Log("privacy-settings", ex); }
    }
}

class CamMicWidget : DeskCard
{
    readonly DispatcherTimer t; bool? muted; List<string> micApps = new List<string>(), camApps = new List<string>(); bool busy; int tick;
    public Border MicButton;   // selftest
    public bool? MutedNow { get { return muted; } }
    public List<string> MicApps { get { return micApps; } }
    public List<string> CamApps { get { return camApps; } }
    public CamMicWidget(WCfg c) : base("cammic", c)
    {
        t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(1500) };
        if (Demo) { muted = false; micApps = new List<string> { "Discord" }; camApps = new List<string>(); }
        else { muted = MicMute.Muted(); t.Tick += (s, e) => Poll(); t.Start(); Loaded += (s, e) => Poll(); }
    }
    public override void Stop() { t.Stop(); }
    // selftest: read everything now (same code as the timer, but in one go)
    public void PollForTest() { muted = MicMute.Muted(); micApps = PrivacyUse.Now("microphone"); camApps = PrivacyUse.Now("webcam"); Build(); }
    void Poll()
    {
        var m = MicMute.Muted(); bool changed = m != muted; muted = m;
        if (!busy && tick++ % 2 == 0)
        {
            busy = true;
            WNet.Async(Dispatcher, () => Tuple.Create(PrivacyUse.Now("microphone"), PrivacyUse.Now("webcam")),
                r => { busy = false; if (!r.Item1.SequenceEqual(micApps) || !r.Item2.SequenceEqual(camApps)) { micApps = r.Item1; camApps = r.Item2; Build(); } },
                ex => { busy = false; });
        }
        if (changed) Build();
    }
    public void ClickMic()
    {
        if (muted == null) return;
        bool want = muted != true;
        if (MicMute.Set(want)) { var m = MicMute.Muted(); muted = m.HasValue ? m : want; }
        Build();
    }
    protected override void AddMenu(List<MItem> items)
    {
        items.Add(new MItem(L.T("הגדרות פרטיות של המצלמה"), "\uE8B8", () => PrivacyUse.OpenSettings("webcam")));
        items.Add(new MItem(L.T("הגדרות פרטיות של המיקרופון"), "\uE720", () => PrivacyUse.OpenSettings("microphone")));
    }
    FrameworkElement UseRow(string glyph, string label, List<string> apps)
    {
        bool on = apps.Count > 0;
        var g = new Grid { Width = 232, Margin = new Thickness(0, 0, 0, 8) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var ic = Icon(glyph, 16, on ? 1 : 0.55); ic.VerticalAlignment = VerticalAlignment.Top; ic.Margin = new Thickness(0, 2, 10, 0); g.Children.Add(ic);
        var sp = new StackPanel(); Grid.SetColumn(sp, 1);
        var top = new StackPanel { Orientation = Orientation.Horizontal };
        top.Children.Add(T(label, 13, true, 0.9));
        var dot = new Ellipse { Width = 8, Height = 8, Margin = new Thickness(7, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Fill = on ? new SolidColorBrush(Down) : Fg(0.22) };
        top.Children.Add(dot); sp.Children.Add(top);
        string s = on ? string.Format(L.T("בשימוש עכשיו: {0}"), string.Join(", ", apps.Take(3)) + (apps.Count > 3 ? " +" + (apps.Count - 3) : "")) : L.T("לא בשימוש");
        var st = T(s, 12, false, on ? 0.85 : 0.55); st.TextWrapping = TextWrapping.Wrap; st.TextTrimming = TextTrimming.None; sp.Children.Add(st);
        g.Children.Add(sp); return g;
    }
    protected override void Build()
    {
        bool h = C.orient == "h"; bool none = muted == null, mu = muted == true;
        var root = new StackPanel();
        var hd = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        hd.Children.Add(Icon("\uE8B8", 14, 0.7)); var ht = T(L.T("מצלמה ומיקרופון"), 12.5, true, 0.7); ht.Margin = new Thickness(6, 0, 0, 0); hd.Children.Add(ht); root.Children.Add(hd);
        var body = new WrapPanel { Orientation = h ? Orientation.Horizontal : Orientation.Vertical };

        var micRow = new StackPanel { Orientation = Orientation.Horizontal, Width = 232, Margin = h ? new Thickness(0, 0, 18, 10) : new Thickness(0, 0, 0, 12) };
        Color bc = none ? Color.FromArgb(0x30, 128, 128, 128) : mu ? Color.FromArgb(0xE6, Down.R, Down.G, Down.B) : Color.FromArgb(0xCC, AccentC.R, AccentC.G, AccentC.B);
        var btn = new Border { Tag = "ia", Width = 46, Height = 46, CornerRadius = new CornerRadius(23), Background = new SolidColorBrush(bc), Cursor = none ? Cursors.Arrow : Cursors.Hand, VerticalAlignment = VerticalAlignment.Center };
        var bi = new TextBlock { Text = mu || none ? "\uEC54" : "\uE720", FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 20, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        btn.Child = bi;
        btn.ToolTip = none ? L.T("לא נמצא מיקרופון") : mu ? L.T("לחץ כדי לבטל השתקה") : L.T("לחץ כדי להשתיק");
        btn.MouseLeftButtonUp += (s, e) => { e.Handled = true; try { ClickMic(); } catch (Exception ex) { Crash.Log("cammic-mute", ex); } };
        MicButton = btn; micRow.Children.Add(btn);
        var mt = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        mt.Children.Add(T(none ? L.T("לא נמצא מיקרופון") : mu ? L.T("המיקרופון מושתק") : L.T("המיקרופון פועל"), 15, true, 1));
        if (!none) mt.Children.Add(T(mu ? L.T("לחץ כדי לבטל השתקה") : L.T("לחץ כדי להשתיק"), 12, false, 0.55));
        micRow.Children.Add(mt); body.Children.Add(micRow);

        var uses = new StackPanel();
        uses.Children.Add(UseRow("\uE720", L.T("מיקרופון"), micApps));
        uses.Children.Add(UseRow("\uE8B8", L.T("מצלמה"), camApps));
        body.Children.Add(uses);
        root.Children.Add(body); Card.Child = root;
    }
}

partial class ManagerWindow
{
    FrameworkElement CamMicOptions(WCfg w)
    {
        var how = new Border { Tag = "toggle", Width = 0 };
        var open = new WrapPanel();
        var b1 = SmallBtn(L.T("הגדרות פרטיות של המצלמה"), true, () => PrivacyUse.OpenSettings("webcam")); b1.Margin = new Thickness(0, 0, 8, 6); open.Children.Add(b1);
        var b2 = SmallBtn(L.T("הגדרות פרטיות של המיקרופון"), false, () => PrivacyUse.OpenSettings("microphone")); b2.Margin = new Thickness(0, 0, 8, 6); open.Children.Add(b2);
        return Card(
            SRow(L.T("השתקת המיקרופון"), L.T("לחיצה על כפתור המיקרופון בווידג'ט משתיקה או מחזירה את המיקרופון של Windows, בכל האפליקציות."), how, false),
            SRow(L.T("מה בשימוש עכשיו"), L.T("הווידג'ט מראה איזו אפליקציה משתמשת עכשיו במצלמה או במיקרופון, לפי הרישום של Windows. הוא רק קורא את המידע ולא מפעיל את המצלמה או את המיקרופון."), new Border { Tag = "toggle", Width = 0 }, false),
            SRow(L.T("כיבוי המצלמה"), L.T("את המצלמה מכבים בהגדרות הפרטיות של Windows. אפשר לפתוח אותן מכאן:"), open, true));
    }
}
