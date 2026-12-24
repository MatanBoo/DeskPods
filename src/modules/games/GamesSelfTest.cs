using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

// ---------------------------------------------------------------- Games folder selftests (no WPF): parsers on fixture files, the fallback tracker,
// "no launcher installed" behaviour and the on / off / on lifecycle. Runs inside DeskPods.exe --selftest and in the stand-alone parser test.
public static class GamesSelfTest
{
    public const string LibraryFoldersVdf = "\"libraryfolders\"\n{\n\t// comment line\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"{ROOT}\"\n\t\t\"label\"\t\t\"\"\n\t\t\"apps\"\n\t\t{\n\t\t\t\"730\"\t\t\"123\"\n\t\t}\n\t}\n\t\"1\"\n\t{\n\t\t\"path\"\t\t\"{LIB2}\"\n\t\t\"label\"\t\t\"Games \\\"SSD\\\"\"\n\t}\n}\n";
    public const string LibraryFoldersOld = "\"LibraryFolders\"\n{\n\t\"TimeNextStatsReport\"\t\t\"1700000000\"\n\t\"ContentStatsID\"\t\t\"-123\"\n\t\"1\"\t\t\"D:\\\\SteamLibrary\"\n}\n";
    public const string Manifest730 = "\"AppState\"\n{\n\t\"appid\"\t\t\"730\"\n\t\"Universe\"\t\t\"1\"\n\t\"name\"\t\t\"Counter-Strike 2\"\n\t\"StateFlags\"\t\t\"4\"\n\t\"installdir\"\t\t\"Counter-Strike Global Offensive\"\n\t\"LastUpdated\"\t\t\"1733900000\"\n\t\"SizeOnDisk\"\t\t\"35000000000\"\n\t\"UserConfig\"\n\t{\n\t\t\"language\"\t\t\"english\"\n\t}\n}\n";
    public const string ManifestRedist = "\"AppState\"\n{\n\t\"appid\"\t\t\"228980\"\n\t\"name\"\t\t\"Steamworks Common Redistributables\"\n\t\"StateFlags\"\t\t\"4\"\n\t\"installdir\"\t\t\"Steamworks Shared\"\n\t\"SizeOnDisk\"\t\t\"1000\"\n}\n";
    public const string ManifestProton = "\"AppState\"\n{\n\t\"appid\"\t\t\"2805730\"\n\t\"name\"\t\t\"Proton 9.0\"\n\t\"StateFlags\"\t\t\"4\"\n\t\"installdir\"\t\t\"Proton 9.0\"\n}\n";
    public const string ManifestDownloading = "\"AppState\"\n{\n\t\"appid\"\t\t\"1245620\"\n\t\"name\"\t\t\"ELDEN RING\"\n\t\"StateFlags\"\t\t\"1026\"\n\t\"installdir\"\t\t\"ELDEN RING\"\n}\n";
    public const string Manifest570 = "\"AppState\"\n{\n\t\"appid\"\t\t\"570\"\n\t\"name\"\t\t\"Dota 2\"\n\t\"StateFlags\"\t\t\"4\"\n\t\"installdir\"\t\t\"dota 2 beta\"\n\t\"LastUpdated\"\t\t\"1733000000\"\n\t\"SizeOnDisk\"\t\t\"60000000000\"\n}\n";
    public const string LoginUsers = "\"users\"\n{\n\t\"76561198000000001\"\n\t{\n\t\t\"AccountName\"\t\t\"old\"\n\t\t\"MostRecent\"\t\t\"0\"\n\t\t\"Timestamp\"\t\t\"1600000000\"\n\t}\n\t\"76561198000000002\"\n\t{\n\t\t\"AccountName\"\t\t\"main\"\n\t\t\"MostRecent\"\t\t\"1\"\n\t\t\"Timestamp\"\t\t\"1500000000\"\n\t}\n}\n";
    public const string LocalConfig = "\"UserLocalConfigStore\"\n{\n\t\"Software\"\n\t{\n\t\t\"Valve\"\n\t\t{\n\t\t\t\"Steam\"\n\t\t\t{\n\t\t\t\t\"apps\"\n\t\t\t\t{\n\t\t\t\t\t\"730\"\n\t\t\t\t\t{\n\t\t\t\t\t\t\"LastPlayed\"\t\t\"1734000000\"\n\t\t\t\t\t\t\"Playtime\"\t\t\"6150\"\n\t\t\t\t\t\t\"Playtime2wks\"\t\t\"90\"\n\t\t\t\t\t}\n\t\t\t\t\t\"440\"\n\t\t\t\t\t{\n\t\t\t\t\t\t\"cloud\"\t\t\"1\"\n\t\t\t\t\t}\n\t\t\t\t}\n\t\t\t}\n\t\t}\n\t}\n}\n";
    public const string EpicItem = "{\n\t\"FormatVersion\": 0,\n\t\"bIsIncompleteInstall\": false,\n\t\"LaunchExecutable\": \"FortniteGame/Binaries/Win64/FortniteLauncher.exe\",\n\t\"DisplayName\": \"Fortnite\",\n\t\"InstallLocation\": \"{EPICDIR}\",\n\t\"InstallSize\": 32212254720,\n\t\"AppName\": \"Fortnite\",\n\t\"MainGameAppName\": \"Fortnite\",\n\t\"CatalogNamespace\": \"fn\",\n\t\"CatalogItemId\": \"4fe75bbc5a674f4f9b356b5c90567da5\",\n\t\"AppCategories\": [\"public\", \"games\", \"applications\"]\n}\n";
    public const string EpicDlc = "{\"DisplayName\": \"Some DLC\", \"AppName\": \"DLC1\", \"MainGameAppName\": \"Fortnite\", \"InstallLocation\": \"C:\\\\x\", \"AppCategories\": [\"addons\"]}";
    public const string EpicIncomplete = "{\"DisplayName\": \"Half\", \"AppName\": \"Half\", \"bIsIncompleteInstall\": true, \"InstallLocation\": \"C:\\\\y\"}";
    public const string EpicEngine = "{\"DisplayName\": \"Unreal Engine\", \"AppName\": \"UE_5.3\", \"InstallLocation\": \"C:\\\\UE\", \"AppCategories\": [\"engines\"]}";
    public const string XboxConfig = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Game configVersion=\"1\">\n  <Identity Name=\"Microsoft.TestGame\" Publisher=\"CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US\" Version=\"1.0.0.0\"/>\n  <ExecutableList>\n    <Executable Name=\"Binaries\\TestGame.exe\" Id=\"Game\" TargetDeviceFamily=\"PC\"/>\n  </ExecutableList>\n  <ShellVisuals DefaultDisplayName=\"Test Game\" PublisherDisplayName=\"Microsoft\" Square150x150Logo=\"Logo150.png\" SplashScreenImage=\"Splash.png\"/>\n  <StoreId>9TESTGAME01</StoreId>\n</Game>\n";

