using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// v0.13 community widgets. SAFE BY DESIGN: a community widget is a small JSON "widget.json" that only DESCRIBES what to show
// (titles, texts, bars, lists, clocks, countdowns, images) and which public JSON addresses to read. It never contains code:
// nothing is executed, there are no host objects, no file or system access, no navigation, and the only network access is
// HTTPS GET to the hosts the package declares (public addresses only, no redirects, size + time + rate limits).
// The same rules are checked by the community repo's GitHub Action (community-repo/tools/validate.mjs).
class CwEl
{
    public string Type = "", Text = "", Sub = "", Label = "", Items = "", Value = "", Max = "", Url = "", Format = "", Tz = "", To = "";
    public int Limit = 5, Height = 0;
    // v0.13.4 translations of text / sub / label: "text_i18n": { "he": "...", "es": "..." } (or "text" itself as such a map); English / the plain text is the fallback
    public Dictionary<string, Dictionary<string, string>> Tr = new Dictionary<string, Dictionary<string, string>>();
    public string Here(string field, string plain) { Dictionary<string, string> m; return Tr.TryGetValue(field, out m) ? CwI18n.Pick(m, plain) : plain; }
}
static class CwI18n
{
    static readonly Regex PhRx = new Regex(@"\{[^{}]*\}");
    public static string Pick(Dictionary<string, string> m, string plain)
    {
        string v, lc = "en"; try { lc = L.Code; } catch { }
        if (m != null && lc != null && m.TryGetValue(lc, out v) && v.Trim() != "") return v;
        if (!string.IsNullOrEmpty(plain)) return plain;
        if (m != null && m.TryGetValue("en", out v)) return v;
        return m == null ? "" : (m.Values.FirstOrDefault() ?? "");
    }
    // a language map: only the 9 app languages, short texts, and the same {placeholders} as the English text
    public static Dictionary<string, string> Map(object v, string plain, int max, string what, List<string> err)
    {
        var r = new Dictionary<string, string>(); var d = v as Dictionary<string, object>;
        if (d == null) { err.Add(what + " translations must be an object of language: text"); return r; }
        var ph = new HashSet<string>(PhRx.Matches(plain ?? "").Cast<Match>().Select(x => x.Value));
        foreach (var kv in d)
        {
            if (Array.IndexOf(L.Codes, kv.Key) < 0) { err.Add(what + ": unknown language " + kv.Key); continue; }
            var s = kv.Value as string; if (s == null || s.Trim() == "" || s.Length > max) { err.Add(what + "." + kv.Key + " must be a short text"); continue; }
            if (!string.IsNullOrEmpty(plain) && !new HashSet<string>(PhRx.Matches(s).Cast<Match>().Select(x => x.Value)).SetEquals(ph)) { err.Add(what + "." + kv.Key + " must use the same {placeholders} as the English text"); continue; }
            r[kv.Key] = s;
        }
        return r;
    }
}
class CwSource { public string Name = "", Url = ""; public int Refresh = 900; }
class CwPackage
{
    public const int MaxBytes = 65536, MaxElements = 40, MaxSources = 3, MaxHosts = 5, MinRefresh = 300, MaxText = 300;
    public static readonly string[] Types = { "title", "text", "caption", "big", "divider", "spacer", "bar", "list", "image", "clock", "countdown" };
    public string Id = "", Author = "", Version = "", Json = ""; public int Width = 240;
    public Dictionary<string, string> Names = new Dictionary<string, string>(), Descs = new Dictionary<string, string>();
    public List<string> Network = new List<string>(); public List<CwSource> Sources = new List<CwSource>(); public List<CwEl> Layout = new List<CwEl>();
    public Dictionary<string, object> Sample = new Dictionary<string, object>();
    public string Repo = "";   // v0.13.1 optional "owner/name" GitHub repo of the widget (store sorting by stars)
    public string AuthorGithub = "", Logo = ""; public DateTime Published = DateTime.MinValue, Updated = DateTime.MinValue; public List<CwMedia> Media = new List<CwMedia>();
    public string Name { get { return Pick(Names); } }
    public string Desc { get { return Pick(Descs); } }
    static string Pick(Dictionary<string, string> d)
    {
        string v; string lc = ""; try { lc = L.Code; } catch { }
        if (lc != null && d.TryGetValue(lc, out v)) return v;
        if (d.TryGetValue("en", out v)) return v;
        return d.Values.FirstOrDefault() ?? "";
    }
    public static readonly Regex IdRx = new Regex(@"^[a-z0-9][a-z0-9-]{1,40}(\.[a-z0-9][a-z0-9-]{0,40}){0,4}$");
    public static readonly Regex HostRx = new Regex(@"^(?=.{4,253}$)([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,24}$");
    static readonly Regex VerRx = new Regex(@"^\d{1,4}\.\d{1,4}\.\d{1,4}$"), SrcRx = new Regex(@"^[a-z][a-z0-9_]{0,19}$"), FmtRx = new Regex(@"^[Hhmsdyt:./ \-]{1,20}$");
    static JavaScriptSerializer Js(int max) { return new JavaScriptSerializer { MaxJsonLength = max, RecursionLimit = 20 }; }

    static string Str(Dictionary<string, object> o, string k) { object v; return o.TryGetValue(k, out v) && v is string ? (string)v : null; }
    static Dictionary<string, string> Texts(object v, int max, string what, List<string> err)
    {
        var r = new Dictionary<string, string>();
        if (v is string) r["en"] = (string)v;
        else if (v is Dictionary<string, object>) foreach (var kv in (Dictionary<string, object>)v) { if (kv.Value is string && kv.Key.Length <= 5) r[kv.Key] = (string)kv.Value; }
        if (r.Count == 0 || r.Values.Any(s => s.Trim() == "")) err.Add(what + " is missing");
        if (r.Values.Any(s => s.Length > max)) err.Add(what + " is longer than " + max);
        return r;
    }
    public static bool HostOk(string h) { return h != null && HostRx.IsMatch(h) && h != "localhost" && !h.EndsWith(".local") && !h.EndsWith(".localhost") && !h.EndsWith(".internal") && !h.EndsWith(".lan"); }

