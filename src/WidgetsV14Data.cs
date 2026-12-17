using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Xml;

// v0.14.0: twelve new widgets (data side). Everything here is OFF until the user turns the widget on, and every test hook
// (Test*) lets the self-test run the widgets with made-up data: nothing is pinged, downloaded, captured or played by a test.

// ---------------------------------------------------------------- ping + network
public class NetInfo { public string Kind = ""; public string Name = ""; public long Speed; public long Rx, Tx; public bool Up; }
static class NetProbe
{
    public static Func<string, long> TestPing;      // host -> ms, -1 = lost
    public static Func<NetInfo> TestInfo;
    public static readonly Regex HostRx = new Regex(@"^[A-Za-z0-9][A-Za-z0-9.\-:]{0,252}$");
    public static long Ping(string host)
    {
        var t = TestPing; if (t != null) return t(host);
        try { using (var p = new Ping()) { var r = p.Send(host, 1500); return r.Status == IPStatus.Success ? r.RoundtripTime : -1; } } catch { return -1; }
    }
    // the adapter that carries the internet traffic (up, has a gateway); Wi-Fi network names are never read
    public static NetInfo Info()
    {
        var t = TestInfo; if (t != null) return t();
        var r = new NetInfo();
        try
        {
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback || n.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                bool gw = false; try { gw = n.GetIPProperties().GatewayAddresses.Any(g => g.Address != null && !g.Address.Equals(IPAddress.Any) && !g.Address.Equals(IPAddress.IPv6Any)); } catch { }
                if (!gw) continue;
                r.Up = true; r.Name = n.Description ?? ""; r.Speed = n.Speed;
                r.Kind = n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? "wifi" : n.NetworkInterfaceType == NetworkInterfaceType.Ethernet || n.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet || n.NetworkInterfaceType == NetworkInterfaceType.FastEthernetT ? "ethernet" : "other";
                try { var s = n.GetIPStatistics(); r.Rx = s.BytesReceived; r.Tx = s.BytesSent; } catch { }
                break;
            }
        }
        catch { }
        return r;
    }
    // average of the answered pings and the % lost
    public static void Stats(IList<long> h, out double avg, out int loss)
    {
        var ok = h.Where(x => x >= 0).ToList(); avg = ok.Count == 0 ? 0 : ok.Average();
        loss = h.Count == 0 ? 0 : (int)Math.Round(100.0 * (h.Count - ok.Count) / h.Count);
    }
    public static string Rate(double bytesPerSec)
    {
        if (bytesPerSec < 0) bytesPerSec = 0;
        if (bytesPerSec >= 1024 * 1024) return (bytesPerSec / 1024 / 1024).ToString(bytesPerSec >= 100 * 1024 * 1024 ? "0" : "0.0", CultureInfo.InvariantCulture) + " MB/s";
        if (bytesPerSec >= 1024) return (bytesPerSec / 1024).ToString("0", CultureInfo.InvariantCulture) + " KB/s";
        return ((int)bytesPerSec) + " B/s";
    }
    public static string Link(long bps)
    {
        if (bps <= 0) return "";
        if (bps >= 1000000000) return (bps / 1e9).ToString("0.#", CultureInfo.InvariantCulture) + " Gbps";
        return (bps / 1000000) + " Mbps";
    }
}

