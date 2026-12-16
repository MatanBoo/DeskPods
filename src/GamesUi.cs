using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

// ---------------------------------------------------------------- Games folder: host integration, art tiles, launching and the game details window.
// The folder is virtual: it lives only in DeskPods (no Desktop directory, no shortcut), its items are launch entries ("deskpods-game:<key>").
static class GamesHost
{
    public const string Id = "deskpods-games";
    public const string Scheme = "deskpods-game:";
    public static bool IsGames(FolderCfg c) { return c != null && c.id == Id; }
    public static bool IsGamePath(string p) { return p != null && p.StartsWith(Scheme, StringComparison.Ordinal); }
    public static string KeyOf(string p) { return IsGamePath(p) ? p.Substring(Scheme.Length) : null; }
    public static string DataDir { get { return System.IO.Path.Combine(Store.Dir, "games"); } }
    public static readonly List<string> Diag = new List<string>();
    static GamesEngine engine; static HostApp host;
    public static bool HasEngine { get { return engine != null; } }
    public static GamesEngine Engine
    {
        get
        {
            if (engine == null)
            {
                engine = new GamesEngine(DataDir) { Sources = DetectSources, ProcessLister = ListProcesses, Decorate = Decorate, AfterDecorate = CleanTiles };
                GameScan.Log = s => { lock (Diag) { Diag.Add(s); if (Diag.Count > 200) Diag.RemoveAt(0); } };
            }
            return engine;
        }
    }

