using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Threading;

// ---------------------------------------------------------------- Game Mode: while a game from the Games folder runs, DeskPods goes almost dormant
// (no scans, no file watchers, no animations, caches released, lower priority) and wakes up when the game closes.
// Only DeskPods itself changes: no Windows settings (power plan, Windows Game Mode, notifications) and no other program is touched.
static class GameMode
{
    static HostApp host; static readonly GameModeState state = new GameModeState();
    static DispatcherTimer poll; static bool busy;
    public static bool Active { get { return state.Active; } }
    public static bool ForceLite;   // measuring only (probe)
    // lite look: while a game runs, everything stays on the desktop but without animations, blur, drag polish or background work
    public static bool Lite { get { return state.Active || ForceLite; } }
    public static string Game { get { return state.Game; } }
    public static int Entered, Left;   // counters (selftest / log)
    public static bool Enabled
    {
        get { try { var h = host; return h != null && Modules.Active(Modules.GameMode) && h.Settings.gamesFolder && !h.Settings.gameModeOff && GamesHost.HasEngine && GamesHost.Engine.Enabled; } catch { return false; } }
    }
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);
    static string PathOf(uint pid)
    {
        if (pid == 0) return null; IntPtr h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return null;   // QUERY_LIMITED_INFORMATION (read-only)
        try { var sb = new StringBuilder(1024); int n = sb.Capacity; return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : null; }
        finally { CloseHandle(h); }
    }
    static List<GameInfo> Games() { try { return GamesHost.HasEngine ? GamesHost.Engine.AllGames : new List<GameInfo>(); } catch { return new List<GameInfo>(); } }

    public static void Attach(HostApp h)
    {
        host = h;
        poll = new DispatcherTimer(DispatcherPriority.Background, h.App.Dispatcher) { Interval = TimeSpan.FromSeconds(4) };
        poll.Tick += (s, e) => Check();
        var first = new DispatcherTimer(DispatcherPriority.Background, h.App.Dispatcher) { Interval = TimeSpan.FromSeconds(45) };   // a game may already be running when DeskPods starts
        first.Tick += (s, e) => { first.Stop(); Check(); };
        first.Start();
    }
    // a window came to the front (the hook DeskPods already has): is it a game? -> quiet right away
    public static void OnForeground(IntPtr hwnd)
    {
        try
        {
            if (!Enabled || state.Active || hwnd == IntPtr.Zero) return;
            uint pid; GetWindowThreadProcessId(hwnd, out pid);
            if (pid == (uint)Process.GetCurrentProcess().Id) return;
            var k = GameModeMatch.Match(Games(), PathOf(pid));
            if (k != null) Apply(state.Update(new[] { k }, DateTime.UtcNow));
        }
        catch { }
    }
    // a game started from the Games folder: look for it every few seconds while the launcher starts it
    public static void NoteLaunch(GameInfo g)
    {
        if (g == null || !Enabled) return;
        state.Launched(g.Key, DateTime.UtcNow); if (poll != null && !poll.IsEnabled) poll.Start();
    }
    // the Settings toggle / the Games folder turned off: wake up at once
    public static void SettingChanged()
    {
        if (!Enabled && state.Active) { state.Reset(); Wake(); }
        if (!Enabled && poll != null) poll.Stop();
        if (Enabled) Check();
    }
    static void Check()
    {
        if (busy || host == null) return;
        if (!Enabled) { SettingChanged(); return; }
        busy = true; var games = Games();
        ThreadPool.QueueUserWorkItem(_ =>
        {   // the process list is read off the UI thread (read-only)
            var run = new List<string>();
            try { foreach (var p in GamesHost.AllProcessPaths()) { var k = GameModeMatch.Match(games, p); if (k != null && !run.Contains(k)) run.Add(k); } } catch { }
            try { host.App.Dispatcher.BeginInvoke(new Action(() => { busy = false; Apply(state.Update(run, DateTime.UtcNow)); if (!state.Active && !state.WatchingLaunch(DateTime.UtcNow) && poll != null) poll.Stop(); })); } catch { busy = false; }
        });
    }
    static void Apply(int t)
    {
        if (t == 1) Quiet(); else if (t == -1) Wake();
        if (state.Active && poll != null && !poll.IsEnabled) poll.Start();
    }
    static void Quiet()
    {
        Entered++;
        try { Crash.Note("[gamemode] on (" + state.Game + ")"); } catch { }
        try { host.EnterGameMode(); } catch (Exception ex) { Crash.Log("gamemode on", ex); }
        try { StarPrompt.NotifyGameMode(); } catch { }
    }
    static void Wake()
    {
        Left++;
        try { Crash.Note("[gamemode] off"); } catch { }
        try { host.LeaveGameMode(); } catch (Exception ex) { Crash.Log("gamemode off", ex); }
        try { if (GamesHost.HasEngine) GamesHost.Engine.Resort(); } catch { }
        try { StarPrompt.NotifyGameMode(); } catch { }
    }
}