// ---------------------------------------------------------------- recent downloads
public class FileItem { public string Name = "", Path = ""; public long Size; public DateTime When; }
static class DlFolder
{
    [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);
    public static string DirOverride;
    public static string Dir()
    {
        if (DirOverride != null) return DirOverride;
        IntPtr p = IntPtr.Zero;
        try { if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out p) == 0) return Marshal.PtrToStringUni(p); }
        catch { }
        finally { if (p != IntPtr.Zero) Marshal.FreeCoTaskMem(p); }
        return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }
    static readonly string[] skip = { ".crdownload", ".part", ".partial", ".tmp", ".download", ".opdownload" };
    // newest files first (folders, hidden / system files and unfinished downloads are left out). Only names, sizes and times are read.
    public static List<FileItem> Recent(string dir, int max)
    {
        var r = new List<FileItem>();
        try
        {
            if (!Directory.Exists(dir)) return r;
            foreach (var f in new DirectoryInfo(dir).EnumerateFiles())
            {
                try
                {
                    if ((f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                    if (skip.Contains(f.Extension.ToLowerInvariant()) || string.Equals(f.Name, "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    var w = f.LastWriteTime > f.CreationTime ? f.LastWriteTime : f.CreationTime;
                    r.Add(new FileItem { Name = f.Name, Path = f.FullName, Size = f.Length, When = w });
                }
                catch { }
            }
        }
        catch { }
        return r.OrderByDescending(x => x.When).Take(max).ToList();
    }
    public static string Size(long b)
    {
        if (b >= 1L << 30) return (b / (double)(1L << 30)).ToString("0.0", CultureInfo.InvariantCulture) + " GB";
        if (b >= 1L << 20) return (b / (double)(1L << 20)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
        if (b >= 1024) return (b / 1024) + " KB";
        return b + " B";
    }
    public static string Glyph(string name)
    {
        string e = (System.IO.Path.GetExtension(name) ?? "").ToLowerInvariant();
        if (new[] { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".heic" }.Contains(e)) return "\uEB9F";
        if (new[] { ".mp4", ".mkv", ".mov", ".avi", ".webm" }.Contains(e)) return "\uE714";
        if (new[] { ".mp3", ".wav", ".flac", ".m4a", ".ogg" }.Contains(e)) return "\uE8D6";
        if (new[] { ".zip", ".rar", ".7z", ".tar", ".gz" }.Contains(e)) return "\uF012";
        if (new[] { ".exe", ".msi", ".msix", ".appx" }.Contains(e)) return "\uE7AC";
        if (e == ".pdf") return "\uEA90";
        return "\uE8A5";
    }
    // "show in folder" only: a click never runs a downloaded file
    public static Action<string> TestReveal;
    public static void Reveal(string path)
    {
        var t = TestReveal; if (t != null) { t(path); return; }
        try { Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"") { UseShellExecute = true }); } catch (Exception ex) { Crash.Log("downloads-reveal", ex); }
    }
    public static void OpenDir(string dir)
    {
        var t = TestReveal; if (t != null) { t(dir); return; }
        try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + dir + "\"") { UseShellExecute = true }); } catch (Exception ex) { Crash.Log("downloads-open", ex); }
    }
}
static class Ago
{
    public static string Of(DateTime when, DateTime now)
    {
        var d = now - when;
        if (d.TotalMinutes < 1) return L.T("עכשיו");
        if (d.TotalMinutes < 60) return string.Format(L.T("לפני {0} דק'"), (int)d.TotalMinutes);
        if (d.TotalHours < 24 && when.Date == now.Date) return string.Format(L.T("לפני {0} שע'"), (int)d.TotalHours);
        if (when.Date == now.Date.AddDays(-1)) return L.T("אתמול");
        return when.ToString("d MMM", CultureInfo.GetCultureInfo(L.Code));
    }
}