    static string W(string dir, string rel, string text) { var p = Path.Combine(dir, rel); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p, text, new UTF8Encoding(false)); return p; }
    static string J(string p) { return p.Replace("\\", "\\\\"); }

    // builds a fake Steam + Epic + Xbox tree under root; returns the sources that point at it
    public static GameSources MakeFixture(string root)
    {
        string steam = Path.Combine(root, "Steam"), lib2 = Path.Combine(root, "Lib2"), epicM = Path.Combine(root, "EpicManifests"), epicDir = Path.Combine(root, "EpicGames", "Fortnite"), xbox = Path.Combine(root, "XboxGames");
        W(steam, Path.Combine("steamapps", "libraryfolders.vdf"), LibraryFoldersVdf.Replace("{ROOT}", J(steam)).Replace("{LIB2}", J(lib2)));
        W(steam, Path.Combine("steamapps", "appmanifest_730.acf"), Manifest730);
        W(steam, Path.Combine("steamapps", "appmanifest_228980.acf"), ManifestRedist);
        W(steam, Path.Combine("steamapps", "appmanifest_2805730.acf"), ManifestProton);
        W(steam, Path.Combine("steamapps", "appmanifest_1245620.acf"), ManifestDownloading);
        W(lib2, Path.Combine("steamapps", "appmanifest_570.acf"), Manifest570);
        Directory.CreateDirectory(Path.Combine(steam, "steamapps", "common", "Counter-Strike Global Offensive"));
        W(lib2, Path.Combine("steamapps", "common", "dota 2 beta", "game", "bin", "win64", "readme.txt"), "x");
        W(lib2, Path.Combine("steamapps", "common", "dota 2 beta", "dota2.exe"), "MZ");
        W(lib2, Path.Combine("steamapps", "common", "dota 2 beta", "unins000.exe"), "MZ");
        W(steam, Path.Combine("config", "loginusers.vdf"), LoginUsers);
        W(steam, Path.Combine("userdata", "39734274", "config", "localconfig.vdf"), LocalConfig);   // 76561198000000002 - base
        W(steam, Path.Combine("appcache", "librarycache", "730_library_600x900.jpg"), "jpg");              // old flat layout
        W(steam, Path.Combine("appcache", "librarycache", "570", "abc123", "library_600x900.jpg"), "jpg"); // new per-app layout
        W(steam, Path.Combine("appcache", "librarycache", "570", "library_hero.jpg"), "jpg");
        W(steam, Path.Combine("appcache", "librarycache", "570", "logo.png"), "png");
        Directory.CreateDirectory(epicDir);
        W(epicM, "A1B2.item", EpicItem.Replace("{EPICDIR}", J(epicDir)));
        W(epicM, "DLC.item", EpicDlc); W(epicM, "HALF.item", EpicIncomplete); W(epicM, "UE.item", EpicEngine); W(epicM, "broken.item", "{ not json");
        string xc = Path.Combine(xbox, "Test Game", "Content");
        W(xc, "MicrosoftGame.config", XboxConfig); W(xc, "Logo150.png", "png"); W(xc, "Splash.png", "png");
        var s = new GameSources { SteamRoot = steam, EpicManifests = epicM }; s.XboxRoots.Add(xbox);
        return s;
    }

    public static void Run(Action<string, bool> chk, string tmp)
    {
        string root = Path.Combine(tmp, "games_fixture"); Directory.CreateDirectory(root);
        GameSources src = null;
        try { src = MakeFixture(root); } catch (Exception ex) { chk("games: fixture tree written (" + ex.Message + ")", false); return; }

        // ---- VDF / ACF
        var v = Vdf.Parse(LibraryFoldersVdf.Replace("{ROOT}", "C:\\\\Program Files (x86)\\\\Steam").Replace("{LIB2}", "D:\\\\SteamLibrary"));
        var lf = v.Node("libraryfolders");
        chk("games vdf: nested blocks, // comments, escaped \\\\ and \\\" are parsed (libraryfolders.vdf)", lf != null && lf.Order.Count == 2 && lf.Node("0").Str("path") == "C:\\Program Files (x86)\\Steam" && lf.Node("1").Str("label") == "Games \"SSD\"" && lf.Node("0").Node("apps").Str("730") == "123");
        chk("games vdf: keys are case-insensitive and garbage / empty input never throws", v.Node("LIBRARYFOLDERS") != null && Vdf.Parse("").Order.Count == 0 && Vdf.Parse("\"a\" { \"b\" ").Order.Count == 1 && Vdf.Parse(null).Order.Count == 0);
        var libs = GameScan.SteamLibraries(src.SteamRoot);
        chk("games steam: libraryfolders.vdf gives every library once (Steam folder + 2nd drive: " + libs.Count + ")", libs.Count == 2 && libs.Any(x => x.EndsWith("Lib2")));
        string oldRoot = Path.Combine(tmp, "games_oldsteam"); W(oldRoot, Path.Combine("steamapps", "libraryfolders.vdf"), LibraryFoldersOld);
        var oldLibs = GameScan.SteamLibraries(oldRoot);
        chk("games steam: the old libraryfolders.vdf format (\"1\" \"D:\\\\SteamLibrary\") is read too, stats keys ignored", oldLibs.Count == 2 && oldLibs.Any(x => x.Contains("SteamLibrary")));
        var g730 = GameScan.ParseAppManifest(Vdf.Parse(Manifest730), "C:\\Steam");
        chk("games steam: appmanifest_730.acf -> name, appid, size on disk, update time, launch / verify / uninstall links", g730 != null && g730.Name == "Counter-Strike 2" && g730.Id == "730" && g730.SizeBytes == 35000000000L && g730.UpdatedUnix == 1733900000 && g730.LaunchUri == "steam://rungameid/730" && g730.VerifyUri == "steam://validate/730" && g730.UninstallUri == "steam://uninstall/730" && g730.InstallDir.Contains("Counter-Strike Global Offensive"));
        chk("games steam: tools and redistributables are skipped (Steamworks Common Redistributables, Proton)", GameScan.ParseAppManifest(Vdf.Parse(ManifestRedist), "C:\\S") == null && GameScan.ParseAppManifest(Vdf.Parse(ManifestProton), "C:\\S") == null && GameScan.IsSteamTool("1070560", "x") && !GameScan.IsSteamTool("730", "Counter-Strike 2"));
        chk("games steam: a game still downloading (StateFlags without 'fully installed') is not listed", GameScan.ParseAppManifest(Vdf.Parse(ManifestDownloading), "C:\\S") == null);
        chk("games steam: loginusers.vdf picks the MostRecent account (userdata id 39734274)", GameScan.SteamActiveAccount(src.SteamRoot) == "39734274");
        var pt = GameScan.SteamPlaytime(Vdf.Parse(LocalConfig));
        chk("games steam: localconfig.vdf -> Playtime 6150 min + LastPlayed for 730; an app without values is not invented", pt.ContainsKey("730") && pt["730"].Minutes == 6150 && pt["730"].LastPlayed == 1734000000 && !pt.ContainsKey("440"));
        var steam = GameScan.ScanSteam(src.SteamRoot);
        var s730 = steam.FirstOrDefault(x => x.Id == "730"); var s570 = steam.FirstOrDefault(x => x.Id == "570");
        chk("games steam: full scan finds 2 games over 2 libraries and skips tools / downloads (" + string.Join(", ", steam.Select(x => x.Name).ToArray()) + ")", steam.Count == 2 && s730 != null && s570 != null);
        chk("games steam: art from the local library cache, old flat names and the new per-app folders (cover, hero, logo)", s730 != null && s730.ArtPortrait != null && s730.ArtPortrait.EndsWith("730_library_600x900.jpg") && s570 != null && s570.ArtPortrait != null && s570.ArtPortrait.EndsWith("library_600x900.jpg") && s570.ArtHero != null && s570.ArtLogo != null);
        chk("games steam: playtime + last played come from Steam itself (730), screenshots folder under userdata\\<id>\\760", s730 != null && s730.LauncherMinutes == 6150 && s730.LauncherLastPlayed == 1734000000 && s730.ScreenshotsDir != null && s730.ScreenshotsDir.Contains("760"));
        chk("games steam: a game Steam has no playtime for (570) needs DeskPods' fallback tracker", s570 != null && s570.LauncherMinutes < 0 && GameStats.NeedsTracker(s570) && !GameStats.NeedsTracker(s730));

        // ---- Epic
        var ep = GameScan.ParseEpicItem(EpicItem.Replace("{EPICDIR}", "C:\\\\Program Files\\\\Epic Games\\\\Fortnite"));
        chk("games epic: .item manifest -> name, install folder, size, exe and the launcher link", ep != null && ep.Name == "Fortnite" && ep.SizeBytes == 32212254720L && ep.InstallDir.EndsWith("Fortnite") && ep.ExeNames.Contains("fortnitelauncher.exe")
            && ep.LaunchUri == "com.epicgames.launcher://apps/fn%3A4fe75bbc5a674f4f9b356b5c90567da5%3AFortnite?action=launch&silent=true");
        chk("games epic: DLC, unfinished installs, engines and broken files are skipped", GameScan.ParseEpicItem(EpicDlc) == null && GameScan.ParseEpicItem(EpicIncomplete) == null && GameScan.ParseEpicItem(EpicEngine) == null && GameScan.ParseEpicItem("{ not json") == null);
        var epics = GameScan.ScanEpic(src.EpicManifests);
        chk("games epic: manifests folder scan finds exactly 1 game (" + epics.Count + ")", epics.Count == 1 && epics[0].Id == "Fortnite" && GameStats.NeedsTracker(epics[0]));

        // ---- Xbox
        chk("games xbox: package family name hash (Microsoft publisher -> 8wekyb3d8bbwe)", GameScan.PublisherId("CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US") == "8wekyb3d8bbwe");
        var xb = GameScan.ScanXbox(src.XboxRoots, null);
        var x0 = xb.FirstOrDefault();
        chk("games xbox: XboxGames\\<game>\\Content\\MicrosoftGame.config -> name, launch via shell:AppsFolder, Store link, local art", xb.Count == 1 && x0.Name == "Test Game" && x0.LaunchUri == "shell:AppsFolder\\Microsoft.TestGame_8wekyb3d8bbwe!Game" && x0.StoreUri == "ms-windows-store://pdp/?ProductId=9TESTGAME01" && x0.ArtPortrait != null && x0.ArtHero != null && x0.ExeNames.Contains("testgame.exe"));

        // ---- no launcher installed (CI): empty results, never an exception
        bool threw = false; int none = -1;
        try
        {
            string nowhere = Path.Combine(tmp, "no_such_launcher_" + Guid.NewGuid().ToString("N"));
            none = GameScan.ScanSteam(null).Count + GameScan.ScanSteam(nowhere).Count + GameScan.ScanEpic(null).Count + GameScan.ScanEpic(nowhere).Count + GameScan.ScanXbox(null, null).Count + GameScan.ScanXbox(new[] { nowhere }, new[] { nowhere }).Count
                + GameScan.SteamLibraries(nowhere).Count - 1 + (GameScan.SteamActiveAccount(nowhere) == null ? 0 : 1);
        }
        catch { threw = true; }
        chk("games: with no Steam / Epic / Xbox installed every scanner returns nothing and never throws", !threw && none == 0);

        // ---- launcher first, DeskPods only as a fallback
        var tr = new PlayRecord { Seconds = 7200, LastPlayed = 1700000000 };
        var a = GameStats.Resolve(s730, tr);
        chk("games playtime: Steam's own playtime / last played win over DeskPods' numbers", a.Minutes == 6150 && a.MinutesFromLauncher && a.LastPlayed == 1734000000 && a.LastFromLauncher);
        var b = GameStats.Resolve(epics[0], tr);
        chk("games playtime: no launcher value -> DeskPods' own tracker (120 min)", b.Minutes == 120 && !b.MinutesFromLauncher && b.LastPlayed == 1700000000 && !b.LastFromLauncher);
        var c = GameStats.Resolve(epics[0], null);
        chk("games playtime: no launcher value and nothing tracked -> unknown (not 0)", c.Minutes == -1 && c.LastPlayed == 0);
        var half = new GameInfo { LauncherMinutes = 30 };
        var hres = GameStats.Resolve(half, tr);
        chk("games playtime: per field (launcher playtime kept, missing last played from the tracker); launcher data never changed", hres.Minutes == 30 && hres.MinutesFromLauncher && hres.LastPlayed == 1700000000 && half.LauncherMinutes == 30 && half.LauncherLastPlayed == 0);

        // ---- fallback tracker
        var t = new PlayTracker(); var t0 = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);
        t.Tick(t0, new[] { "epic:Fortnite" });
        t.Tick(t0.AddSeconds(30), new[] { "epic:Fortnite" });
        t.Tick(t0.AddSeconds(90), new[] { "epic:Fortnite" });
        var rec = t.Get("epic:Fortnite");
        chk("games tracker: start + 2 polls -> 90 s played, last played = now", rec != null && rec.Seconds == 90 && rec.LastPlayed == GameScan.Unix(t0.AddSeconds(90)));
        t.Tick(t0.AddSeconds(120), new string[0]);
        t.Tick(t0.AddSeconds(600), new[] { "epic:Fortnite" });
        chk("games tracker: the time while the game was closed is not counted", t.Get("epic:Fortnite").Seconds == 90);
        t.Tick(t0.AddHours(3), new[] { "epic:Fortnite" });
        chk("games tracker: a long gap (PC asleep) is not counted as play time", t.Get("epic:Fortnite").Seconds == 90 && t.Get("epic:Fortnite").LastPlayed == GameScan.Unix(t0.AddHours(3)));
        var t2 = new PlayTracker(); t2.Load(t.ToJson());
        chk("games tracker: saved file round-trips (playtime + last played)", t2.Get("epic:Fortnite") != null && t2.Get("epic:Fortnite").Seconds == 90 && t2.Get("epic:Fortnite").LastPlayed == t.Get("epic:Fortnite").LastPlayed && new PlayTracker().ToJson() == "{}");
        var procs = new List<KeyValuePair<string, string>> {
            new KeyValuePair<string, string>("fortnitelauncher.exe", Path.Combine(epics[0].InstallDir, "FortniteGame", "Binaries", "Win64", "FortniteLauncher.exe")),
            new KeyValuePair<string, string>("dota2.exe", Path.Combine(tmp, "elsewhere", "dota2.exe")) };
        var m = GameProc.Match(new List<GameInfo> { epics[0], s570 }, procs);
        chk("games tracker: a process counts only when its name AND folder match the game (" + string.Join(",", m.ToArray()) + ")", m.Count == 1 && m[0] == "epic:Fortnite");
        chk("games tracker: exe names for a Steam game without playtime are guessed from its folder (uninstallers skipped)", s570 != null && GameScan.GuessExeNames(s570.InstallDir).Contains("dota2.exe") && !GameScan.GuessExeNames(s570.InstallDir).Any(x => x.StartsWith("unins")));

        // ---- cache + formatting
        var all = steam.Concat(epics).Concat(xb).ToList();
        var back = GameScan.FromJson(GameScan.ToJson(all));
        chk("games cache: games.json round-trips every game (" + back.Count + ")", back.Count == all.Count && GameScan.Signature(back) == GameScan.Signature(all) && back.Any(x => x.ExeNames.Contains("testgame.exe")));
        Func<string, string> heb = k => k;
        var now = new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
        chk("games format: last played as today / yesterday / days / months / over a year",
            GameFmt.Relative(GameScan.Unix(now), now, heb) == "היום" && GameFmt.Relative(GameScan.Unix(now.AddDays(-1)), now, heb) == "אתמול" && GameFmt.Relative(GameScan.Unix(now.AddDays(-3)), now, heb) == "לפני 3 ימים"
            && GameFmt.Relative(GameScan.Unix(now.AddDays(-65)), now, heb) == "לפני 2 חודשים" && GameFmt.Relative(GameScan.Unix(now.AddDays(-500)), now, heb) == "לפני יותר משנה" && GameFmt.Relative(0, now, heb) == null);
        chk("games format: playtime and size", GameFmt.Playtime(0, heb) == "עוד לא שוחק" && GameFmt.Playtime(45, heb) == "45 דקות" && GameFmt.Playtime(-1, heb) == null && GameFmt.Size(0) == null && GameFmt.Size(35000000000L).EndsWith("GB"));

        // ---- on / off / on lifecycle
        string data = Path.Combine(tmp, "dp_data", "games");
        var e = new GamesEngine(data); e.Sources = () => src; e.TrackerIntervalMs = 3600000;
        var running = new List<KeyValuePair<string, string>>(); e.ProcessLister = () => running;
        e.Decorate = (g, en) => { var tiles = Path.Combine(en.DataDir, "tiles"); Directory.CreateDirectory(tiles); File.WriteAllText(Path.Combine(tiles, g.Id.GetHashCode().ToString("x") + ".png"), "tile"); };
        int changedNull = 0, changedList = 0; e.Changed += l => { if (l == null) changedNull++; else changedList++; };
        e.Enable(false); bool scanned = e.Scan(e.Generation);
        chk("games on: scan finds the 4 fixture games, writes DeskPods' own cache + tiles, starts watchers and the playtime monitor",
            scanned && e.Games.Count == 4 && File.Exists(e.CacheFile) && Directory.Exists(Path.Combine(data, "tiles")) && e.WatcherCount >= 2 && e.TrackerRunning && changedList == 1);
        running.Add(procs[0]); e.TrackTick(new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc)); e.TrackTick(new DateTime(2026, 12, 14, 10, 1, 0, DateTimeKind.Utc));
        chk("games on: the fallback monitor records a running Epic game (60 s) in DeskPods' playtime file", e.Play.Get("epic:Fortnite") != null && e.Play.Get("epic:Fortnite").Seconds == 60 && File.Exists(e.PlayFile));
        string libFile = Path.Combine(src.SteamRoot, "steamapps", "appmanifest_730.acf"); string libBefore = File.ReadAllText(libFile);
        e.Disable();
        chk("games off: watchers and the playtime monitor stop at once, the game list is empty",
            !e.Enabled && e.WatcherCount == 0 && !e.TrackerRunning && e.Games.Count == 0 && changedNull == 1);
        chk("games off: DeskPods' own games data (list, tiles, playtime) is deleted completely", !Directory.Exists(data) && e.Play.Count == 0);
        chk("games off: the launchers' own files are untouched", File.Exists(libFile) && File.ReadAllText(libFile) == libBefore && File.Exists(Path.Combine(src.EpicManifests, "A1B2.item")) && Directory.Exists(Path.Combine(src.XboxRoots[0], "Test Game")));
        bool stale = e.Scan(e.Generation - 1); e.TrackTick(); e.Poke();
        chk("games off: a late scan / poll / file change does nothing and writes nothing", !stale && !Directory.Exists(data) && e.WatcherCount == 0);
        e.Enable(false);
        chk("games on again: starts from scratch (no old list, no old playtime)", e.Games.Count == 0 && e.Play.Count == 0 && !File.Exists(e.PlayFile));
        bool scanned2 = e.Scan(e.Generation);
        chk("games on again: everything is rebuilt fresh (4 games, cache, tiles, watchers, monitor)", scanned2 && e.Games.Count == 4 && File.Exists(e.CacheFile) && Directory.Exists(Path.Combine(data, "tiles")) && e.WatcherCount >= 2 && e.TrackerRunning);
        e.Disable();
        chk("games off (2nd time): nothing left behind", !Directory.Exists(data) && e.WatcherCount == 0 && !e.TrackerRunning);

        var none2 = new GamesEngine(Path.Combine(tmp, "dp_data2", "games")); none2.Sources = () => new GameSources { SteamRoot = Path.Combine(tmp, "nope1"), EpicManifests = Path.Combine(tmp, "nope2") };
        none2.Enable(false); bool sc3 = none2.Scan(none2.Generation);
        chk("games on, no launchers installed: an empty list, no watchers, no monitor, no crash", sc3 && none2.Games.Count == 0 && none2.WatcherCount == 0 && !none2.TrackerRunning);
        none2.Disable();
        var safe = new GamesEngine(Path.Combine(tmp, "not_ours")); Directory.CreateDirectory(safe.DataDir); safe.Enable(false); safe.Disable();
        chk("games off: refuses to delete any folder that is not DeskPods' own \"games\" folder", Directory.Exists(Path.Combine(tmp, "not_ours")));        RunExtras(chk, tmp);
    }
    // ---- v2: newer Steam art layout, other launchers (installed-apps list), Steam game icons, the user's hidden / added games
    static UninstallEntry U(string key, string name, string pub, string loc, string icon, string un) { return new UninstallEntry { Key = key, Name = name, Publisher = pub, Location = loc, Icon = icon, UninstallString = un }; }
    public static void RunExtras(Action<string, bool> chk, string tmp)
    {
        string root = Path.Combine(tmp, "dp_games_fx2"); try { if (Directory.Exists(root)) Directory.Delete(root, true); } catch { }
        // Steam: cover kept as library_capsule in a hash subfolder + the small icon <40 hex>.jpg
        string steam = Path.Combine(root, "Steam");
        string hex = "d0444b79e8e51175c46cc2ae7c48f20fc9ad3015";
        W(steam, Path.Combine("appcache", "librarycache", "4859720", "2ed4a2c3dfd90fe71ad85a21f8addc3e0daaf827", "library_capsule.jpg"), "jpg");
        W(steam, Path.Combine("appcache", "librarycache", "4859720", "2dbdabf78218417fe9a6283f448e14cc21343a09", "library_hero.jpg"), "jpg");
        W(steam, Path.Combine("appcache", "librarycache", "4859720", hex + ".jpg"), "jpg");
        var sg = new GameInfo { Id = "4859720", Launcher = "Steam", Name = "Nekome" }; GameScan.FindSteamArt(steam, sg);
        chk("games art: newer Steam cache layout -> the cover comes from library_capsule, the small icon from the <hash>.jpg",
            sg.ArtPortrait != null && sg.ArtPortrait.EndsWith("library_capsule.jpg") && sg.ArtHero != null && sg.ArtIcon != null && sg.ArtIcon.EndsWith(hex + ".jpg"));
        string tinyDir = Path.Combine(tmp, "tiny-logo"); Directory.CreateDirectory(tinyDir);
        string tinyLogo = Path.Combine(tinyDir, "logo.png"), tinyHero = Path.Combine(tinyDir, "hero.png");
        using (var b = new System.Drawing.Bitmap(32, 32)) { using (var g = System.Drawing.Graphics.FromImage(b)) g.Clear(System.Drawing.Color.Red); b.Save(tinyLogo, System.Drawing.Imaging.ImageFormat.Png); }
        using (var b = new System.Drawing.Bitmap(200, 100)) { using (var g = System.Drawing.Graphics.FromImage(b)) g.Clear(System.Drawing.Color.Blue); b.Save(tinyHero, System.Drawing.Imaging.ImageFormat.Png); }
        var tiny = new GameInfo { Key = "tiny-logo", Name = "Tiny Logo", ArtLogo = tinyLogo, ArtHero = tinyHero };
        string tinyTile = GamesHost.MakeTile(tiny, Path.Combine(tinyDir, "out"));
        chk("games tile: a logo under 64 px is skipped and the hero art is used", tinyTile != null && GamesHost.TileKind == "wide");
        // Steam's big .ico for each game ("Steam App <id>" in the installed-apps list)
        string ico = W(steam, Path.Combine("steam", "games", hex + ".ico"), "ico");
        var sl = new List<GameInfo> { sg };
        GameScan.ApplySteamIcons(sl, new[] { U("Steam App 4859720", "Nekome", "ProbablyMonsters", "", ico, null), U("Steam App 1", "Other", "x", "", Path.Combine(steam, "missing.ico"), null) });
        chk("games icons: Steam's own big game icon (.ico) is used when it exists", sg.ArtIcon == ico);
        // other launchers
        string gta = Path.Combine(root, "S", "Grand Theft Auto V Enhanced"), mp3 = Path.Combine(root, "D", "Max Payne 3"), fc = Path.Combine(root, "U", "Far Cry"), val = Path.Combine(root, "Riot Games", "VALORANT");
        string gtaExe = W(gta, "GTA5_Enhanced.exe", "x"), mpExe = W(mp3, "MaxPayne3.exe", "x"); W(fc, "fc.exe", "x"); W(val, "live" + Path.DirectorySeparatorChar + "VALORANT.exe", "x");
        string rsLauncher = W(Path.Combine(root, "L"), "Launcher.exe", "x");
        string dupDir = Path.Combine(root, "SteamLibrary", "common", "Grand Theft Auto IV"); W(dupDir, "GTAIV.exe", "x");
        var entries = new List<UninstallEntry> {
            U("Grand Theft Auto V Enhanced", "Grand Theft Auto V Enhanced", "Rockstar Games", gta, "\"" + gtaExe + "\"", null),
            U("{1AA94747}", "Max Payne 3", "Rockstar Games", mp3, "\"" + mpExe + "\",0", null),
            U("Rockstar Games Launcher", "Rockstar Games Launcher", "Rockstar Games", Path.Combine(root, "L"), "\"" + rsLauncher + "\"", null),
            U("Rockstar Games Social Club", "Rockstar Games SDK", "Rockstar Games", "", "x.exe", null),
            U("Steam App 12210", "Grand Theft Auto IV", "Rockstar North", dupDir, null, null),
            U("GTA IV copy", "GTA IV (Rockstar)", "Rockstar Games", dupDir, Path.Combine(dupDir, "GTAIV.exe"), null),
            U("Uplay Install 5678", "Far Cry", "Ubisoft", fc, null, null),
            U("Ubisoft-Sentinel", "Ubisoft Anti-Cheat", "Ubisoft", fc, null, null),
            U("Riot Game valorant.live", "VALORANT", "Riot Games, Inc", val, null, "\"C:\\Riot Games\\Riot Client\\RiotClientServices.exe\" --uninstall-product=valorant --uninstall-patchline=live"),
            U("Riot Game Riot_Client.", "Riot Client", "Riot Games, Inc", val, null, "\"C:\\Riot Games\\Riot Client\\RiotClientServices.exe\" --uninstall-product=Riot_Client --uninstall-patchline=KeystoneFoundationLiveWin"),
            U("Firefox", "Mozilla Firefox", "Mozilla", root, null, null),
            U("Ghost", "Red Dead Redemption 2", "Rockstar Games", Path.Combine(root, "nope"), Path.Combine(root, "nope", "RDR2.exe"), null) };
        var already = new List<GameInfo> { new GameInfo { Key = "steam:12210", Name = "Grand Theft Auto IV: The Complete Edition", InstallDir = dupDir } };
        var other = GameScan.ScanUninstall(entries, already);
        var names = other.Select(x => x.Name).OrderBy(x => x).ToArray();
        chk("games: other launchers from Windows' installed-apps list (Rockstar x2, Ubisoft, Riot); launchers, SDKs, anti-cheat, other apps, missing folders and Steam copies skipped (" + string.Join(", ", names) + ")",
            names.SequenceEqual(new[] { "Far Cry", "Grand Theft Auto V Enhanced", "Max Payne 3", "VALORANT" }));
        var g5 = other.FirstOrDefault(x => x.Name.StartsWith("Grand")); var mp = other.FirstOrDefault(x => x.Name == "Max Payne 3"); var fcg = other.FirstOrDefault(x => x.Name == "Far Cry"); var vg = other.FirstOrDefault(x => x.Name == "VALORANT");
        chk("games: Rockstar games start through the Rockstar launcher (-launchTitleInFolder), icon + tracking from their own exe (quotes and \",0\" removed), Ubisoft via uplay://, Riot via its client; stable keys",
            g5 != null && g5.Launcher == "Rockstar" && g5.LaunchUri == "\"" + rsLauncher + "\" -launchTitleInFolder \"" + gta + "\"" && g5.Exe == gtaExe && g5.ExeNames.Contains("gta5_enhanced.exe") && g5.Key.StartsWith("rockstar:")
            && mp != null && mp.Exe == mpExe && fcg != null && fcg.LaunchUri == "uplay://launch/5678/0" && vg != null && vg.LaunchUri.Contains("--launch-product=valorant") && vg.LaunchUri.Contains("--launch-patchline=live")
            && GameScan.ScanUninstall(entries, already).Select(x => x.Key).SequenceEqual(other.Select(x => x.Key)));
        // Epic: a manifest left behind after the game folder is gone (uninstalled / drive removed) is not a game any more
        var srcE = MakeFixture(Path.Combine(root, "fx_epic"));
        var epicBefore = GameScan.ScanEpic(srcE.EpicManifests);
        bool moved = false; if (epicBefore.Count > 0 && Directory.Exists(epicBefore[0].InstallDir)) { Directory.Move(epicBefore[0].InstallDir, epicBefore[0].InstallDir + "_gone"); moved = true; }
        var epicAfter = GameScan.ScanEpic(srcE.EpicManifests);
        chk("games: an Epic game whose install folder no longer exists is left out (" + epicBefore.Count + " -> " + epicAfter.Count + ")", moved && epicAfter.Count == epicBefore.Count - 1 && File.Exists(Path.Combine(srcE.EpicManifests, "A1B2.item")));
        // the user's own choices: hide / add by hand, kept across rescans and restarts, wiped when the feature is turned off
        var src = MakeFixture(Path.Combine(root, "fx")); src.Uninstall = entries;
        string data = Path.Combine(root, "dp_data", "games");
        var e = new GamesEngine(data); e.Sources = () => src; e.TrackerIntervalMs = 3600000;
        int changed = 0; e.Changed += l => changed++;
        e.Enable(false); e.Scan(e.Generation);
        int total = e.AllGames.Count;
        chk("games: Steam / Epic / Xbox fixtures + the other-launcher games (4 + 1 not owned by Steam in this fixture) are all found (" + total + ")", total == 9 && e.Games.Count == 9);
        string hideKey = e.Games.First(x => x.Name == "Max Payne 3").Key; int ch0 = changed;
        e.SetHidden(hideKey, true);
        chk("games hide: a hidden game leaves the folder at once (still listed in Settings)", e.Games.Count == 8 && e.AllGames.Count == 9 && e.IsHidden(hideKey) && changed == ch0 + 1 && File.Exists(e.ChoicesFile));
        e.Scan(e.Generation);
        chk("games hide: stays hidden after a rescan", e.Games.Count == 8 && !e.Games.Any(x => x.Key == hideKey));
        string myExe = W(Path.Combine(root, "MyGames", "Indie"), "Indie.exe", "x");
        var mg = GameScan.ManualGame(myExe, myExe, "My Indie Game");
        bool added = e.AddManual(mg); bool again = e.AddManual(GameScan.ManualGame(myExe, myExe, "dup"));
        chk("games add: a game added by hand shows up at once (once only), launches its exe, tracked by its exe name", added && !again && e.Games.Any(x => x.Key == mg.Key && x.Launcher == "Manual" && x.LaunchUri == myExe) && mg.ExeNames.Contains("indie.exe") && e.Games.Count == 9);
        e.Scan(e.Generation);
        chk("games add: stays after a rescan", e.Games.Any(x => x.Key == mg.Key) && e.Games.Count == 9);
        var e2 = new GamesEngine(data); e2.Sources = () => src; e2.TrackerIntervalMs = 3600000; e2.Enable(false);
        bool fromCache = e2.Games.Any(x => x.Key == mg.Key) && !e2.Games.Any(x => x.Key == hideKey);
        e2.Scan(e2.Generation);
        chk("games choices: kept after a restart (from the cache at once, and after the first scan)", fromCache && e2.Games.Any(x => x.Key == mg.Key) && e2.IsHidden(hideKey) && e2.Games.Count == 9);
        bool rem = e2.RemoveManual(mg.Key); e2.SetHidden(hideKey, false);
        chk("games: remove a hand-added game / show a hidden one again", rem && !e2.Games.Any(x => x.Key == mg.Key) && e2.Games.Any(x => x.Key == hideKey) && e2.Games.Count == 9);
        e2.SetHidden(hideKey, true); e2.AddManual(mg);
        e2.Disable();
        chk("games off: the hidden / added choices are deleted with everything else", !Directory.Exists(data) && e2.HiddenCount == 0 && e2.ManualCount == 0 && e2.AllGames.Count == 0);
        e2.Enable(false); e2.Scan(e2.Generation);
        chk("games on again: no old choices (nothing hidden, nothing added), all 9 games back", e2.Games.Count == 9 && e2.HiddenCount == 0 && e2.ManualCount == 0 && !e2.Games.Any(x => x.Key == mg.Key));
        e2.Disable(); e.Disable();
        var cj = new GameChoices(); cj.Hidden.Add("steam:1"); cj.Manual.Add(mg); var cj2 = GameChoices.FromJson(cj.ToJson());
        chk("games choices file: round trip (hidden + added games)", cj2.Hidden.Contains("steam:1") && cj2.Manual.Count == 1 && cj2.Manual[0].Key == mg.Key && cj2.Manual[0].Exe == myExe && GameChoices.FromJson("garbage").Manual.Count == 0);
        try { Directory.Delete(root, true); } catch { }
        RunV4(chk, tmp);
        LayoutSelfTest.Run(chk);
    }

    // ---- v0.10: the Games folder's order and Game Mode
    static void RunV4(Action<string, bool> chk, string tmp)
    {
        var a = new GameInfo { Key = "steam:1", Name = "Alpha", LauncherLastPlayed = 1000 };
        var b = new GameInfo { Key = "epic:b", Name = "beta" };                     // only DeskPods' tracker knows it
        var c = new GameInfo { Key = "steam:3", Name = "Charlie", LauncherLastPlayed = 3000 };
        var d = new GameInfo { Key = "xbox:d", Name = "Delta" };                    // never played
        var e = new GameInfo { Key = "steam:5", Name = "echo", LauncherLastPlayed = 500 };
        var trk = new Dictionary<string, PlayRecord> { { "epic:b", new PlayRecord { LastPlayed = 2000 } }, { "steam:1", new PlayRecord { LastPlayed = 9999 } } };
        Func<string, PlayRecord> tr = k => trk.ContainsKey(k) ? trk[k] : null;
        var list = new List<GameInfo> { d, c, e, a, b };
        chk("games sort: by name A-Z (case-insensitive)", string.Join(",", GameSort.Apply(list, "name", tr).Select(x => x.Name).ToArray()) == "Alpha,beta,Charlie,Delta,echo");
        chk("games sort: recently played first; launcher value before DeskPods' tracker; never played last by name",
            string.Join(",", GameSort.Apply(list, "recent", tr).Select(x => x.Name).ToArray()) == "Charlie,beta,Alpha,echo,Delta");
        chk("games sort: unknown value falls back to by name", GameSort.Norm("whatever") == "name" && GameSort.Norm("recent") == "recent");
        var ch = new GameChoices(); ch.Sort = "recent"; ch.Hidden.Add("x"); var back = GameChoices.FromJson(ch.ToJson());
        chk("games sort: the choice is saved with the Games choices (choices.json)", back.Sort == "recent" && back.Hidden.Contains("x") && GameChoices.FromJson("{\"hidden\":[]}").Sort == "name");
        {   // engine: persists across rescans, re-sorts live when play data changes, wiped when the feature is turned off
            string root = Path.Combine(tmp, "dp_games_v4"); try { if (Directory.Exists(root)) Directory.Delete(root, true); } catch { }
            var src = MakeFixture(root); string data = Path.Combine(root, "games");
            var en = new GamesEngine(data); en.Sources = () => src; en.TrackerIntervalMs = 3600000; en.Enable(false); en.Scan(en.Generation);
            int published = 0; en.Changed += l => published++;
            bool set = en.SetSort("recent");
            en.Scan(en.Generation);
            bool kept = en.SortMode == "recent" && File.ReadAllText(en.ChoicesFile).Contains("recent");
            var g2 = new GamesEngine(data); g2.Sources = () => src; g2.TrackerIntervalMs = 3600000; g2.Enable(false);
            bool reload = g2.SortMode == "recent"; g2.Disable();
            en.Disable();
            var en2 = new GamesEngine(data); en2.Sources = () => src; en2.Enable(false);
            chk("games sort: saved, kept after a rescan and a restart, and the folder re-sorts at once", set && kept && reload && published >= 1);
            chk("games sort: turning the Games folder off wipes the choice (back to by name)", en2.SortMode == "name"); en2.Disable();
            var en3 = new GamesEngine(data); en3.Sources = () => src; en3.TrackerIntervalMs = 3600000; en3.Enable(false); en3.Scan(en3.Generation); en3.SetSort("recent");
            var keys0 = en3.Games.Select(x => x.Key).ToList(); var target = en3.Games.LastOrDefault();
            if (target != null) { en3.Play.Tick(DateTime.UtcNow, new[] { target.Key }); en3.Resort(); }
            var keys1 = en3.Games.Select(x => x.Key).ToList();
            bool live = target == null || !GameStats.NeedsTracker(target) || keys1[0] == target.Key;
            chk("games sort: a game just played moves up right away (live re-sort)", live && keys1.Count == keys0.Count); en3.Disable();
        }
        // Game Mode
        var games = new List<GameInfo> {
            new GameInfo { Key = "steam:730", Name = "CS2", InstallDir = @"D:\SteamLibrary\steamapps\common\Counter-Strike Global Offensive" },
            new GameInfo { Key = "epic:fn", Name = "Fortnite", InstallDir = @"C:\Program Files\Epic Games\Fortnite", Exe = @"C:\Program Files\Epic Games\Fortnite\FortniteGame\Binaries\Win64\FortniteClient-Win64-Shipping.exe" },
            new GameInfo { Key = "bad:root", Name = "Weird", InstallDir = @"D:\" },
            new GameInfo { Key = "bad:pf", Name = "Weird2", InstallDir = @"C:\Program Files" } };
        chk("game mode: a program inside a game's install folder is that game", GameModeMatch.Match(games, @"D:\SteamLibrary\steamapps\common\Counter-Strike Global Offensive\game\bin\win64\cs2.exe") == "steam:730");
        chk("game mode: the game's own exe matches (any case / slashes)", GameModeMatch.Match(games, @"c:/program files/epic games/fortnite/FortniteGame/Binaries/Win64/FortniteClient-Win64-Shipping.exe") == "epic:fn");
        chk("game mode: launchers, other apps, drive roots and shared folders never count as a game",
            GameModeMatch.Match(games, @"C:\Program Files (x86)\Steam\steam.exe") == null && GameModeMatch.Match(games, @"D:\Tools\notepad.exe") == null
            && GameModeMatch.Match(games, @"C:\Program Files\Mozilla Firefox\firefox.exe") == null && GameModeMatch.Match(games, @"D:\SteamLibrary\steamapps\common2\x.exe") == null);
        var gm = new GameModeState(); var t0 = new DateTime(2026, 12, 14, 16, 0, 0, DateTimeKind.Utc);
        gm.Launched("steam:730", t0);
        int s1 = gm.Update(new string[0], t0.AddSeconds(5));          // the launcher is still starting it
        int s2 = gm.Update(new[] { "steam:730" }, t0.AddSeconds(20)); // the game is up -> quiet
        int s3 = gm.Update(new[] { "steam:730" }, t0.AddSeconds(60));
        int s4 = gm.Update(new string[0], t0.AddSeconds(900));        // the game closed -> wake up
        chk("game mode: goes quiet when the game starts, stays quiet while it runs, wakes up when it closes", s1 == 0 && s2 == 1 && s3 == 0 && s4 == -1 && !gm.Active);
        chk("game mode: watches closely only for a while after a launch from the folder", gm.WatchingLaunch(t0.AddSeconds(30)) == false);
        var gm2 = new GameModeState(); gm2.Launched("x", t0);
        chk("game mode: the launch watch ends after 2 minutes", gm2.WatchingLaunch(t0.AddSeconds(60)) && !gm2.WatchingLaunch(t0.AddSeconds(130)));
        var gm3 = new GameModeState(); gm3.Update(new[] { "a", "b" }, t0); int k1 = gm3.Update(new[] { "b" }, t0.AddSeconds(5)); int k2 = gm3.Update(new string[0], t0.AddSeconds(9));
        chk("game mode: two games at once -> stays quiet until the last one closes", k1 == 0 && gm3.Game == null && k2 == -1);
    }
}