    // ---- host lifecycle
    public static void Attach(HostApp h)
    {
        host = h; var e = Engine;
        e.Changed += list => h.App.Dispatcher.BeginInvoke(new Action(() =>
        {
            try { if (list == null || !e.Enabled) h.SetGamesFolder(null); else h.SetGamesFolder(BuildCfg(list)); }
            catch (Exception ex) { Crash.Log("games folder", ex); }
        }));
        L.Changed += () => h.App.Dispatcher.BeginInvoke(new Action(() => { try { if (e.Enabled && h.HasGamesWidget) h.SetGamesFolder(BuildCfg(e.Games)); } catch { } }));   // the folder name follows the language
        if (!h.Settings.gamesFolder) return;
        // after the desktop is up and idle: cached list first (instant), then a fresh scan in the background
        h.App.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            try { e.Enable(false); var cached = e.Games; if (cached.Count > 0) h.SetGamesFolder(BuildCfg(cached)); e.RescanAsync(); }
            catch (Exception ex) { Crash.Log("games start", ex); }
        }));
    }
    // the Settings toggle / Welcome choice: on = rebuild from scratch, off = gone at once (folder, scanning, watchers, monitor, DeskPods' games data)
    public static void Apply(bool on)
    {
        try { var s = Store.LoadSettings(); if (s.gamesFolder != on) { s.gamesFolder = on; Store.SaveSettings(s); } } catch (Exception ex) { Crash.Log("games setting", ex); }
        if (host != null) host.Settings.gamesFolder = on;
        if (!on) { try { var s2 = Store.LoadSettings(); if (s2.gamesNoDetails || s2.gamesOnlineArt) { s2.gamesNoDetails = false; s2.gamesOnlineArt = false; Store.SaveSettings(s2); } if (host != null) { host.Settings.gamesNoDetails = false; host.Settings.gamesOnlineArt = false; } } catch { } }
        if (on)
        {
            if (host != null) { var e = Engine; e.Enable(false); e.RescanAsync(); }
            return;
        }
        Engine.Disable();
        try { GameMode.SettingChanged(); } catch { }
        DeleteSavedLook();
        GameDetailsWindow.CloseAll();
        if (host != null) host.SetGamesFolder(null);
    }
    // turning the feature off always asks first: it removes everything DeskPods collected for the folder (it can be turned on again any time)
    public static bool ConfirmOff(Window owner)
    {
        if (Glass.Offscreen) return true;
        try { return Dlg.Confirm(owner, L.T("לכבות את תיקיית המשחקים?"), L.T("הכיבוי מסיר את תיקיית המשחקים ומוחק מהמחשב את כל המידע ש-DeskPods אסף כדי לבנות אותה: רשימת המשחקים, התמונות, זמני המשחק שנמדדו, ומשחקים שהוספת או הסתרת. המשחקים עצמם וה-launchers לא נוגעים בהם. תמיד אפשר להפעיל שוב."), L.T("כבה ומחק"), L.T("ביטול"), true); }
        catch { return false; }
    }
    public static bool TurnOff(Window owner) { if (!ConfirmOff(owner)) return false; Apply(false); return true; }
    // a click on a game: the details window, or (when the user turned it off) the game right away
    public static void Open(string path)
    {
        bool noDetails = false; try { noDetails = host != null ? host.Settings.gamesNoDetails : Store.LoadSettings().gamesNoDetails; } catch { }
        if (noDetails) { var g = Find(path); if (g != null) Play(g); return; }
        ShowDetails(path);
    }
    // the folder's order: Settings and the right-click menu (a check mark on the current choice)
    public static string SortMode() { try { return HasEngine && engine.Enabled ? engine.SortMode : GameSort.ByName; } catch { return GameSort.ByName; } }
    public static void SetSort(string mode) { try { if (HasEngine && engine.Enabled) engine.SetSort(mode); } catch (Exception ex) { Crash.Log("games sort", ex); } }
    public static List<MItem> SortItems()
    {
        string cur = SortMode();
        return new List<MItem> {
            MItem.Separator(),
            new MItem(L.T("מיין לפי שם"), cur == GameSort.ByName ? "\uE73E" : "\uE8CB", () => SetSort(GameSort.ByName)),
            new MItem(L.T("מיין לפי משחק אחרון"), cur == GameSort.Recent ? "\uE73E" : "\uE81C", () => SetSort(GameSort.Recent)) };
    }
    public static void SetNoDetails(bool v) { if (host != null) host.Settings.gamesNoDetails = v; }
    // the user adds a game DeskPods didn't find: an .exe, a shortcut (.lnk) or an internet shortcut (.url, e.g. steam://...). Returns null when added, else a message.
    public static string AddFromFile(string file)
    {
        if (string.IsNullOrEmpty(file) || !File.Exists(file)) return L.T("הקובץ לא נמצא");
        var e = Engine; if (!e.Enabled) return L.T("תיקיית המשחקים כבויה");
        string ext = System.IO.Path.GetExtension(file).ToLowerInvariant(), exe = null, icon = null, name = System.IO.Path.GetFileNameWithoutExtension(file);
        if (ext == ".exe")
        {
            exe = file;
            try { var vi = FileVersionInfo.GetVersionInfo(file); var pn = !string.IsNullOrWhiteSpace(vi.ProductName) ? vi.ProductName : vi.FileDescription; if (!string.IsNullOrWhiteSpace(pn) && pn.Trim().Length <= 60 && pn.IndexOf("Microsoft", StringComparison.OrdinalIgnoreCase) < 0) name = pn.Trim(); } catch { }
        }
        else if (ext == ".lnk") { try { var t = ShellLinkW.ReadTarget(file); if (!string.IsNullOrEmpty(t) && t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(t)) exe = t; } catch { } }
        else if (ext == ".url")
        {
            try { foreach (var line in File.ReadAllLines(file)) if (line.StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase)) { var f = line.Substring(9).Trim(); if (File.Exists(f)) icon = f; } } catch { }
        }
        else return L.T("אפשר להוסיף רק קובץ הפעלה (exe) או קיצור דרך");
        var g = GameScan.ManualGame(file, exe, name); if (g == null) return L.T("הקובץ לא נמצא");
        if (icon != null) g.ArtIcon = icon;
        return e.AddManual(g) ? null : L.T("המשחק כבר נמצא בתיקייה");
    }
    public static string LauncherLabel(GameInfo g) { return g == null ? "" : g.Launcher == "Manual" ? L.T("נוסף ידנית") : g.Launcher; }
    public static void DeleteSavedLook() { try { var f = System.IO.Path.Combine(Store.FDir, Id + ".json"); if (File.Exists(f)) File.Delete(f); } catch { } }
    public static void ArtSettingChanged(bool on)
    {
        if (!on) { try { var d = System.IO.Path.Combine(DataDir, "art"); if (Directory.Exists(d)) Directory.Delete(d, true); } catch { } triedArt.Clear(); }
        if (engine != null && engine.Enabled) engine.RescanAsync();
    }
    public static void Rescan() { if (engine != null && engine.Enabled) engine.RescanAsync(); }
    public static void OnFolderOpened() { if (engine != null && engine.Enabled) engine.RescanIfStale(TimeSpan.FromSeconds(20)); }

    // ---- the folder model: position / color / symbol from folders\deskpods-games.json (only a look file; never a Desktop directory)
    public static FolderCfg BuildCfg(List<GameInfo> games)
    {
        var c = new FolderCfg { id = Id, dir = "" };
        FolderCfg saved = null; try { saved = Store.Load(Id); } catch { }
        if (saved != null) { c.hasPos = saved.hasPos; c.px = saved.px; c.py = saved.py; c.tint = saved.tint ?? ""; c.badge = saved.badge ?? ""; }
        c.name = L.T("משחקים");
        foreach (var g in games ?? new List<GameInfo>()) c.apps.Add(ToApp(g));
        return c;
    }
    public static AppCfg ToApp(GameInfo g)
    {
        string icon = null;   // the tile already went through every fallback (cover, logo, icons, launcher icon, letter)
        if (!string.IsNullOrEmpty(g.Tile) && File.Exists(g.Tile)) icon = g.Tile;
        else if (!string.IsNullOrEmpty(g.Exe) && File.Exists(g.Exe)) icon = g.Exe;
        return new AppCfg { name = g.Name, path = Scheme + g.Key, icon = icon };
    }
    public static GameInfo Find(string path) { var k = KeyOf(path); return k == null || engine == null ? null : engine.Find(k); }

    // ---- where the launchers keep their data (read-only)
    public static GameSources DetectSources()
    {
        var s = new GameSources();
        try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) { var p = k == null ? null : k.GetValue("SteamPath") as string; if (!string.IsNullOrEmpty(p)) s.SteamRoot = p.Replace('/', '\\'); } } catch { }
        if (string.IsNullOrEmpty(s.SteamRoot))
            try { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam")) { var p = k == null ? null : k.GetValue("InstallPath") as string; if (!string.IsNullOrEmpty(p)) s.SteamRoot = p; } } catch { }
        try { s.EpicManifests = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Epic\EpicGamesLauncher\Data\Manifests"); } catch { }
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                    string root = d.RootDirectory.FullName;
                    var def = System.IO.Path.Combine(root, "XboxGames"); if (!s.XboxRoots.Contains(def, StringComparer.OrdinalIgnoreCase)) s.XboxRoots.Add(def);
                    foreach (var gr in GamingRoots(root)) if (!s.XboxRoots.Contains(gr, StringComparer.OrdinalIgnoreCase)) s.XboxRoots.Add(gr);
                }
                catch { }
            }
        }
        catch { }
        try
        {   // installed packages that are GDK games (MicrosoftGame.config in their install folder)
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages"))
                if (k != null)
                    foreach (var n in k.GetSubKeyNames())
                    {
                        try
                        {
                            using (var pk = k.OpenSubKey(n))
                            {
                                var root = pk == null ? null : pk.GetValue("PackageRootFolder") as string;
                                if (!string.IsNullOrEmpty(root) && File.Exists(System.IO.Path.Combine(root, "MicrosoftGame.config"))) s.PackageRoots.Add(root);
                            }
                        }
                        catch { }
                    }
        }
        catch { }
        try { s.Uninstall = ReadUninstall(); } catch { }
        try { LearnLauncherIcons(s); } catch { }
        return s;
    }
    static List<UninstallEntry> ReadUninstall()
    {
        var r = new List<UninstallEntry>();
        var roots = new List<RegistryKey>();
        Action<RegistryHive, RegistryView> hive = (h, v) =>
        {
            RegistryKey root = null;
            try { root = RegistryKey.OpenBaseKey(h, v); var sub = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"); if (sub != null) roots.Add(sub); }
            catch { }
            finally { try { if (root != null) root.Dispose(); } catch { } }
        };
        hive(RegistryHive.LocalMachine, RegistryView.Registry64);
        hive(RegistryHive.LocalMachine, RegistryView.Registry32);
        try { var cu = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall"); if (cu != null) roots.Add(cu); } catch { }
        foreach (var root in roots)
        {
            if (root == null) continue;
            try
            {
                foreach (var n in root.GetSubKeyNames())
                {
                    try
                    {
                        using (var k = root.OpenSubKey(n))
                        {
                            if (k == null) continue; var name = k.GetValue("DisplayName") as string; if (string.IsNullOrEmpty(name)) continue;
                            r.Add(new UninstallEntry { Key = n, Name = name, Publisher = k.GetValue("Publisher") as string, Location = k.GetValue("InstallLocation") as string, Icon = k.GetValue("DisplayIcon") as string, UninstallString = k.GetValue("UninstallString") as string });
                        }
                    }
                    catch { }
                }
            }
            catch { }
            finally { try { root.Dispose(); } catch { } }
        }
        return r;
    }
    // each launcher's own app icon (Steam / Epic / Rockstar / Ubisoft / EA / GOG / Battle.net / Riot): the fallback tile when a game has no art and no icon of its own
    static readonly Dictionary<string, string> launcherIcons = new Dictionary<string, string>();
    static void LearnLauncherIcons(GameSources s)
    {
        var map = new Dictionary<string, string>();
        Action<string, string> put = (l, f) => { if (!map.ContainsKey(l) && !string.IsNullOrEmpty(f) && File.Exists(f)) map[l] = f; };
        if (!string.IsNullOrEmpty(s.SteamRoot)) put("Steam", System.IO.Path.Combine(s.SteamRoot, "steam.exe"));
        foreach (var pf in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) })
            foreach (var arch in new[] { "Win64", "Win32" })
                put("Epic", System.IO.Path.Combine(pf, @"Epic Games\Launcher\Portal\Binaries\" + arch + @"\EpicGamesLauncher.exe"));
        foreach (var u in s.Uninstall)
            if (u.Name != null && u.Name.Trim().StartsWith("Epic Games Launcher", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(u.Location))
                foreach (var arch in new[] { "Win64", "Win32" }) put("Epic", System.IO.Path.Combine(u.Location, @"Launcher\Portal\Binaries\" + arch + @"\EpicGamesLauncher.exe"));
        string[][] names = { new[] { "Epic", "Epic Games Launcher" }, new[] { "Rockstar", "Rockstar Games Launcher" }, new[] { "Ubisoft", "Ubisoft Connect" }, new[] { "EA", "EA app" }, new[] { "GOG", "GOG GALAXY" }, new[] { "Battle.net", "Battle.net" }, new[] { "Riot", "Riot Client" } };
        foreach (var u in s.Uninstall)
            foreach (var nm in names)
                if (u.Name != null && u.Name.Trim().StartsWith(nm[1], StringComparison.OrdinalIgnoreCase)) put(nm[0], GameScan.CleanExe(u.Icon));
        string xbox = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"System32\GameBarPresenceWriter.exe");
        put("Xbox", xbox);
        lock (launcherIcons) { launcherIcons.Clear(); foreach (var kv in map) launcherIcons[kv.Key] = kv.Value; }
    }
    static string LauncherIcon(string launcher) { lock (launcherIcons) { string f; return launcher != null && launcherIcons.TryGetValue(launcher, out f) ? f : null; } }
    // <drive>\.GamingRoot (written by the Xbox app): "RGBX" + count + UTF-16 folder names
    static List<string> GamingRoots(string driveRoot)
    {
        var r = new List<string>();
        try
        {
            var f = System.IO.Path.Combine(driveRoot, ".GamingRoot"); if (!File.Exists(f)) return r;
            var b = File.ReadAllBytes(f); if (b.Length <= 8) return r;
            foreach (var part in Encoding.Unicode.GetString(b, 8, (b.Length - 8) / 2 * 2).Split('\0'))
            {
                var p = part.Trim().TrimStart('\\'); if (p.Length == 0 || p.IndexOfAny(System.IO.Path.GetInvalidPathChars()) >= 0) continue;
                r.Add(System.IO.Path.Combine(driveRoot, p));
            }
        }
        catch { }
        return r;
    }

    // ---- the fallback monitor's process list: only processes whose name is one of the tracked games' exe names get their full path checked
    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    static string ProcPath(int pid)
    {
        IntPtr h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return null;
        try { var sb = new StringBuilder(1024); int n = sb.Capacity; return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : null; }
        finally { CloseHandle(h); }
    }
    public static IEnumerable<KeyValuePair<string, string>> Processes() { return ListProcesses(); }
    // Game Mode: the full path of every running process (read-only), so a game whose exe name is unknown (e.g. Steam games) is still
    // recognised by its install folder; before, such a game switched Game Mode on from the foreground and off again 4 s later
    public static List<string> AllProcessPaths()
    {
        var r = new List<string>(); if (engine == null || !engine.Enabled) return r;
        foreach (var p in Process.GetProcesses())
        {
            try { if (p.Id > 4) { var path = ProcPath(p.Id); if (!string.IsNullOrEmpty(path)) r.Add(path); } }
            catch { }
            finally { p.Dispose(); }
        }
        return r;
    }
    static IEnumerable<KeyValuePair<string, string>> ListProcesses()
    {
        var r = new List<KeyValuePair<string, string>>(); if (engine == null || !engine.Enabled) return r;
        var names = new HashSet<string>(engine.TrackedGames().SelectMany(g => g.ExeNames), StringComparer.OrdinalIgnoreCase);
        if (names.Count == 0) return r;
        foreach (var p in Process.GetProcesses())
        {
            try { string n = p.ProcessName + ".exe"; if (names.Contains(n)) r.Add(new KeyValuePair<string, string>(n.ToLowerInvariant(), ProcPath(p.Id))); }
            catch { }
            finally { p.Dispose(); }
        }
        return r;
    }

    // ---- art: optional one-time download of missing Steam art (opt-in), then a 256 px tile for the folder (System.Drawing, any thread)
    static readonly HashSet<string> triedArt = new HashSet<string>();
    static void Decorate(GameInfo g, GamesEngine e)
    {
        if (!e.Enabled) return;
        bool online = false; try { online = Store.LoadSettings().gamesOnlineArt; } catch { }
        if (g.Launcher == "Steam")
        {
            string art = System.IO.Path.Combine(e.DataDir, "art");
            Func<string, string> cached = kind => { var f = System.IO.Path.Combine(art, "steam_" + g.Id + "_" + kind + ".jpg"); return File.Exists(f) ? f : null; };
            if (g.ArtPortrait == null) g.ArtPortrait = cached("library_600x900");
            if (g.ArtHero == null) g.ArtHero = cached("library_hero");
            if (online && e.Enabled)
            {
                if (g.ArtPortrait == null) g.ArtPortrait = Download(g.Id, "library_600x900.jpg", art, "library_600x900", e);
                if (g.ArtHero == null && e.Enabled) g.ArtHero = Download(g.Id, "library_hero.jpg", art, "library_hero", e);
            }
        }
        if (!e.Enabled) return;
        g.Tile = MakeTile(g, System.IO.Path.Combine(e.DataDir, "tiles"));
        if (g.Tile == null) GameScan.Log("no tile for " + g.Key);
    }
    // tiles no game uses any more (an older tile style, an uninstalled game) are removed from DeskPods' own tiles folder
    static void CleanTiles(List<GameInfo> games, GamesEngine e)
    {
        try
        {
            string dir = System.IO.Path.Combine(e.DataDir, "tiles"); if (!Directory.Exists(dir)) return;
            var keep = new HashSet<string>(games.Where(x => !string.IsNullOrEmpty(x.Tile)).Select(x => System.IO.Path.GetFileName(x.Tile)), StringComparer.OrdinalIgnoreCase);
            foreach (var f in Directory.GetFiles(dir, "*.png")) if (!keep.Contains(System.IO.Path.GetFileName(f))) { try { File.Delete(f); } catch { } }
        }
        catch { }
    }
    static string Download(string appid, string remote, string dir, string kind, GamesEngine e)
    {
        string key = appid + "/" + remote; lock (triedArt) { if (!triedArt.Add(key)) return null; }
        try
        {
            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;
            var rq = (HttpWebRequest)WebRequest.Create("https://cdn.akamai.steamstatic.com/steam/apps/" + appid + "/" + remote);
            rq.Timeout = 5000; rq.ReadWriteTimeout = 5000; rq.UserAgent = "DeskPods/" + Updater.Current;
            using (var rs = (HttpWebResponse)rq.GetResponse())
            using (var st = rs.GetResponseStream())
            using (var ms = new MemoryStream())
            {
                st.CopyTo(ms); if (ms.Length < 512 || !e.Enabled) return null;
                Directory.CreateDirectory(dir); var f = System.IO.Path.Combine(dir, "steam_" + appid + "_" + kind + ".jpg");
                File.WriteAllBytes(f, ms.ToArray()); return f;
            }
        }
        catch (Exception ex) { WNet.Release(ex); return null; }
    }
    static string Hash(string s) { using (var sha = System.Security.Cryptography.SHA1.Create()) { var h = sha.ComputeHash(Encoding.UTF8.GetBytes(s)); var sb = new StringBuilder(); for (int i = 0; i < 10; i++) sb.Append(h[i].ToString("x2")); return sb.ToString(); } }
    static int ImageWidth(string f)
    {   // header only (no pixel decode)
        try { using (var fs = File.OpenRead(f)) using (var img = System.Drawing.Image.FromStream(fs, false, false)) return img.Width; } catch { return 0; }
    }
    static System.Drawing.Image LoadImage(string f)
    {
        var bytes = File.ReadAllBytes(f);
        using (var ms = new MemoryStream(bytes)) using (var img = System.Drawing.Image.FromStream(ms)) return new System.Drawing.Bitmap(img);
    }
    static System.Drawing.Drawing2D.GraphicsPath Rounded(System.Drawing.RectangleF r, float rad)
    {
        var p = new System.Drawing.Drawing2D.GraphicsPath(); float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure();
        return p;
    }
    public static System.Drawing.Color NameColor(string name, int shift)
    {
        int h = 0; foreach (var ch in name ?? "") h = h * 31 + ch; double hue = ((h & 0x7fffffff) % 360 + shift) % 360;
        Color c = ColorMath.FromHsv(hue, 0.62, 0.62); return System.Drawing.Color.FromArgb(c.R, c.G, c.B);
    }
    // ---- the folder tile, best source first: cover art -> wide art -> logo -> the game's own icon (Steam .ico, exe, small Steam icon) -> launcher icon + initial -> initial only
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint PrivateExtractIcons(string file, int idx, int cx, int cy, IntPtr[] icons, int[] ids, uint n, uint flags);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    // a big icon from an .exe / .ico (any thread, no shell cache), or a small image file; null when the file has no icon of its own
    public static System.Drawing.Bitmap ExtractIcon(string file, int size)
    {
        try
        {
            if (string.IsNullOrEmpty(file) || !File.Exists(file)) return null;
            string ext = System.IO.Path.GetExtension(file).ToLowerInvariant();
            if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".bmp") return (System.Drawing.Bitmap)LoadImage(file);
            var h = new IntPtr[1]; var ids = new int[1];
            uint n = PrivateExtractIcons(file, 0, size, size, h, ids, 1, 0);
            if (n == 0 || n == 0xFFFFFFFF || h[0] == IntPtr.Zero) return null;
            try { using (var ic = System.Drawing.Icon.FromHandle(h[0])) return ic.ToBitmap(); }
            finally { DestroyIcon(h[0]); }
        }
        catch { return null; }
    }
    static readonly string[] NotMainExe = { "unins", "crash", "setup", "redist", "vcredist", "dxsetup", "dotnet", "directx", "prereq", "easyanticheat", "battleye", "report", "updater", "patcher", "cef", "helper", "install", "launcherhelper", "dump", "bugsplat", "webhelper" };
    // the game's own exe when the launcher doesn't say (Steam): name closest to the game's name, then the biggest file, top two folder levels only
    public static List<string> GuessMainExes(GameInfo g)
    {
        var r = new List<string>();
        try
        {
            string dir = g.InstallDir; if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return r;
            var files = Directory.GetFiles(dir, "*.exe").ToList();
            try { var ed = string.IsNullOrEmpty(g.Exe) ? null : System.IO.Path.GetDirectoryName(g.Exe); if (ed != null && Directory.Exists(ed)) files.AddRange(Directory.GetFiles(ed, "*.exe")); } catch { }   // next to the launcher's exe (Epic / Xbox)
            files = files.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            foreach (var d in Directory.GetDirectories(dir)) { try { files.AddRange(Directory.GetFiles(d, "*.exe")); foreach (var d2 in Directory.GetDirectories(d)) { try { files.AddRange(Directory.GetFiles(d2, "*.exe")); } catch { } if (files.Count > 120) break; } } catch { } if (files.Count > 120) break; }
            string want = new string((g.Name ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
            Func<string, int> score = f =>
            {
                string n = new string(System.IO.Path.GetFileNameWithoutExtension(f).ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
                int sc = 0; if (n.Length > 0 && want.Length > 0) { if (want == n) sc += 100; else if (want.Contains(n) || n.Contains(want)) sc += 60; else if (want.Length >= 3 && n.StartsWith(want.Substring(0, 3))) sc += 25; }
                if (f.IndexOf("shipping", StringComparison.OrdinalIgnoreCase) >= 0) sc += 15;
                return sc;
            };
            r = files.Where(f => !NotMainExe.Any(x => System.IO.Path.GetFileName(f).ToLowerInvariant().Contains(x)))
                .OrderByDescending(score).ThenByDescending(f => { try { return new FileInfo(f).Length; } catch { return 0L; } }).Take(4).ToList();
        }
        catch { }
        return r;
    }
    public static List<string> IconCandidates(GameInfo g)
    {
        var l = new List<string>();
        Action<string> add = f => { if (!string.IsNullOrEmpty(f) && !l.Contains(f, StringComparer.OrdinalIgnoreCase)) l.Add(f); };
        if (g.ArtIcon != null && g.ArtIcon.EndsWith(".ico", StringComparison.OrdinalIgnoreCase)) add(g.ArtIcon);   // Steam's big game icon
        add(g.Exe);
        if (g.ArtIcon != null && !g.ArtIcon.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)) add(g.ArtIcon);
        foreach (var f in GuessMainExes(g)) add(f);
        if (g.ArtIcon != null) add(g.ArtIcon);   // the small Steam icon (.jpg): better than nothing
        return l;
    }
    static void Card(System.Drawing.Graphics gr, System.Drawing.RectangleF card, string name)
    {
        using (var lg = new System.Drawing.Drawing2D.LinearGradientBrush(card, NameColor(name, 0), NameColor(name, 40), 45f)) gr.FillRectangle(lg, card);
    }
    static void Initial(System.Drawing.Graphics gr, System.Drawing.RectangleF box, string name, float px)
    {
        string ini = string.IsNullOrEmpty(name) ? "?" : name.Substring(0, char.IsSurrogate(name[0]) && name.Length > 1 ? 2 : 1).ToUpperInvariant();
        using (var f = new System.Drawing.Font("Segoe UI Semibold", px, System.Drawing.GraphicsUnit.Pixel))
        using (var sf = new System.Drawing.StringFormat { Alignment = System.Drawing.StringAlignment.Center, LineAlignment = System.Drawing.StringAlignment.Center })
        using (var wb = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(235, 255, 255, 255)))
            gr.DrawString(ini, f, wb, box, sf);
    }
    static void Fit(System.Drawing.Graphics gr, System.Drawing.Image img, System.Drawing.RectangleF box)
    {
        float s = Math.Min(box.Width / img.Width, box.Height / img.Height); float w = img.Width * s, h = img.Height * s;
        gr.DrawImage(img, box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
    }
    static void Cover(System.Drawing.Graphics gr, System.Drawing.Image img, System.Drawing.RectangleF box)
    {
        float s = Math.Max(box.Width / img.Width, box.Height / img.Height); float w = img.Width * s, h = img.Height * s;
        gr.DrawImage(img, box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
    }
    public static string TileKind;   // selftest: what the last tile was made from
    public static string MakeTile(GameInfo g, string dir)
    {
        {   // RAM/CPU: the tile is already made for the best source -> no full-size decode of the art on every scan
            Func<string, bool> ex = f => !string.IsNullOrEmpty(f) && File.Exists(f);
            string pk = null, ps = null;
            if (ex(g.ArtPortrait)) { pk = "cover"; ps = g.ArtPortrait; }
            else if (ex(g.ArtHeader)) { pk = "wide"; ps = g.ArtHeader; }
            else if (ex(g.ArtLogo) && ImageWidth(g.ArtLogo) >= 64) { pk = "logo"; ps = g.ArtLogo; }
            else if (ex(g.ArtHero)) { pk = "wide"; ps = g.ArtHero; }
            if (pk != null)
            {
                long st0 = 0; try { st0 = File.GetLastWriteTimeUtc(ps).Ticks; } catch { }
                string f0 = System.IO.Path.Combine(dir, Hash(g.Key + "|" + g.Name + "|" + pk + "|" + ps + "|" + st0 + "|v2") + ".png");
                if (File.Exists(f0)) { TileKind = pk; return f0; }
            }
        }
        // pick the best source that actually loads
        System.Drawing.Image img = null; string kind = "letter", src = null;
        Func<string, System.Drawing.Image> load = f => { try { return !string.IsNullOrEmpty(f) && File.Exists(f) ? LoadImage(f) : null; } catch { return null; } };
        if ((img = load(g.ArtPortrait)) != null) { kind = "cover"; src = g.ArtPortrait; }
        else if ((img = load(g.ArtHeader)) != null) { kind = "wide"; src = g.ArtHeader; }
        else if ((img = load(g.ArtLogo)) != null && img.Width >= 64) { kind = "logo"; src = g.ArtLogo; }
        else
        {
            if (img != null) { img.Dispose(); img = null; }   // a logo under 64 px is not used; the next assignment used to leak that bitmap
            if ((img = load(g.ArtHero)) != null) { kind = "wide"; src = g.ArtHero; }
        }
        if (img == null)
            foreach (var f in IconCandidates(g))
            {
                var b = ExtractIcon(f, 256);
                if (b != null && b.Width >= 16) { img = b; kind = "icon"; src = f; break; }
                if (b != null) b.Dispose();
            }
        System.Drawing.Image badge = null;
        if (img == null) { var li = LauncherIcon(g.Launcher); if (li != null) { badge = ExtractIcon(li, 96); if (badge != null) { kind = "launcher"; src = li; } } }
        long stamp = 0; try { if (src != null) stamp = File.GetLastWriteTimeUtc(src).Ticks; } catch { }
        string file = System.IO.Path.Combine(dir, Hash(g.Key + "|" + g.Name + "|" + kind + "|" + src + "|" + stamp + "|v2") + ".png");
        TileKind = kind;
        if (File.Exists(file)) { if (img != null) img.Dispose(); if (badge != null) badge.Dispose(); return file; }
        try
        {
            Directory.CreateDirectory(dir);
            using (var bmp = new System.Drawing.Bitmap(256, 256, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            using (var gr = System.Drawing.Graphics.FromImage(bmp))
            {
                gr.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; gr.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                gr.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality; gr.Clear(System.Drawing.Color.Transparent);
                System.Drawing.RectangleF card;
                if (kind == "cover" && img.Height > img.Width * 1.2) { float w = 252f * img.Width / img.Height; card = new System.Drawing.RectangleF((256 - w) / 2, 2, w, 252); }
                else card = new System.Drawing.RectangleF(10, 10, 236, 236);
                using (var path = Rounded(card, 20))
                {
                    gr.SetClip(path);
                    if (kind == "cover") Cover(gr, img, card);
                    else if (kind == "wide")
                    {   // wide art: the whole picture across the card, over a darkened, enlarged copy of itself
                        Cover(gr, img, card);
                        using (var dk = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(150, 0, 0, 0))) gr.FillRectangle(dk, card);
                        Fit(gr, img, new System.Drawing.RectangleF(card.X, card.Y + 20, card.Width, card.Height - 40));
                    }
                    else if (kind == "logo") { Card(gr, card, g.Name); using (var dk = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(90, 0, 0, 0))) gr.FillRectangle(dk, card); Fit(gr, img, new System.Drawing.RectangleF(card.X + 22, card.Y + 40, card.Width - 44, card.Height - 80)); }
                    else if (kind == "icon")
                    {   // the game's own icon, big, on a soft card in the game's color
                        Card(gr, card, g.Name);
                        using (var dk = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(60, 0, 0, 0))) gr.FillRectangle(dk, card);
                        float sz = img.Width < 64 ? 120 : 168;
                        Fit(gr, img, new System.Drawing.RectangleF(128 - sz / 2, 128 - sz / 2, sz, sz));
                    }
                    else
                    {   // nothing of the game itself: its initial (+ the launcher's icon in the corner when known)
                        Card(gr, card, g.Name);
                        Initial(gr, card, g.Name, 96);
                        if (badge != null) Fit(gr, badge, new System.Drawing.RectangleF(card.Right - 66, card.Bottom - 66, 52, 52));
                    }
                    gr.ResetClip();
                    using (var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(70, 255, 255, 255), 2f)) gr.DrawPath(pen, path);
                }
                bmp.Save(file, System.Drawing.Imaging.ImageFormat.Png);
            }
            return file;
        }
        catch (Exception ex) { GameScan.Log("tile " + g.Key + ": " + ex.Message); return null; }
        finally { if (img != null) img.Dispose(); if (badge != null) badge.Dispose(); }
    }

    // ---- actions (launcher links only; DeskPods never touches game files)
    public static void ShowDetails(string path)
    {
        var g = Find(path); if (g == null) return;
        try { var w = new GameDetailsWindow(g); w.Present(); } catch (Exception ex) { Crash.Log("game details", ex); Play(g); }
    }
    public static void Play(GameInfo g) { if (g != null) { OpenUri(g.LaunchUri); try { GameMode.NoteLaunch(g); } catch { } } if (engine != null && GameStats.NeedsTracker(g)) System.Threading.ThreadPool.QueueUserWorkItem(_ => { System.Threading.Thread.Sleep(20000); try { engine.TrackTick(); } catch { } }); }
    public static void OpenUri(string uri)
    {
        if (string.IsNullOrEmpty(uri)) return;
        try
        {
            if (uri.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) Process.Start(new ProcessStartInfo("explorer.exe", uri) { UseShellExecute = true });
            else if (uri.StartsWith("\"", StringComparison.Ordinal))
            {   // "C:\...\RiotClientServices.exe" --launch-product=...   (a program with arguments)
                int q = uri.IndexOf('"', 1); string exe = q > 1 ? uri.Substring(1, q - 1) : uri.Trim('"'); string args = q > 1 ? uri.Substring(q + 1).Trim() : "";
                Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = true, WorkingDirectory = System.IO.Path.GetDirectoryName(exe) ?? "" });
            }
            else if (uri.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(uri))
                Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true, WorkingDirectory = System.IO.Path.GetDirectoryName(uri) ?? "" });   // a game started straight from its exe needs its own folder as the working folder
            else Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
        }
        catch (Exception ex) { Dlg.Info(null, L.T("לא ניתן לפתוח"), uri + "\n" + ex.Message); }
    }
    public static void OpenFolder(string dir)
    {
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
        try { Process.Start("explorer.exe", "\"" + dir + "\""); } catch { }
    }
    public static string ScreenshotsOf(GameInfo g)
    {
        if (g == null) return null;
        if (!string.IsNullOrEmpty(g.ScreenshotsDir) && Directory.Exists(g.ScreenshotsDir)) return g.ScreenshotsDir;
        if (g.Launcher == "Xbox")
        {   // Game Bar captures
            try { var d = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Captures"); if (Directory.Exists(d)) return d; } catch { }
        }
        return null;
    }
    public static long DirSize(string dir, int maxFiles)
    {
        long total = 0; int n = 0; var st = new Stack<string>(); st.Push(dir);
        while (st.Count > 0 && n < maxFiles)
        {
            var d = st.Pop();
            try { foreach (var f in new DirectoryInfo(d).EnumerateFiles()) { total += f.Length; if (++n >= maxFiles) break; } foreach (var s in Directory.EnumerateDirectories(d)) st.Push(s); } catch { }
        }
        return total;
    }

    // every new UI string of the Games folder (selftest: translated in all 9 languages)
    public static readonly string[] LangKeys =
    {
        "לכבות את תיקיית המשחקים?", "הכיבוי מסיר את תיקיית המשחקים ומוחק מהמחשב את כל המידע ש-DeskPods אסף כדי לבנות אותה: רשימת המשחקים, התמונות, זמני המשחק שנמדדו, ומשחקים שהוספת או הסתרת. המשחקים עצמם וה-launchers לא נוגעים בהם. תמיד אפשר להפעיל שוב.", "כבה ומחק", "הקובץ לא נמצא", "תיקיית המשחקים כבויה", "אפשר להוסיף רק קובץ הפעלה (exe) או קיצור דרך", "המשחק כבר נמצא בתיקייה", "נוסף ידנית", "מוסתר מהתיקייה", "הסר", "הצג בתיקייה", "הוסף משחק", "משחק (קובץ הפעלה או קיצור דרך)", "חלון פרטי משחק", "לחיצה על משחק פותחת חלון עם התמונה, זמן המשחק והכפתורים. כשכבוי, לחיצה על משחק פשוט מפעילה אותו.", "סריקה", "DeskPods בודק לבד כשמתקינים או מסירים משחק. אפשר גם לבדוק עכשיו.", "כשהתיקייה כבויה, DeskPods לא סורק משחקים ולא שומר עליהם שום מידע.", "תיקיית המשחקים מופיעה על שולחן העבודה כשמצב מארח פעיל.", "המשחקים בתיקייה", "כבה משחק כדי להסתיר אותו מהתיקייה, או הוסף משחק ש-DeskPods לא מצא לבד. הבחירות נשמרות גם אחרי סריקה, ונמחקות כשמכבים את תיקיית המשחקים.", "הוסף משחק…", "עוד לא נמצאו משחקים. אם יש לך משחקים מותקנים, נסה סריקה מחדש או הוסף אותם ידנית.", "{0} משחקים · {1} מוסתרים", "תיקיית המשחקים האוטומטית", "תיקיית המשחקים: הפעלה, חלון פרטים, הוספה והסתרה של משחקים",
        "משחקים", "שחק", "פרטי המשחק", "זמן משחק", "שוחק לאחרונה", "גודל בדיסק", "הותקן", "כונן {0}", "פתח את תיקיית המשחק", "צילומי מסך", "דף בחנות", "בדיקת קבצים", "הסרה",
        "פתח בספריית Epic", "עוד לא שוחק", "לא ידוע", "לפי {0}", "נמדד על ידי DeskPods", "{0} שעות", "{0} דקות", "היום", "אתמול", "לפני {0} ימים", "לפני {0} חודשים", "לפני יותר משנה",
        "סרוק משחקים מחדש", "כבה את תיקיית המשחקים", "תיקיית משחקים אוטומטית",
        "מוצאת לבד משחקים מותקנים מ-Steam, Epic ו-Xbox ומציגה אותם בתיקייה אחת עם התמונות שלהם. בלי חשבון ובלי אינטרנט, והמשחקים לא זזים ממקומם. כיבוי מוחק את כל נתוני המשחקים של DeskPods.",
        "הורד תמונות משחקים חסרות",
        "כשל-Steam אין תמונה של משחק במחשב, DeskPods מוריד אותה פעם אחת משרת התמונות של Steam ושומר אותה. כשכבוי, תיקיית המשחקים לא מתחברת לאינטרנט בכלל.",
        "בודק…", "רוצה תיקיית משחקים?",
        "DeskPods יכול למצוא לבד את המשחקים שלך מ-Steam, Epic ו-Xbox ולהציג אותם בתיקייה אחת עם התמונות, שעות המשחק ומתי שיחקת לאחרונה. אפשר להדליק ולכבות בכל רגע בהגדרות."
    };
}