    public static CwPackage Parse(string json, out List<string> err)
    {
        err = new List<string>(); var p = new CwPackage { Json = json ?? "" };
        if (json == null || Encoding.UTF8.GetByteCount(json) > MaxBytes) { err.Add("the package is bigger than 64 KB"); return null; }
        Dictionary<string, object> o;
        try { o = Js(MaxBytes).DeserializeObject(json) as Dictionary<string, object>; } catch (Exception ex) { err.Add("not valid JSON: " + ex.Message); return null; }
        if (o == null) { err.Add("not a JSON object"); return null; }
        object fv; if (!o.TryGetValue("format", out fv) || !(fv is int) || (int)fv != 1) err.Add("format must be 1");
        string type = Str(o, "type") ?? "";
        if (type != "declarative") err.Add(type == "web" ? "HTML/JS widgets are not supported by this DeskPods version" : "type must be \"declarative\"");
        p.Id = Str(o, "id") ?? ""; if (p.Id.Length > 64 || !IdRx.IsMatch(p.Id)) err.Add("id must look like author.widget-name (a-z, 0-9, -, .)");
        object nv; o.TryGetValue("name", out nv); p.Names = Texts(nv, 40, "name", err);
        object dv; o.TryGetValue("description", out dv); p.Descs = Texts(dv, MaxText, "description", err);
        p.Author = Str(o, "author") ?? ""; if (p.Author.Trim() == "" || p.Author.Length > 40) err.Add("author is missing or longer than 40");
        p.Version = Str(o, "version") ?? ""; if (!VerRx.IsMatch(p.Version)) err.Add("version must be like 1.0.0");
        object wv; if (o.TryGetValue("width", out wv)) { if (wv is int && (int)wv >= 140 && (int)wv <= 480) p.Width = (int)wv; else err.Add("width must be 140-480"); }
        object netv; if (o.TryGetValue("network", out netv))
        {
            var arr = netv as object[]; if (arr == null) err.Add("network must be a list of host names");
            else foreach (var h in arr) { var hs = h as string; if (!HostOk(hs)) err.Add("network host not allowed: " + hs); else if (!p.Network.Contains(hs)) p.Network.Add(hs); }
            if (p.Network.Count > MaxHosts) err.Add("at most " + MaxHosts + " network hosts");
        }
        object datv; if (o.TryGetValue("data", out datv))
        {
            var d = datv as Dictionary<string, object>; if (d == null) err.Add("data must be an object");
            else
            {
                if (d.Count > MaxSources) err.Add("at most " + MaxSources + " data sources");
                foreach (var kv in d)
                {
                    var so = kv.Value as Dictionary<string, object>; if (!SrcRx.IsMatch(kv.Key) || so == null) { err.Add("bad data source " + kv.Key); continue; }
                    var s = new CwSource { Name = kv.Key, Url = Str(so, "url") ?? "" }; object rv;
                    if (so.TryGetValue("refresh", out rv) && rv is int) s.Refresh = Math.Max(MinRefresh, Math.Min(86400, (int)rv));
                    Uri u; string why; if (!CwNet.Allowed(s.Url, p.Network, out u, out why)) err.Add("data " + kv.Key + ": " + why);
                    p.Sources.Add(s);
                }
            }
        }
        // store details (optional): creator's GitHub user, dates, logo, screenshots / videos
        p.Repo = Str(o, "repo") ?? ""; if (p.Repo != "" && !StarCache.RepoOk(p.Repo)) err.Add("repo must be a GitHub repository: owner/name");
        p.AuthorGithub = Str(o, "author_github") ?? ""; if (p.AuthorGithub != "" && !StoreMedia.UserOk(p.AuthorGithub)) err.Add("author_github must be a GitHub user name");
        foreach (var dk in new[] { "published", "updated" })
        {
            string ds = Str(o, dk); if (ds == null) continue; DateTime dd;
            if (!DateTime.TryParseExact(ds, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dd)) err.Add(dk + " must be a date like 2026-12-15");
            else if (dk == "published") p.Published = dd; else p.Updated = dd;
        }
        if (p.Published != DateTime.MinValue && p.Updated != DateTime.MinValue && p.Updated < p.Published) err.Add("updated is before published");
        p.Logo = Str(o, "logo") ?? ""; if (p.Logo != "" && !StoreMedia.RefOk(p.Logo, false)) err.Add("logo must be an image file next to widget.json or an https address on GitHub");
        object mdv; if (o.TryGetValue("media", out mdv))
        {
            var ma = mdv as object[]; if (ma == null) err.Add("media must be a list");
            else
            {
                if (ma.Length > StoreMedia.MaxMedia) err.Add("at most " + StoreMedia.MaxMedia + " screenshots / videos");
                foreach (var mx in ma.Take(StoreMedia.MaxMedia))
                {
                    var mo = mx as Dictionary<string, object>; if (mo == null) { err.Add("media item is not an object"); continue; }
                    var m = new CwMedia { Type = Str(mo, "type") ?? "", Url = Str(mo, "url") ?? "", Poster = Str(mo, "poster") ?? "", Caption = Str(mo, "caption") ?? "" };
                    object cm; if (mo.TryGetValue("caption", out cm) && cm is Dictionary<string, object>) { m.Captions = CwI18n.Map(cm, null, 120, "media caption", err); m.Caption = CwI18n.Pick(new Dictionary<string, string>(), m.Captions.ContainsKey("en") ? m.Captions["en"] : m.Captions.Values.FirstOrDefault() ?? ""); }
                    if (mo.TryGetValue("caption_i18n", out cm)) foreach (var kv in CwI18n.Map(cm, m.Caption, 120, "media caption_i18n", err)) m.Captions[kv.Key] = kv.Value;
                    if (m.Type != "image" && m.Type != "video") err.Add("media type must be image or video");
                    else if (!StoreMedia.RefOk(m.Url, m.Type == "video")) err.Add("media url must be a " + (m.Type == "video" ? ".mp4 / .webm" : "png / jpg / gif / webp") + " file next to widget.json or an https address on GitHub");
                    if (m.Poster != "" && !StoreMedia.RefOk(m.Poster, false)) err.Add("media poster must be an image");
                    if (m.Caption.Length > 120 || m.Captions.Values.Any(x => x.Length > 120)) err.Add("media caption is longer than 120");
                    p.Media.Add(m);
                }
            }
        }
        object smv; if (o.TryGetValue("sample", out smv)) { var sm = smv as Dictionary<string, object>; if (sm == null) err.Add("sample must be an object"); else p.Sample = sm; }
        object lv; o.TryGetValue("layout", out lv); var la = lv as object[];
        if (la == null || la.Length == 0) err.Add("layout is missing");
        else
        {
            if (la.Length > MaxElements) err.Add("at most " + MaxElements + " layout elements");
            foreach (var x in la.Take(MaxElements))
            {
                var e = x as Dictionary<string, object>; if (e == null) { err.Add("layout element is not an object"); continue; }
                var el = new CwEl { Type = Str(e, "type") ?? "" };
                if (!Types.Contains(el.Type)) { err.Add("unknown layout type: " + el.Type); continue; }
                foreach (var k in new[] { "text", "sub", "label", "items", "value", "max", "url", "format", "tz", "to" })
                {
                    object v; if (!e.TryGetValue(k, out v)) continue;
                    if ((k == "text" || k == "sub" || k == "label") && v is Dictionary<string, object>)
                    {   // the text itself given as a language map: English (or the first language) is the plain text
                        var dm = (Dictionary<string, object>)v; object ev; v = dm.TryGetValue("en", out ev) ? ev : dm.Values.FirstOrDefault();
                        el.Tr[k] = CwI18n.Map(dm, null, MaxText, el.Type + "." + k, err);
                    }
                    string sv = v is string ? (string)v : v is int || v is decimal || v is double || v is long ? Convert.ToString(v, CultureInfo.InvariantCulture) : null;
                    if (sv == null || sv.Length > MaxText) { err.Add(el.Type + "." + k + " must be a short text"); continue; }
                    switch (k) { case "text": el.Text = sv; break; case "sub": el.Sub = sv; break; case "label": el.Label = sv; break; case "items": el.Items = sv; break; case "value": el.Value = sv; break; case "max": el.Max = sv; break; case "url": el.Url = sv; break; case "format": el.Format = sv; break; case "tz": el.Tz = sv; break; case "to": el.To = sv; break; }
                }
                foreach (var k in new[] { "text", "sub", "label" })
                {
                    object tv; if (!e.TryGetValue(k + "_i18n", out tv)) continue;
                    string plain = k == "text" ? el.Text : k == "sub" ? el.Sub : el.Label;
                    var mm = CwI18n.Map(tv, plain, MaxText, el.Type + "." + k + "_i18n", err); Dictionary<string, string> old;
                    if (el.Tr.TryGetValue(k, out old)) foreach (var kv in old) if (!mm.ContainsKey(kv.Key)) mm[kv.Key] = kv.Value;
                    el.Tr[k] = mm;
                }
                object lim; if (e.TryGetValue("limit", out lim) && lim is int) el.Limit = Math.Max(1, Math.Min(10, (int)lim));
                object hv; if (e.TryGetValue("height", out hv) && hv is int) el.Height = Math.Max(0, Math.Min(el.Type == "image" ? 200 : 40, (int)hv));
                if (el.Type == "image") { Uri u; string why; if (el.Url.Contains("{") || !CwNet.Allowed(el.Url, p.Network, out u, out why)) err.Add("image url must be a fixed https address on a declared host"); }
                if (el.Type == "clock" && el.Format != "" && !FmtRx.IsMatch(el.Format)) err.Add("clock format may use only H h m s d y t : . / - and spaces");
                if (el.Type == "countdown") { DateTime dt; if (!DateTime.TryParse(el.To, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dt)) err.Add("countdown.to must be a date like 2027-01-01T00:00:00"); }
                if (el.Type == "list" && el.Items == "") err.Add("list.items is missing");
                p.Layout.Add(el);
            }
        }
        return err.Count == 0 ? p : null;
    }
}

