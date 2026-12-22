using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

// v0.12.4 "Listening summary": a local, private Wrapped-style summary of what was played on this PC.
// Fed by the Windows media session (the same data the music widget reads). A play counts after 30 s of real playing time.
// Stored only in %LOCALAPPDATA%\DeskPods\listening.tsv (one line per play); nothing is ever sent anywhere.
class ListenPlay { public DateTime At; public string Song = "", Artist = "", Album = "", App = ""; public int Sec; }
class ListenTop { public string Name = "", Sub = ""; public int Plays, Sec; }

static class ListenLog
{
    public const int MinSec = 30;
    public static string PathOverride;   // selftest
    public static string FilePath { get { return PathOverride ?? System.IO.Path.Combine(Store.Dir, "listening.tsv"); } }
    static readonly object gate = new object();
    static List<ListenPlay> cache; static string cacheFor;
    // the song now playing
    static string curKey; static ListenPlay cur; static double curSec; static DateTime lastFeed = DateTime.MinValue; static bool written;
    public static DateTime LastFeed { get { return lastFeed; } }
    public static event Action Changed;

    static string Clean(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim(); }
    public static string AppName(string aumid)
    {
        string a = aumid ?? ""; int bang = a.LastIndexOf('!'); if (bang >= 0) a = a.Substring(bang + 1);
        if (a.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) a = a.Substring(0, a.Length - 4);
        int us = a.IndexOf('_'); if (us > 0 && a.Contains(".")) a = a.Substring(0, us);
        int dot = a.LastIndexOf('.'); if (dot >= 0 && dot < a.Length - 1) a = a.Substring(dot + 1);
        if (a.Length > 0) a = char.ToUpperInvariant(a[0]) + a.Substring(1);
        return a;
    }
    public static string Line(ListenPlay p)
    {
        return p.At.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture) + "\t" + p.Sec + "\t" + Clean(p.Song) + "\t" + Clean(p.Artist) + "\t" + Clean(p.Album) + "\t" + Clean(p.App);
    }
    public static ListenPlay ParseLine(string l)
    {
        var p = (l ?? "").Split('\t'); if (p.Length < 6) return null;
        DateTime at; int sec;
        if (!DateTime.TryParse(p[0], CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out at) || !int.TryParse(p[1], out sec)) return null;
        return new ListenPlay { At = DateTime.SpecifyKind(at, DateTimeKind.Utc).ToLocalTime(), Sec = sec, Song = p[2], Artist = p[3], Album = p[4], App = p[5] };
    }
    public static List<ListenPlay> All()
    {
        lock (gate)
        {
            if (cache != null && cacheFor == FilePath) return cache;
            var r = new List<ListenPlay>();
            try { if (File.Exists(FilePath)) foreach (var l in File.ReadAllLines(FilePath, Encoding.UTF8)) { var p = ParseLine(l); if (p != null) r.Add(p); } } catch { }
            cache = r; cacheFor = FilePath; return r;
        }
    }
    static void Append(ListenPlay p)
    {
        lock (gate)
        {
            try { File.AppendAllText(FilePath, Line(p) + "\r\n", new UTF8Encoding(false)); } catch { }
            if (cache != null && cacheFor == FilePath) cache.Add(p);
        }
        var h = Changed; if (h != null) try { h(); } catch { }
    }
    static void Rewrite(ListenPlay p)   // the last line grows while the same song keeps playing
    {
        lock (gate)
        {
            try
            {
                var all = All(); int i = all.LastIndexOf(p); if (i < 0) return;
                File.WriteAllLines(FilePath + ".tmp", all.Select(Line), new UTF8Encoding(false));
                if (File.Exists(FilePath)) File.Replace(FilePath + ".tmp", FilePath, null); else File.Move(FilePath + ".tmp", FilePath);
            }
            catch { }
        }
    }
    public static void Clear()
    {
        lock (gate) { try { if (File.Exists(FilePath)) File.Delete(FilePath); } catch { } cache = new List<ListenPlay>(); cacheFor = FilePath; cur = null; curKey = null; curSec = 0; written = false; }
        var h = Changed; if (h != null) try { h(); } catch { }
    }
    // called every poll (about every 1-3 s) with what the media session says; counts only real playing time
    public static void Feed(MediaSnap s, DateTime now)
    {
        lock (gate)
        {
            double dt = lastFeed == DateTime.MinValue ? 0 : Math.Max(0, Math.Min(6, (now - lastFeed).TotalSeconds));
            lastFeed = now;
            string key = s != null && s.Has && s.Title != "" ? s.App + "|" + s.Title + "|" + s.Artist : null;
            if (key != curKey) { Finish(); curKey = key; curSec = 0; written = false; cur = key == null ? null : new ListenPlay { At = now, Song = s.Title, Artist = s.Artist, Album = s.Album, App = AppName(s.App) }; return; }
            if (cur == null || !s.Playing) return;
            curSec += dt;
            if (!written && curSec >= MinSec) { cur.Sec = (int)curSec; written = true; Append(cur); }
            else if (written && (int)curSec - cur.Sec >= 60) { cur.Sec = (int)curSec; Rewrite(cur); }
        }
    }
    // the song stopped / changed / the app exits: save its final played time
    public static void Finish()
    {
        lock (gate)
        {
            if (cur != null && written && (int)curSec != cur.Sec) { cur.Sec = (int)curSec; Rewrite(cur); }
            cur = null; curKey = null; curSec = 0; written = false;
        }
    }
    public static DateTime From(string period, DateTime now)
    {
        if (period == "month") return now.Date.AddDays(-29);
        if (period == "all") return DateTime.MinValue;
        return now.Date.AddDays(-6);   // week = the last 7 days
    }
    public static List<ListenTop> TopSongs(IEnumerable<ListenPlay> plays, int n)
    {
        return plays.GroupBy(p => (p.Song + "\u0001" + p.Artist).ToLowerInvariant())
            .Select(g => new ListenTop { Name = g.First().Song, Sub = g.First().Artist, Plays = g.Count(), Sec = g.Sum(p => p.Sec) })
            .OrderByDescending(t => t.Plays).ThenByDescending(t => t.Sec).ThenBy(t => t.Name).Take(n).ToList();
    }
    public static List<ListenTop> TopArtists(IEnumerable<ListenPlay> plays, int n)
    {
        return plays.Where(p => p.Artist != "").GroupBy(p => p.Artist.ToLowerInvariant())
            .Select(g => new ListenTop { Name = g.First().Artist, Plays = g.Count(), Sec = g.Sum(p => p.Sec) })
            .OrderByDescending(t => t.Sec).ThenByDescending(t => t.Plays).ThenBy(t => t.Name).Take(n).ToList();
    }
    public static string Dur(int sec)
    {
        int h = sec / 3600, m = (sec % 3600) / 60;
        return h > 0 ? string.Format(L.T("{0} שע' {1} דק'"), h, m) : string.Format(L.T("{0} דק'"), m);
    }
}

