using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// v0.13.1 the widget store as an app store: "My widgets" and "Widget store" pages inside the main window,
// filters (all / official / community), badges + chips (recommended by the developer, made by the developer, verified),
// sort (GitHub stars, recently updated, name, random), a "restore default" catalog address.
class StoreItem
{
    public string Key = "", Name = "", Desc = "", Author = "", Github = "", Repo = "", Glyph = "", Logo = "", Host = "";
    public bool Official, Recommended, ByDeveloper, Verified, Added, On; public DateTime Updated = DateTime.MinValue; public CwEntry Entry;
}
static class StoreQuery
{
    public const string OfficialRepo = "MatanBoo/DeskPods";
    public static readonly string[] Filters = { "all", "official", "community" };
    public static readonly string[] Chips = { "recommended", "developer", "verified" };
    public static readonly string[] Sorts = { "stars", "updated", "name", "random" };
    public static List<StoreItem> Official(WidgetsCfg c)
    {
        var r = new List<StoreItem>();
        foreach (var k in WidgetStore.Kinds)
        {
            var w = c.Get(k);
            r.Add(new StoreItem { Key = k, Name = WidgetStore.NameOf(k), Desc = ManagerWindow.DescOf(k), Author = OfficialInfo.Author, Github = OfficialInfo.Author, Repo = OfficialRepo, Glyph = WidgetStore.GlyphOf(k),
                Official = true, Recommended = WidgetStore.Recommended.Contains(k) && !WidgetStore.CreatorOnly.Contains(k), ByDeveloper = true, Verified = !WidgetStore.CreatorOnly.Contains(k), Added = w != null && w.added, On = w != null && w.on, Updated = OfficialInfo.Updated(k) });
        }
        return r;
    }
    // the curation badges of a community catalog are trusted only from the official catalog
    public static bool Trusted(string catalogUrl) { return string.Equals((catalogUrl ?? "").Trim(), CwCatalog.DefaultUrl, StringComparison.OrdinalIgnoreCase); }
    public static List<StoreItem> Community(IEnumerable<CwEntry> list, string catalogUrl, WidgetsCfg c)
    {
        var r = new List<StoreItem>(); if (list == null || !Pkg.CommunityAllowed) return r; bool trust = Trusted(catalogUrl);
        foreach (var e in list)
        {
            var p = e.Pkg; string id = e.Id;
            // verified / recommended are only the official catalog's curation flags, set after someone downloaded the widget and checked it (including a security check). Listing a widget never grants them.
            var it = new StoreItem { Key = "cw:" + id, Name = p != null ? p.Name : e.NameHere(), Desc = p != null ? p.Desc : e.DescHere(), Author = p != null ? p.Author : e.Author, Github = p != null ? p.AuthorGithub : "", Repo = p != null && p.Repo != "" ? p.Repo : e.Repo,
                Glyph = "\uE7B8", Entry = e, Host = StoreMedia.CatalogHost(catalogUrl), Recommended = trust && e.Recommended, ByDeveloper = trust && e.ByDeveloper, Verified = trust && e.Verified,
                Added = CommunityStore.Installed(id) && c.community.Any(x => x.id == id), Updated = p == null ? DateTime.MinValue : (p.Updated != DateTime.MinValue ? p.Updated : p.Published) };
            it.On = it.Added && c.community.First(x => x.id == id).on;
            if (p != null && p.Logo != "") it.Logo = StoreMedia.Resolve(e.Loc, p.Logo) ?? "";
            r.Add(it);
        }
        return r;
    }
    public static List<StoreItem> Filter(IEnumerable<StoreItem> items, string filter, ICollection<string> chips)
    {
        var q = items;
        if (filter == "official") q = q.Where(x => x.Official); else if (filter == "community") q = q.Where(x => !x.Official);
        if (chips != null)
        {
            if (chips.Contains("recommended")) q = q.Where(x => x.Recommended);
            if (chips.Contains("developer")) q = q.Where(x => x.ByDeveloper);
            if (chips.Contains("verified")) q = q.Where(x => x.Verified);
        }
        return q.ToList();
    }
    public static List<StoreItem> Sort(IEnumerable<StoreItem> items, string sort, Func<string, int> stars, int seed)
    {
        var l = items.ToList(); var cmp = StringComparer.Create(CultureInfo.CurrentCulture, true);
        if (sort == "random") { var rnd = new Random(seed); return l.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => new { x, k = rnd.Next() }).OrderBy(p => p.k).Select(p => p.x).ToList(); }
        if (sort == "updated") return l.OrderByDescending(x => x.Updated).ThenBy(x => x.Name, cmp).ToList();
        if (sort == "name") return l.OrderBy(x => x.Name, cmp).ToList();
        // GitHub stars: unknown / no repo last
        return l.OrderByDescending(x => stars == null || x.Repo == "" ? -1 : stars(x.Repo)).ThenBy(x => x.Name, cmp).ToList();
    }
    // community widgets are downloaded; official ones already ship inside the app, so they are added. An installed widget is removed.
    public static string ActionText(bool official, bool added)
    {
        if (added) return L.T("הסר");
        return official ? L.T("הוסף") : L.T("הורד");
    }
    // the user's own widgets: official ones added from the store + installed community ones (none in the Store build)
    public static List<string> Mine(WidgetsCfg c)
    {
        var r = WidgetStore.Kinds.Where(k => c.Get(k).added).ToList();
        if (Pkg.CommunityAllowed) r.AddRange(c.community.Where(x => CommunityStore.Installed(x.id)).Select(x => "cw:" + x.id));
        return r;
    }
}