// "{source.path[0].field|n2}" placeholders. Values are shown as plain text only (never as markup or code).
static class CwTemplate
{
    static readonly Regex Ph = new Regex(@"\{([a-zA-Z0-9_.\[\]\-]{1,80})(\|(n[0-4]|int|upper|lower|pct))?\}");
    public static object Get(object scope, string path)
    {
        object cur = scope;
        foreach (Match m in Regex.Matches(path, @"([^.\[\]]+)|\[(\d{1,4})\]"))
        {
            if (cur == null) return null;
            if (m.Groups[2].Success) { var a = cur as object[]; int i = int.Parse(m.Groups[2].Value); var al = cur as ArrayList; if (a != null) cur = i < a.Length ? a[i] : null; else if (al != null) cur = i < al.Count ? al[i] : null; else return null; }
            else
            {
                var d = cur as Dictionary<string, object>; if (d == null) return null; object v; cur = d.TryGetValue(m.Groups[1].Value, out v) ? v : null;
            }
        }
        return cur;
    }
    public static double Num(object v)
    {
        if (v == null) return double.NaN; double r;
        if (v is string) return double.TryParse((string)v, NumberStyles.Float, CultureInfo.InvariantCulture, out r) ? r : double.NaN;
        try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return double.NaN; }
    }
    public static string Show(object v, string fmt)
    {
        if (v == null || v is Dictionary<string, object> || v is object[]) return "\u2014";
        if (v is bool) return (bool)v ? "\u2713" : "\u2715";
        if (v is string && (fmt == null || fmt == "upper" || fmt == "lower")) { var s = (string)v; return fmt == "upper" ? s.ToUpperInvariant() : fmt == "lower" ? s.ToLowerInvariant() : s; }
        double d = Num(v); if (double.IsNaN(d)) return Convert.ToString(v, CultureInfo.InvariantCulture);
        if (fmt == "int") return Math.Round(d, MidpointRounding.AwayFromZero).ToString("#,0", WCulture.Get());
        if (fmt == "pct") return d.ToString("0.##", WCulture.Get()) + "%";
        if (fmt != null && fmt.StartsWith("n")) return d.ToString("N" + fmt.Substring(1), WCulture.Get());
        return d.ToString("#,0.##", WCulture.Get());
    }
    public static string Fill(string t, object scope, object root)
    {
        if (string.IsNullOrEmpty(t)) return "";
        var r = Ph.Replace(t, m => { var v = Get(scope, m.Groups[1].Value); if (v == null && root != scope) v = Get(root, m.Groups[1].Value); return Show(v, m.Groups[3].Success ? m.Groups[3].Value : null); });
        return r.Length > 500 ? r.Substring(0, 500) : r;
    }
    public static object Value(string t, object scope, object root)
    {
        var m = Ph.Match(t ?? ""); if (!m.Success || m.Value != t) return t;
        var v = Get(scope, m.Groups[1].Value); if (v == null && root != scope) v = Get(root, m.Groups[1].Value); return v;
    }
}

// the only door to the network a community widget has
static class CwNet
{
    public static bool Allowed(string url, IList<string> hosts, out Uri u, out string why)
    {
        u = null; why = "";
        if (string.IsNullOrEmpty(url) || url.Length > 400 || !Uri.TryCreate(url, UriKind.Absolute, out u)) { why = "not a valid address"; return false; }
        if (u.Scheme != "https") { why = "only https addresses are allowed"; return false; }
        if (!u.IsDefaultPort || u.UserInfo != "") { why = "no custom ports or user names"; return false; }
        string h = u.Host.ToLowerInvariant();
        if (hosts == null || !hosts.Contains(h)) { why = "host " + h + " is not declared in network"; return false; }
        return true;
    }
    public static bool IsPublic(IPAddress a)
    {
        if (IPAddress.IsLoopback(a)) return false;
        if (a.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (a.IsIPv6LinkLocal || a.IsIPv6SiteLocal || a.IsIPv6Multicast) return false;
            var b6 = a.GetAddressBytes(); if ((b6[0] & 0xFE) == 0xFC) return false;   // fc00::/7
            if (a.IsIPv4MappedToIPv6) return IsPublic(a.MapToIPv4());
            return !a.Equals(IPAddress.IPv6Any);
        }
        var b = a.GetAddressBytes();
        if (b[0] == 0 || b[0] == 10 || b[0] == 127 || b[0] >= 224) return false;
        if (b[0] == 169 && b[1] == 254) return false;
        if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return false;
        if (b[0] == 192 && b[1] == 168) return false;
        if (b[0] == 100 && b[1] >= 64 && b[1] <= 127) return false;
        return true;
    }
    public static byte[] Https(Uri u, int max, bool checkPublic)
    {
        ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;
        if (checkPublic) { var ips = Dns.GetHostAddresses(u.Host); if (ips.Length == 0 || ips.Any(a => !IsPublic(a))) throw new InvalidOperationException("the host points to a private address"); }
        var req = (HttpWebRequest)WebRequest.Create(u);
        req.Method = "GET"; req.AllowAutoRedirect = false; req.Timeout = 10000; req.ReadWriteTimeout = 10000; req.UseDefaultCredentials = false; req.Credentials = null;
        req.UserAgent = "DeskPods-CommunityWidget/1"; req.Accept = "application/json, image/*"; req.AutomaticDecompression = DecompressionMethods.GZip;
        try { return HttpsBody(req, max); }
        catch (WebException ex) { WNet.Release(ex); throw; }
    }
    static byte[] HttpsBody(HttpWebRequest req, int max)
    {
        using (var resp = (HttpWebResponse)req.GetResponse())
        {
            if ((int)resp.StatusCode != 200) throw new InvalidOperationException("HTTP " + (int)resp.StatusCode);
            using (var s = resp.GetResponseStream()) using (var ms = new MemoryStream())
            {
                var buf = new byte[16384]; int n;
                while ((n = s.Read(buf, 0, buf.Length)) > 0) { ms.Write(buf, 0, n); if (ms.Length > max) throw new InvalidOperationException("the answer is too big"); }
                return ms.ToArray();
            }
        }
    }
    public static object GetJson(string url, IList<string> hosts)
    {
        Uri u; string why; if (!Allowed(url, hosts, out u, out why)) throw new InvalidOperationException(why);
        var b = Https(u, 262144, true);
        return new JavaScriptSerializer { MaxJsonLength = 262144, RecursionLimit = 20 }.DeserializeObject(Encoding.UTF8.GetString(b));
    }
    public static byte[] GetImage(string url, IList<string> hosts)
    {
        Uri u; string why; if (!Allowed(url, hosts, out u, out why)) throw new InvalidOperationException(why);
        return Https(u, 1048576, true);
    }
}