// ---------------------------------------------------------------- accessory battery (what Windows itself knows)
public class BattItem { public string Name = ""; public int Level; public string Kind = "bt"; }
static class Batteries
{
    public static Func<List<BattItem>> TestRead;
    [StructLayout(LayoutKind.Sequential)] struct SP_DEVINFO_DATA { public int cbSize; public Guid ClassGuid; public int DevInst; public IntPtr Reserved; }
    [StructLayout(LayoutKind.Sequential)] struct DEVPROPKEY { public Guid fmtid; public int pid; }
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr SetupDiGetClassDevsW(IntPtr classGuid, string enumerator, IntPtr hwnd, int flags);
    [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiEnumDeviceInfo(IntPtr set, int idx, ref SP_DEVINFO_DATA d);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool SetupDiGetDevicePropertyW(IntPtr set, ref SP_DEVINFO_DATA d, ref DEVPROPKEY key, out int type, byte[] buf, int size, out int req, int flags);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    [StructLayout(LayoutKind.Sequential)] struct XBATT { public byte Type; public byte Level; }
    [DllImport("xinput1_4.dll")] static extern int XInputGetBatteryInformation(int user, byte devType, out XBATT b);
    [DllImport("xinput1_4.dll")] static extern int XInputGetState(int user, IntPtr state);

    static readonly DEVPROPKEY BattKey = new DEVPROPKEY { fmtid = new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), pid = 2 };   // DEVPKEY_Bluetooth_Battery
    static readonly DEVPROPKEY NameKey = new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 14 };  // DEVPKEY_Device_FriendlyName
    static readonly DEVPROPKEY DescKey = new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 2 };   // DEVPKEY_Device_DeviceDesc

    public static string KindOf(string name)
    {
        string n = (name ?? "").ToLowerInvariant();
        if (Regex.IsMatch(n, "mouse|mx master|mx anywhere|g pro|deathadder|viper")) return "mouse";
        if (Regex.IsMatch(n, "keyboard|keys|mx mechanical")) return "keyboard";
        if (Regex.IsMatch(n, "controller|gamepad|xbox|dualsense|dualshock|joy-con|8bitdo")) return "pad";
        if (Regex.IsMatch(n, "head|bud|airpods|earphone|ear|wh-|wf-|jbl|bose|soundcore|galaxy buds|hands-free|arctis|hyperx|audio")) return "headset";
        return "bt";
    }
    public static string Glyph(string kind) { return kind == "mouse" ? "\uE962" : kind == "keyboard" ? "\uE765" : kind == "pad" ? "\uE7FC" : kind == "headset" ? "\uE7F6" : kind == "pc" ? "\uE83F" : "\uE702"; }
    public static int XLevel(byte level) { return level == 0 ? 5 : level == 1 ? 30 : level == 2 ? 65 : 100; }

    public static List<BattItem> Read()
    {
        var t = TestRead; if (t != null) return t();
        var r = new List<BattItem>();
        try { r.AddRange(Bluetooth()); } catch { }
        try { r.AddRange(Pads()); } catch { }
        // one row per device name (a headset can show up as several Windows devices with the same battery)
        return r.GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Select(g => g.OrderByDescending(x => x.Level).First()).OrderBy(x => x.Name).ToList();
    }
    static string Str(IntPtr set, ref SP_DEVINFO_DATA d, DEVPROPKEY key)
    {
        var buf = new byte[1024]; int type, req;
        if (!SetupDiGetDevicePropertyW(set, ref d, ref key, out type, buf, buf.Length, out req, 0) || type != 0x12 || req < 2) return null;
        return Encoding.Unicode.GetString(buf, 0, req).TrimEnd('\0').Trim();
    }
    static List<BattItem> Bluetooth()
    {
        var r = new List<BattItem>();
        IntPtr set = SetupDiGetClassDevsW(IntPtr.Zero, null, IntPtr.Zero, 0x2 | 0x4);   // DIGCF_PRESENT | DIGCF_ALLCLASSES
        if (set == IntPtr.Zero || set == new IntPtr(-1)) return r;
        try
        {
            for (int i = 0; i < 4000; i++)
            {
                var d = new SP_DEVINFO_DATA(); d.cbSize = Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
                if (!SetupDiEnumDeviceInfo(set, i, ref d)) break;
                var buf = new byte[8]; int type, req; var bk = BattKey;
                if (!SetupDiGetDevicePropertyW(set, ref d, ref bk, out type, buf, buf.Length, out req, 0) || type != 3 || req < 1) continue;   // DEVPROP_TYPE_BYTE
                int lvl = buf[0]; if (lvl > 100) continue;
                string name = Str(set, ref d, NameKey) ?? Str(set, ref d, DescKey); if (string.IsNullOrEmpty(name)) continue;
                r.Add(new BattItem { Name = name, Level = lvl, Kind = KindOf(name) });
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
        return r;
    }
    static List<BattItem> Pads()
    {
        var r = new List<BattItem>();
        IntPtr st = Marshal.AllocHGlobal(32);
        try
        {
            for (int u = 0; u < 4; u++)
            {
                try
                {
                    if (XInputGetState(u, st) != 0) continue;
                    XBATT b; if (XInputGetBatteryInformation(u, 0, out b) != 0) continue;
                    if (b.Type == 0 || b.Type == 1 || b.Type == 0xFF) continue;   // disconnected, wired, unknown
                    r.Add(new BattItem { Name = string.Format(L.T("שלט משחק {0}"), u + 1), Level = XLevel(b.Level), Kind = "pad" });
                }
                catch (DllNotFoundException) { break; }
                catch (EntryPointNotFoundException) { break; }
            }
        }
        finally { Marshal.FreeHGlobal(st); }
        return r;
    }
}

// ---------------------------------------------------------------- screenshot + recording
static class ScreenCap
{
    public static string DirOverride;
    public static Func<System.Drawing.Rectangle, string, bool> TestShot;   // selftest: never captures the real screen
    public static Action<string> TestLaunch;                               // selftest: never opens the Snipping Tool
    public static string ShotsDir() { return DirOverride ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots"); }
    public static string VideosDir() { return DirOverride ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Screen Recordings"); }
    public static string NewName(DateTime now) { return "DeskPods " + now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture) + ".png"; }
    // the whole screen the widget is on, saved as PNG in Pictures\Screenshots (the user clicked the button; nothing is captured otherwise)
    public static string Take(System.Drawing.Rectangle b)
    {
        string dir = ShotsDir(); Directory.CreateDirectory(dir);
        string f = System.IO.Path.Combine(dir, NewName(DateTime.Now));
        var t = TestShot; if (t != null) return t(b, f) ? f : null;
        using (var bmp = new System.Drawing.Bitmap(b.Width, b.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
        {
            using (var g = System.Drawing.Graphics.FromImage(bmp)) g.CopyFromScreen(b.Left, b.Top, 0, 0, b.Size, System.Drawing.CopyPixelOperation.SourceCopy);
            bmp.Save(f, System.Drawing.Imaging.ImageFormat.Png);
        }
        return f;
    }
    static void Launch(string what, string file, string args)
    {
        var t = TestLaunch; if (t != null) { t(what); return; }
        try { Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true }); } catch (Exception ex) { Crash.Log("capture-" + what, ex); }
    }
    // Windows' own Snipping Tool: the area snip overlay, and the app itself (its Record button makes screen recordings)
    public static void Snip() { Launch("snip", "ms-screenclip:", ""); }
    public static void Recorder() { Launch("record", "explorer.exe", "shell:AppsFolder\\Microsoft.ScreenSketch_8wekyb3d8bbwe!App"); }
    public static void Open(string path) { Launch("open", path, ""); }
    public static List<FileItem> Recent(int max)
    {
        var r = new List<FileItem>();
        foreach (var dir in new[] { ShotsDir(), VideosDir() }.Distinct())
        {
            try
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var f in new DirectoryInfo(dir).EnumerateFiles())
                {
                    string e = f.Extension.ToLowerInvariant();
                    if (e != ".png" && e != ".jpg" && e != ".jpeg" && e != ".mp4" && e != ".gif") continue;
                    r.Add(new FileItem { Name = f.Name, Path = f.FullName, Size = f.Length, When = f.LastWriteTime });
                }
            }
            catch { }
        }
        return r.OrderByDescending(x => x.When).Take(max).ToList();
    }
}