class ListenWidget : DeskCard
{
    readonly DispatcherTimer poll, redraw; bool busy; string lk = ""; Action onChange;
    public ListenWidget(WCfg c) : base("listen", c)
    {
        // feeds the log itself only when the music widget is not already doing it (light: one small query every 3 s)
        poll = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(3) };
        poll.Tick += (s, e) =>
        {
            if (busy || (DateTime.Now - ListenLog.LastFeed).TotalSeconds < 2.5) return;
            if (GameMode.Lite || Demo) return;
            busy = true; string k = lk;
            WNet.Async(Dispatcher, () => MediaCtl.Poll(k), sn => { busy = false; if (sn.ArtChanged) lk = sn.Key; ListenLog.Feed(sn, DateTime.Now); }, ex => { busy = false; });
        };
        poll.Start();
        redraw = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(1) };
        redraw.Tick += (s, e) => { if (shown != null && shown == ListenKey()) return; Build(); }; redraw.Start();
        onChange = () => Dispatcher.BeginInvoke(new Action(Build));
        ListenLog.Changed += onChange;
    }
    public override void Stop() { poll.Stop(); redraw.Stop(); ListenLog.Changed -= onChange; ListenLog.Finish(); }
    string shown;
    // the minute timer only exists so a play can age out of the week. The rows usually do not change.
    string ListenKey()
    {
        var now = DateTime.Now; var from = ListenLog.From(C.period, now);
        var plays = ListenLog.All().Where(p => p.At >= from).ToList();
        var sb = new StringBuilder();
        sb.Append(C.period).Append('|').Append(C.orient).Append('|').Append(L.Code).Append('|').Append(plays.Count).Append('|').Append(plays.Sum(p => p.Sec));
        foreach (var s in ListenLog.TopSongs(plays, 5)) sb.Append('|').Append(s.Name).Append('\u0001').Append(s.Sub).Append(':').Append(s.Plays);
        foreach (var a in ListenLog.TopArtists(plays, 3)) sb.Append('|').Append(a.Name).Append(':').Append(a.Sec);
        return sb.ToString();
    }
    FrameworkElement Seg(string label, string val)
    {
        bool on = (C.period ?? "week") == val;
        var b = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(0, 0, 4, 0), Background = on ? new SolidColorBrush(AccentC) : Fg(0.1), Cursor = System.Windows.Input.Cursors.Hand, Tag = "ia" };
        var t = T(label, 11.5, on, on ? 1 : 0.75); if (on) t.Foreground = Brushes.White; b.Child = t;
        b.MouseLeftButtonUp += (s, e) => { e.Handled = true; WidgetStore.Update(x => { x.listen.period = val; }); C.period = val; Build(); };
        return b;
    }
    protected override void Build()
    {
        shown = ListenKey();
        bool h = C.orient == "h"; double W = 240;
        var root = new StackPanel { Width = h ? 470 : W };
        var hd = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        hd.Children.Add(Seg(L.T("שבוע"), "week")); hd.Children.Add(Seg(L.T("חודש"), "month")); hd.Children.Add(Seg(L.T("הכל"), "all"));
        root.Children.Add(hd);
        var now = DateTime.Now; var from = ListenLog.From(C.period, now);
        var plays = ListenLog.All().Where(p => p.At >= from).ToList();
        if (plays.Count == 0)
        {
            var e = T(L.T("עוד אין היסטוריה. ההיסטוריה נשמרת רק מהרגע שהווידג'ט הופעל, ושיר נספר אחרי 30 שניות האזנה."), 12.5, false, 0.65); e.TextWrapping = TextWrapping.Wrap; e.MaxWidth = W;
            root.Children.Add(e); Card.Child = root; return;
        }
        var tot = T(ListenLog.Dur(plays.Sum(p => p.Sec)), 22, true, 1); root.Children.Add(tot);
        var sub = T(string.Format(L.T("{0} השמעות"), plays.Count), 12, false, 0.6); sub.Margin = new Thickness(0, 0, 0, 10); root.Children.Add(sub);
        var cols = new StackPanel { Orientation = h ? Orientation.Horizontal : Orientation.Vertical };
        var songs = new StackPanel { Width = W - 10, Margin = new Thickness(0, 0, h ? 14 : 0, 8) };
        songs.Children.Add(T(L.T("שירים מובילים"), 12.5, true, 0.85));
        int i = 1;
        foreach (var s in ListenLog.TopSongs(plays, 5))
        {
            var row = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
            var t = T(i++ + ". " + s.Name, 13, false, 1); t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxWidth = W - 10; row.Children.Add(t);
            var a = T((s.Sub == "" ? "" : s.Sub + " · ") + string.Format(L.T("{0} השמעות"), s.Plays), 11, false, 0.55); a.TextTrimming = TextTrimming.CharacterEllipsis; a.MaxWidth = W - 10; row.Children.Add(a);
            songs.Children.Add(row);
        }
        cols.Children.Add(songs);
        var arts = new StackPanel { Width = W - 10 };
        arts.Children.Add(T(L.T("אמנים מובילים"), 12.5, true, 0.85));
        i = 1;
        foreach (var a in ListenLog.TopArtists(plays, 3))
        {
            var t = T(i++ + ". " + a.Name + "  ·  " + ListenLog.Dur(a.Sec), 12.5, false, 0.9); t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxWidth = W - 10; t.Margin = new Thickness(0, 4, 0, 0);
            arts.Children.Add(t);
        }
        cols.Children.Add(arts);
        root.Children.Add(cols);
        Card.Child = root;
    }
}
