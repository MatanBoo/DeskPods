using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// v0.14.0 large Steam widget: continue playing, play time, recent achievements, friends online, wishlist sales.
// Every part can be turned on / off from the widget itself (the "..." button) or from its settings page.
// Data: the games + play time come from the Games folder's own Steam reader (GameScan, read-only), the achievements from the
// files Steam keeps on this PC (appcache\stats, read-only). The wishlist sales use Steam's public, key-less store endpoints
// (only when that part is on). Friends online: Steam keeps no "who is online" on the PC, so it is read from the user's
// PUBLIC Steam friends page (SteamFriends, no key, no login, on a pool thread, every few minutes). Private list -> says so. Nothing is faked.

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

// Valve binary KeyValues (appcache\stats\*.bin): 0 = block, 1 = string, 2 = int32, 3 = float, 4 = pointer, 6 = color, 7 = uint64, 10 = int64, 8 = end
public static class BinKv
{
    public static Dictionary<string, object> Parse(byte[] b)
    {
        try { int i = 0; return Block(b, ref i, 0); } catch { return null; }
    }
    static Dictionary<string, object> Block(byte[] b, ref int i, int depth)
    {
        var d = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        if (depth > 40) return d;
        while (i < b.Length)
        {
            byte t = b[i++];
            if (t == 8 || t == 11) return d;
            string k = Str(b, ref i); object v;
            switch (t)
            {
                case 0: v = Block(b, ref i, depth + 1); break;
                case 1: v = Str(b, ref i); break;
                case 2: case 4: case 6: v = (long)BitConverter.ToInt32(b, i); i += 4; break;
                case 3: v = (double)BitConverter.ToSingle(b, i); i += 4; break;
                case 7: case 10: v = BitConverter.ToInt64(b, i); i += 8; break;
                default: return d;   // unknown type: stop, keep what was read
            }
            d[k] = v;
        }
        return d;
    }
    static string Str(byte[] b, ref int i)
    {
        int j = i; while (j < b.Length && b[j] != 0) j++;
        string s = Encoding.UTF8.GetString(b, i, j - i); i = Math.Min(b.Length, j + 1); return s;
    }
    public static Dictionary<string, object> Node(Dictionary<string, object> d, params string[] path)
    {
        foreach (var p in path) { object o; if (d == null || !d.TryGetValue(p, out o)) return null; d = o as Dictionary<string, object>; }
        return d;
    }
    public static long Long(Dictionary<string, object> d, string k) { object o; return d != null && d.TryGetValue(k, out o) && o is long ? (long)o : 0; }
    public static string Text(Dictionary<string, object> d, string k) { object o; return d != null && d.TryGetValue(k, out o) ? o as string : null; }
}

public static class SteamAch
{
    // DeskPods language -> Steam's language name in the achievement schema (English when the game has no such text)
    public static string SteamLang(string code)
    {
        switch (code) { case "ru": return "russian"; case "ar": return "arabic"; case "es": return "spanish"; case "fr": return "french"; case "de": return "german"; case "pt": return "brazilian"; case "zh": return "schinese"; }
        return "english";
    }
    // the newest unlocked achievements of one account: appcache\stats\UserGameStats_<account>_<appid>.bin (+ the schema for names)
    public static List<SteamAchItem> Recent(string statsDir, string account, Func<string, string> gameName, string lang, int max)
    {
        var all = new List<Tuple<string, string, string, long>>();   // appid, stat, bit, unix
        if (string.IsNullOrEmpty(account) || !Directory.Exists(statsDir)) return new List<SteamAchItem>();
        string[] files; try { files = Directory.GetFiles(statsDir, "UserGameStats_" + account + "_*.bin"); } catch { files = new string[0]; }
        foreach (var f in files)
        {
            string n = Path.GetFileNameWithoutExtension(f); string appid = n.Substring(n.LastIndexOf('_') + 1);
            Dictionary<string, object> d; try { d = BinKv.Parse(File.ReadAllBytes(f)); } catch { continue; }
            var cache = BinKv.Node(d, "cache"); if (cache == null) continue;
            foreach (var kv in cache)
            {
                var st = kv.Value as Dictionary<string, object>; if (st == null) continue;
                var times = BinKv.Node(st, "AchievementTimes"); if (times == null) continue;
                long bits = BinKv.Long(st, "data");
                foreach (var t in times)
                {
                    int bit; if (!int.TryParse(t.Key, out bit) || bit < 0 || bit > 31) continue;
                    long when = t.Value is long ? (long)t.Value : 0; if (when <= 0) continue;
                    if (st.ContainsKey("data") && ((bits >> bit) & 1) == 0) continue;   // relocked
                    all.Add(Tuple.Create(appid, kv.Key, t.Key, when));
                }
            }
        }
        var r = new List<SteamAchItem>(); var schemas = new Dictionary<string, Dictionary<string, object>>();
        foreach (var a in all.OrderByDescending(x => x.Item4).Take(Math.Max(0, max)))
        {
            Dictionary<string, object> sc;
            if (!schemas.TryGetValue(a.Item1, out sc)) { try { var sf = Path.Combine(statsDir, "UserGameStatsSchema_" + a.Item1 + ".bin"); sc = File.Exists(sf) ? BinKv.Node(BinKv.Parse(File.ReadAllBytes(sf)), a.Item1) : null; } catch { sc = null; } schemas[a.Item1] = sc; }
            var bitN = BinKv.Node(sc, "stats", a.Item2, "bits", a.Item3);
            var nm = BinKv.Node(bitN, "display", "name");
            string name = BinKv.Text(nm, lang) ?? BinKv.Text(nm, "english") ?? BinKv.Text(bitN, "name") ?? "";
            string game = (gameName != null ? gameName(a.Item1) : null) ?? BinKv.Text(sc, "gamename") ?? a.Item1;
            r.Add(new SteamAchItem { AppId = a.Item1, Game = game, Name = name, Unlocked = a.Item4 });
        }
        return r;
    }
}