class CwEntry
{
    public string Id = "", Name = "", Desc = "", Author = "", Version = "", Package = "", Sha = ""; public List<string> Network = new List<string>();
    public CwPackage Pkg; public byte[] Bytes; public string Problem = "", Loc = "", Catalog = "";
    public Dictionary<string, string> Names = new Dictionary<string, string>(), Descs = new Dictionary<string, string>();   // v0.13.4 translations from the catalog
    public string NameHere() { return CwI18n.Pick(Names, Name); }
    public string DescHere() { return CwI18n.Pick(Descs, Desc); }
    public string Repo = ""; public bool Recommended, ByDeveloper, Verified;   // v0.13.1 GitHub repo (for stars) + curation badges (trusted only from the official catalog)
}
// the community catalog: index.json at a configurable address (https, or a local file / folder for testing)
static class CwCatalog
{
    public const string DefaultUrl = "https://raw.githubusercontent.com/MatanBoo/DeskPods-Widgets/main/index.json";
    static readonly Regex RelRx = new Regex(@"^[A-Za-z0-9_\-]+(/[A-Za-z0-9_.\-]+){0,4}\.json$");
    public static bool IsLocal(string url) { return !string.IsNullOrEmpty(url) && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase); }
    static string LocalPath(string url) { Uri u; if (url.StartsWith("file:", StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(url, UriKind.Absolute, out u)) return u.LocalPath; return url; }
    public static byte[] Read(string loc, int max)
    {
        if (IsLocal(loc)) { var p = LocalPath(loc); var fi = new FileInfo(p); if (fi.Length > max) throw new InvalidOperationException("too big"); return File.ReadAllBytes(p); }
        Uri u; if (!Uri.TryCreate(loc, UriKind.Absolute, out u) || u.Scheme != "https") throw new InvalidOperationException("the catalog address must be https");
        return CwNet.Https(u, max, false);
    }
    // a package path inside the catalog: relative, no "..", same place as the catalog
    public static string Resolve(string catalog, string rel)
    {
        if (rel == null || !RelRx.IsMatch(rel) || rel.Contains("..")) return null;
        if (IsLocal(catalog)) { var dir = Path.GetDirectoryName(Path.GetFullPath(LocalPath(catalog))); var full = Path.GetFullPath(Path.Combine(dir, rel.Replace('/', '\\'))); return full.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase) ? full : null; }
        var b = new Uri(catalog); var r = new Uri(b, rel); return r.Host == b.Host && r.Scheme == "https" ? r.ToString() : null;
    }
    public static string Sha(byte[] b) { using (var h = SHA256.Create()) return string.Concat(h.ComputeHash(b).Select(x => x.ToString("x2"))); }
    public static List<CwEntry> Parse(string json, out string err)
    {
        err = ""; var r = new List<CwEntry>();
        try
        {
            var o = new JavaScriptSerializer { MaxJsonLength = 524288, RecursionLimit = 20 }.DeserializeObject(json) as Dictionary<string, object>;
            object fv, wv; if (o == null || !o.TryGetValue("format", out fv) || !(fv is int) || (int)fv != 1 || !o.TryGetValue("widgets", out wv) || !(wv is object[])) { err = "not a DeskPods widget catalog"; return r; }
            foreach (var x in ((object[])wv).Take(200))
            {
                var e = x as Dictionary<string, object>; if (e == null) continue;
                Func<string, string> s = k => { object v; return e.TryGetValue(k, out v) && v is string ? (string)v : ""; };
                var en = new CwEntry { Id = s("id"), Name = s("name"), Desc = s("description"), Author = s("author"), Version = s("version"), Package = s("package"), Sha = s("sha256").ToLowerInvariant() };
                object nv; if (e.TryGetValue("network", out nv) && nv is object[]) en.Network = ((object[])nv).OfType<string>().ToList();
                en.Repo = StarCache.RepoOk(s("repo")) ? s("repo") : "";
                // v0.13.4 translated store name / description: "name_i18n" / "description_i18n" (older apps read only the English "name" / "description")
                var ie = new List<string>(); object iv;
                if (e.TryGetValue("name_i18n", out iv)) en.Names = CwI18n.Map(iv, en.Name, 40, "name_i18n", ie);
                if (e.TryGetValue("description_i18n", out iv)) en.Descs = CwI18n.Map(iv, en.Desc, 300, "description_i18n", ie);
                Func<string, bool> bo = k => { object v; return e.TryGetValue(k, out v) && v is bool && (bool)v; };
                en.Recommended = bo("recommended"); en.ByDeveloper = bo("by_developer"); en.Verified = bo("verified");
                if (!CwPackage.IdRx.IsMatch(en.Id) || r.Any(y => y.Id == en.Id)) continue;
                r.Add(en);
            }
        }
        catch (Exception ex) { err = ex.Message; }
        return r;
    }
    // reads the catalog and every package (each must match its sha256 and pass the same checks as an install)
    public static List<CwEntry> Load(string url, out string err)
    {
        var r = Parse(Encoding.UTF8.GetString(Read(url, 524288)), out err);
        foreach (var e in r.Take(60))
        {
            try
            {
                var loc = Resolve(url, e.Package); if (loc == null) { e.Problem = "bad package path"; continue; }
                var b = Read(loc, CwPackage.MaxBytes + 1); if (Sha(b) != e.Sha) { e.Problem = "the package does not match its checksum"; continue; }
                List<string> pe; var p = CwPackage.Parse(Encoding.UTF8.GetString(b), out pe);
                if (p == null) { e.Problem = string.Join("; ", pe.Take(3)); continue; }
                if (p.Id != e.Id) { e.Problem = "the package id does not match the catalog"; continue; }
                e.Pkg = p; e.Bytes = b; e.Loc = loc; e.Catalog = url;
            }
            catch (Exception ex) { e.Problem = ex.Message; }
        }
        return r;
    }
}