// ---------------------------------------------------------------- Home Front Command (Pikud HaOref) alerts: its public alerts feed
public class OrefAlert { public string Id = "", Title = "", Desc = ""; public int Cat; public List<string> Areas = new List<string>(); public DateTime Seen; }
static class Oref
{
    public const string Url = "https://www.oref.org.il/WarningMessages/alert/alerts.json";
    public static Func<string> TestFetch;
    public static string Fetch()
    {
        var t = TestFetch; if (t != null) return t();
        ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;
        var rq = (HttpWebRequest)WebRequest.Create(Url);
        rq.Timeout = 6000; rq.ReadWriteTimeout = 6000; rq.UserAgent = WNet.UserAgent; rq.Accept = "application/json";
        rq.Referer = "https://www.oref.org.il/"; rq.Headers["X-Requested-With"] = "XMLHttpRequest";
        rq.AutomaticDecompression = DecompressionMethods.GZip;
        using (var rs = (HttpWebResponse)rq.GetResponse())
        using (var sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd();
    }
    // the feed is empty when there is no alert, else {"id","cat","title","data":[areas],"desc"}
    public static OrefAlert Parse(string json)
    {
        string s = (json ?? "").Trim().Trim('\uFEFF').Trim();
        if (s.Length < 2 || s[0] != '{') return null;
        var d = new JavaScriptSerializer().DeserializeObject(s) as Dictionary<string, object>; if (d == null) return null;
        var a = new OrefAlert();
        object o;
        if (d.TryGetValue("id", out o) && o != null) a.Id = o.ToString();
        if (d.TryGetValue("title", out o) && o != null) a.Title = o.ToString();
        if (d.TryGetValue("desc", out o) && o != null) a.Desc = o.ToString();
        if (d.TryGetValue("cat", out o) && o != null) { int c; if (int.TryParse(o.ToString(), out c)) a.Cat = c; }
        if (d.TryGetValue("data", out o) && o is object[]) a.Areas = ((object[])o).Where(x => x != null).Select(x => x.ToString().Trim()).Where(x => x.Length > 0).Distinct().ToList();
        if (a.Areas.Count == 0 && a.Title.Length == 0) return null;
        return a;
    }
    public static List<string> Mine(string cfg) { return (cfg ?? "").Split(new[] { ',', '\n', '\r', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 1).Distinct().Take(30).ToList(); }
    public static bool Match(OrefAlert a, List<string> mine)
    {
        if (a == null || mine == null || mine.Count == 0) return false;
        foreach (var area in a.Areas) foreach (var m in mine) if (area == m || area.StartsWith(m + " ") || area.StartsWith(m + " -") || area.Contains(m)) return true;
        return false;
    }
}

// ---------------------------------------------------------------- word + quote of the day (built in, offline)
static class DailyText
{
    public static readonly string[][] Words = {
        new[] { "serendipity", "noun", "finding something good by chance" },
        new[] { "resilient", "adjective", "able to recover quickly from difficulties" },
        new[] { "ephemeral", "adjective", "lasting for a very short time" },
        new[] { "meticulous", "adjective", "showing great attention to detail" },
        new[] { "eloquent", "adjective", "clear, fluent and persuasive in speaking or writing" },
        new[] { "candid", "adjective", "honest and direct" },
        new[] { "tenacious", "adjective", "holding firmly to a goal; not giving up" },
        new[] { "ubiquitous", "adjective", "found everywhere" },
        new[] { "pragmatic", "adjective", "dealing with things in a practical way" },
        new[] { "lucid", "adjective", "easy to understand; thinking clearly" },
        new[] { "benevolent", "adjective", "kind and wanting to help others" },
        new[] { "diligent", "adjective", "working hard and carefully" },
        new[] { "frugal", "adjective", "careful not to waste money or resources" },
        new[] { "gregarious", "adjective", "enjoying the company of other people" },
        new[] { "inquisitive", "adjective", "curious; eager to learn" },
        new[] { "jubilant", "adjective", "feeling or showing great happiness" },
        new[] { "nostalgia", "noun", "a warm longing for the past" },
        new[] { "optimist", "noun", "someone who expects good things to happen" },
        new[] { "paradox", "noun", "a statement that seems to contradict itself but may be true" },
        new[] { "quintessential", "adjective", "the most typical example of something" },
        new[] { "reverie", "noun", "a pleasant daydream" },
        new[] { "sanguine", "adjective", "hopeful and confident about the future" },
        new[] { "tranquil", "adjective", "calm and peaceful" },
        new[] { "vivid", "adjective", "bright, clear and full of life" },
        new[] { "wanderlust", "noun", "a strong desire to travel" },
        new[] { "zeal", "noun", "great energy and enthusiasm" },
        new[] { "altruism", "noun", "caring about the well-being of others" },
        new[] { "brevity", "noun", "using few words; shortness" },
        new[] { "catalyst", "noun", "something that causes a change" },
        new[] { "epiphany", "noun", "a sudden moment of understanding" },
        new[] { "fortitude", "noun", "courage in pain or difficulty" },
    };
    // public-domain quotes (authors who lived long ago)
    public static readonly string[][] Quotes = {
        new[] { "Well done is better than well said.", "Benjamin Franklin" },
        new[] { "The journey of a thousand miles begins with one step.", "Lao Tzu" },
        new[] { "It does not matter how slowly you go as long as you do not stop.", "Confucius" },
        new[] { "Knowing yourself is the beginning of all wisdom.", "Aristotle" },
        new[] { "Simplicity is the ultimate sophistication.", "Leonardo da Vinci" },
        new[] { "He who has a why to live can bear almost any how.", "Friedrich Nietzsche" },
        new[] { "The secret of getting ahead is getting started.", "Mark Twain" },
        new[] { "Nothing is impossible to a willing heart.", "John Heywood" },
        new[] { "Energy and persistence conquer all things.", "Benjamin Franklin" },
        new[] { "If I have seen further, it is by standing on the shoulders of giants.", "Isaac Newton" },
        new[] { "We are what we repeatedly do.", "Will Durant, after Aristotle" },
        new[] { "The best way out is always through.", "Robert Frost" },
        new[] { "Happiness depends upon ourselves.", "Aristotle" },
        new[] { "Do what you can, with what you have, where you are.", "Theodore Roosevelt" },
        new[] { "Imagination is more important than knowledge.", "Albert Einstein" },
        new[] { "What we think, we become.", "Buddha" },
        new[] { "Fortune favours the bold.", "Virgil" },
        new[] { "Begin, be bold, and venture to be wise.", "Horace" },
        new[] { "No great thing is created suddenly.", "Epictetus" },
        new[] { "The mind is everything. What you think you become.", "Buddha" },
        new[] { "Little by little, one travels far.", "J. R. R. Tolkien" },
        new[] { "Keep your face always toward the sunshine.", "Walt Whitman" },
        new[] { "Act as if what you do makes a difference. It does.", "William James" },
        new[] { "Quality is not an act, it is a habit.", "Will Durant, after Aristotle" },
        new[] { "Courage is grace under pressure.", "Ernest Hemingway" },
        new[] { "To be prepared is half the victory.", "Miguel de Cervantes" },
        new[] { "Patience is bitter, but its fruit is sweet.", "Jean-Jacques Rousseau" },
        new[] { "Wherever you go, go with all your heart.", "Confucius" },
        new[] { "Time is the wisest counsellor of all.", "Pericles" },
        new[] { "Great things are done by a series of small things brought together.", "Vincent van Gogh" },
        new[] { "If you're going through hell, keep going.", "attributed to Winston Churchill" },
    };
    public static int Index(DateTime day, int count, int salt) { int n = (int)((day.Date - new DateTime(2026, 1, 1)).TotalDays) + salt; return ((n % count) + count) % count; }
    public static string[] Word(DateTime day) { return Words[Index(day, Words.Length, 0)]; }
    public static string[] Quote(DateTime day) { return Quotes[Index(day, Quotes.Length, 7)]; }
}

// ---------------------------------------------------------------- daily habits + water: per-day records in the widget's own settings
static class HabitLog
{
    public static string Day(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
    public static bool Done(List<string> log, string habit, DateTime day) { return log != null && log.Contains(habit + "|" + Day(day)); }
    public static List<string> Toggle(List<string> log, string habit, DateTime day)
    {
        var l = (log ?? new List<string>()).ToList(); string k = habit + "|" + Day(day);
        if (l.Contains(k)) l.Remove(k); else l.Add(k);
        string cut = Day(day.AddDays(-120));
        return l.Where(x => { int i = x.LastIndexOf('|'); return i > 0 && string.CompareOrdinal(x.Substring(i + 1), cut) >= 0; }).ToList();
    }
    // days in a row, up to today (a day that is not done yet today doesn't break the streak)
    public static int Streak(List<string> log, string habit, DateTime today)
    {
        int n = 0; var d = today.Date; if (!Done(log, habit, d)) d = d.AddDays(-1);
        while (Done(log, habit, d) && n < 999) { n++; d = d.AddDays(-1); }
        return n;
    }
    public static List<string> Clean(IEnumerable<string> lines, int max, int len)
    {
        return (lines ?? new string[0]).Select(x => (x ?? "").Trim()).Where(x => x.Length > 0).Select(x => x.Length > len ? x.Substring(0, len) : x).Select(x => x.Replace("|", "/")).Distinct().Take(max).ToList();
    }
}

// ---------------------------------------------------------------- radio (Radio Browser: a free, open station directory, no account)
public class RadioStation { public string Name = "", Url = "", Country = "", Codec = ""; public int Bitrate; }
static class RadioDir
{
    public static string Api = "https://all.api.radio-browser.info";
    public static Func<string, string> TestGet;
    public static bool OkUrl(string u) { Uri x; return !string.IsNullOrEmpty(u) && Uri.TryCreate(u, UriKind.Absolute, out x) && (x.Scheme == "http" || x.Scheme == "https"); }
    // Empty / UNKNOWN stay in: Radio Browser leaves the codec blank when it is not sure. Anything else Windows cannot decode is dropped.
    public static bool CodecOk(string codec)
    {
        if (string.IsNullOrEmpty(codec)) return true;
        switch (codec.ToUpperInvariant())
        {
            case "MP3": case "AAC": case "AAC+": case "HLS": case "OGG": case "OPUS": case "FLAC": case "WMA": case "WAV": case "UNKNOWN": return true;
            default: return false;
        }
    }
    public static List<RadioStation> Parse(string json)
    {
        var r = new List<RadioStation>();
        var arr = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 }.DeserializeObject(json ?? "[]") as object[]; if (arr == null) return r;
        foreach (var o in arr)
        {
            var d = o as Dictionary<string, object>; if (d == null) continue;
            Func<string, string> s = k => { object v; return d.TryGetValue(k, out v) && v != null ? v.ToString().Trim() : ""; };
            string url = s("url_resolved"); if (!OkUrl(url)) url = s("url"); if (!OkUrl(url)) continue;
            string codec = s("codec").ToUpperInvariant(); if (!CodecOk(codec)) continue;   // formats the Windows 10/11 playback engine can stream
            int br; int.TryParse(s("bitrate"), out br);
            string name = s("name"); if (name.Length == 0) continue; if (name.Length > 60) name = name.Substring(0, 60);
            r.Add(new RadioStation { Name = name, Url = url, Country = s("countrycode"), Codec = codec, Bitrate = br });
        }
        return r.GroupBy(x => x.Url).Select(g => g.First()).Take(12).ToList();
    }
    public static List<RadioStation> Search(string q)
    {
        string url = Api + "/json/stations/search?limit=20&hidebroken=true&order=clickcount&reverse=true&name=" + Uri.EscapeDataString(q ?? "");
        var t = TestGet; return Parse(t != null ? t(url) : WNet.Get(url, 10000));
    }
    public static List<RadioStation> Popular(string country)
    {
        string url = Api + "/json/stations/search?limit=20&hidebroken=true&order=clickcount&reverse=true&countrycode=" + Uri.EscapeDataString(country ?? "");
        var t = TestGet; return Parse(t != null ? t(url) : WNet.Get(url, 10000));
    }
}

// ---------------------------------------------------------------- news (any RSS / Atom feed the user picks)
public class NewsItem { public string Title = "", Link = ""; public DateTime When; }
static class News
{
    public static readonly string[][] Feeds = {
        new[] { "Ynet", "https://www.ynet.co.il/Integration/StoryRss2.xml" },
        new[] { "BBC News", "https://feeds.bbci.co.uk/news/world/rss.xml" },
        new[] { "The Times of Israel", "https://www.timesofisrael.com/feed/" },
        new[] { "The Verge", "https://www.theverge.com/rss/index.xml" },
        new[] { "Hacker News", "https://hnrss.org/frontpage" },
    };
    public static Func<string, string> TestGet;
    public static string DefaultFeed(string lang) { return lang == "he" ? Feeds[0][1] : Feeds[1][1]; }
    public static string NameOf(string url) { foreach (var f in Feeds) if (f[1] == url) return f[0]; Uri u; return Uri.TryCreate(url ?? "", UriKind.Absolute, out u) ? u.Host : ""; }
    public static bool OkUrl(string u) { return RadioDir.OkUrl(u); }
    public static string Get(string url)
    {
        var t = TestGet; if (t != null) return t(url);
        if (!OkUrl(url)) throw new Exception("bad feed address");
        ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;
        var rq = (HttpWebRequest)WebRequest.Create(url);
        rq.Timeout = 12000; rq.ReadWriteTimeout = 12000; rq.UserAgent = WNet.UserAgent; rq.Accept = "application/rss+xml, application/atom+xml, application/xml, text/xml, */*";
        rq.AutomaticDecompression = DecompressionMethods.GZip;
        using (var rs = (HttpWebResponse)rq.GetResponse())
        using (var ms = new MemoryStream())
        {
            var src = rs.GetResponseStream(); var buf = new byte[65536]; int n; long tot = 0;
            while ((n = src.Read(buf, 0, buf.Length)) > 0) { tot += n; if (tot > 4 * 1024 * 1024) throw new Exception("feed too large"); ms.Write(buf, 0, n); }
            ms.Position = 0;
            using (var sr = new StreamReader(ms, Encoding.UTF8, true)) return sr.ReadToEnd();
        }
    }
    static string Txt(XmlNode n, string name) { var c = n.SelectSingleNode("*[local-name()='" + name + "']"); return c == null ? "" : (c.InnerText ?? "").Trim(); }
    public static List<NewsItem> Parse(string xml, int max)
    {
        var r = new List<NewsItem>();
        var doc = new XmlDocument { XmlResolver = null };
        using (var rd = XmlReader.Create(new StringReader(xml ?? ""), new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null })) doc.Load(rd);
        var nodes = doc.SelectNodes("//*[local-name()='item' or local-name()='entry']");
        foreach (XmlNode n in nodes)
        {
            string title = Regex.Replace(WebUtility.HtmlDecode(Txt(n, "title")), @"\s+", " ").Trim(); if (title.Length == 0) continue;
            string link = Txt(n, "link");
            if (!OkUrl(link)) { var ln = n.SelectSingleNode("*[local-name()='link'][@href]"); if (ln != null && ln.Attributes["href"] != null) link = ln.Attributes["href"].Value; }
            if (!OkUrl(link)) link = "";
            DateTime w = DateTime.MinValue; string ds = Txt(n, "pubDate"); if (ds.Length == 0) ds = Txt(n, "published"); if (ds.Length == 0) ds = Txt(n, "updated"); if (ds.Length == 0) ds = Txt(n, "date");
            w = Date(ds);
            r.Add(new NewsItem { Title = title.Length > 160 ? title.Substring(0, 160) : title, Link = link, When = w });
            if (r.Count >= max) break;
        }
        return r;
    }
    public static DateTime Date(string s)
    {
        if (string.IsNullOrEmpty(s)) return DateTime.MinValue;
        DateTime d; s = s.Trim();
        if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out d)) return d.ToLocalTime();
        var m = Regex.Match(s, @"^(?:\w{3},\s*)?(\d{1,2} \w{3} \d{4} \d{1,2}:\d{2}(?::\d{2})?)\s*(.*)$");   // RFC 822 with a zone name
        if (m.Success && DateTime.TryParse(m.Groups[1].Value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out d))
        {
            string z = m.Groups[2].Value.Trim().ToUpperInvariant(); int off = 0;
            var zm = Regex.Match(z, @"^([+-])(\d{2})(\d{2})$"); if (zm.Success) off = (zm.Groups[1].Value == "-" ? -1 : 1) * (int.Parse(zm.Groups[2].Value) * 60 + int.Parse(zm.Groups[3].Value));
            else if (z == "EST") off = -300; else if (z == "EDT") off = -240; else if (z == "PST") off = -480; else if (z == "PDT") off = -420; else if (z == "IDT") off = 180; else if (z == "IST") off = 120;
            return d.AddMinutes(-off).ToLocalTime();
        }
        return DateTime.MinValue;
    }
    public static Action<string> TestOpen;
    public static void Open(string link)
    {
        if (!OkUrl(link)) return;
        var t = TestOpen; if (t != null) { t(link); return; }
        try { Process.Start(new ProcessStartInfo(link) { UseShellExecute = true }); } catch (Exception ex) { Crash.Log("news-open", ex); }
    }
}

