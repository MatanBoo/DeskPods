using System;
using System.Collections.Generic;
using System.Linq;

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