// installed community widgets: %LOCALAPPDATA%\DeskPods\community\<id>.json (checked again every time they are loaded)
static class CommunityStore
{
    public static string DirOverride;
    public static string Dir { get { return DirOverride ?? Path.Combine(Store.Dir, "community"); } }
    static readonly Dictionary<string, Tuple<DateTime, CwPackage>> cache = new Dictionary<string, Tuple<DateTime, CwPackage>>();
    static string FileOf(string id) { return CwPackage.IdRx.IsMatch(id ?? "") ? Path.Combine(Dir, id + ".json") : null; }
    public static bool Installed(string id) { var f = FileOf(id); return f != null && File.Exists(f); }
    public static CwPackage Load(string id)
    {
        var f = FileOf(id); if (f == null || !File.Exists(f)) return null;
        lock (cache)
        {
            try
            {
                var t = File.GetLastWriteTimeUtc(f); Tuple<DateTime, CwPackage> c;
                if (cache.TryGetValue(f, out c) && c.Item1 == t) return c.Item2;
                List<string> err; var p = CwPackage.Parse(File.ReadAllText(f, Encoding.UTF8), out err);
                if (p != null && p.Id != id) p = null;
                cache[f] = Tuple.Create(t, p); return p;
            }
            catch { return null; }
        }
    }
    public static bool Install(CwEntry e, out string err)
    {
        err = "";
        if (e == null || e.Pkg == null || e.Bytes == null) { err = e == null ? "" : e.Problem; return false; }
        List<string> pe; var p = CwPackage.Parse(Encoding.UTF8.GetString(e.Bytes), out pe);
        if (p == null || p.Id != e.Id) { err = "invalid package"; return false; }
        Directory.CreateDirectory(Dir); WriteFile(FileOf(p.Id), e.Bytes);   /* v0.13.6 one-step write */
        try { File.WriteAllLines(System.IO.Path.Combine(Dir, p.Id + ".src"), new[] { e.Loc ?? "", e.Catalog ?? "" }); } catch { }   // where its logo / screenshots live
        RememberSha(p.Id, string.IsNullOrEmpty(e.Sha) ? CwCatalog.Sha(e.Bytes) : e.Sha);
        string id = p.Id;
        WidgetStore.Update(c => { var w = c.community.FirstOrDefault(x => x.id == id); if (w == null) { w = new WCfg { id = id, anchor = "tr" }; c.community.Add(w); } w.on = true; });
        return true;
    }
    // v0.13.5 installed community widgets follow the catalog: a newer version whose checksum matched replaces the old one (settings and position stay)
    public static bool IsNewer(CwEntry e, CwPackage installed)
    {
        return e != null && e.Pkg != null && e.Bytes != null && installed != null && e.Pkg.Id == installed.Id && e.Pkg.Version == e.Version && Updater.CompareVersions(e.Version, installed.Version) > 0;
    }
    public static List<string> UpdateFrom(IEnumerable<CwEntry> catalog)
    {
        var done = new List<string>(); if (catalog == null) return done;
        foreach (var e in catalog)
        {
            try
            {
                if (e == null || !Installed(e.Id)) continue;
                var cur = Load(e.Id); if (!IsNewer(e, cur)) continue;
                List<string> pe; var p = CwPackage.Parse(Encoding.UTF8.GetString(e.Bytes), out pe); if (p == null || p.Id != e.Id) continue;
                WriteFile(FileOf(e.Id), e.Bytes);
                try { File.WriteAllLines(System.IO.Path.Combine(Dir, e.Id + ".src"), new[] { e.Loc ?? "", e.Catalog ?? "" }); } catch { }
                RememberSha(e.Id, string.IsNullOrEmpty(e.Sha) ? CwCatalog.Sha(e.Bytes) : e.Sha);
                done.Add(e.Id);
            }
            catch (Exception ex) { Crash.Log("community update " + (e == null ? "" : e.Id), ex); }
        }
        return done;
    }
    // v0.13.6 a widget package is written to a temp file first and then swapped in, so a crash mid-install can't leave a broken package
    public static void WriteFile(string f, byte[] b)
    {
        string tmp = f + ".tmp";
        File.WriteAllBytes(tmp, b); if (File.Exists(f)) File.Replace(tmp, f, null); else File.Move(tmp, f);
    }
    public static DateTime Stamp(string id) { try { var f = FileOf(id); return f != null && File.Exists(f) ? File.GetLastWriteTimeUtc(f) : DateTime.MinValue; } catch { return DateTime.MinValue; } }
    public static string[] Source(string id) { try { var f = FileOf(id); var s = f == null ? null : System.IO.Path.ChangeExtension(f, ".src"); return s != null && File.Exists(s) ? File.ReadAllLines(s) : new[] { "", "" }; } catch { return new[] { "", "" }; } }
    public static void RememberSha(string id, string sha)
    {
        try
        {
            var f = FileOf(id); if (f == null || string.IsNullOrEmpty(sha)) return;
            File.WriteAllText(Path.ChangeExtension(f, ".sha"), sha.Trim().ToLowerInvariant(), new UTF8Encoding(false));
        }
        catch { }
    }
    public static void BaselineHashes()
    {
        try
        {
            if (!Directory.Exists(Dir)) return;
            foreach (var f in Directory.GetFiles(Dir, "*.json"))
            {
                string id = Path.GetFileNameWithoutExtension(f);
                if (string.IsNullOrEmpty(RecordedSha(id))) RememberSha(id, CwCatalog.Sha(File.ReadAllBytes(f)));
            }
        }
        catch { }
    }
    public static string RecordedSha(string id)
    {
        try
        {
            var f = FileOf(id); if (f == null) return "";
            string s = Path.ChangeExtension(f, ".sha");
            return File.Exists(s) ? (File.ReadAllText(s, Encoding.UTF8) ?? "").Trim().ToLowerInvariant() : "";
        }
        catch { return ""; }
    }
    public static void Remove(string id)
    {
        try { var p = Load(id); var src = Source(id); if (p != null) StoreMedia.ForgetPackage(src.Length > 0 ? src[0] : "", p); } catch { }   // cached logo / screenshots of this widget
        WidgetStore.Update(c => c.community.RemoveAll(x => x.id == id));
        var f = FileOf(id); try { if (f != null && File.Exists(f)) File.Delete(f); if (f != null && File.Exists(System.IO.Path.ChangeExtension(f, ".src"))) File.Delete(System.IO.Path.ChangeExtension(f, ".src")); if (f != null && File.Exists(System.IO.Path.ChangeExtension(f, ".sha"))) File.Delete(System.IO.Path.ChangeExtension(f, ".sha")); } catch { }
    }
}

// draws a package (used by the desktop widget and by the store preview). Text only: nothing in a package is ever executed.
static class CwRender
{
    public static FrameworkElement Build(CwPackage p, Dictionary<string, object> data, Func<string, double, bool, double, TextBlock> T, Func<double, Brush> Fg, Color accent, Dictionary<string, BitmapSource> images, List<Action> tickers)
    {
        var root = new StackPanel { Width = p.Width, FlowDirection = FlowDirection.LeftToRight };   // package texts are laid out left to right in every language
        object rootScope = data;
        foreach (var el in p.Layout)
        {
            try
            {
                switch (el.Type)
                {
                    case "title": root.Children.Add(Wrap(T(CwTemplate.Fill(el.Here("text", el.Text), rootScope, rootScope), 15, true, 1), 2)); break;
                    case "text": root.Children.Add(Wrap(T(CwTemplate.Fill(el.Here("text", el.Text), rootScope, rootScope), 13, false, 0.9), 2)); break;
                    case "caption": root.Children.Add(Wrap(T(CwTemplate.Fill(el.Here("text", el.Text), rootScope, rootScope), 11.5, false, 0.6), 2)); break;
                    case "big": root.Children.Add(Wrap(T(CwTemplate.Fill(el.Here("text", el.Text), rootScope, rootScope), 28, true, 1), 0)); break;
                    case "divider": root.Children.Add(new Border { Height = 1, Background = Fg(0.15), Margin = new Thickness(0, 6, 0, 6) }); break;
                    case "spacer": root.Children.Add(new Border { Height = el.Height > 0 ? el.Height : 8 }); break;
                    case "bar":
                        {
                            double v = CwTemplate.Num(CwTemplate.Value(el.Value, rootScope, rootScope)), mx = el.Max == "" ? 100 : CwTemplate.Num(CwTemplate.Value(el.Max, rootScope, rootScope));
                            double f = double.IsNaN(v) || double.IsNaN(mx) || mx <= 0 ? 0 : Math.Max(0, Math.Min(1, v / mx));
                            var sp = new StackPanel { Margin = new Thickness(0, 4, 0, 6) };
                            var lbl = T(CwTemplate.Fill(el.Here("label", el.Label), rootScope, rootScope), 12.5, true, 0.85); sp.Children.Add(lbl);
                            var g = new Grid { Margin = new Thickness(0, 4, 0, 0) };
                            g.Children.Add(new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = Fg(0.15) });
                            g.Children.Add(new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(accent), HorizontalAlignment = HorizontalAlignment.Left, Width = p.Width * f });
                            sp.Children.Add(g); root.Children.Add(sp); break;
                        }
                    case "list":
                        {
                            var items = CwTemplate.Value(el.Items, rootScope, rootScope); IEnumerable<object> seq = items as object[] ?? (items is ArrayList ? ((ArrayList)items).Cast<object>() : null);
                            if (seq == null) { root.Children.Add(T("\u2014", 12, false, 0.5)); break; }
                            int i = 0;
                            foreach (var it in seq.Take(el.Limit))
                            {
                                var row = new StackPanel { Margin = new Thickness(0, 3, 0, 3) };
                                var a = T(CwTemplate.Fill(el.Here("text", el.Text), it, rootScope), 13, false, 1); a.TextTrimming = TextTrimming.CharacterEllipsis; row.Children.Add(a);
                                if (el.Sub != "") { var b = T(CwTemplate.Fill(el.Here("sub", el.Sub), it, rootScope), 11, false, 0.55); b.TextTrimming = TextTrimming.CharacterEllipsis; row.Children.Add(b); }
                                root.Children.Add(row); i++;
                            }
                            break;
                        }
                    case "image":
                        {
                            BitmapSource bmp; var img = new Image { Height = el.Height > 0 ? el.Height : 120, Stretch = Stretch.Uniform, Margin = new Thickness(0, 4, 0, 4) };
                            if (images != null && images.TryGetValue(el.Url, out bmp)) img.Source = bmp;
                            root.Children.Add(new Border { CornerRadius = new CornerRadius(10), ClipToBounds = true, Background = Fg(0.06), Child = img }); break;
                        }
                    case "clock":
                        {
                            var lbl = el.Label == "" ? null : T(CwTemplate.Fill(el.Here("label", el.Label), rootScope, rootScope), 11.5, false, 0.6);
                            var tb = T("", 22, true, 1); TimeZoneInfo tz = null; try { if (el.Tz != "") tz = TimeZoneInfo.FindSystemTimeZoneById(el.Tz); } catch { }
                            string fmt = el.Format == "" ? "HH:mm" : el.Format;
                            Action up = () => { var n = tz == null ? DateTime.Now : TimeZoneInfo.ConvertTime(DateTime.Now, tz); try { tb.Text = n.ToString(fmt, WCulture.Get()); } catch { tb.Text = n.ToString("HH:mm"); } };
                            up(); if (tickers != null) tickers.Add(up);
                            var sp = new StackPanel { Margin = new Thickness(0, 2, 0, 6) }; if (lbl != null) sp.Children.Add(lbl); sp.Children.Add(tb); root.Children.Add(sp); break;
                        }
                    case "countdown":
                        {
                            DateTime to; DateTime.TryParse(el.To, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out to); if (to.Kind == DateTimeKind.Utc) to = to.ToLocalTime();
                            var lbl = el.Label == "" ? null : T(CwTemplate.Fill(el.Here("label", el.Label), rootScope, rootScope), 11.5, false, 0.6);
                            var tb = T("", 22, true, 1);
                            Action up = () => { var d = to - DateTime.Now; if (d < TimeSpan.Zero) d = TimeSpan.Zero; tb.Text = string.Format(L.T("{0} ימים {1:00}:{2:00}:{3:00}"), (int)d.TotalDays, d.Hours, d.Minutes, d.Seconds); };
                            up(); if (tickers != null) tickers.Add(up);
                            var sp = new StackPanel { Margin = new Thickness(0, 2, 0, 6) }; if (lbl != null) sp.Children.Add(lbl); sp.Children.Add(tb); root.Children.Add(sp); break;
                        }
                }
            }
            catch { }
        }
        return root;
    }
    static TextBlock Wrap(TextBlock t, double bottom) { t.TextWrapping = TextWrapping.Wrap; t.Margin = new Thickness(0, 0, 0, bottom + 2); return t; }
}

