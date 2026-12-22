using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

// ---------------------------------------------------------------- Games folder (core): offline detection of installed Steam / Epic / Xbox games,
// launcher playtime, and DeskPods' own fallback playtime tracker. No WPF in this file (the parsers are also tested on their own).
// Nothing here ever writes to a launcher's files or to a game folder: everything is read-only, DeskPods' own data lives in <data>\games\.

public class GameInfo
{
    public string Key;            // "steam:730" | "epic:<AppName>" | "xbox:<PackageFamilyName>" | "rockstar:<name>" | "manual:<id>" ...
    public string Launcher;       // "Steam" | "Epic" | "Xbox" | "Rockstar" | "Ubisoft" | "EA" | "GOG" | "Battle.net" | "Riot" | "Manual" (added by the user)
    public string Id;             // Steam appid | Epic AppName | Xbox package family name
    public string Name;
    public string InstallDir;
    public string Exe;            // main executable when the launcher says so (Epic / Xbox)
    public string LaunchUri;      // steam://rungameid/.. | com.epicgames.launcher://.. | shell:AppsFolder\..
    public string StoreUri, VerifyUri, UninstallUri, LibraryUri, ScreenshotsDir;
    public long SizeBytes;        // 0 = unknown
    public long InstalledUnix;    // 0 = unknown
    public long UpdatedUnix;
    public string Tile;           // DeskPods' own 256 px folder tile (<data>\games\tiles)
    public string ArtPortrait, ArtHero, ArtLogo, ArtHeader;   // local image files (launcher cache or DeskPods' own art cache)
    public string ArtIcon;        // the game's own icon file (.ico / .exe / small .jpg) when there is no cover art
    public long LauncherMinutes = -1;       // -1 = the launcher has no saved value
    public long LauncherLastPlayed;         // unix seconds, 0 = none
    public List<string> ExeNames = new List<string>();   // executable file names for the fallback tracker (lower case, no path)
    public string Namespace, CatalogId, StoreId;
    public string Drive { get { try { return string.IsNullOrEmpty(InstallDir) ? "" : (Path.GetPathRoot(InstallDir) ?? "").TrimEnd('\\'); } catch { return ""; } } }
}

// ---- Valve KeyValues text (".vdf" / ".acf"): quoted or bare tokens, { } blocks, // comments, \" \\ \n \t escapes. Keys are case-insensitive.
public class VdfNode
{
    public readonly Dictionary<string, object> Items = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
    public readonly List<string> Order = new List<string>();
    public VdfNode Node(string k) { object o; return Items.TryGetValue(k, out o) ? o as VdfNode : null; }
    public string Str(string k) { object o; return Items.TryGetValue(k, out o) ? o as string : null; }
    public long Long(string k, long def) { long v; var s = Str(k); return s != null && long.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def; }
    public VdfNode Path(params string[] keys) { var n = this; foreach (var k in keys) { if (n == null) return null; n = n.Node(k); } return n; }
    internal void Add(string k, object v) { if (Items.ContainsKey(k)) { var a = Items[k] as VdfNode; var b = v as VdfNode; if (a != null && b != null) foreach (var kk in b.Order) if (!a.Items.ContainsKey(kk)) a.Add(kk, b.Items[kk]); return; } Items[k] = v; Order.Add(k); }
}
public static class Vdf
{
    public static VdfNode Parse(string text)
    {
        var root = new VdfNode(); if (string.IsNullOrEmpty(text)) return root;
        int i = 0; var stack = new Stack<VdfNode>(); stack.Push(root); string pendingKey = null;
        while (true)
        {
            string tok; bool quoted; int kind = Next(text, ref i, out tok, out quoted);   // 0 = end, 1 = token, 2 = {, 3 = }
            if (kind == 0) break;
            if (kind == 2) { var n = new VdfNode(); stack.Peek().Add(pendingKey ?? "", n); stack.Push(n); pendingKey = null; continue; }
            if (kind == 3) { if (stack.Count > 1) stack.Pop(); pendingKey = null; continue; }
            if (!quoted && tok.StartsWith("[")) continue;          // "[$WIN32]" style conditionals: ignored
            if (pendingKey == null) pendingKey = tok; else { stack.Peek().Add(pendingKey, tok); pendingKey = null; }
        }
        return root;
    }
    static int Next(string s, ref int i, out string tok, out bool quoted)
    {
        tok = null; quoted = false;
        while (i < s.Length)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c) || c == '\uFEFF') { i++; continue; }
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '/') { while (i < s.Length && s[i] != '\n') i++; continue; }
            break;
        }
        if (i >= s.Length) return 0;
        char ch = s[i];
        if (ch == '{') { i++; return 2; }
        if (ch == '}') { i++; return 3; }
        var sb = new StringBuilder();
        if (ch == '"')
        {
            quoted = true; i++;
            while (i < s.Length && s[i] != '"')
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    char e = s[i + 1];
                    if (e == 'n') sb.Append('\n'); else if (e == 't') sb.Append('\t'); else if (e == '\\') sb.Append('\\'); else if (e == '"') sb.Append('"'); else { sb.Append('\\'); sb.Append(e); }
                    i += 2; continue;
                }
                sb.Append(s[i]); i++;
            }
            i++; tok = sb.ToString(); return 1;
        }
        while (i < s.Length && !char.IsWhiteSpace(s[i]) && s[i] != '{' && s[i] != '}' && s[i] != '"') { sb.Append(s[i]); i++; }
        tok = sb.ToString(); return 1;
    }
    public static VdfNode Load(string file) { try { return File.Exists(file) ? Parse(File.ReadAllText(file, Encoding.UTF8)) : null; } catch { return null; } }
}

// ---- a tiny JSON reader / writer (Epic .item manifests, DeskPods' own games cache + playtime file). Objects -> Dictionary, arrays -> List<object>.
public static class MiniJson
{
    public static object Parse(string s) { int i = 0; try { var v = Val(s ?? "", ref i); return v; } catch { return null; } }
    static void Ws(string s, ref int i) { while (i < s.Length && (char.IsWhiteSpace(s[i]) || s[i] == '\uFEFF')) i++; }
    static object Val(string s, ref int i)
    {
        Ws(s, ref i); if (i >= s.Length) throw new FormatException("eof");
        char c = s[i];
        if (c == '{')
        {
            var d = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase); i++; Ws(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return d; }
            while (true)
            {
                Ws(s, ref i); string k = Str(s, ref i); Ws(s, ref i); if (s[i] != ':') throw new FormatException(":"); i++;
                d[k] = Val(s, ref i); Ws(s, ref i);
                if (s[i] == ',') { i++; continue; }
                if (s[i] == '}') { i++; return d; }
                throw new FormatException("obj");
            }
        }
        if (c == '[')
        {
            var l = new List<object>(); i++; Ws(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return l; }
            while (true)
            {
                l.Add(Val(s, ref i)); Ws(s, ref i);
                if (s[i] == ',') { i++; continue; }
                if (s[i] == ']') { i++; return l; }
                throw new FormatException("arr");
            }
        }
        if (c == '"') return Str(s, ref i);
        if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
        if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
        if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
        int st = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
        if (st == i) throw new FormatException("tok");
        double dv; double.TryParse(s.Substring(st, i - st), NumberStyles.Float, CultureInfo.InvariantCulture, out dv); return dv;
    }
    static string Str(string s, ref int i)
    {
        if (s[i] != '"') throw new FormatException("str"); i++; var sb = new StringBuilder();
        while (s[i] != '"')
        {
            if (s[i] == '\\')
            {
                char e = s[i + 1]; i += 2;
                switch (e)
                {
                    case 'n': sb.Append('\n'); break; case 't': sb.Append('\t'); break; case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break; case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber)); i += 4; break;
                    default: sb.Append(e); break;
                }
                continue;
            }
            sb.Append(s[i]); i++;
        }
        i++; return sb.ToString();
    }
    public static string Get(Dictionary<string, object> d, string k) { object o; return d != null && d.TryGetValue(k, out o) && o != null ? Convert.ToString(o, CultureInfo.InvariantCulture) : null; }
    public static long GetLong(Dictionary<string, object> d, string k, long def)
    {
        object o; if (d == null || !d.TryGetValue(k, out o) || o == null) return def;
        if (o is double) return (long)(double)o;
        long v; return long.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def;
    }
    public static bool GetBool(Dictionary<string, object> d, string k) { object o; return d != null && d.TryGetValue(k, out o) && o is bool && (bool)o; }
    public static string Quote(string s)
    {
        if (s == null) return "null";
        var sb = new StringBuilder("\"");
        foreach (var c in s)
        {
            if (c == '"') sb.Append("\\\""); else if (c == '\\') sb.Append("\\\\"); else if (c == '\n') sb.Append("\\n"); else if (c == '\r') sb.Append("\\r"); else if (c == '\t') sb.Append("\\t");
            else if (c < 0x20) sb.Append("\\u" + ((int)c).ToString("x4")); else sb.Append(c);
        }
        return sb.Append('"').ToString();
    }
}

