using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

// ======================================================================= v0.12 desktop widgets (local build only)
// widgets.json (next to settings.json) holds every widget's on/off, look and position. Both the DeskPods window and the host
// read-modify-write it (WidgetStore.Update); the host follows the file and shows / updates / closes the desktop widgets.
// A fresh install (no widgets.json yet) adds eight widgets and turns on only the clock and the calendar. Anything else stays
// off, so it is not created, no timer runs and nothing goes online. An existing widgets.json is never rewritten with those defaults.

static class WidgetStore
{
    // v0.13 "Recommended by the developer" in the official store (the widgets Matan himself uses)
    public static readonly string[] Recommended = { "stocks", "music", "clock", "weather", "perf", "timer", "calendar", "listen" };   // from his widgets.json, 15.12.2026
    // fresh install only (no widgets.json yet): these eight are already in My widgets. Only the clock and the calendar are on.
    // Discord is in the store (Kinds) and is intentionally absent here, so a fresh install, first launch and a defaults reset never turn it on.
    public static readonly string[] DefaultAdded = { "stocks", "music", "clock", "weather", "perf", "timer", "calendar", "listen" };
    public static readonly string[] DefaultOn = { "clock", "calendar" };
    public static void ApplyFreshDefaults(WidgetsCfg c)
    {
        if (c == null) return;
        foreach (var k in DefaultAdded)
        {
            var w = c.Get(k); if (w == null) continue;
            w.added = true; w.on = Array.IndexOf(DefaultOn, k) >= 0;
        }
    }
    // creates widgets.json the first time, and never again: an existing file (even one with everything removed) is the user's own setup
    public static void EnsureFreshDefaults()
    {
        lock (gate)
        {
            try
            {
                if (File.Exists(F)) return;
                var dir = Path.GetDirectoryName(F); if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var c = Fix(new WidgetsCfg()); ApplyFreshDefaults(c); Save(c);
            }
            catch { }
        }
    }
    // full delete of a built-in widget: it leaves My widgets and its own settings go back to the defaults (the code stays in the exe).
    // Pinned symbols and extra notes are their own widgets, so they stay. The stocks list is part of the stocks widget, so it starts fresh.
    public static void DeleteBuiltin(string kind)
    {
        if (Array.IndexOf(Kinds, kind) < 0) return;
        Update(c =>
        {
            var blank = new WidgetsCfg(); var fresh = blank.Get(kind); if (fresh == null) return;
            fresh.added = false; fresh.on = false; c.Set(kind, fresh);
            if (kind == "stocks") { c.watch = new List<string>(blank.watch); c.compare = new List<string>(); }
        });
    }
    public static readonly string[] Kinds = { "stocks", "music", "clock", "weather", "perf", "note", "timer", "calendar", "listen", "worldclock", "cammic", "steam", "ping", "downloads", "battery", "capture", "alerts", "water", "daily", "habits", "radio", "news", "cooking", "discord" };
    // v0.14.0 new widgets Matan hasn't tested or used yet: the store marks them only "created by the developer" (not recommended, not verified)
    public static readonly string[] CreatorOnly = { "cammic", "steam", "ping", "downloads", "battery", "capture", "alerts", "water", "daily", "habits", "radio", "news", "cooking", "discord" };
    // Discord stays in the catalog, but its listing shows no developer sticker: not "created by the developer", not recommended, not verified.
    // Every other built-in widget keeps the badges it already has.
    public static readonly string[] NoDeveloperBadge = { "discord" };
    public static bool HidesDeveloperBadge(string k) { return Array.IndexOf(NoDeveloperBadge, k) >= 0; }
    public static void ListingBadges(string k, out bool rec, out bool dev, out bool ver)
    {
        bool plain = HidesDeveloperBadge(k), fresh = Array.IndexOf(CreatorOnly, k) >= 0;
        rec = !plain && Array.IndexOf(Recommended, k) >= 0 && !fresh; dev = !plain; ver = !plain && !fresh;
    }
    public static string FilePath { get { return Path.Combine(Store.Dir, "widgets.json"); } }
    static readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    static readonly object gate = new object();
    public static string PathOverride;   // selftest
    static string F { get { return PathOverride ?? FilePath; } }

