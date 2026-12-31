using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

// About page: installed version, when this PC last updated, and the release date of that version.
// GitHub builds read published_at for the installed tag (cached, so the next open works offline).
// Microsoft Store builds never use a GitHub date: package install time when Windows has it, otherwise the embedded Store stamp.
// DeskPods stays offline-first: a failed lookup is silent and the page still shows a date.
static class AboutInfo
{
    public const string GitHubUrl = "https://github.com/MatanBoo/DeskPods";
    public const string ReleasesUrl = "https://github.com/MatanBoo/DeskPods/releases";
    public const string IssuesUrl = "https://github.com/MatanBoo/DeskPods/issues";
    public const string PrivacyUrl = "https://github.com/MatanBoo/DeskPods/blob/main/PRIVACY.md";
    public const string XUrl = "https://x.com/MatanBoo1";
    public const string KofiUrl = "https://ko-fi.com/pizzaboo";
    // Fallback publish stamps for this build. Kept separate so a Store install never displays the GitHub date.
    public const string GitHubReleaseUtc = "2026-12-17T00:00:00Z";
    public const string StoreReleaseUtc = "2026-12-17T00:00:00Z";

    public const string KindStoreMeta = "store-meta";
    public const string KindStoreEmbedded = "store-embedded";
    public const string KindGitHubCache = "github-cache";
    public const string KindGitHubFetch = "github-fetch";
    public const string KindGitHubEmbedded = "github-embedded";

    public const string KeyAbout = "אודות";
    public const string KeyBlurb = "גרסה, מקור הורדה וקרדיטים";
    public const string KeyNav = "גרסה וקרדיטים";
    public const string KeyInstalled = "גרסה מותקנת";
    public const string KeyUpdated = "עודכנה לאחרונה";
    public const string KeySource = "מקור ההורדה";
    public const string KeyPublished = "תאריך פרסום הגרסה";
    public const string KeyNotes = "הערות גרסה";
    public const string KeyLicense = "DeskPods היא תוכנה חופשית ובקוד פתוח ברישיון GPL-3.0.";
    public const string KeyKofi = "אם אהבתם, אשמח שהקפה הבא שלי יהיה עליכם";
    public const string KeyNote = "מתן תמיד שמח לקבל הודעות, הצעות ושאלות.";
    public const string KeyIssues = "שלחו הודעה ב-GitHub";
    public const string KeyPrivacy = "DeskPods לא שולחת שום מידע. היא עובדת בלי אינטרנט כברירת מחדל, והקוד פתוח ברישיון GPL-3.0.";
    public const string KeyPrivacyLink = "מדיניות פרטיות";
    public const string KeyReport = "דווח על באג / הצע רעיון";
    public const string KeyCopy = "העתק מידע מערכת";
    public const string KeyCopyHint = "לדיווח על באג: גרסה, מקור ההתקנה, Windows, מספר המסכים והשפה. בלי שם משתמש ובלי שם המחשב.";
    public const string KeyCopied = "הועתק";
    public const string KeyCopyFail = "לא ניתן להעתיק";
    public static readonly string[] LangKeys = { KeyAbout, KeyBlurb, KeyNav, KeyInstalled, KeyUpdated, KeySource, KeyPublished, KeyNotes, KeyLicense, KeyKofi, KeyNote, KeyIssues, KeyPrivacy, KeyPrivacyLink, KeyReport, KeyCopy, KeyCopyHint, KeyCopied, KeyCopyFail };

    // false during --selftest so the suite never touches the network
    public static bool AllowLiveFetch = true;
    // selftest: pretend a Store package install time (null = ask Windows, which fails soft)
    public static Func<string> StoreMetaOverride;
    // selftest: cache file. null = about-releases.json next to settings.json
    public static string CacheFile;
    // set by NoteVersion so a later SaveSettings keeps the stamp even if it reloads settings.json
    public static string PinVersion;
    public static string PinUtc;

