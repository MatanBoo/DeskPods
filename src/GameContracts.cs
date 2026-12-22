using System;
using System.Collections.Generic;
using System.IO;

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

public static class GameSort
{
    public const string ByName = "name", Recent = "recent";
    public static string Norm(string m) { return m == Recent ? Recent : ByName; }
    public static long LastOf(GameInfo g, PlayRecord tracked)
    {
        object r = Mod.Call(Modules.Games, "GameSortCore", "LastOf", g, tracked);
        return r == null ? 0 : (long)r;
    }
    public static List<GameInfo> Apply(IEnumerable<GameInfo> list, string mode, Func<string, PlayRecord> tracked)
    {
        object r = Mod.Call(Modules.Games, "GameSortCore", "Apply", list, mode, tracked);
        return r as List<GameInfo> ?? new List<GameInfo>();
    }
}