// GitHub star counts for sorting: public API, cached for 6 hours on disk, and a pause until GitHub's reset time when the hourly limit is hit
static class StarCache
{
    public const int TtlHours = 6;
    public static string PathOverride;
    static string F { get { return PathOverride ?? System.IO.Path.Combine(System.IO.Path.Combine(Store.Dir, "cache"), "github-stars.json"); } }
    static readonly object gate = new object();
    static readonly Regex RepoRx = new Regex(@"^[A-Za-z0-9](?:[A-Za-z0-9]|-(?=[A-Za-z0-9])){0,38}/[A-Za-z0-9._-]{1,100}$");
    public static bool RepoOk(string r) { return !string.IsNullOrEmpty(r) && RepoRx.IsMatch(r) && !r.EndsWith("/.") && !r.EndsWith("/.."); }
    class Data { public Dictionary<string, int> stars = new Dictionary<string, int>(); public Dictionary<string, DateTime> at = new Dictionary<string, DateTime>(); public DateTime blockedUntil = DateTime.MinValue; }
    static Data data;
    static Data D()
    {
        if (data != null) return data;
        try { if (File.Exists(F)) data = new JavaScriptSerializer().Deserialize<Data>(File.ReadAllText(F, Encoding.UTF8)); } catch { }
        if (data == null || data.stars == null || data.at == null) data = new Data();
        return data;
    }
    static void Save() { try { Directory.CreateDirectory(System.IO.Path.GetDirectoryName(F)); File.WriteAllText(F, new JavaScriptSerializer().Serialize(D()), new UTF8Encoding(false)); } catch { } }
    public static void ResetForTest() { lock (gate) data = null; }
    public static int Get(string repo) { lock (gate) { int v; return repo != null && D().stars.TryGetValue(repo.ToLowerInvariant(), out v) ? v : -1; } }
    public static bool Fresh(string repo, DateTime now) { lock (gate) { DateTime t; return repo != null && D().at.TryGetValue(repo.ToLowerInvariant(), out t) && (now - t).TotalHours < TtlHours; } }
    public static bool Blocked(DateTime now) { lock (gate) return D().blockedUntil > now; }
    public static void Put(string repo, int stars, DateTime now) { lock (gate) { var d = D(); d.stars[repo.ToLowerInvariant()] = stars; d.at[repo.ToLowerInvariant()] = now; } }
    // GitHub says the hourly limit is used up: wait until its reset time (or an hour)
    public static bool RateLimited(int status, string remaining, string reset, DateTime nowUtc, out DateTime until)
    {
        until = DateTime.MinValue;
        if (status != 403 && status != 429) return false;
        if (status == 403 && remaining != "0") return false;
        long r; until = long.TryParse(reset, out r) ? new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(r) : nowUtc.AddHours(1);
        if (until <= nowUtc) until = nowUtc.AddMinutes(5);
        return true;
    }
    public static List<string> Stale(IEnumerable<string> repos, DateTime now) { return repos.Where(RepoOk).Select(x => x.ToLowerInvariant()).Distinct().Where(x => !Fresh(x, now)).Take(30).ToList(); }
    // pool thread; returns true when some count changed
    public static bool Refresh(IEnumerable<string> repos)
    {
        var now = DateTime.UtcNow; bool changed = false;
        foreach (var repo in Stale(repos, now))
        {
            if (Blocked(now)) break;
            try
            {
                ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;
                var req = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/" + repo);
                req.UserAgent = "DeskPods-Store/1"; req.Accept = "application/vnd.github+json"; req.Timeout = 10000; req.ReadWriteTimeout = 10000; req.AllowAutoRedirect = true; req.MaximumAutomaticRedirections = 2;
                HttpWebResponse resp; try { resp = (HttpWebResponse)req.GetResponse(); } catch (WebException we) { resp = we.Response as HttpWebResponse; if (resp == null) throw; }
                using (resp)
                {
                    int code = (int)resp.StatusCode; DateTime until;
                    if (RateLimited(code, resp.Headers["X-RateLimit-Remaining"], resp.Headers["X-RateLimit-Reset"], now, out until)) { lock (gate) D().blockedUntil = until; break; }
                    if (code == 404) { int old = Get(repo); Put(repo, 0, now); changed |= old != 0; continue; }
                    if (code != 200) continue;
                    string body; using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) { var buf = new char[65536]; int n = sr.ReadBlock(buf, 0, buf.Length); body = new string(buf, 0, n); }
                    var m = Regex.Match(body, "\"stargazers_count\"\\s*:\\s*(\\d+)");
                    if (m.Success) { int s = int.Parse(m.Groups[1].Value); int old = Get(repo); Put(repo, s, now); changed |= old != s; }
                }
            }
            catch { }
        }
        lock (gate) Save();
        return changed;
    }
}