public static class SteamWish
{
    public const string WishUrl = "https://api.steampowered.com/IWishlistService/GetWishlist/v1/?steamid=";
    public const string PriceUrl = "https://store.steampowered.com/api/appdetails?filters=price_overview&appids=";
    public const string NameUrl = "https://store.steampowered.com/api/appdetails?filters=basic&appids=";
    public static List<string> ParseWishlist(string json)
    {
        var r = new List<string>();
        var d = MiniJson.Parse(json) as Dictionary<string, object>; object o;
        var resp = d != null && d.TryGetValue("response", out o) ? o as Dictionary<string, object> : null;
        var items = resp != null && resp.TryGetValue("items", out o) ? o as List<object> : null;
        if (items != null) foreach (var it in items) { var a = MiniJson.Get(it as Dictionary<string, object>, "appid"); if (!string.IsNullOrEmpty(a) && !r.Contains(a)) r.Add(a); }
        return r;
    }
    // appdetails?filters=price_overview -> the games on sale
    public static List<SteamSale> ParsePrices(string json)
    {
        var r = new List<SteamSale>();
        var d = MiniJson.Parse(json) as Dictionary<string, object>; if (d == null) return r;
        foreach (var kv in d)
        {
            var e = kv.Value as Dictionary<string, object>; object o;
            var data = e != null && e.TryGetValue("data", out o) ? o as Dictionary<string, object> : null;
            var po = data != null && data.TryGetValue("price_overview", out o) ? o as Dictionary<string, object> : null;
            if (po == null) continue;
            int pct = (int)MiniJson.GetLong(po, "discount_percent", 0); if (pct <= 0) continue;
            r.Add(new SteamSale { AppId = kv.Key, Pct = pct, Price = MiniJson.Get(po, "final_formatted") ?? "", Was = MiniJson.Get(po, "initial_formatted") ?? "" });
        }
        return r.OrderByDescending(x => x.Pct).ToList();
    }
    public static string ParseName(string json, string appid)
    {
        var d = MiniJson.Parse(json) as Dictionary<string, object>; object o;
        var e = d != null && d.TryGetValue(appid, out o) ? o as Dictionary<string, object> : null;
        var data = e != null && e.TryGetValue("data", out o) ? o as Dictionary<string, object> : null;
        return MiniJson.Get(data, "name");
    }
    static readonly Dictionary<string, string> names = new Dictionary<string, string>();
    // the whole check (pool thread): wishlist -> prices -> names of the games on sale. null + err when it can't be read.
    public static List<SteamSale> Fetch(string steamId64, out string err)
    {
        err = null;
        List<string> ids;
        try { ids = ParseWishlist(WNet.Get(WishUrl + steamId64, 12000)); } catch { err = "net"; return null; }
        if (ids.Count == 0) { err = "private"; return null; }
        var sales = new List<SteamSale>();
        for (int i = 0; i < ids.Count && i < 300; i += 50)
        {
            try { sales.AddRange(ParsePrices(WNet.Get(PriceUrl + string.Join(",", ids.Skip(i).Take(50)), 12000))); } catch { if (sales.Count == 0 && i == 0) { err = "net"; return null; } }
        }
        sales = sales.OrderByDescending(x => x.Pct).Take(6).ToList();
        foreach (var s in sales)
        {
            string n; lock (names) names.TryGetValue(s.AppId, out n);
            if (n == null) { try { n = ParseName(WNet.Get(NameUrl + s.AppId, 10000), s.AppId); } catch { } if (n != null) lock (names) names[s.AppId] = n; }
            s.Name = n ?? ("App " + s.AppId);
        }
        return sales;
    }
}

