using System;
using System.Collections.Generic;
using System.Linq;

// Automatic internet label for every widget, official and community.
// Official widgets are labelled from what they actually do. A setting that turns the network on or off is reflected.
static class WidgetNet
{
    public static string Label(string key, WidgetsCfg cfg)
    {
        List<string> hosts = Hosts(key, cfg);
        if (hosts == null || hosts.Count == 0) return L.T("לא מתחבר לאינטרנט");
        return L.T("מתחבר אל: ") + string.Join(", ", hosts.ToArray());
    }
    public static bool UsesNetwork(string key, WidgetsCfg cfg)
    {
        var h = Hosts(key, cfg);
        return h != null && h.Count > 0;
    }

    public static List<string> Hosts(string key, WidgetsCfg cfg)
    {
        var r = new List<string>();
        if (string.IsNullOrEmpty(key)) return r;
        if (key.StartsWith("cw:"))
        {
            var p = CommunityStore.Load(key.Substring(3));
            if (p != null && p.Network != null) foreach (var h in p.Network) Add(r, h);
            return r;
        }
        if (key.StartsWith("pin:")) { Add(r, "query1.finance.yahoo.com"); Add(r, "api.coinbase.com"); return r; }
        if (key.StartsWith("note:")) return r;
        WCfg w = cfg == null ? null : cfg.Get(key);
        switch (key)
        {
            case "clock":
            case "calendar":
            case "music":
            case "perf":
            case "note":
            case "timer":
            case "listen":
            case "worldclock":
            case "cammic":
            case "downloads":
            case "battery":
            case "capture":
            case "water":
            case "daily":
            case "habits":
            case "cooking":
                return r;
            case "news":
                Add(r, NewsHost(w));
                return r;
            case "radio":
                Add(r, "all.api.radio-browser.info");
                if (w != null && !string.IsNullOrEmpty(w.stationUrl)) Add(r, HostOf(w.stationUrl));
                return r;
            case "alerts":
                foreach (var h in AlertHosts(w)) Add(r, h);
                return r;
            case "discord":
                if (w != null && !string.IsNullOrEmpty(w.server)) Add(r, "discord.com");
                return r;
            case "steam":
                SteamHosts(w, r);
                return r;
            case "weather":
                Add(r, "api.open-meteo.com");
                Add(r, "api.met.no");
                Add(r, "geocoding-api.open-meteo.com");
                if (w == null || w.autoLoc)
                {
                    Add(r, "ipwho.is");
                    Add(r, "ipinfo.io");
                    Add(r, "get.geojs.io");
                    Add(r, "freeipapi.com");
                }
                return r;
            case "stocks":
                Add(r, "query1.finance.yahoo.com");
                Add(r, "api.coinbase.com");
                return r;
            case "ping":
                Add(r, PingHost(w));
                return r;
        }
        return r;
    }

    static void SteamHosts(WCfg w, List<string> r)
    {
        var on = SteamWidget.On(w);
        if (on == null) return;
        if (on.Contains("friends")) Add(r, "steamcommunity.com");
        if (on.Contains("sales")) { Add(r, "api.steampowered.com"); Add(r, "store.steampowered.com"); }
    }
    static string NewsHost(WCfg w)
    {
        string feed = w == null ? "" : (w.feed ?? "");
        if (feed.Length == 0)
        {
            try { feed = L.Code == "he" ? "https://www.ynet.co.il/Integration/StoryRss2.xml" : "https://feeds.bbci.co.uk/news/world/rss.xml"; }
            catch { feed = "https://feeds.bbci.co.uk/news/world/rss.xml"; }
        }
        return HostOf(feed);
    }
    static string PingHost(WCfg w)
    {
        string h = w == null ? "" : (w.host ?? "");
        if (string.IsNullOrEmpty(h)) return "1.1.1.1";
        return h.Trim();
    }
    static List<string> AlertHosts(WCfg w)
    {
        var r = new List<string>();
        try
        {
            var src = AlertDir.Resolve(w == null ? "auto" : w.alertSource, false);
            if (src != null)
            {
                Add(r, HostOf(src.Url));
                if (!string.IsNullOrEmpty(src.Url2)) Add(r, HostOf(src.Url2));
            }
        }
        catch { Add(r, "www.oref.org.il"); }
        return r;
    }
    static string HostOf(string url)
    {
        try
        {
            Uri u;
            if (Uri.TryCreate(url, UriKind.Absolute, out u) && !string.IsNullOrEmpty(u.Host)) return u.Host.ToLowerInvariant();
        }
        catch { }
        return (url ?? "").Trim();
    }
    static void Add(List<string> r, string h)
    {
        if (string.IsNullOrEmpty(h)) return;
        if (!r.Contains(h, StringComparer.OrdinalIgnoreCase)) r.Add(h);
    }
}
