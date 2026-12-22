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
        community = new List<WCfg>(); storeUrl = CwCatalog.DefaultUrl;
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
static class WNet
{
    public static string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) DeskPods-Widgets";
    public static string Get(string url, int timeoutMs)
    {
        ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;
        var rq = (HttpWebRequest)WebRequest.Create(url);
        rq.Timeout = timeoutMs; rq.ReadWriteTimeout = timeoutMs; rq.UserAgent = UserAgent; rq.Accept = "application/json";
        rq.AutomaticDecompression = DecompressionMethods.GZip;   // gzip only: a "deflate" answer (zlib-wrapped) breaks .NET's DeflateStream
        try
        {
            using (var rs = (HttpWebResponse)rq.GetResponse())
            using (var sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd();
        }
        catch (WebException ex) { Release(ex); throw; }
    }
    // a 4xx/5xx throws and leaves the response on the exception. Close it (StatusCode stays readable) or the two connections to that host stay checked out.
    public static void Release(Exception ex)
    {
        var we = ex as WebException; if (we == null || we.Response == null) return;
        try { we.Response.Close(); } catch { }
    }
    public static int Status(Exception ex)
    {
        var we = ex as WebException; if (we == null) return 0;
        var r = we.Response as HttpWebResponse; return r == null ? -1 : (int)r.StatusCode;
    }
    // run on a pool thread, come back on the dispatcher
    public static void Async<T>(Dispatcher d, Func<T> work, Action<T> ok, Action<Exception> fail)
    {
        ThreadPool.QueueUserWorkItem(_ =>
        {
            T r = default(T); Exception err = null;
            try { r = work(); } catch (Exception ex) { err = ex; }
            try { d.BeginInvoke(new Action(() => { try { if (err == null) ok(r); else if (fail != null) fail(err); } catch (Exception ex2) { Crash.Log("widget-async", ex2); } })); } catch { }
        });
    }
    public static string Q(string s) { return Uri.EscapeDataString(s ?? ""); }
}

static class WJ
{
    static readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    public static object Parse(string s) { return js.DeserializeObject(s); }
    public static object At(object o, params object[] path)
    {
        foreach (var p in path)
        {
            if (o == null) return null;
            if (p is string) { var d = o as IDictionary<string, object>; object v; if (d == null || !d.TryGetValue((string)p, out v)) return null; o = v; }
            else { var a = o as object[]; int i = (int)p; if (a == null || i < 0 || i >= a.Length) return null; o = a[i]; }
        }
        return o;
    }
    public static double Num(object o, double def)
    {
        if (o == null) return def;
        try { return Convert.ToDouble(o, CultureInfo.InvariantCulture); } catch { return def; }
    }
    public static string Str(object o) { return o == null ? null : Convert.ToString(o, CultureInfo.InvariantCulture); }
    public static object[] Arr(object o) { return o as object[] ?? new object[0]; }
}

static class WCulture
{
    static readonly object gate = new object(); static string cachedFor; static CultureInfo cached;
    public static CultureInfo Get()
    {
        string c = L.Code ?? "en";
        lock (gate) { if (cached != null && cachedFor == c) return cached; }
        string n = c == "he" ? "he-IL" : c == "ru" ? "ru-RU" : c == "ar" ? "ar-EG" : c == "es" ? "es-ES" : c == "fr" ? "fr-FR" : c == "de" ? "de-DE" : c == "pt" ? "pt-BR" : c == "zh" ? "zh-CN" : "en-US";
        CultureInfo ci; try { ci = (CultureInfo)CultureInfo.GetCultureInfo(n).Clone(); if (!(ci.Calendar is GregorianCalendar)) ci.DateTimeFormat.Calendar = new GregorianCalendar(); } catch { ci = CultureInfo.InvariantCulture; }
        lock (gate) { cachedFor = c; cached = ci; return ci; }
    }
}

// ---------------------------------------------------------------- the base desktop widget window: frosted glass card, styles, drag, z-order
abstract class DeskCard : Window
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
        if (Modules.Active(Modules.Community) || Pkg.IsPackaged)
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
        if (kind.StartsWith("cw:") && (Pkg.CommunityAllowed || (Pkg.IsPackaged && OwnerWidgets.IsAllowed(kind.Substring(3))))) { var p = CommunityStore.Load(kind.Substring(3)); return p == null ? null : new CommunityWidget(kind.Substring(3), p, c); }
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