public static class SteamData
{
    // what the widget shows, read once and shared by every rebuild (refreshed in the background)
    public static Func<SteamSnap> TestSnap;                    // selftest / screenshots
    public static Func<List<SteamFriend>> FriendsSource;       // null = not connected (Steam keeps no "who is online" on the PC)
    public static Func<List<SteamSale>> TestSales;             // selftest / screenshots
    public static Action<GameInfo> PlayOverride;               // selftest: never starts a game
    public static Action<string> OpenOverride;                 // selftest: never opens Steam

    public static List<GameInfo> ContinueList(IEnumerable<GameInfo> games, int n)
    {
        return (games ?? new GameInfo[0]).Where(g => g != null && g.LauncherLastPlayed > 0).OrderByDescending(g => g.LauncherLastPlayed).ThenBy(g => g.Name).Take(n).ToList();
    }
    public static List<GameInfo> MostPlayed(IEnumerable<GameInfo> games, int n)
    {
        return (games ?? new GameInfo[0]).Where(g => g != null && g.LauncherMinutes > 0).OrderByDescending(g => g.LauncherMinutes).ThenBy(g => g.Name).Take(n).ToList();
    }
    public static long TotalMinutes(IEnumerable<GameInfo> games) { return (games ?? new GameInfo[0]).Where(g => g != null && g.LauncherMinutes > 0).Sum(g => g.LauncherMinutes); }

    public static SteamSnap Read()
    {
        var t = TestSnap; if (t != null) return t();
        var s = new SteamSnap { At = DateTime.UtcNow };
        string root = null; try { root = GamesHost.DetectSources().SteamRoot; } catch { }
        if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) { s.NoSteam = true; return s; }
        s.Account = GameScan.SteamActiveAccount(root);
        var hidden = new HashSet<string>();
        try { var cf = Path.Combine(GamesHost.DataDir, "choices.json"); if (File.Exists(cf)) hidden = new HashSet<string>(GameChoices.FromJson(File.ReadAllText(cf, Encoding.UTF8)).Hidden); } catch { }
        try { s.Games = GameScan.ScanSteam(root).Where(g => !hidden.Contains(g.Key)).ToList(); } catch { }
        var byId = s.Games.GroupBy(g => g.Id).ToDictionary(g => g.Key, g => g.First().Name);
        try { s.Ach = SteamAch.Recent(Path.Combine(Path.Combine(root, "appcache"), "stats"), s.Account, id => { string n; return byId.TryGetValue(id, out n) ? n : null; }, SteamAch.SteamLang(L.Code), 5); } catch { }
        if (s.Account == null && s.Games.Count == 0) s.NoSteam = true;
        return s;
    }
    public static string SteamId64(string account) { long a; return long.TryParse(account, out a) ? (GameScan.SteamId64Base + a).ToString(CultureInfo.InvariantCulture) : null; }
    public static void Play(GameInfo g) { var o = PlayOverride; if (o != null) { o(g); return; } GamesHost.Play(g); }
    public static void Open(string uri) { var o = OpenOverride; if (o != null) { o(uri); return; } GamesHost.OpenUri(uri); }
}