    public static WidgetsCfg Parse(string json)
    {
        WidgetsCfg c = null;
        try { if (!string.IsNullOrWhiteSpace(json)) c = js.Deserialize<WidgetsCfg>(json); } catch { c = null; }
        return Fix(c ?? new WidgetsCfg());
    }
    public static WidgetsCfg Fix(WidgetsCfg c)
    {
        var d = new WidgetsCfg();
        if (c.stocks == null) c.stocks = d.stocks; if (c.music == null) c.music = d.music; if (c.clock == null) c.clock = d.clock; if (c.weather == null) c.weather = d.weather;
        if (c.perf == null) c.perf = d.perf; if (c.note == null) c.note = d.note; if (c.timer == null) c.timer = d.timer; if (c.calendar == null) c.calendar = d.calendar; if (c.listen == null) c.listen = d.listen; if (c.worldclock == null) c.worldclock = d.worldclock; if (c.cammic == null) c.cammic = d.cammic; if (c.steam == null) c.steam = d.steam; if (c.ping == null) c.ping = d.ping; if (c.downloads == null) c.downloads = d.downloads; if (c.battery == null) c.battery = d.battery; if (c.capture == null) c.capture = d.capture; if (c.alerts == null) c.alerts = d.alerts; if (c.water == null) c.water = d.water; if (c.daily == null) c.daily = d.daily; if (c.habits == null) c.habits = d.habits; if (c.radio == null) c.radio = d.radio; if (c.news == null) c.news = d.news; if (c.cooking == null) c.cooking = d.cooking; if (c.discord == null) c.discord = d.discord;
        if (c.community == null) c.community = new List<WCfg>(); if (string.IsNullOrWhiteSpace(c.storeUrl)) c.storeUrl = CwCatalog.DefaultUrl;
        c.community = c.community.Where(x => x != null && CwPackage.IdRx.IsMatch(x.id ?? "")).GroupBy(x => x.id).Select(g => g.First()).ToList();
        if (c.watch == null) c.watch = d.watch; if (c.compare == null) c.compare = new List<string>(); if (c.pins == null) c.pins = new List<WCfg>(); if (c.notes == null) c.notes = new List<WCfg>();
        if (Array.IndexOf(StoreQuery.Filters, c.storeFilter) < 0) c.storeFilter = "official"; if (c.storeView != "list") c.storeView = "grid"; if (Array.IndexOf(StoreQuery.Sorts, c.storeSort) < 0) c.storeSort = "stars";
        c.storeChips = (c.storeChips ?? new List<string>()).Where(x => StoreQuery.Chips.Contains(x)).Distinct().ToList();
        c.notes = c.notes.Where(x => x != null).Take(NoteWidget.MaxNotes).ToList(); foreach (var n in c.notes) if (string.IsNullOrEmpty(n.id) || c.notes.Count(o => o.id == n.id) > 1) n.id = Guid.NewGuid().ToString("N").Substring(0, 8);
        if (string.IsNullOrEmpty(c.range)) c.range = "1mo";
        c.watch = c.watch.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim().ToUpperInvariant()).Distinct().ToList();
        c.compare = c.compare.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim().ToUpperInvariant()).Distinct().Take(8).ToList();
        foreach (var w in new[] { c.stocks, c.music, c.clock, c.weather, c.perf, c.note, c.timer, c.calendar, c.listen, c.worldclock, c.cammic, c.steam, c.ping, c.downloads, c.battery, c.capture, c.alerts, c.water, c.daily, c.habits, c.radio, c.news, c.cooking, c.discord }.Concat(c.pins).Concat(c.notes).Concat(c.community)) FixOne(w);
        if (c.alerts != null) c.alerts.alertSource = AlertDir.Canon(c.alerts.alertSource);
        if (c.version < 2) { foreach (var k in Kinds) { var w = c.Get(k); if (w != null && w.on) w.added = true; } c.version = 2; }   // keep the user's own setup
        foreach (var k in Kinds) { var w = c.Get(k); if (w != null && w.on) w.added = true; }
        foreach (var w in c.community) w.added = true;
        c.worldclock.cities = WorldCities.Fix(c.worldclock.cities);
        if (c.listen.period != "week" && c.listen.period != "month" && c.listen.period != "all") c.listen.period = "week";
        c.pins = c.pins.Where(p => !string.IsNullOrEmpty(p.sym)).ToList();
        foreach (var p in c.pins) if (string.IsNullOrEmpty(p.id)) p.id = Guid.NewGuid().ToString("N").Substring(0, 8);
        return c;
    }
    public static void FixOne(WCfg w)
    {
        if (w.style == null || Array.IndexOf(Styles, w.style) < 0) w.style = "glass";
        w.opacity = Math.Max(20, Math.Min(100, w.opacity <= 0 ? 82 : w.opacity));
        w.scale = Math.Max(70, Math.Min(160, w.scale <= 0 ? 100 : w.scale));
        if (w.orient != "h") w.orient = "v";
        if (string.IsNullOrEmpty(w.anchor)) w.anchor = "tr";
        if (w.design == null || Array.IndexOf(Designs, w.design) < 0) w.design = "digital";
        w.rows = Math.Max(1, Math.Min(15, w.rows <= 0 ? 5 : w.rows));
        if (w.units != "f") w.units = "c";
        if (w.city == null) w.city = ""; if (w.sym == null) w.sym = ""; if (w.id == null) w.id = ""; if (w.text == null) w.text = ""; if (w.metrics == null) w.metrics = "cpu,gpu,ram,disk,temp";
        w.minutes = Math.Max(1, Math.Min(180, w.minutes <= 0 ? 25 : w.minutes)); w.breakMin = Math.Max(1, Math.Min(60, w.breakMin <= 0 ? 5 : w.breakMin));
        if (w.text.Length > 4000) w.text = w.text.Substring(0, 4000);
        if (w.color == null || Array.IndexOf(NoteWidget.Colors, w.color) < 0) w.color = "";
        w.goal = Math.Max(1, Math.Min(30, w.goal <= 0 ? 8 : w.goal)); w.count = Math.Max(0, Math.Min(99, w.count)); w.volume = Math.Max(0, Math.Min(100, w.volume));
        if (w.show != "word" && w.show != "quote") w.show = "both"; if (w.host == null) w.host = ""; if (w.areas == null) w.areas = ""; if (w.server == null) w.server = "";
        if (w.areas.Length > 2000) w.areas = w.areas.Substring(0, 2000); if (w.items != null) w.items = w.items.Where(x => !string.IsNullOrWhiteSpace(x)).Take(12).ToList(); if (w.log != null && w.log.Count > 2000) w.log = w.log.Skip(w.log.Count - 2000).ToList();
        if (w.stationUrl != null && !RadioDir.OkUrl(w.stationUrl)) { w.stationUrl = null; w.station = null; } if (w.feed != null && !News.OkUrl(w.feed)) w.feed = null;
    }
    public static readonly string[] Styles = { "glass", "light", "dark", "accent", "clear" };
    public static readonly string[] Designs = { "digital", "analog", "minimal", "ring" };

    public static WidgetsCfg Load()
    {
        EnsureFreshDefaults();
        lock (gate)
        {
            try { if (File.Exists(F)) return Parse(File.ReadAllText(F, Encoding.UTF8)); } catch { }
            return Fix(new WidgetsCfg());
        }
    }
    public static string ReadRaw() { try { return File.Exists(F) ? File.ReadAllText(F, Encoding.UTF8) : ""; } catch { return null; } }
    public static string Serialize(WidgetsCfg c) { return js.Serialize(c); }
    public static void Save(WidgetsCfg c)
    {
        lock (gate)
        {
            string text = js.Serialize(Fix(c)); var enc = new UTF8Encoding(false);
            string tmp = F + ".tmp";
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    File.WriteAllText(tmp, text, enc);
                    if (File.Exists(F)) File.Replace(tmp, F, null); else File.Move(tmp, F);
                    return;
                }
                catch (IOException) { Thread.Sleep(30); }
                catch (UnauthorizedAccessException) { Thread.Sleep(30); }
            }
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            File.WriteAllText(F, text, enc);   // same fallback as Store.WriteAtomic: a locked replace must not look saved while the file stays old
        }
    }
    // re-read, change, save: the two processes never overwrite each other's newer values with stale ones
    public static WidgetsCfg Update(Action<WidgetsCfg> change)
    {
        using (var m = new Mutex(false, "Local\\DeskPodsWidgetsCfg"))
        {
            bool got = false; try { got = m.WaitOne(2000); } catch (AbandonedMutexException) { got = true; }
            try { var c = Load(); change(c); Save(c); return c; }
            finally { if (got) try { m.ReleaseMutex(); } catch { } }
        }
    }
    public static string NameOf(string kind)
    {
        if (kind == "store") return L.T("חנות ווידג'טים");
        if (kind != null && kind.StartsWith("cw:")) { var p = CommunityStore.Load(kind.Substring(3)); return p != null ? p.Name : kind.Substring(3); }
        switch (kind)
        {
            case "stocks": return L.T("מניות וקריפטו");
            case "music": return L.T("מוזיקה");
            case "clock": return L.T("שעון");
            case "weather": return L.T("מזג אוויר");
            case "perf": return L.T("ביצועי המחשב");
            case "note": return L.T("פתק");
            case "timer": return L.T("טיימר ופומודורו");
            case "calendar": return L.T("לוח שנה");
            case "listen": return L.T("סיכום האזנה");
            case "worldclock": return L.T("שעונים בעולם");
            case "cammic": return L.T("מצלמה ומיקרופון");
            case "steam": return "Steam";
            case "ping": return L.T("פינג ורשת");
            case "downloads": return L.T("הורדות אחרונות");
            case "battery": return L.T("סוללת אביזרים");
            case "capture": return L.T("צילום מסך והקלטה");
            case "alerts": return L.T("התרעות חירום");
            case "water": return L.T("מעקב מים");
            case "daily": return L.T("מילה וציטוט יומי");
            case "habits": return L.T("הרגלים יומיים");
            case "radio": return L.T("רדיו");
            case "news": return L.T("חדשות");
            case "cooking": return L.T("טיימר לבישול");
            case "discord": return L.T("סטטוס Discord");
        }
        return kind;
    }
    public static string GlyphOf(string kind)
    {
        if (kind == "listen") return "\uE93C";
        if (kind == "worldclock") return "\uE12B";
        if (kind == "cammic") return "\uE8B8";
        if (kind == "steam") return "\uE7FC";
        if (kind == "ping") return "\uE701";
        if (kind == "downloads") return "\uE896";
        if (kind == "battery") return "\uE83F";
        if (kind == "capture") return "\uE722";
        if (kind == "alerts") return "\uE7BA";
        if (kind == "water") return "\uEB42";
        if (kind == "daily") return "\uE82D";
        if (kind == "habits") return "\uE930";
        if (kind == "radio") return "\uEC05";
        if (kind == "news") return "\uE774";
        if (kind == "cooking") return "\uEC32";
        if (kind == "discord") return "\uE8F2";
        if (kind == "store") return "\uE719";
        if (kind != null && kind.StartsWith("cw:")) return "\uE7B8";
        switch (kind) { case "stocks": return "\uE9D2"; case "music": return "\uE8D6"; case "clock": return "\uE823"; case "weather": return "\uE753"; case "perf": return "\uE9D9"; case "note": return "\uE70B"; case "timer": return "\uE916"; case "calendar": return "\uE787"; }
        return "\uE71D";
    }
}

