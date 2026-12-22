using System;
using System.Collections.Generic;
using System.Linq;

public class PlayRecord { public long Seconds; public long LastPlayed; }

public class GameSources
{
    public string SteamRoot;                 // HKCU\Software\Valve\Steam SteamPath
    public string EpicManifests;             // C:\ProgramData\Epic\EpicGamesLauncher\Data\Manifests
    public List<string> XboxRoots = new List<string>();     // <d>:\XboxGames
    public List<string> PackageRoots = new List<string>();  // package install folders that may hold a MicrosoftGame.config
    public List<UninstallEntry> Uninstall = new List<UninstallEntry>();   // Windows' installed-apps list (other launchers, Steam's game icons)
}

public class UninstallEntry { public string Key, Name, Publisher, Location, Icon, UninstallString; }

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