class SteamWidget : DeskCard
{
    public static readonly string[] Parts = { "cont", "time", "ach", "friends", "sales" };
    public static HashSet<string> On(WCfg c)
    {
        if (c == null || c.parts == null) return new HashSet<string>(Parts);
        return new HashSet<string>(c.parts.Split(',').Select(x => x.Trim()).Where(x => Parts.Contains(x)));
    }
    public static string PartName(string p)
    {
        switch (p) { case "cont": return L.T("המשך לשחק"); case "time": return L.T("זמן משחק"); case "ach": return L.T("הישגים אחרונים"); case "friends": return L.T("חברים מחוברים"); case "sales": return L.T("מבצעים מרשימת המשאלות"); }
        return p;
    }
    // shared between widget rebuilds / instances
    static SteamSnap snap; static bool snapBusy; static List<SteamSale> sales; static string salesErr; static DateTime salesAt; static bool salesBusy;
    static List<SteamFriend> friends; static string friendsErr; static DateTime friendsAt, friendsOkAt; static bool friendsBusy;   // last good list is kept when a refresh fails
    public static void ResetForTest() { snap = null; snapBusy = false; sales = null; salesErr = null; salesAt = DateTime.MinValue; salesBusy = false; friends = null; friendsErr = null; friendsAt = DateTime.MinValue; friendsOkAt = DateTime.MinValue; friendsBusy = false; }
    static void FriendsDone(List<SteamFriend> l, string err, DateTime now)
    {
        friendsAt = now;
        if (l != null) { friends = l; friendsErr = null; friendsOkAt = now; } else friendsErr = err ?? "page";
    }
    public static DateTime FriendsTriedForTest { get { return friendsAt; } }
    readonly DispatcherTimer t; bool chipsOpen; const double W = 344;
    public SteamWidget(WCfg c) : base("steam", c)
    {
        t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(60) };
        t.Tick += (s, e) => Refresh(false);
        if (!Demo) { t.Start(); Loaded += (s, e) => Refresh(false); }
    }
    public override void Stop() { t.Stop(); }
    public bool ChipsOpen { get { return chipsOpen; } }
    public SteamSnap Snap { get { return snap; } }
    public void ToggleChips() { chipsOpen = !chipsOpen; Build(); }
    public void TogglePart(string p)
    {
        var on = On(C); if (on.Contains(p)) on.Remove(p); else on.Add(p);
        string v = string.Join(",", Parts.Where(on.Contains)); C.parts = v; string k = Kind;
        WidgetHost.SaveQuiet(c => { var w = c.Get(k); if (w != null) w.parts = v; });
        Build(); Refresh(false);
    }
    // selftest: read now, on this thread
    public void LoadForTest()
    {
        snap = SteamData.Read(); var ts = SteamData.TestSales; if (ts != null) { sales = ts(); salesErr = sales == null ? "private" : null; salesAt = DateTime.UtcNow; }
        if (SteamFriends.TestGet != null && snap != null && !snap.NoSteam) { string fe; var fl = SteamFriends.Fetch(SteamData.SteamId64(snap.Account), out fe); FriendsDone(fl, fe, DateTime.UtcNow); }
        Build();
    }
    public void PlayForTest(int i) { var l = SteamData.ContinueList(snap == null ? null : snap.Games, 3); if (i >= 0 && i < l.Count) SteamData.Play(l[i]); }
    void Refresh(bool force)
    {
        if (Demo) return;
        if (!snapBusy && (snap == null || force || (DateTime.UtcNow - snap.At).TotalMinutes >= 5))
        {
            snapBusy = true;
            WNet.Async(Dispatcher, () => SteamData.Read(), s => { snapBusy = false; snap = s; Build(); Refresh(false); }, ex => { snapBusy = false; });
        }
        var on = On(C);
        if (on.Contains("friends") && SteamData.FriendsSource == null && !friendsBusy && snap != null && !snap.NoSteam && SteamFriends.Due(friendsAt, friendsErr, DateTime.UtcNow))
        {
            string fid = SteamData.SteamId64(snap.Account);
            if (fid == null) FriendsDone(null, "noacct", DateTime.UtcNow);
            else
            {
                friendsBusy = true;   // the page is read on a pool thread, never on the UI thread
                WNet.Async(Dispatcher, () => { string err; var l = SteamFriends.Fetch(fid, out err); return Tuple.Create(l, err); },
                    r => { friendsBusy = false; FriendsDone(r.Item1, r.Item2, DateTime.UtcNow); Build(); }, ex => { friendsBusy = false; FriendsDone(null, "net", DateTime.UtcNow); Build(); });
            }
        }
        if (on.Contains("sales") && !salesBusy && snap != null && !snap.NoSteam && (sales == null && salesErr == null || (DateTime.UtcNow - salesAt).TotalHours >= 6 || (salesErr == "net" && (DateTime.UtcNow - salesAt).TotalMinutes >= 15)))
        {
            string id = SteamData.SteamId64(snap.Account); if (id == null) { salesErr = "private"; salesAt = DateTime.UtcNow; return; }
            salesBusy = true; var ts = SteamData.TestSales;
            WNet.Async(Dispatcher, () => { string err = null; var l = ts != null ? ts() : SteamWish.Fetch(id, out err); if (l == null && err == null) err = "private"; return Tuple.Create(l, err); },
                r => { salesBusy = false; sales = r.Item1; salesErr = r.Item2; salesAt = DateTime.UtcNow; Build(); }, ex => { salesBusy = false; salesErr = "net"; salesAt = DateTime.UtcNow; });
        }
    }
    void DemoData()
    {
        long now = GameScan.Unix(DateTime.UtcNow);
        var g1 = new GameInfo { Key = "steam:1", Id = "1", Name = "Space Raiders", Launcher = "Steam", LauncherMinutes = 2520, LauncherLastPlayed = now - 3600 };
        var g2 = new GameInfo { Key = "steam:2", Id = "2", Name = "Farm Story", Launcher = "Steam", LauncherMinutes = 860, LauncherLastPlayed = now - 86400 * 2 };
        var g3 = new GameInfo { Key = "steam:3", Id = "3", Name = "Night Racer", Launcher = "Steam", LauncherMinutes = 410, LauncherLastPlayed = now - 86400 * 6 };
        snap = new SteamSnap { Games = new List<GameInfo> { g1, g2, g3 }, At = DateTime.UtcNow, Account = "1",
            Ach = new List<SteamAchItem> { new SteamAchItem { AppId = "2", Game = "Farm Story", Name = "First Harvest", Unlocked = now - 7200 }, new SteamAchItem { AppId = "1", Game = "Space Raiders", Name = "Ace Pilot", Unlocked = now - 86400 } } };
        sales = new List<SteamSale> { new SteamSale { AppId = "9", Name = "Galaxy Quest", Pct = 40, Price = "$17.99", Was = "$29.99" }, new SteamSale { AppId = "8", Name = "Dungeon Party", Pct = 25, Price = "$11.24", Was = "$14.99" } };
        salesErr = null;
    }

    // ---- look
    Border Chip(string text, bool on, Action click)
    {
        var b = new Border { Tag = "ia", CornerRadius = new CornerRadius(11), Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 6), Cursor = Cursors.Hand,
            Background = on ? new SolidColorBrush(Color.FromArgb(0xB0, AccentC.R, AccentC.G, AccentC.B)) : Fg(0.10) };
        var tx = T(text, 12, on, on ? 1 : 0.7); tx.TextTrimming = TextTrimming.None; b.Child = tx;
        b.MouseLeftButtonUp += (s, e) => { e.Handled = true; try { click(); } catch (Exception ex) { Crash.Log("steam-chip", ex); } };
        return b;
    }
    static ImageSource Img(GameInfo g, int w)
    {
        foreach (var f in new[] { g.ArtHeader, g.ArtHero, g.ArtPortrait, g.Tile })
        {
            if (string.IsNullOrEmpty(f) || !File.Exists(f)) continue;
            try { var bi = new BitmapImage(); bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.DecodePixelWidth = w; bi.UriSource = new Uri(f); bi.EndInit(); bi.Freeze(); return bi; } catch { }
        }
        return null;
    }
    Border Art(GameInfo g, double w, double h, double radius)
    {
        var b = new Border { Width = w, Height = h, CornerRadius = new CornerRadius(radius) };
        var im = Img(g, (int)(w * 2));
        if (im != null) b.Background = new ImageBrush(im) { Stretch = Stretch.UniformToFill };
        else { b.Background = new LinearGradientBrush(Color.FromArgb(0xD0, AccentC.R, AccentC.G, AccentC.B), Color.FromArgb(0x70, 0x20, 0x22, 0x30), 35); var ic = Icon("\uE7FC", h * 0.38, 0.85); ic.HorizontalAlignment = HorizontalAlignment.Center; ic.VerticalAlignment = VerticalAlignment.Center; b.Child = ic; }
        return b;
    }
    Border PlayBtn(GameInfo g, double size)
    {
        var b = new Border { Tag = "ia", Width = size, Height = size, CornerRadius = new CornerRadius(size / 2), Background = new SolidColorBrush(Color.FromArgb(0xF0, AccentC.R, AccentC.G, AccentC.B)), Cursor = Cursors.Hand, ToolTip = L.T("שחק") + " · " + g.Name };
        var ic = new TextBlock { Text = "\uE768", FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = size * 0.42, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight };
        b.Child = ic; var gg = g;
        b.MouseLeftButtonUp += (s, e) => { e.Handled = true; try { SteamData.Play(gg); } catch (Exception ex) { Crash.Log("steam-play", ex); } };
        return b;
    }
    StackPanel Section(string part)
    {
        var sp = new StackPanel { Width = W, Margin = new Thickness(0, 0, 0, 14), Tag = "steam-part:" + part };
        var tt = T(PartName(part), 12.5, true, 0.7); tt.Margin = new Thickness(0, 0, 0, 7); sp.Children.Add(tt); return sp;
    }
    // Hebrew / Arabic text mixed with a game name, inside this left-to-right card: keep it in right-to-left order
    static TextBlock Rtl(TextBlock t) { if (L.IsRtl) { t.FlowDirection = FlowDirection.RightToLeft; t.HorizontalAlignment = HorizontalAlignment.Left; } return t; }
    TextBlock Note(string s) { var x = T(s, 12.5, false, 0.6); x.TextWrapping = TextWrapping.Wrap; x.TextTrimming = TextTrimming.None; return x; }

    protected override void Build()
    {
        if (Demo && snap == null) DemoData();
        bool h = C.orient == "h"; var on = On(C);
        var root = new StackPanel();
        var hd = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        hd.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); hd.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var hl = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        hl.Children.Add(Icon("\uE7FC", 16, 0.85)); var ht = T("Steam", 15, true, 0.95); ht.Margin = new Thickness(8, 0, 0, 0); hl.Children.Add(ht); hd.Children.Add(hl);
        var more = IconBtn("\uE712", 13, ToggleChips); more.ToolTip = L.T("הצג או הסתר חלקים"); Grid.SetColumn(more, 1); hd.Children.Add(more);
        root.Children.Add(hd);
        if (chipsOpen)
        {
            var chips = new WrapPanel { Margin = new Thickness(0, 0, 0, 8), MaxWidth = h ? (W + 18) * 2 : W, Tag = "steam-chips" };
            foreach (var p in Parts) { string pp = p; var ch = Chip(PartName(p), on.Contains(p), () => TogglePart(pp)); ch.Tag = "ia"; chips.Children.Add(ch); }
            root.Children.Add(chips);
        }
        var body = new WrapPanel { Orientation = h ? Orientation.Horizontal : Orientation.Vertical, MaxWidth = h ? (W + 18) * 2 : double.PositiveInfinity };
        Action<StackPanel> add = s => { if (h) s.Margin = new Thickness(0, 0, 18, 14); body.Children.Add(s); };
        var sn = snap;
        if (on.Count == 0) { var n0 = Note(L.T("כל החלקים כבויים. לחץ על ⋯ כדי לבחור מה להציג.")); n0.Width = W; body.Children.Add(n0); }
        else if (sn == null) { var n1 = Note(L.T("טוען…")); n1.Width = W; body.Children.Add(n1); }
        else if (sn.NoSteam && (on.Contains("cont") || on.Contains("time") || on.Contains("ach") || on.Contains("sales"))) { var n2 = Note(L.T("לא נמצא Steam במחשב הזה.")); n2.Width = W; body.Children.Add(n2); }
        if (sn != null && !sn.NoSteam)
        {
            if (on.Contains("cont"))
            {
                var s = Section("cont"); var l = SteamData.ContinueList(sn.Games, 3);
                if (l.Count == 0) s.Children.Add(Note(L.T("עוד לא שיחקת במשחקי Steam במחשב הזה.")));
                for (int i = 0; i < l.Count; i++)
                {
                    var g = l[i]; string when = GameFmt.Relative(g.LauncherLastPlayed, DateTime.UtcNow, L.T) ?? "";
                    if (i == 0)
                    {
                        var big = new Grid { Width = W, Height = 161, Margin = new Thickness(0, 0, 0, 8) };
                        big.Children.Add(Art(g, W, 161, 14));
                        var shade = new Border { CornerRadius = new CornerRadius(0, 0, 14, 14), Height = 64, VerticalAlignment = VerticalAlignment.Bottom, Background = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(0xC8, 0, 0, 0), 90) };
                        big.Children.Add(shade);
                        var cap = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(12, 0, 60, 10) };
                        var nm = new TextBlock { Text = g.Name, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis };
                        var wn = new TextBlock { Text = when, FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromArgb(0xC0, 255, 255, 255)) };
                        cap.Children.Add(nm); cap.Children.Add(wn); big.Children.Add(cap);
                        var pb = PlayBtn(g, 40); pb.HorizontalAlignment = HorizontalAlignment.Right; pb.VerticalAlignment = VerticalAlignment.Bottom; pb.Margin = new Thickness(0, 0, 10, 10); big.Children.Add(pb);
                        s.Children.Add(big);
                    }
                    else
                    {
                        var row = new Grid { Width = W, Margin = new Thickness(0, 0, 0, 6) };
                        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        row.Children.Add(Art(g, 92, 43, 8));
                        var tx = new StackPanel { Margin = new Thickness(10, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(tx, 1);
                        tx.Children.Add(T(g.Name, 13.5, true, 0.95)); tx.Children.Add(T(when, 11.5, false, 0.55)); row.Children.Add(tx);
                        var pb = PlayBtn(g, 30); pb.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(pb, 2); row.Children.Add(pb);
                        s.Children.Add(row);
                    }
                }
                add(s);
            }
            if (on.Contains("time"))
            {
                var s = Section("time"); long tot = SteamData.TotalMinutes(sn.Games); var top = SteamData.MostPlayed(sn.Games, 3);
                if (tot <= 0) s.Children.Add(Note(L.T("עוד לא נשמר זמן משחק.")));
                else
                {
                    var big = T(GameFmt.Playtime(tot, L.T), 22, false, 1); big.FontWeight = FontWeights.Light; s.Children.Add(big);
                    var sub = T(L.T("סך הכול ב-Steam"), 11.5, false, 0.55); sub.Margin = new Thickness(0, 0, 0, 8); s.Children.Add(sub);
                    long mx = Math.Max(1, top.Count > 0 ? top[0].LauncherMinutes : 1);
                    foreach (var g in top)
                    {
                        var gr = new Grid { Width = W }; gr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); gr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        gr.Children.Add(T(g.Name, 12.5, false, 0.9)); var hv = T(GameFmt.Playtime(g.LauncherMinutes, L.T), 12, false, 0.6); Grid.SetColumn(hv, 1); gr.Children.Add(hv);
                        s.Children.Add(gr);
                        var bar = new Grid { Width = W, Margin = new Thickness(0, 4, 0, 8) };
                        bar.Children.Add(new Border { Height = 5, CornerRadius = new CornerRadius(2.5), Background = Fg(0.12) });
                        bar.Children.Add(new Border { Height = 5, CornerRadius = new CornerRadius(2.5), Background = new SolidColorBrush(AccentC), HorizontalAlignment = HorizontalAlignment.Left, Width = Math.Max(4, W * g.LauncherMinutes / (double)mx) });
                        s.Children.Add(bar);
                    }
                }
                add(s);
            }
            if (on.Contains("ach"))
            {
                var s = Section("ach");
                if (sn.Ach.Count == 0) s.Children.Add(Note(L.T("לא נמצאו הישגים במחשב הזה.")));
                foreach (var a in sn.Ach.Take(4))
                {
                    var row = new Grid { Width = W, Margin = new Thickness(0, 0, 0, 7) };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    var ib = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(8), Background = new SolidColorBrush(Color.FromArgb(0x40, 0xFF, 0xC8, 0x3D)), VerticalAlignment = VerticalAlignment.Top };
                    var ic = Icon("\uE734", 14, 1); ic.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xC8, 0x3D)); ic.HorizontalAlignment = HorizontalAlignment.Center; ic.VerticalAlignment = VerticalAlignment.Center; ib.Child = ic; row.Children.Add(ib);
                    var tx = new StackPanel { Margin = new Thickness(10, 0, 0, 0) }; Grid.SetColumn(tx, 1);
                    tx.Children.Add(T(a.Name, 13, true, 0.95)); tx.Children.Add(T(a.Game + " · " + (GameFmt.Relative(a.Unlocked, DateTime.UtcNow, L.T) ?? ""), 11.5, false, 0.55)); row.Children.Add(tx);
                    s.Children.Add(row);
                }
                add(s);
            }
            if (on.Contains("sales"))
            {
                var s = Section("sales");
                if (sales == null && salesErr == null) s.Children.Add(Note(L.T("טוען…")));
                else if (salesErr == "private") s.Children.Add(Note(L.T("לא ניתן לקרוא את רשימת המשאלות. היא צריכה להיות ציבורית בהגדרות הפרטיות של Steam.")));
                else if (salesErr != null) s.Children.Add(Note(L.T("אין חיבור ל-Steam כרגע. ננסה שוב בעוד כמה דקות.")));
                else if (sales.Count == 0) s.Children.Add(Note(L.T("אין כרגע מבצעים ברשימת המשאלות.")));
                else
                    foreach (var x in sales.Take(4))
                    {
                        var row = new Grid { Width = W, Margin = new Thickness(0, 0, 0, 7), Tag = "ia", Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = L.T("פתח ב-Steam") };
                        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        var badge = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(6, 2, 6, 2), Background = new SolidColorBrush(Color.FromRgb(0x4C, 0x6B, 0x22)), VerticalAlignment = VerticalAlignment.Center };
                        badge.Child = new TextBlock { Text = "-" + x.Pct + "%", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0xBE, 0xEE, 0x11)), FlowDirection = FlowDirection.LeftToRight };
                        row.Children.Add(badge);
                        var nm = T(x.Name, 13, false, 0.95); nm.Margin = new Thickness(10, 0, 8, 0); nm.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(nm, 1); row.Children.Add(nm);
                        var pr = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(pr, 2);
                        if (!string.IsNullOrEmpty(x.Was)) { var was = T(x.Was, 11.5, false, 0.45); was.TextDecorations = TextDecorations.Strikethrough; was.Margin = new Thickness(0, 0, 6, 0); pr.Children.Add(was); }
                        pr.Children.Add(T(x.Price, 13, true, 1)); row.Children.Add(pr);
                        string app = x.AppId; row.MouseLeftButtonUp += (o, e) => { e.Handled = true; SteamData.Open("steam://store/" + app); };
                        s.Children.Add(row);
                    }
                add(s);
            }
        }
        if (on.Contains("friends"))
        {
            var s = Section("friends"); var src = SteamData.FriendsSource; List<SteamFriend> fl = null; string ferr = null; bool stale = false;
            if (src != null) { try { fl = src(); } catch { fl = null; } if (fl == null) ferr = "off"; }
            else if (Demo) fl = new List<SteamFriend> { new SteamFriend { Name = "Alex", Game = "Night Racer", Online = true }, new SteamFriend { Name = "Dana", Online = true } };
            else if (snap != null && (snap.NoSteam || snap.Account == null)) ferr = "noacct";
            else if (friends != null) { fl = friends; stale = friendsErr != null; }
            else ferr = friendsErr ?? "loading";
            if (fl == null)
            {
                string fTitle, fNote;
                switch (ferr)
                {
                    case "private": fTitle = L.T("רשימת החברים פרטית"); fNote = L.T("כדי לראות מי מחובר, רשימת החברים צריכה להיות ציבורית בהגדרות הפרטיות של Steam."); break;
                    case "net": case "page": fTitle = L.T("אין חיבור ל-Steam"); fNote = L.T("לא ניתן לקרוא את רשימת החברים כרגע. ננסה שוב בעוד כמה דקות."); break;
                    case "noacct": fTitle = L.T("לא מחובר"); fNote = L.T("לא נמצא חשבון Steam במחשב הזה."); break;
                    case "loading": fTitle = L.T("טוען…"); fNote = null; break;
                    default: fTitle = L.T("לא מחובר"); fNote = L.T("Steam לא שומר במחשב מי מהחברים מחובר. כדי להציג את זה צריך חיבור לחשבון Steam, והוא לא מחובר."); break;
                }
                var row = new Grid { Width = W }; row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var ic = Icon("\uE716", 18, 0.5); ic.VerticalAlignment = VerticalAlignment.Top; ic.Margin = new Thickness(0, 1, 10, 0); row.Children.Add(ic);
                var tx = new StackPanel { Tag = "steam-friends-off" }; Grid.SetColumn(tx, 1);
                row.Tag = "steam-friends-why:" + ferr;
                tx.Children.Add(T(fTitle, 13, true, 0.85));
                if (fNote != null) tx.Children.Add(Note(fNote));
                row.Children.Add(tx); s.Children.Add(row);
            }
            else
            {
                var online = SteamFriends.Online(fl);
                if (online.Count == 0) s.Children.Add(Note(L.T("אין כרגע חברים מחוברים.")));
                foreach (var f in online.Take(6))
                {
                    var row = new Grid { Width = W, Margin = new Thickness(0, 0, 0, 7) };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    bool playing = !string.IsNullOrEmpty(f.Game); var col = playing ? Color.FromRgb(0x90, 0xBA, 0x3C) : Color.FromRgb(0x57, 0xCB, 0xDE);
                    var av = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = new SolidColorBrush(Color.FromArgb(0x50, col.R, col.G, col.B)), BorderBrush = new SolidColorBrush(col), BorderThickness = new Thickness(1.5) };
                    av.Child = new TextBlock { Text = (f.Name ?? "?").Substring(0, Math.Min(1, (f.Name ?? "?").Length)).ToUpperInvariant(), Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                    row.Children.Add(av);
                    var tx = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(tx, 1);
                    tx.Children.Add(T(f.Name ?? "", 13, true, 0.95));
                    var st = Rtl(T(playing ? string.Format(L.T("משחק ב-{0}"), f.Game) : L.T("מחובר"), 11.5, false, 0.9)); st.Foreground = new SolidColorBrush(col); tx.Children.Add(st);
                    row.Children.Add(tx); s.Children.Add(row);
                }
                if (online.Count > SteamFriends.Show) { var frMore = Rtl(Note(string.Format(L.T("+{0} נוספים"), online.Count - SteamFriends.Show))); frMore.Tag = "steam-friends-more"; s.Children.Add(frMore); }
                if (stale) { var frStale = Rtl(Note(string.Format(L.T("לא התעדכן כרגע. מוצגת הרשימה מ-{0}."), friendsOkAt.ToLocalTime().ToString("HH:mm")))); frStale.Tag = "steam-friends-stale"; s.Children.Add(frStale); }
            }
            add(s);
        }
        root.Children.Add(body); Card.Child = root;
    }
}