// ---------------------------------------------------------------- cooking timers
public class CookPreset { public string Name = ""; public int Min; public bool BuiltIn; }
public class CookRun { public string Name = ""; public DateTime End; public int TotalSec; public bool Done; public int Beeps; }
static class Cooking
{
    public static readonly string[][] Defaults = { new[] { "פסטה", "10" }, new[] { "ביצה רכה", "6" }, new[] { "ביצה קשה", "10" }, new[] { "אורז", "18" }, new[] { "תה", "4" }, new[] { "פיצה בתנור", "12" } };
    public static List<CookPreset> Presets(List<string> items)
    {
        if (items == null || items.Count == 0) return Defaults.Select(d => new CookPreset { Name = d[0], Min = int.Parse(d[1]), BuiltIn = true }).ToList();
        var r = new List<CookPreset>();
        foreach (var it in items) { var p = ParseLine(it); if (p != null) r.Add(p); }
        return r;
    }
    // "Pasta 10", "Pasta | 10", "Pasta: 10"
    public static CookPreset ParseLine(string line)
    {
        var m = Regex.Match((line ?? "").Trim(), @"^(.+?)[\s|:,\-]+(\d{1,3})\s*$"); if (!m.Success) return null;
        int min = int.Parse(m.Groups[2].Value); if (min < 1 || min > 600) return null;
        string n = m.Groups[1].Value.Trim(); if (n.Length == 0) return null; if (n.Length > 30) n = n.Substring(0, 30);
        return new CookPreset { Name = n, Min = min };
    }
    public static string Line(CookPreset p) { return p.Name + " | " + p.Min; }
    public static string Clock(TimeSpan t) { if (t < TimeSpan.Zero) t = TimeSpan.Zero; int s = (int)Math.Ceiling(t.TotalSeconds); return s >= 3600 ? (s / 3600) + ":" + (s / 60 % 60).ToString("00") + ":" + (s % 60).ToString("00") : (s / 60) + ":" + (s % 60).ToString("00"); }
}