class CommunityWidget : DeskCard
{
    readonly CwPackage pkg; readonly Dictionary<string, object> data = new Dictionary<string, object>(); readonly Dictionary<string, BitmapSource> images = new Dictionary<string, BitmapSource>();
    readonly List<DispatcherTimer> timers = new List<DispatcherTimer>(); readonly DispatcherTimer tick; List<Action> tickers = new List<Action>();
    public CommunityWidget(string id, CwPackage p, WCfg c) : base("cw:" + id, c)
    {
        pkg = p; foreach (var kv in p.Sample) data[kv.Key] = kv.Value;   // sample data until the real answer arrives
        tick = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
        tick.Tick += (s, e) => { foreach (var a in tickers) { try { a(); } catch { } } };
        if (p.Layout.Any(x => x.Type == "clock" || x.Type == "countdown")) tick.Start();
        foreach (var src in p.Sources)
        {
            var s0 = src; var t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(s0.Refresh) };
            t.Tick += (s, e) => Fetch(s0); t.Start(); timers.Add(t);
            Dispatcher.BeginInvoke(new Action(() => Fetch(s0)), DispatcherPriority.Background);
        }
        foreach (var el in p.Layout.Where(x => x.Type == "image"))
        {
            string url = el.Url;
            WNet.Async(Dispatcher, () => CwNet.GetImage(url, pkg.Network), b => { try { var bi = new BitmapImage(); bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.DecodePixelWidth = 480; bi.StreamSource = new MemoryStream(b); bi.EndInit(); bi.Freeze(); images[url] = bi; Build(); } catch { } }, ex => { });
        }
    }
    void Fetch(CwSource s)
    {
        if (GameMode.Lite) return;
        WNet.Async(Dispatcher, () => CwNet.GetJson(s.Url, pkg.Network), d => { data[s.Name] = d; Build(); }, ex => { });
    }
    public override void Stop() { tick.Stop(); foreach (var t in timers) t.Stop(); }
    protected override void Build()
    {
        if (pkg == null) return;
        var tk = new List<Action>();
        Card.Child = CwRender.Build(pkg, data, T, Fg, AccentC, images, tk);
        tickers = tk;
    }
}