// ---------------------------------------------------------------- small shared helpers (network, json, culture)



// ---------------------------------------------------------------- the host side: shows / updates / closes the widgets as widgets.json changes
static class WidgetHost
{
    static readonly Dictionary<string, DeskCard> live = new Dictionary<string, DeskCard>();
    static FileSystemWatcher fw, cfw; static DispatcherTimer deb, upd; static string lastRaw; static Dispatcher disp; static bool running;
    static readonly Dictionary<string, DateTime> cwStamp = new Dictionary<string, DateTime>();   // v0.13.5 the package file each community widget was built from
    public static IEnumerable<Window> Windows { get { return live.Values.Cast<Window>().ToList(); } }
    public static int Count { get { return live.Count; } }
    public static DeskCard Find(string kind) { DeskCard w; return live.TryGetValue(kind, out w) ? w : null; }

    public static void Start(Dispatcher d)
    {
        if (!Modules.Active(Modules.Widgets)) return;
        if (running) { Reload(true); return; }
        running = true; disp = d;
        try { Directory.CreateDirectory(Store.Dir); } catch { }
        try { WidgetStore.EnsureFreshDefaults(); } catch (Exception ex) { Crash.Log("widgets-defaults", ex); }   // fresh install: clock + calendar on, six more installed but off
        deb = new DispatcherTimer(DispatcherPriority.Background, d) { Interval = TimeSpan.FromMilliseconds(300) };
        deb.Tick += (s, e) => { deb.Stop(); Reload(false); };
        try
        {
            fw = new FileSystemWatcher(Store.Dir, "widgets.json") { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName, EnableRaisingEvents = true };
            FileSystemEventHandler h = (s, e) => { try { d.BeginInvoke(new Action(() => { if (!running || deb == null) return; deb.Stop(); deb.Start(); })); } catch { } };
            fw.Changed += h; fw.Created += h; fw.Renamed += (s, e) => h(s, null);
        }
        catch (Exception ex) { Crash.Log("widgets-watch", ex); }
        if (Pkg.IsPackaged) { try { OwnerWidgets.Seed(); OwnerWidgets.EnsureAdded(); } catch (Exception ex) { Crash.Log("owner-widgets", ex); } }   // Store build: his widgets are already in the exe, and every widget is listed
        bool wantCommunity = false;
        try { var peek = WidgetStore.Load(); wantCommunity = peek.community != null && peek.community.Any(x => x != null && x.on); } catch { }
        if (wantCommunity && (Modules.Active(Modules.Community) || Pkg.IsPackaged))
        {
            try
            {   // v0.13.5 a community widget that was updated (here or from the store window) is rebuilt with its new package
                Directory.CreateDirectory(CommunityStore.Dir);
                cfw = new FileSystemWatcher(CommunityStore.Dir, "*.json") { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName, EnableRaisingEvents = true };
                FileSystemEventHandler ch = (s, e) => { try { d.BeginInvoke(new Action(() => { if (!running || deb == null) return; lastRaw = null; deb.Stop(); deb.Start(); })); } catch { } };
                cfw.Changed += ch; cfw.Created += ch; cfw.Renamed += (s, e) => ch(s, null);
            }
            catch (Exception ex) { Crash.Log("community-watch", ex); }
            if (Modules.Active(Modules.Community))
            {
                upd = new DispatcherTimer(DispatcherPriority.Background, d) { Interval = TimeSpan.FromMinutes(2) };
                upd.Tick += (s, e) => { upd.Interval = TimeSpan.FromHours(6); CheckCommunityUpdates(); };
                upd.Start();
            }
        }
        Reload(true);
    }
    // looks for newer versions of the installed community widgets in the store catalog (only when some are installed; background thread)
    static bool checking;
    public static void CheckCommunityUpdates()
    {
        if (checking || !Pkg.CommunityAllowed || !Modules.Active(Modules.Community)) return;
        WidgetsCfg c; try { c = WidgetStore.Load(); } catch { return; }
        if (!c.community.Any(x => CommunityStore.Installed(x.id))) return;
        string url = string.IsNullOrEmpty(c.storeUrl) ? CwCatalog.DefaultUrl : c.storeUrl; checking = true;
        System.Threading.ThreadPool.QueueUserWorkItem(_ =>
        {
            try { string err; var l = CwCatalog.Load(url, out err); if (err == "") CommunityStore.UpdateFrom(l); }
            catch (Exception ex) { Crash.Log("community-updates", ex); }
            finally { checking = false; }
        });
    }
    public static void SetQuiet(bool on)
    {
        DeskCard.Quiet = on;
        try { if (upd != null) { if (on) upd.Stop(); else if (running) upd.Start(); } } catch { }
    }
    public static void Stop()
    {
        running = false;
        try { if (upd != null) upd.Stop(); } catch { }
        try { if (deb != null) deb.Stop(); } catch { }
        try { if (fw != null) { fw.EnableRaisingEvents = false; fw.Dispose(); fw = null; } } catch { }
        try { if (cfw != null) { cfw.EnableRaisingEvents = false; cfw.Dispose(); cfw = null; } } catch { }
        foreach (var w in live.Values.ToList()) { try { w.Stop(); w.Close(); } catch { } }
        live.Clear();
    }
    static void Reload(bool force)
    {
        string raw = WidgetStore.ReadRaw(); if (raw == null) return;
        if (!force && raw == lastRaw) return; lastRaw = raw;
        try { Apply(WidgetStore.Parse(raw)); } catch (Exception ex) { Crash.Log("widgets-apply", ex); }
    }
    public static void Apply(WidgetsCfg c)
    {
        var want = new Dictionary<string, WCfg>();
        if (Modules.Active(Modules.Widgets))
        {
            foreach (var k in WidgetStore.Kinds) { var w = c.Get(k); if (w != null && w.on) want[k] = w; }
            foreach (var p in c.pins) want["pin:" + p.id] = p;
            if (c.note.added) foreach (var n in c.notes) if (n.on) want["note:" + n.id] = n;   // v0.13.1 more notes
            if (Pkg.CommunityAllowed && Modules.Active(Modules.Community)) { foreach (var cw in c.community) if (cw.on && CommunityStore.Installed(cw.id)) want["cw:" + cw.id] = cw; }
            else if (Pkg.IsPackaged) { foreach (var cw in c.community) if (cw.on && OwnerWidgets.IsAllowed(cw.id)) want["cw:" + cw.id] = cw; }
        }
        foreach (var k in live.Keys.ToList()) if (!want.ContainsKey(k) || (k.StartsWith("cw:") && cwStamp.ContainsKey(k) && cwStamp[k] != CommunityStore.Stamp(k.Substring(3)))) { var w = live[k]; live.Remove(k); try { w.Stop(); w.Close(); } catch { } }
        bool added = false;
        foreach (var kv in want)
        {
            DeskCard w;
            if (live.TryGetValue(kv.Key, out w)) { if (WidgetStore.Serialize(new WidgetsCfg { pins = new List<WCfg> { w.C } }) != WidgetStore.Serialize(new WidgetsCfg { pins = new List<WCfg> { kv.Value } })) w.Apply(kv.Value); else w.Refresh(c); continue; }
            w = Make(kv.Key, kv.Value); if (w == null) continue;
            if (kv.Key.StartsWith("cw:")) cwStamp[kv.Key] = CommunityStore.Stamp(kv.Key.Substring(3));
            live[kv.Key] = w; w.Apply(kv.Value); w.Refresh(c);
            try { w.Show(); added = true; } catch (Exception ex) { Crash.Log("widget-show " + kv.Key, ex); live.Remove(kv.Key); }
        }
        if (added) PlaceZ();
        if (live.Count == 0) Market.StopAll();
    }
    public static DeskCard MakeForTest(string kind, WCfg c) { return Make(kind, c); }
    static DeskCard Make(string kind, WCfg c)
    {
        switch (kind)
        {
            case "stocks": return new StocksWidget(c);
            case "music": return new MusicWidget(c);
            case "clock": return new ClockWidget(c);
            case "weather": return new WeatherWidget(c);
            case "perf": return new PerfWidget(c);
            case "note": return new NoteWidget(c);
            case "timer": return new TimerWidget(c);
            case "calendar": return new CalendarWidget(c);
            case "listen": return new ListenWidget(c);
            case "worldclock": return new WorldClockWidget(c);
            case "cammic": return new CamMicWidget(c);
            case "steam": return new SteamWidget(c);
            case "ping": return new PingWidget(c);
            case "downloads": return new DownloadsWidget(c);
            case "battery": return new BatteryWidget(c);
            case "capture": return new CaptureWidget(c);
            case "alerts": return new AlertsWidget(c);
            case "water": return new WaterWidget(c);
            case "daily": return new DailyWidget(c);
            case "habits": return new HabitsWidget(c);
            case "radio": return new RadioWidget(c);
            case "news": return new NewsWidget(c);
            case "cooking": return new CookingWidget(c);
            case "discord": return new DiscordWidget(c);
        }
        if (kind.StartsWith("pin:")) return new PinWidget(kind, c);
        if (kind.StartsWith("note:")) return new NoteWidget(kind, c);
        if (kind.StartsWith("cw:") && (Pkg.CommunityAllowed || (Pkg.IsPackaged && OwnerWidgets.IsAllowed(kind.Substring(3))))) return CommunityHost.Make(kind, c);
        return null;
    }
    public static void PlaceZ()
    {
        if (DeskCard.NoPlace) return;
        try
        {
            var hs = HostApp.Current;
            if (hs != null && hs.Desk != null) { hs.Desk.PlaceAll(); return; }
            IntPtr b = Native.DesktopLayer();
            foreach (var w in live.Values) { var h = new WindowInteropHelper(w).Handle; if (h != IntPtr.Zero) DeskHost.PlaceAbove(h, b); }
        }
        catch { }
    }
    public static bool IsOurs(IntPtr h) { foreach (var w in live.Values) if (new WindowInteropHelper(w).Handle == h) return true; return false; }
    // a change made from a widget itself (drag, lock, pin...): saved, and remembered as already applied so nothing gets rebuilt
    public static void SaveQuiet(Action<WidgetsCfg> change)
    {
        try { WidgetStore.Update(change); lastRaw = WidgetStore.ReadRaw(); } catch (Exception ex) { Crash.Log("widgets-save", ex); }
    }
    public static void Save(Action<WidgetsCfg> change)
    {
        try { var c = WidgetStore.Update(change); if (disp != null) { lastRaw = WidgetStore.ReadRaw(); Apply(c); } } catch (Exception ex) { Crash.Log("widgets-save", ex); }
    }
    public static void TurnOff(string kind)
    {
        if (kind.StartsWith("pin:")) { string id = kind.Substring(4); Save(c => c.pins.RemoveAll(p => p.id == id)); }
        else if (kind.StartsWith("note:")) { string id = kind.Substring(5); Save(c => { var n = c.notes.FirstOrDefault(x => x.id == id); if (n != null) n.on = false; }); }
        else Save(c => { var w = c.Get(kind); if (w != null) w.on = false; });
    }
    public static void OpenSettings(string kind)
    {
        try { Ipc.ShowWidget(kind.StartsWith("pin:") ? "stocks" : kind); } catch (Exception ex) { Crash.Log("widget-settings", ex); }
    }
}