public static class GameScan
{
    public static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    public static long Unix(DateTime utc) { return (long)(utc.ToUniversalTime() - Epoch).TotalSeconds; }
    public static DateTime FromUnix(long s) { return Epoch.AddSeconds(s); }
    public static Action<string> Log = delegate { };
    static string Norm(string p) { if (string.IsNullOrEmpty(p)) return ""; if (Path.DirectorySeparatorChar == '\\') p = p.Replace('/', '\\').Replace("\\\\", "\\"); return p.Length > 3 ? p.TrimEnd('\\', '/') : p; }
    static string Join(string a, params string[] parts) { string r = a; foreach (var p in parts) r = Path.Combine(r, p); return r; }
    static long CreatedUnix(string dir) { try { return Directory.Exists(dir) ? Unix(Directory.GetCreationTimeUtc(dir)) : 0; } catch { return 0; } }

    // ================= Steam
    public const long SteamId64Base = 76561197960265728L;
    static readonly HashSet<string> SteamTools = new HashSet<string> { "228980", "1070560", "1391110", "1628350", "1493710", "1826330", "1161040", "1580130", "1887720", "2180100", "2230260", "2348590", "250820", "1007", "1113280", "1245040", "1420170" };
    static readonly string[] SteamToolPrefixes = { "Proton", "Steam Linux Runtime", "Steamworks Common Redistributables", "Steamworks Shared", "SteamVR", "Steam Audio" };
    public static bool IsSteamTool(string appid, string name)
    {
        if (appid != null && SteamTools.Contains(appid)) return true;
        if (string.IsNullOrEmpty(name)) return false;
        foreach (var p in SteamToolPrefixes) if (name.StartsWith(p, StringComparison.OrdinalIgnoreCase)) return true;
        if (name.EndsWith("Dedicated Server", StringComparison.OrdinalIgnoreCase) || name.EndsWith(" Redistributables", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
    // every Steam library: the Steam folder itself + all paths in steamapps\libraryfolders.vdf (new "path" blocks and the old "1" "D:\\..." form)
    public static List<string> SteamLibraries(string steamRoot)
    {
        var l = new List<string>(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Action<string> add = p => { p = Norm(p); if (p.Length > 0 && seen.Add(p)) l.Add(p); };
        if (!string.IsNullOrEmpty(steamRoot)) add(steamRoot);
        var v = Vdf.Load(Join(steamRoot ?? "", "steamapps", "libraryfolders.vdf"));
        var lf = v == null ? null : (v.Node("libraryfolders") ?? v.Node("LibraryFolders"));
        if (lf != null)
            foreach (var k in lf.Order)
            {
                object o = lf.Items[k]; var n = o as VdfNode;
                if (n != null) { var p = n.Str("path"); if (!string.IsNullOrEmpty(p)) add(p); }
                else { long tmp; var s = o as string; if (s != null && long.TryParse(k, out tmp) && (s.Contains("\\") || s.Contains("/") || s.Contains(":"))) add(s); }
            }
        return l;
    }
    // loginusers.vdf: the account with MostRecent = 1 (else the newest Timestamp); returns the 32-bit account id used by userdata\<id>, or null
    public static string SteamActiveAccount(string steamRoot)
    {
        var v = Vdf.Load(Join(steamRoot ?? "", "config", "loginusers.vdf")); var users = v == null ? null : v.Node("users");
        string best = null; long bestTs = -1;
        if (users != null)
            foreach (var k in users.Order)
            {
                var u = users.Node(k); long id64; if (u == null || !long.TryParse(k, out id64)) continue;
                long ts = u.Long("Timestamp", 0); bool recent = u.Long("MostRecent", 0) == 1;
                long score = recent ? long.MaxValue : ts;
                if (score > bestTs) { bestTs = score; best = (id64 - SteamId64Base).ToString(CultureInfo.InvariantCulture); }
            }
        if (best != null) return best;
        try
        {   // no loginusers.vdf: the userdata folder whose localconfig.vdf changed last
            var ud = Join(steamRoot ?? "", "userdata"); if (!Directory.Exists(ud)) return null;
            DateTime bt = DateTime.MinValue;
            foreach (var d in Directory.GetDirectories(ud))
            {
                var lc = Join(d, "config", "localconfig.vdf"); if (!File.Exists(lc)) continue;
                var t = File.GetLastWriteTimeUtc(lc); if (t > bt) { bt = t; best = Path.GetFileName(d); }
            }
        }
        catch { }
        return best;
    }
    public struct SteamPlay { public long Minutes; public long LastPlayed; }
    // userdata\<account>\config\localconfig.vdf -> Software\Valve\Steam\apps\<appid>\Playtime (minutes) + LastPlayed (unix)
    public static Dictionary<string, SteamPlay> SteamPlaytime(VdfNode localconfig)
    {
        var r = new Dictionary<string, SteamPlay>();
        if (localconfig == null) return r;
        var apps = localconfig.Path("UserLocalConfigStore", "Software", "Valve", "Steam", "apps");
        if (apps == null) return r;
        foreach (var k in apps.Order)
        {
            var a = apps.Node(k); if (a == null) continue;
            bool hasPt = a.Str("Playtime") != null, hasLp = a.Str("LastPlayed") != null;
            if (!hasPt && !hasLp) continue;
            r[k] = new SteamPlay { Minutes = hasPt ? Math.Max(0, a.Long("Playtime", 0)) : -1, LastPlayed = Math.Max(0, a.Long("LastPlayed", 0)) };
        }
        return r;
    }
    public static GameInfo ParseAppManifest(VdfNode acf, string library)
    {
        var a = acf == null ? null : acf.Node("AppState"); if (a == null) return null;
        string id = a.Str("appid"), name = a.Str("name"), dir = a.Str("installdir");
        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name)) return null;
        long flags = a.Long("StateFlags", 4);
        if ((flags & 4) == 0) return null;                    // not fully installed (downloading / uninstalled leftovers)
        if (IsSteamTool(id, name)) return null;
        var g = new GameInfo { Launcher = "Steam", Id = id, Key = "steam:" + id, Name = name };
        g.InstallDir = string.IsNullOrEmpty(dir) ? "" : Join(library, "steamapps", "common", dir);
        g.SizeBytes = Math.Max(0, a.Long("SizeOnDisk", 0));
        g.UpdatedUnix = a.Long("LastUpdated", 0);
        long created = CreatedUnix(g.InstallDir);
        g.InstalledUnix = created > 0 ? created : g.UpdatedUnix;
        g.LaunchUri = "steam://rungameid/" + id; g.StoreUri = "steam://store/" + id; g.VerifyUri = "steam://validate/" + id; g.UninstallUri = "steam://uninstall/" + id;
        g.LibraryUri = "steam://nav/games/details/" + id;
        return g;
    }
    static readonly string[] ArtNames = { "library_600x900", "library_hero", "logo", "header" };
    // local art in Steam\appcache\librarycache: old flat names (<id>_library_600x900.jpg) and the newer <id>\[hash\]library_600x900.jpg layout
    public static void FindSteamArt(string steamRoot, GameInfo g)
    {
        string cache = Join(steamRoot ?? "", "appcache", "librarycache");
        if (!Directory.Exists(cache)) return;
        var found = new string[ArtNames.Length];
        string[] exts = { ".jpg", ".png", ".jpeg" };
        for (int k = 0; k < ArtNames.Length; k++)
        {
            foreach (var suffix in new[] { "", "_2x" })
                foreach (var e in exts) { var f = Join(cache, g.Id + "_" + ArtNames[k] + suffix + e); if (found[k] == null && File.Exists(f)) found[k] = f; }
        }
        string sub = Join(cache, g.Id);
        try
        {
            if (Directory.Exists(sub))
            {
                var files = Directory.GetFiles(sub, "*.*", SearchOption.TopDirectoryOnly).ToList();
                foreach (var d in Directory.GetDirectories(sub)) try { files.AddRange(Directory.GetFiles(d)); } catch { }
                for (int k = 0; k < ArtNames.Length; k++)
                {
                    if (found[k] != null) continue;
                    foreach (var f in files)
                    {
                        var n = Path.GetFileNameWithoutExtension(f);
                        if (string.Equals(n, ArtNames[k], StringComparison.OrdinalIgnoreCase) || string.Equals(n, ArtNames[k] + "_2x", StringComparison.OrdinalIgnoreCase)) { found[k] = f; break; }
                    }
                }
            }
        }
        catch { }
        g.ArtPortrait = found[0]; g.ArtHero = found[1]; g.ArtLogo = found[2]; g.ArtHeader = found[3];
        // newer Steam clients keep the cover as library_capsule (in a hash subfolder) instead of library_600x900
        if (g.ArtPortrait == null) g.ArtPortrait = FindNamed(cache, sub, g.Id, "library_capsule");
        if (g.ArtHeader == null) g.ArtHeader = FindNamed(cache, sub, g.Id, "library_header");
        // the game's small icon: a <40 hex>.jpg right inside librarycache\<appid>
        try
        {
            if (g.ArtIcon == null && Directory.Exists(sub))
                foreach (var f in Directory.GetFiles(sub, "*.jpg", SearchOption.TopDirectoryOnly))
                {
                    var n = Path.GetFileNameWithoutExtension(f);
                    if (n.Length == 40 && n.All(ch => (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f'))) { g.ArtIcon = f; break; }
                }
        }
        catch { }
    }
    static string FindNamed(string cache, string sub, string id, string name)
    {
        try
        {
            foreach (var e in new[] { ".jpg", ".png" }) { var f = Join(cache, id + "_" + name + e); if (File.Exists(f)) return f; }
            if (!Directory.Exists(sub)) return null;
            var files = Directory.GetFiles(sub, "*.*", SearchOption.TopDirectoryOnly).ToList();
            foreach (var d in Directory.GetDirectories(sub)) try { files.AddRange(Directory.GetFiles(d)); } catch { }
            foreach (var f in files)
            {
                var n = Path.GetFileNameWithoutExtension(f);
                if (string.Equals(n, name, StringComparison.OrdinalIgnoreCase) || string.Equals(n, name + "_2x", StringComparison.OrdinalIgnoreCase)) return f;
            }
        }
        catch { }
        return null;
    }
    public static List<GameInfo> ScanSteam(string steamRoot)
    {
        var r = new List<GameInfo>();
        if (string.IsNullOrEmpty(steamRoot) || !Directory.Exists(steamRoot)) return r;
        string acct = SteamActiveAccount(steamRoot);
        Dictionary<string, SteamPlay> play = new Dictionary<string, SteamPlay>();
        if (acct != null) play = SteamPlaytime(Vdf.Load(Join(steamRoot, "userdata", acct, "config", "localconfig.vdf")));
        var seen = new HashSet<string>();
        foreach (var lib in SteamLibraries(steamRoot))
        {
            string sa = Join(lib, "steamapps"); string[] files;
            try { if (!Directory.Exists(sa)) continue; files = Directory.GetFiles(sa, "appmanifest_*.acf"); } catch { continue; }
            foreach (var f in files)
            {
                try
                {
                    var g = ParseAppManifest(Vdf.Load(f), lib);
                    if (g == null || !seen.Add(g.Id)) continue;
                    FindSteamArt(steamRoot, g);
                    SteamPlay sp; if (play.TryGetValue(g.Id, out sp)) { g.LauncherMinutes = sp.Minutes; g.LauncherLastPlayed = sp.LastPlayed; }
                    if (acct != null) g.ScreenshotsDir = Join(steamRoot, "userdata", acct, "760", "remote", g.Id, "screenshots");
                    r.Add(g);
                }
                catch (Exception ex) { Log("steam manifest " + f + ": " + ex.Message); }
            }
        }
        return r;
    }

    // ================= Epic Games Launcher: C:\ProgramData\Epic\EpicGamesLauncher\Data\Manifests\*.item (JSON)
    public static GameInfo ParseEpicItem(string json)
    {
        var d = MiniJson.Parse(json) as Dictionary<string, object>; if (d == null) return null;
        string app = MiniJson.Get(d, "AppName"), name = MiniJson.Get(d, "DisplayName"), loc = MiniJson.Get(d, "InstallLocation");
        if (string.IsNullOrEmpty(app) || string.IsNullOrEmpty(name)) return null;
        if (MiniJson.GetBool(d, "bIsIncompleteInstall")) return null;
        string main = MiniJson.Get(d, "MainGameAppName"); if (!string.IsNullOrEmpty(main) && !string.Equals(main, app, StringComparison.OrdinalIgnoreCase)) return null;   // DLC / add-on
        object cats; if (d.TryGetValue("AppCategories", out cats) && cats is List<object>)
        {
            var cl = ((List<object>)cats).Select(x => Convert.ToString(x)).ToList();
            if (cl.Count > 0 && !cl.Any(x => string.Equals(x, "games", StringComparison.OrdinalIgnoreCase))) return null;   // engines, plugins, ...
        }
        var g = new GameInfo { Launcher = "Epic", Id = app, Key = "epic:" + app, Name = name, InstallDir = Norm(loc) };
        g.Namespace = MiniJson.Get(d, "CatalogNamespace"); g.CatalogId = MiniJson.Get(d, "CatalogItemId");
        string exe = MiniJson.Get(d, "LaunchExecutable");
        if (!string.IsNullOrEmpty(exe) && !string.IsNullOrEmpty(g.InstallDir)) { g.Exe = Path.Combine(g.InstallDir, exe.Replace('/', '\\')); g.ExeNames.Add(Path.GetFileName(exe.Replace('\\', '/').Split('/').Last()).ToLowerInvariant()); }
        g.SizeBytes = Math.Max(0, MiniJson.GetLong(d, "InstallSize", 0));
        long created = CreatedUnix(g.InstallDir); g.InstalledUnix = created;
        g.LaunchUri = EpicLaunchUri(g.Namespace, g.CatalogId, app);
        g.LibraryUri = "com.epicgames.launcher://library";
        return g;
    }
    public static string EpicLaunchUri(string ns, string id, string app)
    {
        if (string.IsNullOrEmpty(ns) || string.IsNullOrEmpty(id)) return "com.epicgames.launcher://apps/" + Uri.EscapeDataString(app) + "?action=launch&silent=true";
        return "com.epicgames.launcher://apps/" + Uri.EscapeDataString(ns) + "%3A" + Uri.EscapeDataString(id) + "%3A" + Uri.EscapeDataString(app) + "?action=launch&silent=true";
    }
    public static List<GameInfo> ScanEpic(string manifestsDir)
    {
        var r = new List<GameInfo>();
        try
        {
            if (string.IsNullOrEmpty(manifestsDir) || !Directory.Exists(manifestsDir)) return r;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in Directory.GetFiles(manifestsDir, "*.item"))
            {
                try
                {
                    var g = ParseEpicItem(File.ReadAllText(f, Encoding.UTF8)); if (g == null) continue;
                    // a manifest left behind after the game was removed / its drive is gone: not installed any more
                    if (string.IsNullOrEmpty(g.InstallDir) || !Directory.Exists(g.InstallDir)) { Log("epic: skipped " + g.Id + " (install folder missing)"); continue; }
                    if (seen.Add(g.Id)) r.Add(g);
                }
                catch (Exception ex) { Log("epic manifest " + f + ": " + ex.Message); }
            }
        }
        catch { }
        return r;
    }

    // ================= Xbox / Game Pass (GDK games): <package root>\MicrosoftGame.config
    // package family name = Identity Name + "_" + publisher id (13 chars: Crockford base32 of the first 8 bytes of SHA-256 over the UTF-16LE publisher)
    public static string PublisherId(string publisher)
    {
        const string abc = "0123456789abcdefghjkmnpqrstvwxyz";
        byte[] h; using (var sha = System.Security.Cryptography.SHA256.Create()) h = sha.ComputeHash(Encoding.Unicode.GetBytes(publisher ?? ""));
        ulong v = 0; for (int i = 0; i < 8; i++) v = (v << 8) | h[i];
        var sb = new StringBuilder();
        for (int i = 0; i < 13; i++) { int shift = 59 - i * 5; int idx = shift >= 0 ? (int)((v >> shift) & 31) : (int)((v << 1) & 31); sb.Append(abc[idx]); }
        return sb.ToString();
    }
    public static GameInfo ParseMicrosoftGameConfig(string xml, string contentDir, string fallbackName)
    {
        var doc = new System.Xml.XmlDocument(); doc.XmlResolver = null; doc.LoadXml(xml);
        var game = doc.DocumentElement; if (game == null || !string.Equals(game.LocalName, "Game", StringComparison.OrdinalIgnoreCase)) return null;
        System.Xml.XmlElement ident = null, vis = null; var exes = new List<System.Xml.XmlElement>(); string storeId = null;
        foreach (System.Xml.XmlNode n in game.ChildNodes)
        {
            var e = n as System.Xml.XmlElement; if (e == null) continue;
            if (e.LocalName == "Identity") ident = e;
            else if (e.LocalName == "ShellVisuals") vis = e;
            else if (e.LocalName == "StoreId") storeId = e.InnerText.Trim();
            else if (e.LocalName == "ExecutableList") foreach (System.Xml.XmlNode x in e.ChildNodes) { var xe = x as System.Xml.XmlElement; if (xe != null && xe.LocalName == "Executable") exes.Add(xe); }
        }
        if (ident == null) return null;
        string idName = ident.GetAttribute("Name"), pub = ident.GetAttribute("Publisher");
        if (string.IsNullOrEmpty(idName) || string.IsNullOrEmpty(pub)) return null;
        string pfn = idName + "_" + PublisherId(pub);
        string name = vis != null ? vis.GetAttribute("DefaultDisplayName") : null;
        if (string.IsNullOrEmpty(name) || name.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase)) name = fallbackName;
        if (string.IsNullOrEmpty(name)) name = idName;
        var g = new GameInfo { Launcher = "Xbox", Id = pfn, Key = "xbox:" + pfn, Name = name, InstallDir = Norm(contentDir), StoreId = storeId };
        string appId = "Game";
        if (exes.Count > 0)
        {
            var first = exes[0]; if (!string.IsNullOrEmpty(first.GetAttribute("Id"))) appId = first.GetAttribute("Id");
            foreach (var x in exes) { var en = x.GetAttribute("Name"); if (!string.IsNullOrEmpty(en)) { var fn = en.Replace('\\', '/').Split('/').Last().ToLowerInvariant(); if (!g.ExeNames.Contains(fn)) g.ExeNames.Add(fn); } }
            var n0 = first.GetAttribute("Name"); if (!string.IsNullOrEmpty(n0) && !string.IsNullOrEmpty(contentDir)) g.Exe = Path.Combine(contentDir, n0.Replace('/', '\\'));
        }
        g.LaunchUri = "shell:AppsFolder\\" + pfn + "!" + appId;
        if (!string.IsNullOrEmpty(storeId)) g.StoreUri = "ms-windows-store://pdp/?ProductId=" + storeId;
        g.UninstallUri = "ms-settings:appsfeatures";
        if (vis != null && !string.IsNullOrEmpty(contentDir))
        {
            Func<string, string> art = a => { var v = vis.GetAttribute(a); if (string.IsNullOrEmpty(v)) return null; var p = Path.Combine(contentDir, v.Replace('\\', Path.DirectorySeparatorChar)); return File.Exists(p) ? p : null; };
            g.ArtPortrait = art("Square480x480Logo") ?? art("Square150x150Logo") ?? art("StoreLogo");
            g.ArtHero = art("SplashScreenImage");
        }
        g.InstalledUnix = CreatedUnix(contentDir);
        return g;
    }
    // XboxGames folders on every fixed drive (<d>:\XboxGames\<game>\Content) plus extra package roots (from the AppModel repository in the registry)
    public static List<GameInfo> ScanXbox(IEnumerable<string> xboxGamesRoots, IEnumerable<string> packageRoots)
    {
        var r = new List<GameInfo>(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var dirs = new List<KeyValuePair<string, string>>();
        foreach (var root in xboxGamesRoots ?? new string[0])
        {
            try { if (!Directory.Exists(root)) continue; foreach (var d in Directory.GetDirectories(root)) { dirs.Add(new KeyValuePair<string, string>(Path.Combine(d, "Content"), Path.GetFileName(d))); dirs.Add(new KeyValuePair<string, string>(d, Path.GetFileName(d))); } }
            catch { }
        }
        foreach (var p in packageRoots ?? new string[0]) dirs.Add(new KeyValuePair<string, string>(p, null));
        foreach (var kv in dirs)
        {
            try
            {
                var cfg = Path.Combine(kv.Key, "MicrosoftGame.config"); if (!File.Exists(cfg)) continue;
                var g = ParseMicrosoftGameConfig(File.ReadAllText(cfg), kv.Key, kv.Value);
                if (g != null && seen.Add(g.Id)) r.Add(g);
            }
            catch (Exception ex) { Log("xbox " + kv.Key + ": " + ex.Message); }
        }
        return r;
    }

    // ================= cache file (DeskPods' own <data>\games\games.json)
    static readonly string[] Fields = { "Key", "Launcher", "Id", "Name", "InstallDir", "Exe", "LaunchUri", "StoreUri", "VerifyUri", "UninstallUri", "LibraryUri", "ScreenshotsDir", "ArtPortrait", "ArtHero", "ArtLogo", "ArtHeader", "ArtIcon", "Tile", "Namespace", "CatalogId", "StoreId" };
    public static string ToJson(List<GameInfo> games)
    {
        var sb = new StringBuilder("[");
        for (int i = 0; i < games.Count; i++)
        {
            var g = games[i]; if (i > 0) sb.Append(',');
            sb.Append('{');
            foreach (var f in Fields) { var fi = typeof(GameInfo).GetField(f); sb.Append(MiniJson.Quote(f)).Append(':').Append(MiniJson.Quote((string)fi.GetValue(g))).Append(','); }
            sb.Append("\"SizeBytes\":").Append(g.SizeBytes.ToString(CultureInfo.InvariantCulture)).Append(",\"InstalledUnix\":").Append(g.InstalledUnix.ToString(CultureInfo.InvariantCulture))
              .Append(",\"UpdatedUnix\":").Append(g.UpdatedUnix.ToString(CultureInfo.InvariantCulture)).Append(",\"LauncherMinutes\":").Append(g.LauncherMinutes.ToString(CultureInfo.InvariantCulture))
              .Append(",\"LauncherLastPlayed\":").Append(g.LauncherLastPlayed.ToString(CultureInfo.InvariantCulture)).Append(",\"ExeNames\":[").Append(string.Join(",", g.ExeNames.Select(x => MiniJson.Quote(x)).ToArray())).Append("]}");
        }
        return sb.Append(']').ToString();
    }
    public static List<GameInfo> FromJson(string json) { return FromObjects(MiniJson.Parse(json) as List<object>); }
    public static List<GameInfo> FromObjects(List<object> l)
    {
        var r = new List<GameInfo>(); if (l == null) return r;
        foreach (var o in l)
        {
            var d = o as Dictionary<string, object>; if (d == null) continue;
            var g = new GameInfo();
            foreach (var f in Fields) typeof(GameInfo).GetField(f).SetValue(g, MiniJson.Get(d, f));
            g.SizeBytes = MiniJson.GetLong(d, "SizeBytes", 0); g.InstalledUnix = MiniJson.GetLong(d, "InstalledUnix", 0); g.UpdatedUnix = MiniJson.GetLong(d, "UpdatedUnix", 0);
            g.LauncherMinutes = MiniJson.GetLong(d, "LauncherMinutes", -1); g.LauncherLastPlayed = MiniJson.GetLong(d, "LauncherLastPlayed", 0);
            object ex; if (d.TryGetValue("ExeNames", out ex) && ex is List<object>) g.ExeNames = ((List<object>)ex).Select(x => Convert.ToString(x)).ToList();
            if (!string.IsNullOrEmpty(g.Key) && !string.IsNullOrEmpty(g.Name)) r.Add(g);
        }
        return r;
    }
    // ================= other launchers, from the Windows "installed apps" list (Uninstall registry keys): Rockstar, Ubisoft, EA, GOG, Battle.net, Riot
    static readonly string[] NotAGameName = { "launcher", "anti-cheat", "anticheat", "sdk", "redistributable", "redist", "social club", "prerequisite", "online services", "vanguard", "connect", "ea app", "desktop", "galaxy", "battle.net", "riot client", "overlay", "updater", "uninstall", "runtime", "driver", "toolkit", "service" };
    public static string LauncherOfPublisher(UninstallEntry u)
    {
        string pub = u.Publisher ?? "", key = u.Key ?? "";
        if (pub.IndexOf("Rockstar Games", StringComparison.OrdinalIgnoreCase) >= 0) return "Rockstar";
        if (key.StartsWith("Uplay Install ", StringComparison.OrdinalIgnoreCase)) return "Ubisoft";
        if (pub.IndexOf("Electronic Arts", StringComparison.OrdinalIgnoreCase) >= 0) return "EA";
        if (pub.IndexOf("GOG", StringComparison.OrdinalIgnoreCase) >= 0 || key.EndsWith("_is1", StringComparison.OrdinalIgnoreCase) && (u.Location ?? "").IndexOf("GOG Games", StringComparison.OrdinalIgnoreCase) >= 0) return "GOG";
        if (pub.IndexOf("Blizzard", StringComparison.OrdinalIgnoreCase) >= 0) return "Battle.net";
        if (key.StartsWith("Riot Game ", StringComparison.OrdinalIgnoreCase)) return "Riot";
        return null;
    }
    public static string CleanExe(string icon)
    {
        if (string.IsNullOrEmpty(icon)) return null;
        string s = icon.Trim(); int comma = s.LastIndexOf(','); if (comma > 2 && s.Substring(comma + 1).Trim().TrimStart('-').All(char.IsDigit)) s = s.Substring(0, comma);
        s = s.Trim().Trim('"').Trim();
        return s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? s : null;
    }
    public static GameInfo ParseUninstallEntry(UninstallEntry u)
    {
        if (u == null || string.IsNullOrEmpty(u.Name)) return null;
        string launcher = LauncherOfPublisher(u); if (launcher == null) return null;
        string lname = u.Name.ToLowerInvariant();
        if (launcher != "Riot" && NotAGameName.Any(x => lname.Contains(x))) return null;
        if ((u.Key ?? "").StartsWith("Steam App ", StringComparison.OrdinalIgnoreCase)) return null;
        string exe = CleanExe(u.Icon), dir = Norm(u.Location);
        if (exe != null && !File.Exists(exe)) exe = null;
        if (string.IsNullOrEmpty(dir) && exe != null) dir = Norm(Path.GetDirectoryName(exe));
        if (exe != null && Path.GetFileName(exe).ToLowerInvariant().StartsWith("unins")) exe = null;
        string launch = null;
        if (launcher == "Ubisoft") launch = "uplay://launch/" + u.Key.Substring("Uplay Install ".Length).Trim() + "/0";
        else if (launcher == "Riot")
        {   // "...RiotClientServices.exe" --uninstall-product=valorant --uninstall-patchline=live
            var us = u.UninstallString ?? "";
            if (us.IndexOf("--uninstall-product=", StringComparison.OrdinalIgnoreCase) < 0 || us.IndexOf("riot_client", StringComparison.OrdinalIgnoreCase) >= 0) return null;
            launch = us.Replace("--uninstall-product=", "--launch-product=").Replace("--uninstall-patchline=", "--launch-patchline=");
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;
        }
        else launch = exe;
        if (string.IsNullOrEmpty(launch)) return null;
        if (launcher != "Ubisoft" && launcher != "Riot" && (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))) return null;
        var g = new GameInfo { Launcher = launcher, Name = u.Name.Trim(), InstallDir = dir, Exe = exe, LaunchUri = launch, ArtIcon = exe };
        g.Id = StableId((u.Key ?? u.Name).ToLowerInvariant());
        g.Key = launcher.ToLowerInvariant().Replace(".", "") + ":" + g.Id;
        g.InstalledUnix = CreatedUnix(dir);
        if (exe != null) g.ExeNames.Add(Path.GetFileName(exe).ToLowerInvariant());
        return g;
    }
    public static List<GameInfo> ScanUninstall(IEnumerable<UninstallEntry> entries, IList<GameInfo> already)
    {
        var r = new List<GameInfo>(); if (entries == null) return r;
        var dirs = new HashSet<string>((already ?? new List<GameInfo>()).Where(x => !string.IsNullOrEmpty(x.InstallDir)).Select(x => Norm(x.InstallDir).ToLowerInvariant()));
        var names = new HashSet<string>((already ?? new List<GameInfo>()).Select(x => (x.Name ?? "").Trim().ToLowerInvariant()));
        var keys = new HashSet<string>();
        // Rockstar games start through the Rockstar Games Launcher ("Launcher.exe" -launchTitleInFolder "<game folder>"), like its own shortcuts
        string rsl = null;
        foreach (var u in entries) if (u != null && u.Name != null && u.Name.Trim().StartsWith("Rockstar Games Launcher", StringComparison.OrdinalIgnoreCase)) { var x = CleanExe(u.Icon); if (x != null && File.Exists(x)) rsl = x; }
        foreach (var u in entries)
        {
            try
            {
                var g = ParseUninstallEntry(u); if (g == null) continue;
                if (g.Launcher == "Rockstar" && rsl != null && !string.IsNullOrEmpty(g.InstallDir)) g.LaunchUri = "\"" + rsl + "\" -launchTitleInFolder \"" + g.InstallDir + "\"";
                if (!string.IsNullOrEmpty(g.InstallDir) && dirs.Contains(g.InstallDir.ToLowerInvariant())) continue;   // the same game is already listed by Steam / Epic / Xbox
                if (names.Contains(g.Name.ToLowerInvariant()) || !keys.Add(g.Key)) continue;
                if (!string.IsNullOrEmpty(g.InstallDir)) dirs.Add(g.InstallDir.ToLowerInvariant());
                r.Add(g);
            }
            catch (Exception ex) { Log("installed app " + u.Key + ": " + ex.Message); }
        }
        return r;
    }
    // Steam writes a big .ico for each game it installs ("Steam App <id>" DisplayIcon -> Steam\steam\games\<hash>.ico): the best icon when there is no cover art
    public static void ApplySteamIcons(IEnumerable<GameInfo> games, IEnumerable<UninstallEntry> entries)
    {
        if (entries == null) return;
        var map = new Dictionary<string, string>();
        foreach (var u in entries)
        {
            if (u == null || u.Key == null || !u.Key.StartsWith("Steam App ", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(u.Icon)) continue;
            string ico = u.Icon.Trim().Trim('"'); int comma = ico.LastIndexOf(','); if (comma > 2 && !ico.EndsWith(".ico", StringComparison.OrdinalIgnoreCase)) ico = ico.Substring(0, comma).Trim('"');
            if (File.Exists(ico)) map[u.Key.Substring("Steam App ".Length).Trim()] = ico;
        }
        foreach (var g in games) { string f; if (g.Launcher == "Steam" && map.TryGetValue(g.Id ?? "", out f)) g.ArtIcon = f; }
    }

    // ================= games the user added by hand (an .exe, a shortcut or an internet shortcut). Kept in DeskPods' own choices.json.
    public static string StableId(string s)
    {
        ulong h = 14695981039346656037UL; foreach (var ch in s ?? "") { h ^= ch; h *= 1099511628211UL; }
        return h.ToString("x16", CultureInfo.InvariantCulture);
    }
    public static GameInfo ManualGame(string launchPath, string exe, string name)
    {
        if (string.IsNullOrEmpty(launchPath)) return null;
        var g = new GameInfo { Launcher = "Manual", LaunchUri = launchPath, Exe = string.IsNullOrEmpty(exe) ? null : exe };
        g.Id = StableId(launchPath.ToLowerInvariant()); g.Key = "manual:" + g.Id;
        g.Name = !string.IsNullOrEmpty(name) ? name.Trim() : Path.GetFileNameWithoutExtension(launchPath);
        if (g.Exe != null) { g.InstallDir = Norm(Path.GetDirectoryName(g.Exe)); g.ExeNames.Add(Path.GetFileName(g.Exe).ToLowerInvariant()); g.ArtIcon = g.Exe; }
        g.InstalledUnix = Unix(DateTime.UtcNow);
        return g;
    }
    public static string Signature(List<GameInfo> games) { return string.Join("|", games.OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key + "~" + g.Name + "~" + g.Tile + "~" + g.ArtPortrait + "~" + g.ArtHeader + "~" + g.LauncherMinutes + "~" + g.LauncherLastPlayed + "~" + g.SizeBytes).ToArray()); }
    // a Steam game with no saved launcher value gets the fallback tracker: its exe names come from the top two folder levels of the install dir
    static readonly string[] NotGameExe = { "unins", "crash", "setup", "redist", "vc_redist", "vcredist", "dxsetup", "dotnet", "directx", "unitycrashhandler", "ue4prereq", "easyanticheat", "battleye", "report", "updater", "launcherpatcher", "cefprocess", "helper" };
    public static List<string> GuessExeNames(string installDir)
    {
        var r = new List<string>();
        try
        {
            if (string.IsNullOrEmpty(installDir) || !Directory.Exists(installDir)) return r;
            var files = Directory.GetFiles(installDir, "*.exe").ToList();
            foreach (var d in Directory.GetDirectories(installDir)) { try { files.AddRange(Directory.GetFiles(d, "*.exe")); } catch { } if (files.Count > 60) break; }
            foreach (var f in files)
            {
                var n = Path.GetFileName(f).ToLowerInvariant();
                if (NotGameExe.Any(x => n.Contains(x))) continue;
                if (!r.Contains(n)) r.Add(n);
                if (r.Count >= 12) break;
            }
        }
        catch { }
        return r;
    }
}

// ---- DeskPods' own fallback playtime: used ONLY when the launcher has no saved value (Epic, Xbox, a Steam game without localconfig data).
public class PlayRecord { public long Seconds; public long LastPlayed; }
public class PlayTracker
{
    public readonly Dictionary<string, PlayRecord> Records = new Dictionary<string, PlayRecord>(StringComparer.Ordinal);
    readonly Dictionary<string, DateTime> lastSeen = new Dictionary<string, DateTime>(StringComparer.Ordinal);
    public TimeSpan MaxGap = TimeSpan.FromMinutes(5);   // a longer gap between two ticks (sleep / hibernate) is not counted as play time
    public IEnumerable<string> Running { get { return lastSeen.Keys; } }
    public PlayRecord Get(string key) { lock (Records) { PlayRecord r; return key != null && Records.TryGetValue(key, out r) ? new PlayRecord { Seconds = r.Seconds, LastPlayed = r.LastPlayed } : null; } }
    // one poll: running = keys of the tracked games whose process is up now. Returns true when the saved data changed.
    public bool Tick(DateTime nowUtc, IEnumerable<string> running) { lock (Records) return TickCore(nowUtc, running); }
    bool TickCore(DateTime nowUtc, IEnumerable<string> running)
    {
        bool changed = false; var now = new HashSet<string>(running ?? new string[0], StringComparer.Ordinal);
        foreach (var k in now)
        {
            PlayRecord r; if (!Records.TryGetValue(k, out r)) { r = new PlayRecord(); Records[k] = r; }
            DateTime prev;
            if (lastSeen.TryGetValue(k, out prev))
            {
                var d = nowUtc - prev;
                if (d > TimeSpan.Zero && d <= MaxGap) r.Seconds += (long)d.TotalSeconds;
            }
            r.LastPlayed = GameScan.Unix(nowUtc); changed = true;
            lastSeen[k] = nowUtc;
        }
        foreach (var k in lastSeen.Keys.ToList()) if (!now.Contains(k)) lastSeen.Remove(k);
        return changed;
    }
    public void Clear() { lock (Records) { Records.Clear(); lastSeen.Clear(); } }
    public int Count { get { lock (Records) return Records.Count; } }
    public string ToJson() { lock (Records) return ToJsonCore(); }
    string ToJsonCore()
    {
        var sb = new StringBuilder("{"); bool first = true;
        foreach (var kv in Records.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            if (!first) sb.Append(','); first = false;
            sb.Append(MiniJson.Quote(kv.Key)).Append(":{\"s\":").Append(kv.Value.Seconds.ToString(CultureInfo.InvariantCulture)).Append(",\"l\":").Append(kv.Value.LastPlayed.ToString(CultureInfo.InvariantCulture)).Append('}');
        }
        return sb.Append('}').ToString();
    }
    public void Load(string json) { lock (Records) LoadCore(json); }
    void LoadCore(string json)
    {
        Records.Clear(); var d = MiniJson.Parse(json) as Dictionary<string, object>; if (d == null) return;
        foreach (var kv in d) { var v = kv.Value as Dictionary<string, object>; if (v == null) continue; Records[kv.Key] = new PlayRecord { Seconds = Math.Max(0, MiniJson.GetLong(v, "s", 0)), LastPlayed = Math.Max(0, MiniJson.GetLong(v, "l", 0)) }; }
    }
}

// ---- what the details window shows: the launcher's value first, DeskPods' own tracker only when the launcher has none
public class GameStats
{
    public long Minutes = -1; public long LastPlayed; public bool MinutesFromLauncher, LastFromLauncher;
    public static GameStats Resolve(GameInfo g, PlayRecord tracked)
    {
        var s = new GameStats();
        if (g != null && g.LauncherMinutes >= 0) { s.Minutes = g.LauncherMinutes; s.MinutesFromLauncher = true; }
        else if (tracked != null) s.Minutes = tracked.Seconds / 60;
        if (g != null && g.LauncherLastPlayed > 0) { s.LastPlayed = g.LauncherLastPlayed; s.LastFromLauncher = true; }
        else if (tracked != null && tracked.LastPlayed > 0) s.LastPlayed = tracked.LastPlayed;
        return s;
    }
    // a game needs the fallback tracker when the launcher gives neither playtime nor last played
    public static bool NeedsTracker(GameInfo g) { return g != null && g.LauncherMinutes < 0 && g.LauncherLastPlayed <= 0; }
}

// ---- process matching for the tracker (pure): a process counts for a game when its file name is one of the game's exe names
// and, when the full path is known, it lives under the game's install folder
public static class GameProc
{
    public static List<string> Match(IList<GameInfo> tracked, IEnumerable<KeyValuePair<string, string>> procs)   // procs: name.exe (lower) -> full path or null
    {
        var r = new List<string>(); if (tracked == null || procs == null) return r;
        var list = procs.ToList();
        foreach (var g in tracked)
        {
            if (g == null || g.ExeNames == null || g.ExeNames.Count == 0) continue;
            string dir = (g.InstallDir ?? "").TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            foreach (var p in list)
            {
                if (!g.ExeNames.Contains((p.Key ?? "").ToLowerInvariant())) continue;
                if (!string.IsNullOrEmpty(p.Value) && dir.Length > 1 && !p.Value.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) continue;
                r.Add(g.Key); break;
            }
        }
        return r;
    }
}

// ---- formatting (language-neutral parts; the words come from the caller's translator)
public static class GameFmt
{
    public static string Relative(long unix, DateTime nowUtc, Func<string, string> tr)
    {
        if (unix <= 0) return null;
        var then = GameScan.FromUnix(unix).ToLocalTime().Date; var today = nowUtc.ToLocalTime().Date;
        int days = (int)Math.Round((today - then).TotalDays);
        if (days <= 0) return tr("היום");
        if (days == 1) return tr("אתמול");
        if (days < 31) return string.Format(tr("לפני {0} ימים"), days);
        if (days < 365) return string.Format(tr("לפני {0} חודשים"), Math.Max(1, days / 30));
        return tr("לפני יותר משנה");
    }
    public static string Playtime(long minutes, Func<string, string> tr)
    {
        if (minutes < 0) return null;
        if (minutes == 0) return tr("עוד לא שוחק");
        if (minutes < 60) return string.Format(tr("{0} דקות"), minutes);
        double h = minutes / 60.0;
        return string.Format(tr("{0} שעות"), h < 10 ? h.ToString("0.#", CultureInfo.CurrentCulture) : Math.Round(h, MidpointRounding.AwayFromZero).ToString("N0", CultureInfo.CurrentCulture));
    }
    public static string Size(long bytes)
    {
        if (bytes <= 0) return null;
        double gb = bytes / 1073741824.0;
        if (gb >= 1) return gb.ToString(gb < 10 ? "0.0" : "N0", CultureInfo.CurrentCulture) + " GB";
        return (bytes / 1048576.0).ToString("N0", CultureInfo.CurrentCulture) + " MB";
    }
}

// ---- where to look (filled from the registry / drives on Windows, or a fixture tree in the selftest)
public class GameSources
{
    public string SteamRoot;                 // HKCU\Software\Valve\Steam SteamPath
    public string EpicManifests;             // C:\ProgramData\Epic\EpicGamesLauncher\Data\Manifests
    public List<string> XboxRoots = new List<string>();     // <d>:\XboxGames
    public List<string> PackageRoots = new List<string>();  // package install folders that may hold a MicrosoftGame.config
    public List<UninstallEntry> Uninstall = new List<UninstallEntry>();   // Windows' installed-apps list (other launchers, Steam's game icons)
}
public class UninstallEntry { public string Key, Name, Publisher, Location, Icon, UninstallString; }

// ---- the user's own choices for the Games folder: hidden games + games added by hand (<data>\games\choices.json, removed with everything else when the feature is turned off)
public class GameChoices
{
    public readonly HashSet<string> Hidden = new HashSet<string>(StringComparer.Ordinal);
    public readonly List<GameInfo> Manual = new List<GameInfo>();
    public string Sort = GameSort.ByName;   // the folder's order ("name" | "recent")
    public string ToJson()
    {
        return "{\"hidden\":[" + string.Join(",", Hidden.OrderBy(x => x, StringComparer.Ordinal).Select(x => MiniJson.Quote(x)).ToArray()) + "],\"manual\":" + GameScan.ToJson(Manual) + ",\"sort\":" + MiniJson.Quote(GameSort.Norm(Sort)) + "}";
    }
    public static GameChoices FromJson(string json)
    {
        var c = new GameChoices(); var d = MiniJson.Parse(json) as Dictionary<string, object>; if (d == null) return c;
        object h; if (d.TryGetValue("hidden", out h) && h is List<object>) foreach (var x in (List<object>)h) { var k = Convert.ToString(x); if (!string.IsNullOrEmpty(k)) c.Hidden.Add(k); }
        object so; if (d.TryGetValue("sort", out so)) c.Sort = GameSort.Norm(Convert.ToString(so));
        object m; if (d.TryGetValue("manual", out m) && m is List<object>) foreach (var g in GameScan.FromObjects((List<object>)m)) if (g.Key.StartsWith("manual:", StringComparison.Ordinal)) c.Manual.Add(g);
        return c;
    }
}

// ---- the Games folder's order (pure): by name A-Z, or most recently played first (the same last-played value the details window shows:
// the launcher's first, DeskPods' own tracker as the fallback); games never played go last, by name
public static class GameSort
{
    public const string ByName = "name", Recent = "recent";
    public static string Norm(string m) { return m == Recent ? Recent : ByName; }
    public static long LastOf(GameInfo g, PlayRecord tracked) { return GameStats.Resolve(g, tracked).LastPlayed; }
    public static List<GameInfo> Apply(IEnumerable<GameInfo> list, string mode, Func<string, PlayRecord> tracked)
    {
        var l = (list ?? new GameInfo[0]).Where(x => x != null).ToList();
        var byName = l.OrderBy(x => x.Name ?? "", StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.Key, StringComparer.Ordinal);
        if (Norm(mode) != Recent) return byName.ToList();
        Func<GameInfo, long> last = g => { PlayRecord r = null; try { r = tracked == null ? null : tracked(g.Key); } catch { } return LastOf(g, r); };
        return byName.OrderBy(x => last(x) > 0 ? 0 : 1).ThenByDescending(x => last(x)).ToList();   // stable: same day / never played keep A-Z
    }
}

// ---- Game Mode (pure parts): which running program is a game, and when DeskPods goes quiet / wakes up again
public static class GameModeMatch
{
    // a running program is a game from the Games folder when it IS the game's exe, or lives inside the game's own install folder
    // (never a drive root or a shared parent such as "C:\Program Files")
    public static string Match(IList<GameInfo> games, string procPath)
    {
        if (games == null || string.IsNullOrEmpty(procPath)) return null;
        string pp = procPath.Replace('/', '\\');
        foreach (var g in games)
        {
            if (g == null) continue;
            if (!string.IsNullOrEmpty(g.Exe) && string.Equals(g.Exe.Replace('/', '\\'), pp, StringComparison.OrdinalIgnoreCase)) return g.Key;
            string dir = (g.InstallDir ?? "").Replace('/', '\\').TrimEnd('\\');
            if (!DeepEnough(dir)) continue;
            if (pp.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase)) return g.Key;
        }
        return null;
    }
    static readonly string[] Shared = { "program files", "program files (x86)", "windows", "users", "programdata", "games", "steamlibrary", "xboxgames", "epic games" };
    public static bool DeepEnough(string dir)
    {
        if (string.IsNullOrEmpty(dir)) return false;
        var parts = dir.Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return false;   // "D:" or "D:\" alone
        if (parts.Length == 2 && Shared.Contains(parts[1].ToLowerInvariant())) return false;
        string last = parts[parts.Length - 1].ToLowerInvariant();
        return last != "common" && last != "steamapps";
    }
}
public class GameModeState
{
    public bool Active { get; private set; }
    public string Game { get; private set; }
    DateTime pendingUntil = DateTime.MinValue; string pendingKey;
    public TimeSpan LaunchWindow = TimeSpan.FromSeconds(120);
    // a game was started from the Games folder: watch closely for its process for a while (launchers take time)
    public void Launched(string key, DateTime now) { pendingKey = key; pendingUntil = now + LaunchWindow; }
    public bool WatchingLaunch(DateTime now) { return pendingKey != null && now < pendingUntil; }
    // one look at what runs: the keys of games whose program is running now. Returns +1 = go quiet, -1 = wake up, 0 = no change.
    public int Update(IEnumerable<string> runningGames, DateTime now)
    {
        var run = (runningGames ?? new string[0]).Where(x => x != null).ToList();
        if (!Active)
        {
            if (run.Count == 0) return 0;
            Active = true; Game = run.Contains(pendingKey) ? pendingKey : run[0]; pendingKey = null; return 1;
        }
        if (run.Count > 0) { if (!run.Contains(Game)) Game = run[0]; return 0; }
        Active = false; Game = null; return -1;
    }
    public void Reset() { Active = false; Game = null; pendingKey = null; }
}

// ---- the Games folder engine: on / off, scanning, watchers, the fallback tracker and DeskPods' own cache folder (<data>\games).
// Off = nothing runs and nothing of it stays on disk; on again = everything is rebuilt from scratch. Thread-safe; UI-free.
public class GamesEngine
{
    public readonly string DataDir;                       // DeskPods' own folder, deleted completely when the feature is turned off
    public Func<GameSources> Sources = delegate { return new GameSources(); };
    public Func<IEnumerable<KeyValuePair<string, string>>> ProcessLister = delegate { return new KeyValuePair<string, string>[0]; };
    public Action<GameInfo, GamesEngine> Decorate;        // optional (UI side): tiles / art cache, runs on the scan thread
    public Action<List<GameInfo>, GamesEngine> AfterDecorate;   // optional (UI side): e.g. removes tiles no game uses any more
    public event Action<List<GameInfo>> Changed;          // raised off the UI thread; null = the feature was turned off
    public int TrackerIntervalMs = 30000, WatchDebounceMs = 2500;
    readonly object gate = new object(), scanLock = new object();
    volatile bool enabled; int gen; List<GameInfo> games = new List<GameInfo>(), all = new List<GameInfo>(); string lastSig;
    GameChoices choices = new GameChoices();
    readonly List<FileSystemWatcher> watchers = new List<FileSystemWatcher>();
    System.Threading.Timer tracker, debounce; DateTime lastScanUtc = DateTime.MinValue;
    public readonly PlayTracker Play = new PlayTracker();
    public GamesEngine(string dataDir) { DataDir = dataDir; }
    public bool Enabled { get { return enabled; } }
    public int WatcherCount { get { lock (gate) return watchers.Count; } }
    public bool TrackerRunning { get { lock (gate) return tracker != null; } }
    public List<GameInfo> Games { get { lock (gate) return games.ToList(); } }          // what the folder shows (hidden games left out)
    public List<GameInfo> AllGames { get { lock (gate) return all.ToList(); } }         // detected + added by hand, hidden ones included (Settings list)
    public bool IsHidden(string key) { lock (gate) return key != null && choices.Hidden.Contains(key); }
    public int HiddenCount { get { lock (gate) return choices.Hidden.Count; } }
    public int ManualCount { get { lock (gate) return choices.Manual.Count; } }
    public string ChoicesFile { get { return Path.Combine(DataDir, "choices.json"); } }
    public int Generation { get { return gen; } }
    public bool IsCurrent(int g) { return enabled && g == gen; }
    public string CacheFile { get { return Path.Combine(DataDir, "games.json"); } }
    public string PlayFile { get { return Path.Combine(DataDir, "playtime.json"); } }
    public GameInfo Find(string key) { lock (gate) return all.FirstOrDefault(x => x.Key == key) ?? games.FirstOrDefault(x => x.Key == key); }
    List<GameInfo> VisibleOf(List<GameInfo> list) { return GameSort.Apply(list.Where(x => !choices.Hidden.Contains(x.Key)), choices.Sort, k => Play.Get(k)); }
    public string SortMode { get { lock (gate) return GameSort.Norm(choices.Sort); } }
    // the folder's order: saved with the user's other Games choices (kept across rescans, wiped when the feature is turned off)
    public bool SetSort(string mode)
    {
        mode = GameSort.Norm(mode);
        lock (scanLock)
        {
            lock (gate) { if (!enabled) return false; if (choices.Sort == mode) return true; choices.Sort = mode; }
            SaveChoices();
        }
        Publish(); return true;
    }
    // something changed when games were last played (tracker tick, a game just closed): re-sort the folder live
    public void Resort() { if (enabled && SortMode == GameSort.Recent) Publish(); }
    void SaveChoices() { try { Directory.CreateDirectory(DataDir); Store.WriteAtomic(ChoicesFile, choices.ToJson());   /* v0.13.6 one-step save */ } catch { } }
    void Publish()
    {
        List<GameInfo> vis;
        lock (gate) { if (!enabled) return; games = VisibleOf(all); vis = games.ToList(); lastSig = null; }
        var h = Changed; if (h != null) { try { h(vis); } catch { } }
    }
    // hide / show a game in the folder (kept across rescans; wiped when the feature is turned off)
    public bool SetHidden(string key, bool hidden)
    {
        if (string.IsNullOrEmpty(key)) return false;
        lock (scanLock)
        {
            lock (gate) { if (!enabled) return false; if (hidden) choices.Hidden.Add(key); else choices.Hidden.Remove(key); }
            SaveChoices();
        }
        Publish(); return true;
    }
    // a game the scan did not find: shown right away, art / tile follow with the next scan
    public bool AddManual(GameInfo g)
    {
        if (g == null || string.IsNullOrEmpty(g.Key)) return false;
        lock (scanLock)
        {
            lock (gate)
            {
                if (!enabled || choices.Manual.Any(x => x.Key == g.Key)) return false;
                if (g.Exe != null && all.Any(x => x.Exe != null && string.Equals(x.Exe, g.Exe, StringComparison.OrdinalIgnoreCase))) { choices.Hidden.Remove(all.First(x => x.Exe != null && string.Equals(x.Exe, g.Exe, StringComparison.OrdinalIgnoreCase)).Key); }
                else { choices.Manual.Add(g); all.Add(g); all = all.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList(); }
                choices.Hidden.Remove(g.Key);
            }
            SaveChoices();
        }
        Publish(); RescanAsync(); return true;
    }
    public bool RemoveManual(string key)
    {
        bool ok;
        lock (scanLock)
        {
            lock (gate) { if (!enabled) return false; ok = choices.Manual.RemoveAll(x => x.Key == key) > 0; if (ok) { all.RemoveAll(x => x.Key == key); choices.Hidden.Remove(key); } }
            if (ok) SaveChoices();
        }
        if (ok) Publish(); return ok;
    }

    public void Enable(bool scanNow)
    {
        lock (gate) { if (enabled) return; enabled = true; gen++; }
        try { Directory.CreateDirectory(DataDir); } catch { }
        try { if (File.Exists(PlayFile)) Play.Load(File.ReadAllText(PlayFile, Encoding.UTF8)); } catch { }
        try { var ch = File.Exists(ChoicesFile) ? GameChoices.FromJson(File.ReadAllText(ChoicesFile, Encoding.UTF8)) : new GameChoices(); lock (gate) choices = ch; } catch { }
        try { if (File.Exists(CacheFile)) { var c = GameScan.FromJson(File.ReadAllText(CacheFile, Encoding.UTF8)); lock (gate) { all = c; games = VisibleOf(c); } } } catch { }
        if (scanNow) RescanAsync(); 
    }
    // Module off / deleted: stop scanning and hide the folder, but keep DeskPods' games data so turning the module back on restores it.
    public void HaltKeepData()
    {
        List<FileSystemWatcher> ws; System.Threading.Timer t1, t2;
        lock (gate)
        {
            enabled = false; gen++;
            ws = watchers.ToList(); watchers.Clear(); t1 = tracker; tracker = null; t2 = debounce; debounce = null;
            games = new List<GameInfo>(); all = new List<GameInfo>(); lastSig = null;
        }
        foreach (var w in ws) { try { w.EnableRaisingEvents = false; w.Dispose(); } catch { } }
        if (t1 != null) t1.Dispose(); if (t2 != null) t2.Dispose();
        var h = Changed; if (h != null) { try { h(null); } catch { } }
    }
    // off: stop everything at once, then remove DeskPods' own games data (never anything of the launchers or the games)
    public void Disable()
    {
        List<FileSystemWatcher> ws; System.Threading.Timer t1, t2;
        lock (gate)
        {
            enabled = false; gen++;
            ws = watchers.ToList(); watchers.Clear(); t1 = tracker; tracker = null; t2 = debounce; debounce = null;
            games = new List<GameInfo>(); all = new List<GameInfo>(); choices = new GameChoices(); lastSig = null; lastScanUtc = DateTime.MinValue;
        }
        foreach (var w in ws) { try { w.EnableRaisingEvents = false; w.Dispose(); } catch { } }
        if (t1 != null) t1.Dispose(); if (t2 != null) t2.Dispose();
        lock (scanLock) { Play.Clear(); DeleteOwnData(); }   // waits for a scan in flight (it stops at its next check)
        var h = Changed; if (h != null) { try { h(null); } catch { } }
    }
    void DeleteOwnData()
    {
        try
        {
            if (string.IsNullOrEmpty(DataDir) || !Directory.Exists(DataDir)) return;
            if (!string.Equals(Path.GetFileName(DataDir.TrimEnd('\\', '/')), "games", StringComparison.OrdinalIgnoreCase)) return;   // safety: only our own "games" folder
            for (int i = 0; i < 3 && Directory.Exists(DataDir); i++) { try { Directory.Delete(DataDir, true); } catch { System.Threading.Thread.Sleep(60); } }
        }
        catch { }
    }
    public void RescanAsync() { int g = gen; System.Threading.ThreadPool.QueueUserWorkItem(_ => Scan(g)); }
    public void RescanIfStale(TimeSpan age) { if (enabled && DateTime.UtcNow - lastScanUtc > age) RescanAsync(); }
    // synchronous scan (thread pool or selftest). Returns false when it was cancelled / the feature is off.
    public bool Scan(int g)
    {
        lock (scanLock)
        {
            if (!IsCurrent(g)) return false;
            GameSources src; try { src = Sources() ?? new GameSources(); } catch { src = new GameSources(); }
            var all = new List<GameInfo>();
            try { all.AddRange(GameScan.ScanSteam(src.SteamRoot)); } catch (Exception ex) { GameScan.Log("steam: " + ex.Message); }
            if (!IsCurrent(g)) return false;
            try { all.AddRange(GameScan.ScanEpic(src.EpicManifests)); } catch (Exception ex) { GameScan.Log("epic: " + ex.Message); }
            if (!IsCurrent(g)) return false;
            try { all.AddRange(GameScan.ScanXbox(src.XboxRoots, src.PackageRoots)); } catch (Exception ex) { GameScan.Log("xbox: " + ex.Message); }
            try { all.AddRange(GameScan.ScanUninstall(src.Uninstall, all)); } catch (Exception ex) { GameScan.Log("installed apps: " + ex.Message); }
            try { GameScan.ApplySteamIcons(all, src.Uninstall); } catch { }
            List<GameInfo> manual; lock (gate) manual = choices.Manual.ToList();
            foreach (var m in manual)
                if (!all.Any(x => x.Key == m.Key || (m.Exe != null && x.Exe != null && string.Equals(x.Exe, m.Exe, StringComparison.OrdinalIgnoreCase)))) all.Add(m);
            foreach (var x in all) if (x.ExeNames.Count == 0 && GameStats.NeedsTracker(x)) x.ExeNames = GameScan.GuessExeNames(x.InstallDir);
            all = all.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            if (Decorate != null) foreach (var x in all) { if (!IsCurrent(g)) return false; try { Decorate(x, this); } catch (Exception ex) { GameScan.Log("art " + x.Key + ": " + ex.Message); } }
            if (!IsCurrent(g)) return false;
            if (AfterDecorate != null) { try { AfterDecorate(all, this); } catch { } }
            string sig; bool changed; List<GameInfo> vis;
            lock (gate) { vis = VisibleOf(all); sig = GameScan.Signature(vis); changed = sig != lastSig; this.all = all; games = vis; lastSig = sig; lastScanUtc = DateTime.UtcNow; }
            try { Directory.CreateDirectory(DataDir); File.WriteAllText(CacheFile, GameScan.ToJson(all), new UTF8Encoding(false)); } catch { }
            RestartWatchers(src, g); UpdateTracker(g);
            if (changed) { var h = Changed; if (h != null) { try { h(vis); } catch { } } }
            return true;
        }
    }
    void RestartWatchers(GameSources src, int g)
    {
        var dirs = new List<KeyValuePair<string, string>>();
        try { foreach (var lib in GameScan.SteamLibraries(src.SteamRoot)) { var d = Path.Combine(lib, "steamapps"); if (Directory.Exists(d)) dirs.Add(new KeyValuePair<string, string>(d, "appmanifest_*.acf")); } } catch { }
        if (!string.IsNullOrEmpty(src.EpicManifests) && Directory.Exists(src.EpicManifests)) dirs.Add(new KeyValuePair<string, string>(src.EpicManifests, "*.item"));
        lock (gate)
        {
            if (!IsCurrent(g)) return;
            var want = new HashSet<string>(dirs.Select(x => x.Key + "|" + x.Value), StringComparer.OrdinalIgnoreCase);
            var have = new HashSet<string>(watchers.Select(w => w.Path + "|" + w.Filter), StringComparer.OrdinalIgnoreCase);
            if (want.SetEquals(have)) return;
            foreach (var w in watchers) { try { w.EnableRaisingEvents = false; w.Dispose(); } catch { } }
            watchers.Clear();
            foreach (var d in dirs)
            {
                try
                {
                    var w = new FileSystemWatcher(d.Key, d.Value) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite, IncludeSubdirectories = false };
                    FileSystemEventHandler on = (s, e) => Poke();
                    w.Created += on; w.Deleted += on; w.Changed += on; w.Renamed += (s, e) => Poke();
                    w.EnableRaisingEvents = !paused; watchers.Add(w);
                }
                catch { }
            }
        }
    }
    // Game Mode: the launcher watchers stay quiet while a game runs (one rescan when it ends catches up)
    volatile bool paused;
    public bool Paused { get { return paused; } }
    public void Pause(bool on)
    {
        paused = on;
        lock (gate) foreach (var w in watchers) { try { w.EnableRaisingEvents = !on; } catch { } }
        if (!on && enabled) RescanAsync();
    }
    // a launcher manifest changed (install / uninstall / update): rescan once things settle
    public void Poke()
    {
        lock (gate)
        {
            if (!enabled || paused) return;
            if (debounce == null) debounce = new System.Threading.Timer(_ => { if (enabled) RescanAsync(); }, null, WatchDebounceMs, System.Threading.Timeout.Infinite);
            else debounce.Change(WatchDebounceMs, System.Threading.Timeout.Infinite);
        }
    }
    public List<GameInfo> TrackedGames() { lock (gate) return games.Where(x => GameStats.NeedsTracker(x) && x.ExeNames.Count > 0).ToList(); }
    // the process monitor runs only while the feature is on AND at least one game has no launcher playtime
    void UpdateTracker(int g)
    {
        bool need = TrackedGames().Count > 0;
        lock (gate)
        {
            if (!IsCurrent(g)) return;
            if (need && tracker == null) tracker = new System.Threading.Timer(_ => TrackTick(), null, TrackerIntervalMs, TrackerIntervalMs);
            else if (!need && tracker != null) { tracker.Dispose(); tracker = null; }
        }
    }
    public void TrackTick() { TrackTick(DateTime.UtcNow); }
    public void TrackTick(DateTime nowUtc)
    {
        if (!enabled) return;
        try
        {
            var tg = TrackedGames(); if (tg.Count == 0) return;
            var running = GameProc.Match(tg, ProcessLister());
            bool ch;
            lock (scanLock)
            {
                if (!enabled) return;
                ch = Play.Tick(nowUtc, running);
                if (ch) { Directory.CreateDirectory(DataDir); Store.WriteAtomic(PlayFile, Play.ToJson());   /* v0.13.6 one-step save: play time survives a crash mid-save */ }
            }
            if (ch) Resort();
        }
        catch (Exception ex) { GameScan.Log("tracker: " + ex.Message); }
    }
}