    static readonly object CacheLock = new object();
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 2 * 1024 * 1024 };

    public static bool IsStore { get { return Pkg.IsPackaged; } }
    public static bool ShowSupport() { return ShowSupport(IsStore); }
    public static bool ShowSupport(bool store) { return !store; }
    public static string SourceName(bool store) { return store ? "Microsoft Store" : "GitHub"; }

    public static string VersionLabel()
    {
        string v = null;
        try
        {
            var attr = Attribute.GetCustomAttribute(Assembly.GetExecutingAssembly(), typeof(AssemblyInformationalVersionAttribute)) as AssemblyInformationalVersionAttribute;
            if (attr != null) v = attr.InformationalVersion;
        }
        catch { }
        if (string.IsNullOrEmpty(v)) v = Updater.Current;
        if (v.StartsWith("v", StringComparison.OrdinalIgnoreCase)) return v;
        return "v" + v;
    }
    public static string VersionCore()
    {
        string v = VersionLabel();
        if (!string.IsNullOrEmpty(v) && v.StartsWith("v", StringComparison.OrdinalIgnoreCase)) return v.Substring(1);
        return v ?? "";
    }
    public static string TagOf(string version)
    {
        string v = string.IsNullOrEmpty(version) ? VersionCore() : version.Trim();
        if (v.StartsWith("v", StringComparison.OrdinalIgnoreCase)) return "v" + v.Substring(1);
        return "v" + v;
    }
    public static string ReleaseApiUrl(string tag)
    {
        return Updater.ApiUrl + "/tags/" + Uri.EscapeDataString(tag ?? "");
    }

    public static bool IsIsoUtc(string s)
    {
        DateTime dt;
        return TryParseUtc(s, out dt);
    }
    public static bool TryParseUtc(string s, out DateTime utc)
    {
        utc = DateTime.MinValue;
        if (string.IsNullOrEmpty(s)) return false;
        DateTimeOffset dto;
        if (!DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dto)) return false;
        utc = dto.UtcDateTime;
        return utc.Year >= 2000 && utc.Year <= 2100;
    }
    public static string ToIso(DateTime utc)
    {
        DateTime u = utc.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(utc, DateTimeKind.Utc) : utc.ToUniversalTime();
        return u.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
    }
    public static string NormalizeIso(string s)
    {
        DateTime dt;
        return TryParseUtc(s, out dt) ? ToIso(dt) : null;
    }
    public static string FormatLocal(DateTime local)
    {
        return local.ToString("g", CultureInfo.CurrentCulture);
    }
    public static string FormatUtcIso(string iso)
    {
        DateTime utc;
        if (!TryParseUtc(iso, out utc)) return "";
        return FormatLocal(utc.ToLocalTime());
    }

    // true when the running version was not yet recorded (first start, or the first start after an update)
    public static bool NoteVersion(Settings s, string current, DateTime nowUtc)
    {
        if (s == null) return false;
        string cur = current ?? "";
        string have = s.installedVersion ?? "";
        if (have.Length > 0 && string.Equals(have, cur, StringComparison.OrdinalIgnoreCase))
        {
            PinVersion = have;
            PinUtc = s.lastUpdatedUtc ?? "";
            return false;
        }
        string iso = ToIso(nowUtc);
        s.installedVersion = cur;
        s.lastUpdatedUtc = iso;
        PinVersion = cur;
        PinUtc = iso;
        return true;
    }
    public static void ApplyPin(Settings s)
    {
        if (s == null || PinVersion == null) return;
        s.installedVersion = PinVersion;
        if (PinUtc != null) s.lastUpdatedUtc = PinUtc;
    }
    // stored stamp, otherwise DeskPods.exe last-write time (local), otherwise now
    public static DateTime LastUpdatedLocal(Settings s, string exePath)
    {
        DateTime utc;
        if (s != null && TryParseUtc(s.lastUpdatedUtc, out utc)) return utc.ToLocalTime();
        try
        {
            if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath)) return File.GetLastWriteTime(exePath);
        }
        catch { }
        return DateTime.Now;
    }

    public static string ParsePublishedAt(string json)
    {
        try
        {
            if (string.IsNullOrEmpty(json)) return null;
            var d = Json.DeserializeObject(json) as Dictionary<string, object>;
            if (d == null) return null;
            object o;
            if (!d.TryGetValue("published_at", out o) || o == null) return null;
            if (o is DateTime) return ToIso((DateTime)o);
            return NormalizeIso(o.ToString());
        }
        catch { return null; }
    }

    static Dictionary<string, string> CacheMap(string json)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var raw = Json.DeserializeObject(string.IsNullOrEmpty(json) ? "{}" : json) as Dictionary<string, object>;
            if (raw == null) return map;
            foreach (var kv in raw)
            {
                if (kv.Value == null || string.IsNullOrEmpty(kv.Key)) continue;
                string iso = kv.Value is DateTime ? ToIso((DateTime)kv.Value) : NormalizeIso(kv.Value.ToString());
                if (iso != null) map[kv.Key] = iso;
            }
        }
        catch { }
        return map;
    }
    public static string CacheLookup(string json, string tag)
    {
        if (string.IsNullOrEmpty(tag)) return null;
        string s;
        return CacheMap(json).TryGetValue(tag, out s) ? s : null;
    }
    public static string CacheUpsert(string json, string tag, string iso)
    {
        if (string.IsNullOrEmpty(tag) || !IsIsoUtc(iso)) return json ?? "";
        var map = CacheMap(json);
        map[tag] = NormalizeIso(iso);
        return Json.Serialize(map);
    }
    public static string CachePath { get { return string.IsNullOrEmpty(CacheFile) ? Path.Combine(Store.Dir, "about-releases.json") : CacheFile; } }
    static string ReadCacheRaw()
    {
        try { string p = CachePath; if (File.Exists(p)) return File.ReadAllText(p, Encoding.UTF8); } catch { }
        return "";
    }
    static void WriteCacheRaw(string json)
    {
        try
        {
            string p = CachePath;
            string dir = Path.GetDirectoryName(p);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (string.IsNullOrEmpty(CacheFile)) Store.WriteAtomic(p, json ?? "");
            else File.WriteAllText(p, json ?? "", new UTF8Encoding(false));
        }
        catch { }
    }
    public static string ReadCache() { lock (CacheLock) return ReadCacheRaw(); }
    public static void Remember(string tag, string iso)
    {
        if (string.IsNullOrEmpty(tag) || !IsIsoUtc(iso)) return;
        lock (CacheLock)
        {
            string next = CacheUpsert(ReadCacheRaw(), tag, iso);
            WriteCacheRaw(next);
        }
    }

    // Which date to show, and why. Store never reads the GitHub cache or a fetched GitHub body.
    public static string ResolvePublishedUtc(bool store, string tag, string cacheJson, string fetchedJson, string storeMetaUtc, out string kind)
    {
        if (store)
        {
            string meta = NormalizeIso(storeMetaUtc);
            if (meta != null) { kind = KindStoreMeta; return meta; }
            kind = KindStoreEmbedded;
            return StoreReleaseUtc;
        }
        string hit = CacheLookup(cacheJson, tag);
        if (hit != null) { kind = KindGitHubCache; return hit; }
        string parsed = ParsePublishedAt(fetchedJson);
        if (parsed != null) { kind = KindGitHubFetch; return parsed; }
        kind = KindGitHubEmbedded;
        return GitHubReleaseUtc;
    }

    public static string StoreMetaUtc()
    {
        try
        {
            if (StoreMetaOverride != null) return StoreMetaOverride();
            return ReadPackageInstalledUtc();
        }
        catch { return null; }
    }
    // Windows.ApplicationModel.Package.InstalledDate, without a compile-time WinRT reference (.NET Framework 4).
    static string ReadPackageInstalledUtc()
    {
        if (!Pkg.IsPackaged) return null;
        try
        {
            Type t = Type.GetType("Windows.ApplicationModel.Package, Windows.ApplicationModel, ContentType=WindowsRuntime", false);
            if (t == null) t = Type.GetType("Windows.ApplicationModel.Package, Windows, ContentType=WindowsRuntime", false);
            if (t == null) return null;
            var curProp = t.GetProperty("Current");
            if (curProp == null) return null;
            object cur = curProp.GetValue(null, null);
            if (cur == null) return null;
            var inst = cur.GetType().GetProperty("InstalledDate");
            if (inst == null) return null;
            object dto = inst.GetValue(cur, null);
            if (dto == null) return null;
            var utcProp = dto.GetType().GetProperty("UtcDateTime");
            if (utcProp == null) return null;
            object utc = utcProp.GetValue(dto, null);
            if (!(utc is DateTime)) return null;
            return ToIso((DateTime)utc);
        }
        catch { return null; }
    }

    // background only. null = offline, error, Store build, or a body without published_at. Never throws.
    public static string TryFetchPublished(string tag)
    {
        try
        {
            if (!AllowLiveFetch || Glass.Offscreen) return null;
            if (IsStore) return null;
            string url = ReleaseApiUrl(tag);
            if (!Updater.IsTrustedUpdateUrl(url)) return null;
            string json = Updater.GetTrustedText(url);
            string iso = ParsePublishedAt(json);
            if (!IsIsoUtc(iso)) return null;
            Remember(tag, iso);
            return NormalizeIso(iso);
        }
        catch { return null; }
    }

    public static bool CanOpen(string url)
    {
        if (string.IsNullOrEmpty(url)) return false;
        Uri u;
        if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
        if (u.Scheme != Uri.UriSchemeHttps || !u.IsDefaultPort || !string.IsNullOrEmpty(u.UserInfo)) return false;
        if (!string.IsNullOrEmpty(u.Query) || !string.IsNullOrEmpty(u.Fragment)) return false;
        string host = (u.Host ?? "").ToLowerInvariant();
        string path = u.AbsolutePath ?? "";
        if (path.Length > 1 && path.EndsWith("/")) path = path.Substring(0, path.Length - 1);
        if (host == "github.com")
            return path.Equals("/MatanBoo/DeskPods", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/MatanBoo/DeskPods/releases", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/MatanBoo/DeskPods/issues", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/MatanBoo/DeskPods/blob/main/PRIVACY.md", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/fr4gout/glide", StringComparison.OrdinalIgnoreCase);
        if (host == "x.com") return path.Equals("/MatanBoo1", StringComparison.OrdinalIgnoreCase);
        if (host == "ko-fi.com") return path.Equals("/pizzaboo", StringComparison.OrdinalIgnoreCase);
        return false;
    }
    public static void Open(string url)
    {
        if (!CanOpen(url)) return;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }

    // Bug-report text. Only the five fields below, then a scrub that drops the Windows user name,
    // the PC name, file paths and IPv4 addresses if any of those ever show up inside a field.
    public static string SystemInfo(string version, string source, string windows, int monitors, string language)
    {
        if (monitors < 0) monitors = 0;
        if (monitors > 64) monitors = 64;
        var sb = new StringBuilder();
        sb.Append("DeskPods ").Append(Clean(version));
        sb.Append("\nSource: ").Append(Clean(source));
        sb.Append("\nWindows: ").Append(Clean(windows));
        sb.Append("\nMonitors: ").Append(monitors.ToString(CultureInfo.InvariantCulture));
        sb.Append("\nLanguage: ").Append(Clean(language));
        return FinishInfo(sb.ToString());
    }
    public static string DiagnosticText()
    {
        string lang = "";
        try
        {
            lang = L.Code ?? "";
            if (L.Setting == "auto" && lang.Length > 0) lang = "auto (" + lang + ")";
        }
        catch { }
        return SystemInfo(VersionLabel(), SourceName(IsStore), WindowsLabel(), MonitorCount(), lang);
    }
    public static int MonitorCount()
    {
        try
        {
            int n = System.Windows.Forms.Screen.AllScreens.Length;
            if (n < 0) return 0;
            if (n > 64) return 64;
            return n;
        }
        catch { return 0; }
    }
    // Product name, display version and build number only. Never the registered owner, the computer name or a path.
    public static string FormatWindows(string product, string display, string build, string ubr)
    {
        int buildNum = 0;
        int.TryParse(build ?? "", out buildNum);
        string p = product ?? "";
        if (buildNum >= 22000) p = p.Replace("Windows 10", "Windows 11");
        string b = build ?? "";
        int un = 0;
        if (!string.IsNullOrEmpty(ubr) && b.Length > 0 && int.TryParse(ubr, out un) && un >= 0)
            b = b + "." + un.ToString(CultureInfo.InvariantCulture);
        string label = Clean(p);
        string d = Clean(display);
        string bn = Clean(b);
        if (d.Length > 0) label = label.Length > 0 ? label + " " + d : d;
        if (bn.Length > 0) label = (label.Length > 0 ? label + " " : "") + "(build " + bn + ")";
        return FinishInfo(label);
    }
    public static string WindowsLabel()
    {
        try
        {
            using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
            {
                if (k != null)
                {
                    string product = k.GetValue("ProductName") as string;
                    string display = k.GetValue("DisplayVersion") as string;
                    if (string.IsNullOrEmpty(display)) display = k.GetValue("ReleaseId") as string;
                    string build = k.GetValue("CurrentBuild") as string;
                    object ubrObj = k.GetValue("UBR");
                    string label = FormatWindows(product, display, build, ubrObj == null ? null : ubrObj.ToString());
                    if (label.Length > 0) return label;
                }
            }
        }
        catch { }
        try
        {
            var v = Environment.OSVersion.Version;
            return "Windows (build " + v.Major.ToString(CultureInfo.InvariantCulture) + "." + v.Minor.ToString(CultureInfo.InvariantCulture) + "." + v.Build.ToString(CultureInfo.InvariantCulture) + ")";
        }
        catch { return "Windows"; }
    }
    public static bool CopyText(string text)
    {
        try { System.Windows.Clipboard.SetText(text ?? ""); return true; }
        catch { return false; }
    }
    public static bool ContainsIdentity(string text, string name)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(name)) return false;
        name = name.Trim();
        if (name.Length < 3) return false;
        return IndexOfWord(text, name) >= 0;
    }

    static string Clean(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder();
        foreach (char c in s)
        {
            if (c == '\r' || c == '\n' || c == '\t') { sb.Append(' '); continue; }
            if (c < 32) continue;
            if (c == '\\' || c == '/' || c == ':' || c == '@' || c == '|' || c == '<' || c == '>') { sb.Append(' '); continue; }
            sb.Append(c);
        }
        return sb.ToString();
    }
    static string IdentityName(bool machine)
    {
        try
        {
            string n = machine ? Environment.MachineName : Environment.UserName;
            return string.IsNullOrEmpty(n) ? "" : n.Trim();
        }
        catch { return ""; }
    }
    static int IndexOfWord(string text, string word)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(word)) return -1;
        int i = 0;
        while (i < text.Length)
        {
            int at = text.IndexOf(word, i, StringComparison.OrdinalIgnoreCase);
            if (at < 0) return -1;
            bool left = at == 0 || !IsIdentChar(text[at - 1]);
            int end = at + word.Length;
            bool right = end >= text.Length || !IsIdentChar(text[end]);
            if (left && right) return at;
            i = at + 1;
        }
        return -1;
    }
    static string StripWord(string text, string word)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(word) || word.Length < 3) return text;
        var sb = new StringBuilder();
        int i = 0;
        while (i < text.Length)
        {
            int at = IndexOfWord(text.Substring(i), word);
            if (at < 0) { sb.Append(text, i, text.Length - i); break; }
            at += i;
            sb.Append(text, i, at - i);
            i = at + word.Length;
        }
        return sb.ToString();
    }
    static bool IsIdentChar(char c) { return char.IsLetterOrDigit(c) || c == '-' || c == '_'; }
    static bool IsIpv4(string token)
    {
        if (string.IsNullOrEmpty(token)) return false;
        string[] p = token.Split('.');
        if (p.Length != 4) return false;
        for (int i = 0; i < 4; i++)
        {
            if (p[i].Length == 0 || p[i].Length > 3) return false;
            int n;
            if (!int.TryParse(p[i], out n) || n < 0 || n > 255) return false;
            if (p[i].Length > 1 && p[i][0] == '0') return false;
        }
        return true;
    }
    static string FinishInfo(string text)
    {
        if (text == null) text = "";
        text = StripWord(text, IdentityName(false));
        text = StripWord(text, IdentityName(true));
        text = text.Replace("\r\n", "\n").Replace('\r', '\n');
        string[] lines = text.Split('\n');
        var sb = new StringBuilder();
        for (int li = 0; li < lines.Length; li++)
        {
            if (li > 0) sb.Append("\r\n");
            string[] parts = lines[li].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            bool first = true;
            for (int i = 0; i < parts.Length; i++)
            {
                if (IsIpv4(parts[i])) continue;
                if (!first) sb.Append(' ');
                first = false;
                sb.Append(parts[i]);
            }
        }
        return sb.ToString().Trim();
    }
}