// ---------------------------------------------------------------- Discord: is it open / in a call (local), and a server's public widget
public class DcMember { public string Name = "", Status = "", Game = ""; }
public class DcServer { public string Name = ""; public int Online; public List<DcMember> Members = new List<DcMember>(); }
static class DiscordInfo
{
    public static Func<bool> TestRunning; public static Func<string, string> TestGet;
    public static readonly Regex IdRx = new Regex(@"^\d{15,21}$");
    public static bool Running()
    {
        var t = TestRunning; if (t != null) return t();
        foreach (var n in new[] { "Discord", "DiscordPTB", "DiscordCanary" }) { Process[] ps = null; try { ps = Process.GetProcessesByName(n); if (ps.Length > 0) return true; } catch { } finally { if (ps != null) foreach (var p in ps) p.Dispose(); } }
        return false;
    }
    // Windows' own record says Discord uses the microphone right now (read only, same as the camera + mic widget)
    public static bool InCall() { try { return PrivacyUse.Now("microphone").Any(a => a.IndexOf("discord", StringComparison.OrdinalIgnoreCase) >= 0); } catch { return false; } }
    public static string WidgetUrl(string id) { return "https://discord.com/api/guilds/" + id + "/widget.json"; }
    public static DcServer Parse(string json)
    {
        var d = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 }.DeserializeObject(json ?? "") as Dictionary<string, object>; if (d == null) return null;
        var s = new DcServer(); object o;
        if (d.TryGetValue("name", out o) && o != null) s.Name = o.ToString();
        if (d.TryGetValue("presence_count", out o) && o != null) { int n; int.TryParse(o.ToString(), out n); s.Online = n; }
        if (d.TryGetValue("members", out o) && o is object[])
            foreach (var mo in (object[])o)
            {
                var m = mo as Dictionary<string, object>; if (m == null) continue; var dm = new DcMember(); object v;
                if (m.TryGetValue("username", out v) && v != null) dm.Name = v.ToString();
                if (m.TryGetValue("status", out v) && v != null) dm.Status = v.ToString();
                if (m.TryGetValue("game", out v) && v is Dictionary<string, object>) { object gn; if (((Dictionary<string, object>)v).TryGetValue("name", out gn) && gn != null) dm.Game = gn.ToString(); }
                if (dm.Name.Length > 0) s.Members.Add(dm);
            }
        return s;
    }
    // "off" = the server has no public widget (an admin turns it on), "net" = no connection
    public static DcServer Server(string id, out string err)
    {
        err = "";
        if (!IdRx.IsMatch(id ?? "")) { err = "id"; return null; }
        try { var t = TestGet; return Parse(t != null ? t(WidgetUrl(id)) : WNet.Get(WidgetUrl(id), 10000)); }
        catch (Exception ex) { int st = WNet.Status(ex); err = st == 403 || st == 404 ? "off" : "net"; return null; }
    }
}