// v0.13 store details: creator (GitHub), dates, logo, screenshots / videos. Media come only from the catalog's own place or GitHub,
// are size-limited, checked to really be images, and cached in %LOCALAPPDATA%\DeskPods\cache\store.
class CwMedia { public string Type = "image", Url = "", Poster = "", Caption = ""; public Dictionary<string, string> Captions = new Dictionary<string, string>(); public string Here() { return CwI18n.Pick(Captions, Caption); } }
static class StoreMedia
{
    public const int MaxImage = 2 * 1048576, MaxCache = 50 * 1048576, MaxMedia = 8;
    public static readonly string[] GitHubHosts = { "github.com", "raw.githubusercontent.com", "avatars.githubusercontent.com", "user-images.githubusercontent.com" };
    public static readonly Regex UserRx = new Regex(@"^[A-Za-z0-9](?:[A-Za-z0-9]|-(?=[A-Za-z0-9])){0,38}$");
    public static readonly Regex RelRx = new Regex(@"^[A-Za-z0-9_\-]+(/[A-Za-z0-9_\-]+){0,2}\.(png|jpg|jpeg|gif|webp|mp4|webm)$", RegexOptions.IgnoreCase);
    public static string DirOverride;
    public static string Dir { get { return DirOverride ?? System.IO.Path.Combine(System.IO.Path.Combine(Store.Dir, "cache"), "store"); } }
    public static string Avatar(string user) { return UserOk(user) ? "https://github.com/" + user + ".png?size=96" : null; }
    public static string Profile(string user) { return UserOk(user) ? "https://github.com/" + user : null; }
    public static bool UserOk(string u) { return !string.IsNullOrEmpty(u) && UserRx.IsMatch(u); }
    public static bool IsVideo(string url) { var l = (url ?? "").ToLowerInvariant(); int q = l.IndexOf('?'); if (q >= 0) l = l.Substring(0, q); return l.EndsWith(".mp4") || l.EndsWith(".webm"); }
    // a media address inside a package: relative to the widget folder, or https on GitHub
    public static bool RefOk(string s, bool video)
    {
        if (string.IsNullOrEmpty(s) || s.Length > 300 || s.Contains("..")) return false;
        if (s.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) { Uri u; return Uri.TryCreate(s, UriKind.Absolute, out u) && HostOk(u, null) && IsVideo(s) == video; }
        return RelRx.IsMatch(s) && IsVideo(s) == video;
    }
    public static bool HostOk(Uri u, string catalogHost)
    {
        if (u == null || u.Scheme != "https" || !u.IsDefaultPort || u.UserInfo != "") return false;
        string h = u.Host.ToLowerInvariant();
        return GitHubHosts.Contains(h) || (!string.IsNullOrEmpty(catalogHost) && h == catalogHost.ToLowerInvariant());
    }
    // where a package's relative media file lives: next to the package (same folder / same host as the catalog)
    public static string Resolve(string packageLoc, string rel)
    {
        if (string.IsNullOrEmpty(rel)) return null;
        if (rel.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return rel;
        if (string.IsNullOrEmpty(packageLoc) || !RelRx.IsMatch(rel) || rel.Contains("..")) return null;
        if (CwCatalog.IsLocal(packageLoc))
        {
            var dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(packageLoc)); var full = System.IO.Path.GetFullPath(System.IO.Path.Combine(dir, rel.Replace('/', '\\')));
            return full.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase) ? full : null;
        }
        var b = new Uri(packageLoc); var r = new Uri(b, rel); return r.Host == b.Host && r.Scheme == "https" ? r.ToString() : null;
    }
    public static bool LooksLikeImage(byte[] b)
    {
        if (b == null || b.Length < 12) return false;
        if (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return true;          // PNG
        if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return true;                            // JPEG
        if (b[0] == 0x47 && b[1] == 0x49 && b[2] == 0x46) return true;                            // GIF
        if (b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50) return true;   // WEBP
        return false;
    }
    static byte[] Download(Uri u, string catalogHost, int max)
    {
        ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;
        for (int hop = 0; hop < 4; hop++)
        {
            if (!HostOk(u, catalogHost)) throw new InvalidOperationException("media is allowed only from GitHub or the catalog");
            var ips = Dns.GetHostAddresses(u.Host); if (ips.Length == 0 || ips.Any(a => !CwNet.IsPublic(a))) throw new InvalidOperationException("private address");
            var req = (HttpWebRequest)WebRequest.Create(u);
            req.AllowAutoRedirect = false; req.Timeout = 15000; req.ReadWriteTimeout = 15000; req.UseDefaultCredentials = false; req.UserAgent = "DeskPods-Store/1";
            HttpWebResponse resp;
            try { resp = (HttpWebResponse)req.GetResponse(); }
            catch (WebException we) { resp = we.Response as HttpWebResponse; if (resp == null) throw; }
            using (resp)
            {
                int code = (int)resp.StatusCode;
                if (code >= 300 && code < 400) { var loc = resp.Headers["Location"]; if (string.IsNullOrEmpty(loc)) throw new InvalidOperationException("bad redirect"); u = new Uri(u, loc); continue; }   // each hop is checked again
                if (code != 200) throw new InvalidOperationException("HTTP " + code);
                if (resp.ContentLength > max) throw new InvalidOperationException("too big");
                using (var s = resp.GetResponseStream()) using (var ms = new MemoryStream())
                {
                    var buf = new byte[16384]; int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) { ms.Write(buf, 0, n); if (ms.Length > max) throw new InvalidOperationException("too big"); }
                    return ms.ToArray();
                }
            }
        }
        throw new InvalidOperationException("too many redirects");
    }
    static string Key(string loc) { using (var h = SHA1.Create()) return string.Concat(h.ComputeHash(Encoding.UTF8.GetBytes(loc)).Select(x => x.ToString("x2"))); }
    // an image (logo, avatar, screenshot, video poster) as a local cached file; null when not allowed / not an image / too big
    public static string Image(string loc, string catalogHost)
    {
        try
        {
            if (string.IsNullOrEmpty(loc) || IsVideo(loc)) return null;
            Directory.CreateDirectory(Dir); string f = System.IO.Path.Combine(Dir, Key(loc) + ".img");
            if (File.Exists(f) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalDays < 7) { File.SetLastAccessTimeUtc(f, DateTime.UtcNow); return f; }
            byte[] b;
            if (CwCatalog.IsLocal(loc)) { var fi = new FileInfo(loc); if (!fi.Exists || fi.Length > MaxImage) return null; b = File.ReadAllBytes(loc); }
            else { Uri u; if (!Uri.TryCreate(loc, UriKind.Absolute, out u)) return null; b = Download(u, catalogHost, MaxImage); }
            if (!LooksLikeImage(b)) return null;
            File.WriteAllBytes(f, b); Prune(); return f;
        }
        catch { return null; }
    }
    public static void Forget(string loc)
    {
        try
        {
            if (string.IsNullOrEmpty(loc) || IsVideo(loc)) return;
            string f = System.IO.Path.Combine(Dir, Key(loc) + ".img"); if (File.Exists(f)) File.Delete(f);
        }
        catch { }
    }
    // drops the cached logo, screenshots and creator avatar of one community widget (videos are not cached)
    public static void ForgetPackage(string packageLoc, CwPackage p)
    {
        if (p == null) return;
        if (p.Logo != "") Forget(Resolve(packageLoc, p.Logo));
        foreach (var m in p.Media) { Forget(Resolve(packageLoc, m.Url)); if (m.Poster != "") Forget(Resolve(packageLoc, m.Poster)); }
        if (p.AuthorGithub != "") Forget(Avatar(p.AuthorGithub));
    }
    public static void Prune()
    {
        try
        {
            var fs = new DirectoryInfo(Dir).GetFiles("*.img").OrderByDescending(x => x.LastAccessTimeUtc).ToList(); long tot = 0;
            foreach (var f in fs) { tot += f.Length; if (tot > MaxCache) try { f.Delete(); } catch { } }
        }
        catch { }
    }
    // videos (and a creator's GitHub profile) open in the default app / browser, only from allowed places
    public static bool CanOpen(string loc, string catalogHost)
    {
        if (string.IsNullOrEmpty(loc)) return false;
        if (CwCatalog.IsLocal(loc)) return IsVideo(loc) && File.Exists(loc);
        Uri u; return Uri.TryCreate(loc, UriKind.Absolute, out u) && HostOk(u, catalogHost);
    }
    public static void Open(string loc, string catalogHost)
    {
        if (!CanOpen(loc, catalogHost)) return;
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(loc) { UseShellExecute = true }); } catch { }
    }
    public static BitmapSource Load(string file, int width)
    {
        try { var bi = new BitmapImage(); bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; if (width > 0) bi.DecodePixelWidth = width; bi.UriSource = new Uri(file); bi.EndInit(); bi.Freeze(); return bi; } catch { return null; }
    }
    public static string CatalogHost(string catalogUrl) { Uri u; return !CwCatalog.IsLocal(catalogUrl) && Uri.TryCreate(catalogUrl, UriKind.Absolute, out u) ? u.Host : null; }
}

// details of an official widget for the store page
static class OfficialInfo
{
    public const string Author = "MatanBoo";
    public static DateTime Published(string kind) { return Array.IndexOf(WidgetStore.CreatorOnly, kind) >= 0 ? new DateTime(2026, 12, 16) : new DateTime(2026, 12, 15); }   // first commit of every official widget (git); v0.14.0 widgets: 16.12
    public static DateTime Updated(string kind) { return Published(kind); }
    public static string Version { get { return Updater.Current; } }
    // v0.13.1 real screenshots of every official widget (drawn with demo data), built into DeskPods.exe as store.<kind>.png / store.<kind>-2.png
    public static string ShotDirOverride;
    public static List<string> Shots(string kind)
    {
        var r = new List<string>();
        try
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly(); var names = asm.GetManifestResourceNames();
            string dir = ShotDirOverride ?? Path.Combine(Path.Combine(Path.Combine(Store.Dir, "cache"), "store-shots"), Updater.Current);
            foreach (var suf in new[] { "", "-2", "-3" })
            {
                string rn = "store." + kind + suf + ".png"; if (!names.Contains(rn)) continue;
                Directory.CreateDirectory(dir); string f = Path.Combine(dir, kind + suf + ".png");
                if (!File.Exists(f)) using (var src = asm.GetManifestResourceStream(rn)) using (var dst = File.Create(f)) src.CopyTo(dst);
                r.Add(f);
            }
        }
        catch { }
        return r;
    }
}


// v0.13: running as the Microsoft Store (MSIX) package? The Store build has no widget store (no Community
// column, no GitHub catalog page). Widgets Matan prepared are built into the exe; see OwnerWidgets.
static class Pkg
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int GetCurrentPackageFullName(ref int length, StringBuilder name);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int GetCurrentPackageFamilyName(ref int length, StringBuilder name);
    public static bool? ForceForTest;
    public static string TestFamilyName;   // selftest: "" = no family name, null = ask Windows, otherwise the name to use
    public static string FamilyName()
    {
        if (TestFamilyName != null) return TestFamilyName.Length == 0 ? null : TestFamilyName;
        if (!IsPackaged) return null;
        try
        {
            int len = 0;
            GetCurrentPackageFamilyName(ref len, null);
            if (len <= 1 || len > 1024) return null;
            var sb = new StringBuilder(len);
            if (GetCurrentPackageFamilyName(ref len, sb) != 0) return null;
            string n = sb.ToString();
            return string.IsNullOrEmpty(n) ? null : n;
        }
        catch { return null; }
    }
    static bool? cached;
    public static bool IsPackaged
    {
        get
        {
            if (ForceForTest.HasValue) return ForceForTest.Value;
            if (cached.HasValue) return cached.Value;
            bool r = false;
            try { int len = 0; int rc = GetCurrentPackageFullName(ref len, null); r = rc != 15700; }   // 15700 = APPMODEL_ERROR_NO_PACKAGE; Windows 7 / no API: not packaged
            catch { r = false; }
            cached = r; return r;
        }
    }
    public static bool CommunityAllowed { get { return !IsPackaged; } }
}


