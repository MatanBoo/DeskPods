using System;
using System.Collections.Generic;
using System.Globalization;

// Shared data types. Module DLLs use these types from DeskPods.exe so values can cross the loader.

class MediaSnap { public bool Has, Playing; public string Title = "", Artist = "", Album = "", App = "", Key = ""; public byte[] Art; public bool ArtChanged; }

class WxDay { public DateTime Date; public int Code; public double Max, Min; }

class WxData { public string City = ""; public double Temp, Feels, Hum, Wind; public int Code; public bool Day = true; public List<WxDay> Days = new List<WxDay>(); public DateTime Got; }

public class BattItem { public string Name = ""; public int Level; public string Kind = "bt"; }

class Quote
{
    public string Sym, Name, Cur, Type, Exch;
    public double Price, Prev, Pct; public long Time;   // Time = unix seconds of the last trade
    public double[] Spark = new double[0];
    public string State = "live";                       // live | delayed | closed | stale
    public int DelayMin;
}

class SearchHit { public string Sym, Name, Type, Exch; }

class Series { public string Sym, Range; public long[] T = new long[0]; public double[] V = new double[0]; public Quote Q; public DateTime Got; }

public class UseEntry { public string Key; public bool Packaged; public long Start, Stop; }

public class SteamAchItem { public string AppId, Game, Name; public long Unlocked; }

public class SteamSale { public string AppId, Name, Price, Was; public int Pct; }

public class SteamFriend { public string Name, Game; public bool Online; }

public class SteamSnap
{
    public List<GameInfo> Games = new List<GameInfo>();          // Steam games, hidden ones left out
    public List<SteamAchItem> Ach = new List<SteamAchItem>();
    public bool NoSteam;                                           // Steam isn't installed / no account on this PC
    public string Account;                                         // 32-bit account id (userdata\<id>)
    public DateTime At;
}

class CalEvent { public DateTime Date; public string Id, Group, Name; }

public class NetInfo { public string Kind = ""; public string Name = ""; public long Speed; public long Rx, Tx; public bool Up; }

public class FileItem { public string Name = "", Path = ""; public long Size; public DateTime When; }

public class OrefAlert { public string Id = "", Title = "", Desc = "", Sev = "", Search = ""; public int Cat, Rank; public List<string> Areas = new List<string>(); public DateTime Seen; }

public class NewsItem { public string Title = "", Link = ""; public DateTime When; }

public class DcMember { public string Name = "", Status = "", Game = ""; }

public class DcServer { public string Name = ""; public int Online; public List<DcMember> Members = new List<DcMember>(); }

public class RadioVar { public string Url = "", Codecs = ""; public int Bandwidth; }

public class RadioSeg { public string Url = ""; public double Dur; public int Seq; }

class ListenPlay { public DateTime At; public string Song = "", Artist = "", Album = "", App = ""; public int Sec; }

class ListenTop { public string Name = "", Sub = ""; public int Plays, Sec; }

class TimerState
{
    public int WorkMin = 25, BreakMin = 5; public bool Pomodoro;
    public bool Running, OnBreak; public TimeSpan Left; DateTime endsAt;
    public TimerState(int minutes, bool pomodoro, int breakMin) { WorkMin = Math.Max(1, minutes); Pomodoro = pomodoro; BreakMin = Math.Max(1, breakMin); Reset(); }
    public TimeSpan Length { get { return TimeSpan.FromMinutes(OnBreak ? BreakMin : WorkMin); } }
    public void Reset() { Running = false; OnBreak = false; Left = TimeSpan.FromMinutes(WorkMin); }
    public void Start(DateTime now) { if (Running) return; endsAt = now + Left; Running = true; }
    public void Pause(DateTime now) { if (!Running) return; Left = Max0(endsAt - now); Running = false; }
    public void Add(TimeSpan d, DateTime now) { if (Running) endsAt += d; else Left += d; }
    static TimeSpan Max0(TimeSpan t) { return t < TimeSpan.Zero ? TimeSpan.Zero : t; }
    // advance to now; true when a phase just ended
    public bool Tick(DateTime now)
    {
        if (!Running) return false;
        Left = Max0(endsAt - now);
        if (Left > TimeSpan.Zero) return false;
        if (Pomodoro) { OnBreak = !OnBreak; Left = Length; endsAt = now + Left; }
        else Running = false;
        return true;
    }
    public static string Fmt(TimeSpan t) { int s = (int)Math.Ceiling(t.TotalSeconds); return (s >= 3600 ? (s / 3600) + ":" + ((s / 60) % 60).ToString("00") : (s / 60).ToString()) + ":" + (s % 60).ToString("00"); }
}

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