// ---------------------------------------------------------------- game details: frosted glass window with hero art, logo, launcher badge, stats and launcher actions
class GameDetailsWindow : Window
{
    public readonly GameInfo Game;
    public readonly Button PlayButton;
    public readonly List<Button> Actions = new List<Button>();
    public readonly TextBlock PlaytimeText, LastPlayedText, SizeText;
    static readonly List<GameDetailsWindow> open = new List<GameDetailsWindow>();
    // extension point for later online extras (achievements, news, friends): each provider may add one section under the buttons
    public static readonly List<Func<GameInfo, FrameworkElement>> Extras = new List<Func<GameInfo, FrameworkElement>>();
    static Color W(byte a) { return Color.FromArgb(a, 255, 255, 255); }
    const double CW = 720, HeroH = 300;

    public static void CloseAll() { foreach (var w in open.ToList()) { try { w.Close(); } catch { } } }
    static BitmapSource Img(string f, int decodeW)
    {
        if (string.IsNullOrEmpty(f) || !File.Exists(f)) return null;
        try
        {
            var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            if (decodeW > 0) b.DecodePixelWidth = decodeW; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); return b;
        }
        catch { return null; }
    }
    public static Color BadgeColor(string launcher)
    {
        if (launcher == "Steam") return Color.FromRgb(0x1B, 0x28, 0x38);
        if (launcher == "Xbox") return Color.FromRgb(0x10, 0x7C, 0x10);
        return Color.FromRgb(0x20, 0x20, 0x24);
    }

    public GameDetailsWindow(GameInfo g)
    {
        Game = g; var st = Store.LoadSettings(); var acc = Gfx.Parse(st.accent);
        Title = g.Name; try { var ic = AppIcon.Wpf(); if (ic != null) Icon = ic; } catch { }
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize; Topmost = true; ShowInTaskbar = true;
        Width = CW + 48; SizeToContent = SizeToContent.Height; WindowStartupLocation = WindowStartupLocation.CenterScreen; UseLayoutRounding = true;
        FontFamily = Glass.Ui; FlowDirection = L.Flow; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        var rd = UI.Dict(); Resources.MergedDictionaries.Add(rd);

        var card = new Border { CornerRadius = new CornerRadius(26), Margin = new Thickness(24), BorderThickness = new Thickness(1), BorderBrush = new SolidColorBrush(W(0x26)),
            Background = new LinearGradientBrush(Color.FromArgb(0xF4, 0x22, 0x22, 0x2B), Color.FromArgb(0xF8, 0x12, 0x12, 0x17), 90),
            Effect = new DropShadowEffect { BlurRadius = 32, ShadowDepth = 0, Opacity = 0.6 } };
        card.MouseLeftButtonDown += (o, e) => { try { if (!e.Handled && e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed && !Glass.Offscreen) DragMove(); } catch { } };
        var inner = new Grid();
        inner.SizeChanged += (o, e) => inner.Clip = new RectangleGeometry(new Rect(0, 0, inner.ActualWidth, inner.ActualHeight), 25, 25);
        inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(HeroH) });
        inner.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // ---- hero
        var hero = new Grid { FlowDirection = FlowDirection.LeftToRight };
        int heroPx = (int)Math.Ceiling(CW * Math.Max(1, Glass.Dpi()));   // decoded at the size it is shown, not the 1920 px original
        var heroSrc = Img(g.ArtHero, heroPx) ?? Img(g.ArtHeader, heroPx);
        bool blurred = false;
        if (heroSrc == null) { heroSrc = Img(g.ArtPortrait, 600); blurred = heroSrc != null; }
        if (heroSrc != null)
        {
            var hi = new Image { Source = heroSrc, Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            RenderOptions.SetBitmapScalingMode(hi, BitmapScalingMode.HighQuality);
            if (blurred) { hi.Effect = new BlurEffect { Radius = 40, RenderingBias = RenderingBias.Quality }; hi.Margin = new Thickness(-60); }
            hero.Children.Add(hi);
        }
        else
        {
            var c1 = GamesHost.NameColor(g.Name, 0); var c2 = GamesHost.NameColor(g.Name, 50);
            hero.Children.Add(new Border { Background = new LinearGradientBrush(Color.FromRgb(c1.R, c1.G, c1.B), Color.FromRgb(c2.R, c2.G, c2.B), 30) });
        }
        var fade = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(0x10, 0x16, 0x16, 0x1C), 0)); fade.GradientStops.Add(new GradientStop(Color.FromArgb(0x30, 0x16, 0x16, 0x1C), 0.45));
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(0xF0, 0x1C, 0x1C, 0x24), 1));
        hero.Children.Add(new Border { Background = fade, IsHitTestVisible = false });
        var logoSrc = Img(g.ArtLogo, (int)Math.Ceiling(360 * Math.Max(1, Glass.Dpi())));
        bool rtl = L.IsRtl;
        if (logoSrc != null)
        {
            var li = new Image { Source = logoSrc, Stretch = Stretch.Uniform, MaxHeight = 120, MaxWidth = 360, Margin = new Thickness(32, 0, 32, 26),
                HorizontalAlignment = rtl ? HorizontalAlignment.Right : HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
                Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 0, Opacity = 0.7 } };
            RenderOptions.SetBitmapScalingMode(li, BitmapScalingMode.HighQuality); hero.Children.Add(li);
        }
        else
        {
            var nt = UI.Lbl(g.Name, 36, true, 1); nt.Margin = new Thickness(32, 0, 32, 26); nt.VerticalAlignment = VerticalAlignment.Bottom; nt.MaxWidth = CW - 64;
            nt.FlowDirection = L.Flow; nt.HorizontalAlignment = rtl ? HorizontalAlignment.Right : HorizontalAlignment.Left; nt.TextAlignment = rtl ? TextAlignment.Right : TextAlignment.Left;
            nt.Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 0, Opacity = 0.8 }; hero.Children.Add(nt);
        }
        var badge = new Border { CornerRadius = new CornerRadius(11), Padding = new Thickness(12, 5, 12, 6), Margin = new Thickness(22, 20, 22, 0), Tag = "badge",
            Background = new SolidColorBrush(Color.FromArgb(0xD8, BadgeColor(g.Launcher).R, BadgeColor(g.Launcher).G, BadgeColor(g.Launcher).B)), BorderBrush = new SolidColorBrush(W(0x40)), BorderThickness = new Thickness(1),
            HorizontalAlignment = rtl ? HorizontalAlignment.Right : HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock { Text = GamesHost.LauncherLabel(g), Foreground = Brushes.White, FontFamily = Glass.Ui, FontSize = 13, FontWeight = FontWeights.SemiBold } };
        hero.Children.Add(badge);
        var close = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(Color.FromArgb(0x70, 0, 0, 0)), Cursor = Cursors.Hand, Tag = "close",
            HorizontalAlignment = rtl ? HorizontalAlignment.Left : HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(18),
            Child = new TextBlock { Text = "\u00D7", Foreground = Brushes.White, FontSize = 19, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -3, 0, 0) } };
        close.MouseLeftButtonDown += (o, e) => { e.Handled = true; Close(); };
        hero.Children.Add(close);
        inner.Children.Add(hero);

        // ---- body
        var body = new StackPanel { Margin = new Thickness(30, 6, 30, 28) };
        var title = UI.Lbl(g.Name, 24, true, 1); title.Margin = new Thickness(0, 0, 0, 16); body.Children.Add(title);
        var stats = GameStats.Resolve(g, GamesHost.HasEngine ? GamesHost.Engine.Play.Get(g.Key) : null);
        var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4, Margin = new Thickness(-5, 0, -5, 18) };
        Func<string, string, string, TextBlock> tile = (label, value, sub) =>
        {
            var b = new Border { Background = new SolidColorBrush(W(0x12)), BorderBrush = new SolidColorBrush(W(0x14)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(14, 12, 14, 12), Margin = new Thickness(5) };
            var sp = new StackPanel();
            sp.Children.Add(UI.Lbl(label, 12, false, 0.55));
            var v = UI.Lbl(value, 17, true, 1); v.Margin = new Thickness(0, 4, 0, 0); v.TextTrimming = TextTrimming.CharacterEllipsis; sp.Children.Add(v);
            if (!string.IsNullOrEmpty(sub)) { var s2 = UI.Lbl(sub, 11, false, 0.42); s2.Margin = new Thickness(0, 3, 0, 0); sp.Children.Add(s2); }
            b.Child = sp; grid.Children.Add(b); return v;
        };
        Func<string, string> tr = k => L.T(k);
        string ptVal = GameFmt.Playtime(stats.Minutes, tr) ?? L.T("לא ידוע");
        string ptSub = stats.Minutes < 0 ? null : (stats.MinutesFromLauncher ? string.Format(L.T("לפי {0}"), g.Launcher) : L.T("נמדד על ידי DeskPods"));
        PlaytimeText = tile(L.T("זמן משחק"), ptVal, ptSub);
        string lpVal = GameFmt.Relative(stats.LastPlayed, DateTime.UtcNow, tr) ?? (stats.Minutes == 0 ? L.T("עוד לא שוחק") : L.T("לא ידוע"));
        string lpSub = stats.LastPlayed <= 0 ? null : (stats.LastFromLauncher ? string.Format(L.T("לפי {0}"), g.Launcher) : L.T("נמדד על ידי DeskPods"));
        LastPlayedText = tile(L.T("שוחק לאחרונה"), lpVal, lpSub);
        string drive = g.Drive;
        SizeText = tile(L.T("גודל בדיסק"), GameFmt.Size(g.SizeBytes) ?? (Directory.Exists(g.InstallDir ?? "") ? L.T("בודק…") : L.T("לא ידוע")), drive.Length > 0 ? string.Format(L.T("כונן {0}"), drive) : null);
        string inst = L.T("לא ידוע");
        if (g.InstalledUnix > 0) { try { inst = GameScan.FromUnix(g.InstalledUnix).ToLocalTime().ToString("d", Culture()); } catch { } }
        tile(L.T("הותקן"), inst, null);
        body.Children.Add(grid);
        if (g.SizeBytes <= 0 && Directory.Exists(g.InstallDir ?? ""))
        {
            var dir = g.InstallDir;
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                long sz = GamesHost.DirSize(dir, 400000);
                try { Dispatcher.BeginInvoke(new Action(() => { if (sz > 0) { g.SizeBytes = sz; SizeText.Text = GameFmt.Size(sz); } else SizeText.Text = L.T("לא ידוע"); })); } catch { }
            });
        }

        PlayButton = UI.Btn(rd, "", acc, Colors.White); PlayButton.Padding = new Thickness(26, 14, 26, 14); PlayButton.HorizontalAlignment = HorizontalAlignment.Stretch; PlayButton.Tag = "play";
        var pc = new StackPanel { Orientation = Orientation.Horizontal };
        pc.Children.Add(new TextBlock { Text = "\uE768", FontFamily = Glass.Icons, FontSize = 18, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 12, 0), Foreground = Brushes.White });
        pc.Children.Add(new TextBlock { Text = L.T("שחק"), FontSize = 19, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.White });
        PlayButton.Content = pc; PlayButton.IsDefault = true;
        PlayButton.Effect = new DropShadowEffect { Color = acc, BlurRadius = 22, ShadowDepth = 0, Opacity = 0.45 };
        PlayButton.Click += (o, e) => { GamesHost.Play(g); Close(); };
        body.Children.Add(PlayButton);

        var acts = new WrapPanel { Margin = new Thickness(-4, 12, -4, 0) };
        Action<string, string, string, Action> add = (glyph, text, tag, act) =>
        {
            var b = UI.Btn(rd, "", W(0x1E), Colors.White); b.Padding = new Thickness(14, 9, 16, 9); b.Margin = new Thickness(4); b.Tag = tag;
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock { Text = glyph, FontFamily = Glass.Icons, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 8, 0), Foreground = Brushes.White });
            sp.Children.Add(new TextBlock { Text = text, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.White });
            b.Content = sp; b.Click += (o, e) => { try { act(); } catch (Exception ex) { Crash.Log("game action " + tag, ex); } };
            acts.Children.Add(b); Actions.Add(b);
        };
        if (Directory.Exists(g.InstallDir ?? "")) add("\uE838", L.T("פתח את תיקיית המשחק"), "folder", () => GamesHost.OpenFolder(g.InstallDir));
        var shots = GamesHost.ScreenshotsOf(g); if (shots != null) add("\uE722", L.T("צילומי מסך"), "screenshots", () => GamesHost.OpenFolder(shots));
        if (!string.IsNullOrEmpty(g.StoreUri)) add("\uE719", L.T("דף בחנות"), "store", () => GamesHost.OpenUri(g.StoreUri));
        if (!string.IsNullOrEmpty(g.VerifyUri)) add("\uE9F5", L.T("בדיקת קבצים"), "verify", () => GamesHost.OpenUri(g.VerifyUri));
        if (g.Launcher == "Epic" && !string.IsNullOrEmpty(g.LibraryUri)) add("\uE8F1", L.T("פתח בספריית Epic"), "library", () => GamesHost.OpenUri(g.LibraryUri));
        if (!string.IsNullOrEmpty(g.UninstallUri)) add("\uE74D", L.T("הסרה"), "uninstall", () => { GamesHost.OpenUri(g.UninstallUri); Close(); });
        body.Children.Add(acts);
        foreach (var x in Extras) { try { var el = x(g); if (el != null) body.Children.Add(el); } catch (Exception ex) { Crash.Log("game extra", ex); } }
        Grid.SetRow(body, 1); inner.Children.Add(body);

        card.Child = inner; Content = card;
        PreviewKeyDown += (o, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
        Loaded += (o, e) =>
        {
            open.Add(this);
            if (Glass.Offscreen) return;
            var s = new ScaleTransform(0.94, 0.94); card.RenderTransformOrigin = new Point(0.5, 0.5); card.RenderTransform = s;
            Motion.From(s, ScaleTransform.ScaleXProperty, 0.94, 1, 320, Motion.Spring); Motion.From(s, ScaleTransform.ScaleYProperty, 0.94, 1, 320, Motion.Spring);
            card.BeginAnimation(OpacityProperty, Motion.P(new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140))));
        };
        Closed += (o, e) => { open.Remove(this); try { Content = null; var hc = HostApp.Current; if (hc != null) hc.ScheduleTrim(); } catch { } };   // RAM: the hero art goes with the window
    }
    static CultureInfo Culture()
    {
        string c = L.Code; if (c == "zh") c = "zh-CN"; if (c == "pt") c = "pt-BR";
        try { return CultureInfo.GetCultureInfo(c); } catch { return CultureInfo.CurrentCulture; }
    }
    public void Present() { if (Glass.Offscreen) { ShowActivated = false; Show(); } else { Show(); Activate(); } }
}