// --storetest <outdir> <catalog>: the community store end to end against a LOCAL test catalog (community-repo/index.json):
// read + verify, install all, show each widget off-screen, read the live data (read only), tamper check, remove all.
// Uses a throwaway settings file and widget folder in <outdir>; the real DeskPods settings are never touched.
static class StoreTest
{
    public static int Cli(string[] a)
    {
        string outDir = a.Length > 1 ? a[1] : System.IO.Path.Combine(System.IO.Path.GetTempPath(), "dp-storetest"); Directory.CreateDirectory(outDir);
        string cat = a.Length > 2 ? a[2] : ""; var log = new List<string>(); int fails = 0;
        Action<string, bool> chk = (n, ok) => { log.Add((ok ? "PASS " : "FAIL ") + n); if (!ok) fails++; };
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += (s, e) =>
        {
            try
            {
                WidgetStore.PathOverride = System.IO.Path.Combine(outDir, "widgets.json"); CommunityStore.DirOverride = System.IO.Path.Combine(outDir, "community"); StoreMedia.DirOverride = System.IO.Path.Combine(outDir, "media-cache");
                try { File.Delete(WidgetStore.PathOverride); } catch { }
                DeskCard.NoPlace = true;
                string err; var list = CwCatalog.Load(cat, out err);
                chk("catalog read (" + list.Count + " widgets) " + err, err == "" && list.Count >= 2);
                foreach (var en in list) chk("package verified: " + en.Id + (en.Problem != "" ? " (" + en.Problem + ")" : ""), en.Pkg != null);
                foreach (var en in list) { string ie; chk("installed: " + en.Id, CommunityStore.Install(en, out ie) && CommunityStore.Installed(en.Id)); }
                var cfg = WidgetStore.Load();
                chk("installed widgets are on, with the normal position / style settings", cfg.community.Count == list.Count && cfg.community.All(x => x.on && x.style != null && x.anchor != null));
                var wins = new List<DeskCard>();
                foreach (var w in cfg.community)
                {
                    var p = CommunityStore.Load(w.id); var dw = new CommunityWidget(w.id, p, w); dw.Apply(w); dw.Left = -30000; dw.Top = -30000; dw.ShowActivated = false; dw.Show(); dw.Left = -30000; wins.Add(dw);
                    w.orient = "h"; w.style = "light"; dw.Apply(w);
                }
                chk("every community widget is shown (off-screen)", wins.Count == list.Count);
                // real screenshots of each widget (drawn from its sample data) for the store gallery
                string shotDir = System.IO.Path.Combine(outDir, "shots"); Directory.CreateDirectory(shotDir);
                foreach (var w in cfg.community)
                {
                    try
                    {
                        var p = CommunityStore.Load(w.id); var wc = new WCfg { id = w.id, on = true, style = "dark", opacity = 100, scale = 100, orient = "v" }; WidgetStore.FixOne(wc); wc.style = "dark"; wc.opacity = 100;
                        var sw = new CommunityWidget(w.id, p, wc); sw.FlowDirection = FlowDirection.LeftToRight; sw.Apply(wc); sw.Left = -30000; sw.Top = -30000; sw.ShowActivated = false; sw.Show(); sw.Left = -30000; sw.FlowDirection = FlowDirection.LeftToRight; ((FrameworkElement)sw.Content).FlowDirection = FlowDirection.LeftToRight; sw.UpdateLayout();
                        var fe = (FrameworkElement)sw.Content; fe.UpdateLayout();
                        int pw = (int)Math.Ceiling(fe.ActualWidth * 2), ph = (int)Math.Ceiling(fe.ActualHeight * 2);
                        var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(Math.Max(1, pw), Math.Max(1, ph), 192, 192, System.Windows.Media.PixelFormats.Pbgra32); rtb.Render(fe);
                        var pe2 = new System.Windows.Media.Imaging.PngBitmapEncoder(); pe2.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
                        using (var fs = File.Create(System.IO.Path.Combine(shotDir, w.id + ".png"))) pe2.Save(fs);
                        sw.Stop(); sw.Close();
                    }
                    catch (Exception ex) { log.Add("shot " + w.id + ": " + ex.Message); }
                }
                chk("a screenshot of every community widget was drawn", Directory.GetFiles(shotDir, "*.png").Length == cfg.community.Count);

                foreach (var en in list.Where(x => x.Pkg != null))
                    foreach (var src in en.Pkg.Sources)
                    {
                        try { var d = CwNet.GetJson(src.Url, en.Pkg.Network); log.Add("live  " + en.Id + "/" + src.Name + ": OK " + CwTemplate.Fill(en.Id.Contains("crypto") ? (src.Name == "price" ? "bitcoin {bitcoin.usd|int} USD" : "trending: {coins[0].item.name}") : "{full_name}: {stargazers_count} stars", d, d)); }
                        catch (Exception ex) { log.Add("live  " + en.Id + "/" + src.Name + ": not reachable now (" + ex.Message + ")"); }
                    }
                bool blocked = false; try { CwNet.GetJson("https://example.com/", new List<string> { "api.github.com" }); } catch (InvalidOperationException) { blocked = true; } catch { }
                chk("a request to a host the package did not declare is blocked", blocked);
                if (CwCatalog.IsLocal(cat)) {
                string tdir = System.IO.Path.Combine(outDir, "tampered"); if (Directory.Exists(tdir)) Directory.Delete(tdir, true);
                string srcDir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(cat));
                foreach (var f in Directory.GetFiles(srcDir, "*.json", SearchOption.AllDirectories)) { var rel = f.Substring(srcDir.Length + 1); var dst = System.IO.Path.Combine(tdir, rel); Directory.CreateDirectory(System.IO.Path.GetDirectoryName(dst)); File.Copy(f, dst); }
                var victim = Directory.GetFiles(System.IO.Path.Combine(tdir, "widgets"), "widget.json", SearchOption.AllDirectories).First();
                File.WriteAllText(victim, File.ReadAllText(victim) + " ");   // any change at all breaks the checksum
                var tl = CwCatalog.Load(System.IO.Path.Combine(tdir, "index.json"), out err);
                chk("a changed package is refused (checksum)", tl.Count(x => x.Pkg == null && x.Problem.Contains("checksum")) == 1);
                }
                // the store page details (logo, screenshots, avatar) come down through the checked media cache
                foreach (var en in list.Where(x => x.Pkg != null)) { string host = StoreMedia.CatalogHost(cat); var lg = StoreMedia.Resolve(en.Loc, en.Pkg.Logo); var sh = en.Pkg.Media.Count > 0 ? StoreMedia.Resolve(en.Loc, en.Pkg.Media[0].Url) : null; chk("details media for " + en.Id + " (logo, screenshot, avatar)", (lg == null || StoreMedia.Image(lg, host) != null) && (sh == null || StoreMedia.Image(sh, host) != null) && (en.Pkg.AuthorGithub == "" || StoreMedia.Image(StoreMedia.Avatar(en.Pkg.AuthorGithub), host) != null)); }
                foreach (var w in wins) { w.Stop(); w.Close(); }
                foreach (var en in list) CommunityStore.Remove(en.Id);
                chk("remove deletes the widget and its settings", WidgetStore.Load().community.Count == 0 && !list.Any(x => CommunityStore.Installed(x.Id)));
            }
            catch (Exception ex) { chk("store test crashed: " + ex, false); }
            log.Add(fails == 0 ? "ALL PASSED" : fails + " FAILED");
            File.WriteAllLines(System.IO.Path.Combine(outDir, "storetest.txt"), log);
            app.Shutdown(fails == 0 ? 0 : 1);
        };
        int code = app.Run();
        return code;
    }
}