partial class ManagerWindow
{
    FrameworkElement SteamOptions(WCfg w)
    {
        var on = SteamWidget.On(w); var rows = new List<FrameworkElement>();
        string[] descs = {
            L.T("המשחקים ששיחקת בהם לאחרונה, עם תמונה וכפתור הפעלה."),
            L.T("כמה זמן שיחקת בסך הכול, ובאילו משחקים הכי הרבה."),
            L.T("ההישגים האחרונים שפתחת, מהקבצים ש-Steam שומר במחשב."),
            L.T("מי מהחברים מחובר ומה הוא משחק, מדף החברים הציבורי שלך ב-Steam. בלי סיסמה ובלי מפתח. דורש אינטרנט ורשימת חברים ציבורית; מתעדכן כל 3 דקות."),
            L.T("משחקים מרשימת המשאלות שלך שנמצאים עכשיו במבצע. דורש אינטרנט ורשימת משאלות ציבורית.") };
        for (int i = 0; i < SteamWidget.Parts.Length; i++)
        {
            string p = SteamWidget.Parts[i];
            var tg = Toggle(on.Contains(p), v => Wupd("steam", x => { var s = SteamWidget.On(x); if (v) s.Add(p); else s.Remove(p); x.parts = string.Join(",", SteamWidget.Parts.Where(s.Contains)); }, false)); tg.Tag = "toggle";
            rows.Add(SRow(SteamWidget.PartName(p), descs[i], tg, false));
        }
        rows.Add(SRow(L.T("איך זה עובד"), L.T("המשחקים, זמני המשחק וההישגים נקראים מהקבצים ש-Steam שומר במחשב. הווידג'ט לא מתחבר לחשבון שלך ולא מבקש סיסמה. אפשר להדליק ולכבות כל חלק גם מהווידג'ט עצמו, בכפתור ⋯."), new Border { Tag = "toggle", Width = 0 }, true));
        return Card(rows.ToArray());
    }
}
