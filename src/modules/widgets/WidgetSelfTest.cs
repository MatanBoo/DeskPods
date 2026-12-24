using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

// Desktop widgets: offline tests (no network, nothing shown on screen). Part of --selftest.
static class WidgetSelfTest
{
    static void PumpW(int ms)
    {
        var end = DateTime.Now.AddMilliseconds(ms);
        while (DateTime.Now < end)
        {
            var f = new System.Windows.Threading.DispatcherFrame();
            System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => f.Continue = false));
            System.Windows.Threading.Dispatcher.PushFrame(f); System.Threading.Thread.Sleep(5);
        }
    }
    public static int NetCheck(string outDir)
    {
        var log = new List<string>();
        foreach (var q in new[] { "ילין לפידות S&P 500", "Yelin S&P 500", "טבע", "לאומי", "הראל סל נאסדק", "TEVA.TA", "NVDA", "bitcoin" })
        {
            try { var h = Market.SearchNow(q); log.Add(q + " => " + string.Join(" ; ", h.Take(4).Select(x => x.Sym + " | " + x.Name))); }
            catch (Exception ex) { log.Add(q + " => ERROR " + ex.Message); }
        }
        try { Market.FetchNow(new List<string> { "YELN-F1.TA", "TEVA.TA", "LUMI.TA", "AAPL", "BTC-USD" }); foreach (var s in new[] { "YELN-F1.TA", "TEVA.TA", "LUMI.TA", "AAPL", "BTC-USD" }) { var q = Market.Get(s); log.Add("quote " + s + ": " + (q == null ? "none " + Market.LastError : Market.Price(q.Price, q.Cur) + " " + Market.Pct(q.Pct) + " " + q.State + " | " + q.Name)); } }
        catch (Exception ex) { log.Add("quotes ERROR " + ex.Message); }
        try { var w = Weather.Load(new WCfg { autoLoc = true }); log.Add("weather auto: " + w.City + " " + w.Temp + " code " + w.Code + " days " + w.Days.Count); } catch (Exception ex) { log.Add("weather auto ERROR " + ex.Message); }
        try { var g = Weather.Geocode("Paris"); log.Add("geocode Paris: " + string.Join(" ; ", g.Take(3).Select(x => x.ToString()))); } catch (Exception ex) { log.Add("geocode ERROR " + ex.Message); }
        File.WriteAllLines(Path.Combine(outDir, "netcheck.txt"), log, System.Text.Encoding.UTF8);
        return 0;
    }
    public static void Run(Action<string, bool> chk, string tmp)
    {
        string old = WidgetStore.PathOverride;
        try
        {
            string f = Path.Combine(tmp, "wt_widgets.json"); WidgetStore.PathOverride = f;
            try { if (File.Exists(f)) File.Delete(f); } catch { }
            var d = WidgetStore.Load();
            chk("widgets: a fresh install adds stocks, music, clock, weather, perf, timer, calendar and listen, and turns on only the clock and the calendar",
                File.Exists(f) && WidgetStore.DefaultAdded.SequenceEqual(new[] { "stocks", "music", "clock", "weather", "perf", "timer", "calendar", "listen" }) && WidgetStore.DefaultOn.SequenceEqual(new[] { "clock", "calendar" })
                && WidgetStore.DefaultAdded.All(k => d.Get(k).added) && d.clock.on && d.calendar.on
                && new[] { "stocks", "music", "weather", "perf", "timer", "listen" }.All(k => d.Get(k).added && !d.Get(k).on)
                && WidgetStore.Kinds.Except(WidgetStore.DefaultAdded).All(k => !d.Get(k).added && !d.Get(k).on) && !d.discord.on && !d.discord.added && WidgetStore.Kinds.Contains("discord") && d.pins.Count == 0);
            string keepF = Path.Combine(tmp, "wt_keep.json"); WidgetStore.PathOverride = keepF; WidgetStore.Save(new WidgetsCfg());
            var kept = WidgetStore.Load(); WidgetStore.PathOverride = f;
            chk("widgets: an existing setup is kept (fresh-install defaults are not applied again, and the other widgets stay off so nothing extra goes online)",
                WidgetStore.DefaultAdded.All(k => !kept.Get(k).added && !kept.Get(k).on) && !kept.discord.on && !kept.discord.added && !d.stocks.on && !d.music.on && !d.weather.on);
            chk("widgets: a broken settings file falls back to defaults", WidgetStore.Parse("{not json").watch.Count > 0 && WidgetStore.Parse("").clock != null);
            WidgetStore.Update(c => { c.clock.on = true; c.clock.design = "analog"; c.watch.Add("NVDA"); c.pins.Add(new WCfg { id = "p1", sym = "BTC-USD", on = true }); });
            var r = WidgetStore.Load();
            chk("widgets: settings are saved and read back (on/off, design, watchlist, pins)", r.clock.on && r.clock.design == "analog" && r.watch.Contains("NVDA") && r.Get("pin:p1") != null && r.Get("pin:p1").sym == "BTC-USD");
            var big = new WidgetsCfg(); for (int i = 0; i < 500; i++) big.watch.Add("S" + i); WidgetStore.Save(big);
            chk("widgets: the watchlist has no limit (500+ symbols)", WidgetStore.Load().watch.Count >= 500);

            string spark = "{\"spark\":{\"result\":[{\"symbol\":\"TEVA.TA\",\"response\":[{\"meta\":{\"symbol\":\"TEVA.TA\",\"currency\":\"ILA\",\"instrumentType\":\"EQUITY\",\"shortName\":\"TEVA\",\"regularMarketPrice\":6500,\"previousClose\":6400,\"regularMarketTime\":1700000000},\"indicators\":{\"quote\":[{\"close\":[6400,null,6450,6500]}]}}]},"
                + "{\"symbol\":\"BTC-USD\",\"response\":[{\"meta\":{\"symbol\":\"BTC-USD\",\"currency\":\"USD\",\"instrumentType\":\"CRYPTOCURRENCY\",\"regularMarketPrice\":100000,\"chartPreviousClose\":95000,\"regularMarketChangePercent\":2.5,\"regularMarketTime\":1700000000},\"indicators\":{\"quote\":[{\"close\":[95000,100000]}]}}]}]}}";
            var qs = Market.ParseSpark(spark);
            var teva = qs.FirstOrDefault(q => q.Sym == "TEVA.TA"); var btc = qs.FirstOrDefault(q => q.Sym == "BTC-USD");
            chk("stocks: prices are read (Tel Aviv agorot shown as shekels, change % worked out)", teva != null && Math.Abs(teva.Price - 65) < 1e-9 && teva.Cur == "ILS" && Math.Abs(teva.Pct - 1.5625) < 1e-6 && teva.Spark.Length == 3);
            chk("stocks: crypto keeps Yahoo's own change %", btc != null && Math.Abs(btc.Pct - 2.5) < 1e-9 && btc.Price == 100000);
            int dm;
            chk("stocks: crypto is live / stale", Market.StateOf("CRYPTOCURRENCY", 1000, 0, 0, 1100, out dm) == "live" && Market.StateOf("CRYPTOCURRENCY", 1000, 0, 0, 3000, out dm) == "stale");
            chk("stocks: market closed is shown as closed", Market.StateOf("EQUITY", 1000, 2000, 3000, 5000, out dm) == "closed");
            chk("stocks: a delayed price says how many minutes", Market.StateOf("EQUITY", 1000, 0, 9000, 1000 + 900, out dm) == "delayed" && dm == 15);
            string chart = "{\"chart\":{\"result\":[{\"meta\":{\"symbol\":\"AAPL\",\"currency\":\"USD\",\"regularMarketPrice\":200,\"chartPreviousClose\":190},\"timestamp\":[1,2,3,4],\"indicators\":{\"quote\":[{\"close\":[190,null,195,200]}]}}]}}";
            var s = Market.ParseChart(chart, "5y");
            chk("stocks: chart points are read and gaps skipped", s != null && s.Sym == "AAPL" && s.T.Length == 3 && s.V[2] == 200 && s.Range == "5y");
            chk("stocks: every chart range has a matching interval", new[] { "1d", "5d", "1mo", "6mo", "ytd", "1y", "5y", "10y", "max" }.All(x => !string.IsNullOrEmpty(Market.Interval(x))));
            string search = "{\"quotes\":[{\"symbol\":\"tsla\",\"quoteType\":\"EQUITY\",\"longname\":\"Tesla, Inc.\",\"exchDisp\":\"NASDAQ\"},{\"symbol\":\"X\",\"quoteType\":\"OPTION\"},{\"symbol\":\"SPY\",\"quoteType\":\"ETF\",\"shortname\":\"SPDR\"},{\"symbol\":\"ETH-USD\",\"quoteType\":\"CRYPTOCURRENCY\"}]}";
            var hits = Market.ParseSearch(search);
            chk("stocks: search finds stocks, ETFs and crypto (and skips options)", hits.Count == 3 && hits[0].Sym == "TSLA" && hits[0].Name == "Tesla, Inc." && hits.Any(h => h.Sym == "SPY") && hits.Any(h => h.Sym == "ETH-USD"));
            chk("stocks: Hebrew names are translated for the search (Israeli funds and companies)", Market.Translate("ילין לפידות S&P 500") == "Yelin Lapidot S&P 500" && Market.Translate("טבע") == "Teva" && Market.Translate("קרן סל הראל נאסדק") == "ETF Harel Nasdaq");
            var rk = Market.Rank(new List<SearchHit> { new SearchHit { Sym = "YELN-F4.TA", Name = "Yelin Lapidot - Nasdaq100 Etf" }, new SearchHit { Sym = "YELN-F1.TA", Name = "Yelin Lapidot - S&P 500 Etf" } }, Market.Terms("Yelin Lapidot S&P 500"));
            chk("stocks: results that match more of the typed words come first", rk[0].Sym == "YELN-F1.TA");
            chk("stocks: change % text", Market.Pct(1.234) == "+1.23%" && Market.Pct(-2) == "\u22122.00%");

            string wx = "{\"current\":{\"temperature_2m\":21.4,\"apparent_temperature\":20,\"relative_humidity_2m\":55,\"weather_code\":3,\"is_day\":0,\"wind_speed_10m\":12},\"daily\":{\"time\":[\"2026-12-15\",\"2026-12-16\"],\"weather_code\":[3,61],\"temperature_2m_max\":[22,19],\"temperature_2m_min\":[12,11]}}";
            var w = Weather.Parse(wx);
            chk("weather: current weather and the next days are read", Math.Abs(w.Temp - 21.4) < 1e-9 && w.Code == 3 && !w.Day && w.Days.Count == 2 && w.Days[1].Code == 61 && w.Days[1].Max == 19);
            bool threw = false; try { Weather.Parse("{}"); } catch { threw = true; }
            chk("weather: an empty answer is an error, never a fake 0°", threw);
            var geo = Weather.ParseGeo("{\"results\":[{\"name\":\"Tel Aviv\",\"admin1\":\"Tel Aviv\",\"country\":\"Israel\",\"latitude\":32.08,\"longitude\":34.78}]}");
            chk("weather: city search results are read", geo.Count == 1 && geo[0].Name == "Tel Aviv" && Math.Abs(geo[0].Lat - 32.08) < 1e-9);
            string cty, ctr; Weather.SplitPlace("Paris, United States", out cty, out ctr);
            var many = new List<GeoHit> { new GeoHit { Name = "Paris", Country = "France" }, new GeoHit { Name = "Paris", Admin = "Texas", Country = "United States" } };
            chk("weather: 'city, country' picks the right country among same-named cities", cty == "Paris" && ctr == "United States" && Weather.FilterCountry(many, ctr).Count == 1 && Weather.FilterCountry(many, ctr)[0].Admin == "Texas" && Weather.FilterCountry(many, "").Count == 2);
            string metJ = "{\"properties\":{\"timeseries\":[{\"time\":\"2026-12-15T10:00:00Z\",\"data\":{\"instant\":{\"details\":{\"air_temperature\":20.0,\"relative_humidity\":50,\"wind_speed\":5}},\"next_1_hours\":{\"summary\":{\"symbol_code\":\"partlycloudy_day\"}},\"next_6_hours\":{\"summary\":{\"symbol_code\":\"rain\"}}}},{\"time\":\"2026-12-16T10:00:00Z\",\"data\":{\"instant\":{\"details\":{\"air_temperature\":12.0}},\"next_6_hours\":{\"summary\":{\"symbol_code\":\"heavyrainandthunder\"}}}}]}}";
            var mwx = Weather.ParseMet(metJ, 34.8, false, new DateTime(2026, 12, 15, 10, 30, 0, DateTimeKind.Utc));
            chk("weather: the second free source (MET Norway) is read when Open-Meteo refuses", mwx.Temp == 20 && mwx.Code == 2 && mwx.Day && Math.Abs(mwx.Wind - 18) < 1e-9 && mwx.Days.Count == 2 && mwx.Days[1].Code == 95 && Weather.ParseMet(metJ, 34.8, true, new DateTime(2026, 12, 15, 10, 30, 0, DateTimeKind.Utc)).Temp == 68);
            chk("weather: every weather code has a text", new[] { 0, 1, 2, 3, 45, 51, 61, 71, 80, 95 }.All(c => !string.IsNullOrEmpty(Weather.Text(c))));

            var tr = (Dictionary<string, string[]>)typeof(L).GetField("Tr", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
            var miss = WidgetLang.KeysForTest.Where(k => { string[] v; return !(tr.TryGetValue(k, out v) && v.Length == 8 && v.All(x => !string.IsNullOrEmpty(x))); }).ToList();
            chk("widgets: all widget texts exist in all 9 languages" + (miss.Count > 0 ? " (missing: " + string.Join(" | ", miss.Take(3)) + ")" : ""), miss.Count == 0 && WidgetLang.KeysForTest.Length > 50);
            chk("more widgets: PC performance, note, timer and the newer widgets are off on a fresh install; the calendar is on", WidgetStore.Kinds.Length == 24 && !d.steam.on && !d.cammic.on && !d.perf.on && !d.worldclock.on && !d.note.on && !d.timer.on && d.calendar.on && d.calendar.added && d.timer.minutes == 25 && d.calendar.hebrew);
            var oldJson = WidgetStore.Parse("{\"clock\":{\"on\":true}}");
            chk("more widgets: an older settings file gets the new widgets (off) with sane values", oldJson.clock.on && oldJson.perf != null && !oldJson.perf.on && oldJson.timer.minutes == 25 && oldJson.note.text == "");
            PerfInfo.Cpu(); System.Threading.Thread.Sleep(150); double cpu = PerfInfo.Cpu(); double mu, mt, mp; PerfInfo.Mem(out mu, out mt, out mp);
            chk("PC performance: CPU, memory and disks are read (read only)", cpu >= 0 && cpu <= 100 && mt > 0.5 && mu > 0 && mu <= mt && mp > 0 && mp <= 100 && PerfInfo.Disks().Count > 0);
            var ts = new TimerState(2, false, 5); var t0 = new DateTime(2026, 1, 1, 10, 0, 0);
            ts.Start(t0); bool e1 = ts.Tick(t0.AddSeconds(30)); ts.Pause(t0.AddSeconds(30)); var leftP = ts.Left; ts.Start(t0.AddMinutes(5)); bool e2 = ts.Tick(t0.AddMinutes(5).AddSeconds(91));
            chk("timer: start, pause, resume and finish keep the right time", !e1 && leftP == TimeSpan.FromSeconds(90) && e2 && !ts.Running && TimerState.Fmt(TimeSpan.FromSeconds(90)) == "1:30");
            var pm = new TimerState(1, true, 2); pm.Start(t0); bool ph = pm.Tick(t0.AddSeconds(61));
            chk("pomodoro: focus turns into a break and keeps running", ph && pm.OnBreak && pm.Running && pm.Left == TimeSpan.FromMinutes(2));
            var cells = CalInfo.MonthCells(2026, 12, DayOfWeek.Sunday);
            chk("calendar: 6 weeks, starting on the right weekday, with the whole month inside", cells.Count == 42 && cells[0] == new DateTime(2026, 11, 29) && cells.Contains(new DateTime(2026, 12, 31)) && cells[0].DayOfWeek == DayOfWeek.Sunday);
            string hd = CalInfo.Hebrew(new DateTime(2024, 10, 3));
            chk("calendar: Hebrew date (" + hd + ")", hd.Contains("תשפ") && hd.Contains("תשרי"));
            var wk = CalInfo.WeekCells(new DateTime(2026, 12, 15), DayOfWeek.Sunday);
            chk("calendar: week view shows the 7 days of this week (Sunday to Saturday)", wk.Count == 7 && wk[0] == new DateTime(2026, 12, 13) && wk[6] == new DateTime(2026, 12, 19) && CalInfo.WeekCells(new DateTime(2026, 12, 13), DayOfWeek.Monday)[0] == new DateTime(2026, 12, 7));
            var dm2 = new WCfg();
            chk("PC performance: GPU (and CPU, memory, disks, temperatures) are on by default; old settings get them too", PerfWidget.On(dm2).SetEquals(PerfWidget.All) && PerfWidget.On(dm2).Contains("gpu") && WidgetStore.Parse("{\"perf\":{\"on\":true}}").perf.metrics.Contains("gpu"));
            chk("PC performance: unknown metric names are ignored", PerfWidget.On(new WCfg { metrics = "cpu, bogus ,gpu" }).SetEquals(new[] { "cpu", "gpu" }));
            string gn; double gu, gm, gt, gtp;
            chk("GPU: the nvidia-smi answer is read (usage, memory, temperature)", GpuInfo.ParseSmi("NVIDIA GeForce RTX 5060, 2, 1336, 8151, 52.22", out gn, out gu, out gm, out gt, out gtp) && gn == "NVIDIA GeForce RTX 5060" && gu == 2 && gm == 1336 && gt == 8151 && Math.Abs(gtp - 52.22) < 1e-9
                && !GpuInfo.ParseSmi("", out gn, out gu, out gm, out gt, out gtp) && PerfWidget.Deg(52.6) == "53\u00B0C" && PerfWidget.Deg(double.NaN) == "");
            GpuInfo.Poll(); GpuInfo.Poll();
            chk("GPU: live reading without admin rights (" + GpuInfo.Source + ": " + (GpuInfo.Has ? Math.Round(GpuInfo.Usage) + "%, " + Math.Round(GpuInfo.MemUsedMb) + " MB, " + PerfWidget.Deg(GpuInfo.Temp) : "none") + ")", GpuInfo.Has && GpuInfo.Usage >= 0 && GpuInfo.Usage <= 100);
            bool lowOk = false; var lt = new System.Threading.Thread(() => { if (LowPrio.Begin()) { lowOk = true; LowPrio.End(); } }); lt.Start(); lt.Join();
            chk("locked: big files are encrypted at background priority on a worker thread (never on the UI thread)", lowOk && (System.Windows.Threading.Dispatcher.FromThread(System.Threading.Thread.CurrentThread) == null || !LowPrio.Begin()));
            // ---- listening summary (throwaway history file, fake media snapshots; nothing real is read or written)
            ListenLog.PathOverride = System.IO.Path.Combine(tmp, "listening-test.tsv"); ListenLog.Clear();
            var lt0 = new DateTime(2026, 12, 15, 12, 0, 0);
            Func<string, string, bool, MediaSnap> snapF = (song, art, playing) => new MediaSnap { Has = song != null, Playing = playing, Title = song ?? "", Artist = art ?? "", Album = "Alb", App = "SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify" };
            int sec = 0; Action<string, string, bool, int> play = (song, art, playing, secs) => { for (int q = 0; q <= secs; q += 2) ListenLog.Feed(snapF(song, art, playing), lt0.AddSeconds(sec += 2)); };
            play("Song A", "Artist X", true, 26);
            bool notYet = ListenLog.All().Count == 0;
            play("Song A", "Artist X", true, 8);
            bool counted = ListenLog.All().Count == 1;
            play("Song A", "Artist X", false, 40);   // paused: does not count
            play("Song B", "Artist Y", true, 12);     // too short
            play(null, null, false, 4);
            var lp = ListenLog.All();
            chk("listening: a song counts only after 30 s of real playing (pauses and short plays don't)", notYet && counted && lp.Count == 1 && lp[0].Song == "Song A" && lp[0].Sec >= 30 && lp[0].Sec <= 38 && lp[0].App == "Spotify");
            ListenLog.PathOverride = System.IO.Path.Combine(tmp, "listening-test2.tsv"); ListenLog.PathOverride = System.IO.Path.Combine(tmp, "listening-test.tsv");
            var reread = ListenLog.ParseLine(ListenLog.Line(new ListenPlay { At = lt0, Sec = 95, Song = "a	b", Artist = "שיר", Album = "", App = "Chrome" }));
            chk("listening: history lines are saved and read back (tabs cleaned, Hebrew kept)", reread != null && reread.At == lt0 && reread.Sec == 95 && reread.Song == "a b" && reread.Artist == "שיר" && File.ReadAllText(ListenLog.FilePath).Contains("Song A"));
            chk("listening: player names are made readable", ListenLog.AppName("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify") == "Spotify" && ListenLog.AppName("chrome.exe") == "Chrome" && ListenLog.AppName("") == "");
            var fake = new List<ListenPlay>();
            Action<string, string, int, int> fp = (s2, a2, n2, d2) => { for (int q = 0; q < n2; q++) fake.Add(new ListenPlay { At = lt0.AddDays(-d2), Song = s2, Artist = a2, Sec = 200 }); };
            fp("One", "Alpha", 5, 1); fp("Two", "Beta", 3, 2); fp("Three", "Alpha", 1, 3); fp("Old", "Gamma", 9, 60);
            var wkP = fake.Where(p => p.At >= ListenLog.From("week", lt0)).ToList();
            var ts2 = ListenLog.TopSongs(wkP, 5); var ta2 = ListenLog.TopArtists(wkP, 3);
            chk("listening: top songs and artists for the week, month and all time", ts2.Count == 3 && ts2[0].Name == "One" && ts2[0].Plays == 5 && ta2[0].Name == "Alpha" && ta2[0].Sec == 1200
                && ListenLog.TopSongs(fake, 1)[0].Name == "Old" && fake.Count(p => p.At >= ListenLog.From("month", lt0)) == 9 && ListenLog.From("all", lt0) == DateTime.MinValue);
            chk("listening: total time text", ListenLog.Dur(3 * 3600 + 20 * 60) == string.Format(L.T("{0} שע' {1} דק'"), 3, 20) && ListenLog.Dur(125) == string.Format(L.T("{0} דק'"), 2));
            ListenLog.Clear();
            chk("listening: 'clear history' deletes it from the PC", !File.Exists(ListenLog.FilePath) && ListenLog.All().Count == 0);
            chk("listening: the widget is OFF by default and starts on 'this week'", !d.listen.on && d.listen.period == "week" && WidgetStore.Parse("{\"listen\":{\"on\":true,\"period\":\"bogus\"}}").listen.period == "week");
            sec = 0; play("Song A", "Artist X", true, 40); play(null, null, false, 2);   // data for the widget render below
            // ---- widget store: community packages (no code, sandboxed), catalog checks, install / remove in a throwaway folder
            string goodPkg = "{\"format\":1,\"type\":\"declarative\",\"id\":\"test.hello\",\"name\":{\"en\":\"Hello\",\"he\":\"שלום\"},\"description\":\"d\",\"author\":\"t\",\"version\":\"1.0.0\",\"network\":[\"api.example.org\"],\"data\":{\"q\":{\"url\":\"https://api.example.org/x\",\"refresh\":10}},\"sample\":{\"q\":{\"v\":42.5,\"name\":\"A\",\"items\":[{\"n\":\"one\"},{\"n\":\"two\"}]}},\"layout\":[{\"type\":\"title\",\"text\":\"Value {q.v|n1}\"},{\"type\":\"bar\",\"label\":\"b\",\"value\":\"{q.v}\",\"max\":100},{\"type\":\"list\",\"items\":\"{q.items}\",\"text\":\"{n} {q.name}\"},{\"type\":\"clock\",\"format\":\"HH:mm\"},{\"type\":\"countdown\",\"to\":\"2030-01-01T00:00:00\"}]}";
            List<string> pe; var gp = CwPackage.Parse(goodPkg, out pe);
            chk("store: a valid community package is read (" + string.Join("; ", pe) + ")", gp != null && gp.Id == "test.hello" && gp.Layout.Count == 5 && gp.Sources[0].Refresh == 300 && gp.Names["he"] == "שלום");
            Func<string, string, bool> refused = (from, to) => { List<string> pe2; return CwPackage.Parse(goodPkg.Replace(from, to), out pe2) == null && pe2.Count > 0; };
            chk("store: packages with code, http, undeclared or private hosts, file images or unknown parts are refused",
                refused("\"declarative\"", "\"web\"") && refused("https://api.example.org/x", "http://api.example.org/x") && refused("https://api.example.org/x", "https://evil.example.com/x")
                && refused("[\"api.example.org\"]", "[\"api.example.org\",\"localhost\"]") && refused("[\"api.example.org\"]", "[\"api.example.org\",\"127.0.0.1\"]")
                && refused("{\"type\":\"title\"", "{\"type\":\"script\"") && refused("{\"type\":\"clock\",\"format\":\"HH:mm\"}", "{\"type\":\"image\",\"url\":\"file:///C:/Windows/win.ini\"}")
                && refused("\"test.hello\"", "\"../evil\"") && refused("\"format\":1", "\"format\":2") && CwPackage.Parse(goodPkg.Replace("\"d\"", "\"" + new string('x', 70000) + "\""), out pe) == null);
            Uri cu; string cwhy;
            chk("store: the network door allows only https GET to declared hosts on public addresses",
                CwNet.Allowed("https://api.example.org/a?b=1", new[] { "api.example.org" }, out cu, out cwhy) && !CwNet.Allowed("https://api.example.org:8080/", new[] { "api.example.org" }, out cu, out cwhy)
                && !CwNet.Allowed("https://user@api.example.org/", new[] { "api.example.org" }, out cu, out cwhy) && !CwNet.Allowed("https://example.org/", new[] { "api.example.org" }, out cu, out cwhy)
                && !CwNet.IsPublic(System.Net.IPAddress.Parse("127.0.0.1")) && !CwNet.IsPublic(System.Net.IPAddress.Parse("192.168.1.1")) && !CwNet.IsPublic(System.Net.IPAddress.Parse("10.0.0.5"))
                && !CwNet.IsPublic(System.Net.IPAddress.Parse("169.254.1.1")) && !CwNet.IsPublic(System.Net.IPAddress.Parse("::1")) && !CwNet.IsPublic(System.Net.IPAddress.Parse("fd00::1")) && CwNet.IsPublic(System.Net.IPAddress.Parse("8.8.8.8")));
            var sdat = gp == null ? null : gp.Sample.ToDictionary(x => x.Key, x => x.Value);
            chk("store: placeholders show data as plain text (numbers, lists, missing values)", sdat != null && CwTemplate.Fill("V={q.v|int} {q.missing} <b>{q.name}</b>", sdat, sdat) == "V=" + 43.ToString("#,0") + " \u2014 <b>A</b>" && CwTemplate.Fill("{n}", ((object[])CwTemplate.Get(sdat, "q.items"))[1], sdat) == "two");
            string cdir = System.IO.Path.Combine(tmp, "cat"); Directory.CreateDirectory(System.IO.Path.Combine(cdir, "widgets"));
            File.WriteAllText(System.IO.Path.Combine(cdir, "widgets", "hello.json"), goodPkg); string gsha = CwCatalog.Sha(File.ReadAllBytes(System.IO.Path.Combine(cdir, "widgets", "hello.json")));
            Func<string, string, string> catJ = (pkgPath, shaV) => "{\"format\":1,\"widgets\":[{\"id\":\"test.hello\",\"name\":\"Hello\",\"description\":\"d\",\"author\":\"t\",\"version\":\"1.0.0\",\"package\":\"" + pkgPath + "\",\"sha256\":\"" + shaV + "\"}]}";
            string cfile = System.IO.Path.Combine(cdir, "index.json"); string cerr;
            File.WriteAllText(cfile, catJ("widgets/hello.json", gsha)); var cl = CwCatalog.Load(cfile, out cerr);
            File.WriteAllText(cfile, catJ("widgets/hello.json", new string('0', 64))); var cl2 = CwCatalog.Load(cfile, out cerr);
            File.WriteAllText(cfile, catJ("../hello.json", gsha)); var cl3 = CwCatalog.Load(cfile, out cerr);
            chk("store: the catalog is read; a changed package or a path outside the catalog is refused", cl.Count == 1 && cl[0].Pkg != null && cl2[0].Pkg == null && cl2[0].Problem.Contains("checksum") && cl3[0].Pkg == null
                && CwCatalog.Resolve("https://raw.githubusercontent.com/a/b/main/index.json", "widgets/x/widget.json") == "https://raw.githubusercontent.com/a/b/main/widgets/x/widget.json" && CwCatalog.Resolve("https://raw.githubusercontent.com/a/b/main/index.json", "//evil.com/x.json") == null);
            string wpo = WidgetStore.PathOverride; WidgetStore.PathOverride = System.IO.Path.Combine(tmp, "widgets-store-test.json"); CommunityStore.DirOverride = System.IO.Path.Combine(tmp, "community");
            try
            {
                string ie; bool inst = CommunityStore.Install(cl[0], out ie); var wc2 = WidgetStore.Load();
                chk("store: a community widget is installed on, with the same position / style / on-off settings, and shown in the widget list", inst && CommunityStore.Installed("test.hello") && wc2.Get("cw:test.hello") != null && wc2.Get("cw:test.hello").on && WidgetStore.NameOf("cw:test.hello") != "" && WidgetStore.GlyphOf("cw:test.hello") != "");
                File.WriteAllText(System.IO.Path.Combine(CommunityStore.DirOverride, "test.hello.json"), goodPkg.Replace("\"declarative\"", "\"web\""));
                File.SetLastWriteTimeUtc(System.IO.Path.Combine(CommunityStore.DirOverride, "test.hello.json"), DateTime.UtcNow.AddSeconds(3));
                chk("store: a widget file changed on disk is refused when loaded", CommunityStore.Load("test.hello") == null);
                CommunityStore.Remove("test.hello");
                chk("store: remove deletes the widget file and its settings", !CommunityStore.Installed("test.hello") && WidgetStore.Load().Get("cw:test.hello") == null);
                chk("store: the community warning is shown until 'don't show again' is ticked; the catalog address is configurable", !new WidgetsCfg().communityWarnSkip && new WidgetsCfg().storeUrl == CwCatalog.DefaultUrl && WidgetStore.Parse("{\"storeUrl\":\"\"}").storeUrl == CwCatalog.DefaultUrl);
            }
            finally { WidgetStore.PathOverride = wpo; CommunityStore.DirOverride = null; }
            // ---- store details: creator (GitHub), dates, logo, screenshots / videos (only from the catalog or GitHub, size-limited, cached)
            string detPkg = goodPkg.Replace("\"author\":\"t\",", "\"author\":\"t\",\"author_github\":\"MatanBoo\",\"published\":\"2026-12-01\",\"updated\":\"2026-12-15\",\"logo\":\"logo.png\",\"media\":[{\"type\":\"image\",\"url\":\"shots/one.png\",\"caption\":\"c\"},{\"type\":\"video\",\"url\":\"demo.mp4\",\"poster\":\"poster.jpg\"},{\"type\":\"image\",\"url\":\"https://raw.githubusercontent.com/a/b/main/x.png\"}],");
            List<string> dpe; var dp = CwPackage.Parse(detPkg, out dpe);
            chk("store details: creator, GitHub user, dates, logo and media are read from the package (" + string.Join("; ", dpe) + ")", dp != null && dp.AuthorGithub == "MatanBoo" && dp.Published == new DateTime(2026, 12, 1) && dp.Updated == new DateTime(2026, 12, 15) && dp.Logo == "logo.png" && dp.Media.Count == 3 && dp.Media[1].Type == "video" && dp.Media[1].Poster == "poster.jpg");
            Func<string, string, bool> dref = (from, to) => { List<string> e3; return CwPackage.Parse(detPkg.Replace(from, to), out e3) == null; };
            string nineMedia = "[" + string.Join(",", Enumerable.Range(0, 9).Select(q => "{\"type\":\"image\",\"url\":\"s" + q + ".png\"}")) + "]";
            chk("store details: bad GitHub names, media from other sites, wrong file types, too many items, dates out of order and paths outside the widget are refused",
                dref("\"MatanBoo\"", "\"bad user!\"") && dref("\"shots/one.png\"", "\"https://evil.com/one.png\"") && dref("\"shots/one.png\"", "\"tool.exe\"") && dref("\"demo.mp4\"", "\"demo.png\"")
                && dref("\"logo.png\"", "\"../logo.png\"") && dref("\"2026-12-01\"", "\"2026-12-31\"") && dref("\"published\":\"2026-12-01\"", "\"published\":\"yesterday\"")
                && CwPackage.Parse(goodPkg.Replace("\"author\":\"t\",", "\"author\":\"t\",\"media\":" + nineMedia + ","), out dpe) == null && dref("\"shots/one.png\"", "\"http://raw.githubusercontent.com/a.png\""));
            chk("store details: the creator's avatar comes from github.com/<user>.png and the name opens their GitHub profile", StoreMedia.Avatar("MatanBoo") == "https://github.com/MatanBoo.png?size=96" && StoreMedia.Profile("MatanBoo") == "https://github.com/MatanBoo" && StoreMedia.Avatar("a b") == null && StoreMedia.CanOpen(StoreMedia.Profile("MatanBoo"), null) && OfficialInfo.Author == "MatanBoo");
            Func<string, Uri> U = x => new Uri(x);
            chk("store details: images and videos are allowed only from GitHub or the catalog's own site, over https",
                StoreMedia.HostOk(U("https://avatars.githubusercontent.com/u/1"), null) && StoreMedia.HostOk(U("https://github.com/MatanBoo.png"), null) && StoreMedia.HostOk(U("https://cdn.example.net/a.png"), "cdn.example.net")
                && !StoreMedia.HostOk(U("https://evil.com/a.png"), "cdn.example.net") && !StoreMedia.HostOk(U("http://github.com/a.png"), null) && !StoreMedia.HostOk(U("https://github.com:444/a.png"), null)
                && !StoreMedia.CanOpen("https://evil.com/v.mp4", null) && StoreMedia.CanOpen("https://raw.githubusercontent.com/a/b/v.mp4", null));
            string mdir = System.IO.Path.Combine(tmp, "media-cat"); Directory.CreateDirectory(System.IO.Path.Combine(mdir, "w"));
            string pkgLoc = System.IO.Path.Combine(mdir, "w", "widget.json");
            chk("store details: media paths are resolved next to the widget and can't leave its folder", StoreMedia.Resolve(pkgLoc, "shots/one.png") == System.IO.Path.Combine(mdir, "w", "shots", "one.png") && StoreMedia.Resolve(pkgLoc, "../x.png") == null
                && StoreMedia.Resolve("https://raw.githubusercontent.com/a/b/main/widgets/x/widget.json", "logo.png") == "https://raw.githubusercontent.com/a/b/main/widgets/x/logo.png");
            var bs = System.Windows.Media.Imaging.BitmapSource.Create(4, 4, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, new byte[64], 16);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder(); enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bs));
            string realPng = System.IO.Path.Combine(mdir, "w", "logo.png"); using (var fs2 = File.Create(realPng)) enc.Save(fs2);
            string fakePng = System.IO.Path.Combine(mdir, "w", "fake.png"); File.WriteAllBytes(fakePng, new byte[] { 0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0, 0xFF, 0xFF });
            string bigPng = System.IO.Path.Combine(mdir, "w", "big.png"); var bigB = new byte[StoreMedia.MaxImage + 10]; Array.Copy(File.ReadAllBytes(realPng), bigB, 8); File.WriteAllBytes(bigPng, bigB);
            string vid = System.IO.Path.Combine(mdir, "w", "demo.mp4"); File.WriteAllBytes(vid, new byte[16]);
            StoreMedia.DirOverride = System.IO.Path.Combine(tmp, "media-cache");
            try
            {
                string cached = StoreMedia.Image(realPng, null);
                chk("store details: images are checked (real image, size limit) and cached locally", cached != null && cached.StartsWith(StoreMedia.DirOverride) && File.Exists(cached) && StoreMedia.Load(cached, 0) != null
                    && StoreMedia.Image(fakePng, null) == null && StoreMedia.Image(bigPng, null) == null && StoreMedia.Image(vid, null) == null && StoreMedia.LooksLikeImage(File.ReadAllBytes(realPng)));
                chk("store details: a video opens in the default player only when it's a real video from the catalog", StoreMedia.CanOpen(vid, null) && !StoreMedia.CanOpen(realPng, null) && !StoreMedia.CanOpen(System.IO.Path.Combine(mdir, "w", "x.exe"), null));
            }
            finally { StoreMedia.DirOverride = null; }
            chk("store build flag: this copy is not the Microsoft Store package, so the Community column is shown", !Pkg.IsPackaged && Pkg.CommunityAllowed);
            Pkg.ForceForTest = true;
            try { chk("store build flag: in the Microsoft Store (MSIX) build the Community column and community widgets are hidden", !Pkg.CommunityAllowed && WidgetHost.MakeForTest("cw:test.hello", new WCfg { id = "test.hello" }) == null); }
            finally { Pkg.ForceForTest = null; }
            var fresh = new WidgetsCfg(); WidgetStore.Fix(fresh);
            chk("store: a blank config has nothing added (the fresh-install defaults are applied only when widgets.json is missing)", WidgetStore.Kinds.All(k => !fresh.Get(k).added && !fresh.Get(k).on) && fresh.community.Count == 0 && fresh.version == 2);
            var mig = WidgetStore.Parse("{\"version\":1,\"stocks\":{\"on\":true},\"music\":{\"on\":true},\"clock\":{\"on\":true},\"weather\":{\"on\":true},\"perf\":{\"on\":true},\"timer\":{\"on\":true},\"note\":{\"on\":false}}");
            chk("store: an existing setup keeps every widget that was on (added and still running)", new[] { "stocks", "music", "clock", "weather", "perf", "timer" }.All(k => mig.Get(k).added && mig.Get(k).on) && !mig.Get("note").added && !mig.Get("calendar").added && mig.version == 2);
            var v2 = WidgetStore.Parse("{\"version\":2,\"clock\":{\"on\":false,\"added\":true},\"note\":{\"on\":false,\"added\":false}}");
            chk("store: added / removed is remembered (a hidden widget stays in the list)", v2.clock.added && !v2.clock.on && !v2.note.added);
            chk("store: 'Recommended by the developer' = the widgets Matan uses (stocks, music, clock, weather, PC performance, timer, calendar, listening summary); the rest are regular official widgets", WidgetStore.Recommended.SequenceEqual(new[] { "stocks", "music", "clock", "weather", "perf", "timer", "calendar", "listen" }) && WidgetStore.Recommended.All(k => WidgetStore.Kinds.Contains(k)) && WidgetStore.Kinds.Where(k => !WidgetStore.Recommended.Contains(k)).SequenceEqual(new[] { "note", "worldclock", "cammic", "steam", "ping", "downloads", "battery", "capture", "alerts", "water", "daily", "habits", "radio", "news", "cooking", "discord" }));
            bool more = true; string whyM = ""; bool npM = DeskCard.NoPlace; DeskCard.NoPlace = true;
            try
            {
                foreach (var k in new[] { "perf", "note", "timer", "calendar", "listen", "community" })
                {
                    var wc = new WCfg { on = true }; DeskCard dw = k == "perf" ? (DeskCard)new PerfWidget(wc) : k == "note" ? (DeskCard)new NoteWidget(wc) : k == "timer" ? (DeskCard)new TimerWidget(wc) : k == "listen" ? (DeskCard)new ListenWidget(wc) : k == "community" ? CommunityHost.MakePkg("test.hello", gp, wc) : new CalendarWidget(wc);
                    dw.Apply(wc); wc.orient = "h"; dw.Apply(wc);
                    if (k == "perf") { wc.metrics = ""; dw.Apply(wc); wc.metrics = "gpu,temp"; dw.Apply(wc); wc.metrics = "cpu,gpu,ram,disk,temp"; dw.Apply(wc); }
                    if (k == "calendar") { wc.week = true; dw.Apply(wc); wc.orient = "v"; dw.Apply(wc); }
                    if (k == "listen") { wc.period = "all"; dw.Apply(wc); wc.period = "month"; dw.Apply(wc); }
                    dw.Stop(); dw.Close();
                }
            }
            catch (Exception ex) { more = false; whyM = ex.GetType().Name + ": " + ex.Message; }
            finally { DeskCard.NoPlace = npM; }
            chk("more widgets: all 4 build in both directions" + (more ? "" : " (" + whyM + ")"), more);
            chk("widgets: every widget has a name and an icon", WidgetStore.Kinds.All(k => !string.IsNullOrEmpty(WidgetStore.NameOf(k)) && !string.IsNullOrEmpty(WidgetStore.GlyphOf(k))));

            bool built = true; string why = "";
            bool np = DeskCard.NoPlace; DeskCard.NoPlace = true;
            try
            {
                foreach (var ds in new[] { "digital", "analog", "minimal", "ring" })
                {
                    var cw = new ClockWidget(new WCfg { on = true, design = ds, seconds = true });
                    try { cw.Stop(); cw.Close(); } catch { }
                }
            }
            catch (Exception ex) { built = false; why = ex.GetType().Name + ": " + ex.Message; }
            finally { DeskCard.NoPlace = np; }
            chk("clock: all 4 designs build" + (built ? "" : " (" + why + ")"), built);
            bool volOk = true; try { double v = MasterVolume.Get(); volOk = double.IsNaN(v) || (v >= 0 && v <= 1); } catch { volOk = false; }
            chk("music: reading the Windows volume works (read only)", volOk);
            bool mediaOk = true; try { MediaCtl.Poll(null); } catch { mediaOk = false; }
            chk("music: reading what Windows is playing works (read only)", mediaOk);
            // ---- v0.13.1 app-store pages, badges, sort / filter, GitHub stars, multiple notes
            {
                var cfgS = new WidgetsCfg(); WidgetStore.Fix(cfgS); cfgS.clock.added = true; cfgS.note.added = true;
                chk("store app: the store opens on official widgets, sorted by GitHub stars, as large cards (list view remembered); bad values are fixed", cfgS.storeFilter == "official" && cfgS.storeSort == "stars" && cfgS.storeView == "grid" && cfgS.storeChips.Count == 0 && WidgetStore.Parse("{\"version\":2,\"storeView\":\"list\"}").storeView == "list" && WidgetStore.Parse("{\"version\":2,\"storeView\":\"x\"}").storeView == "grid"
                    && WidgetStore.Parse("{\"version\":2,\"storeFilter\":\"x\",\"storeSort\":\"y\",\"storeChips\":[\"verified\",\"bad\",\"verified\"]}").storeFilter == "official"
                    && WidgetStore.Parse("{\"version\":2,\"storeSort\":\"y\",\"storeChips\":[\"verified\",\"bad\",\"verified\"]}").storeChips.SequenceEqual(new[] { "verified" })
                    && WidgetStore.Parse("{\"version\":2,\"storeSort\":\"name\"}").storeSort == "name");
                var off = StoreQuery.Official(cfgS);
                var com = new List<StoreItem> {
                    new StoreItem { Key = "cw:a.one", Name = "Alpha", Repo = "someone/alpha", Updated = new DateTime(2026, 12, 1), Verified = true },
                    new StoreItem { Key = "cw:b.two", Name = "Zulu", Repo = "", Updated = new DateTime(2026, 12, 10), Recommended = true, ByDeveloper = true, Verified = true },
                    new StoreItem { Key = "cw:c.three", Name = "Mike", Repo = "other/mike", Updated = new DateTime(2026, 11, 1) } };
                var all = off.Concat(com).ToList();
                chk("store app: official widgets are ours (made by the developer + verified), the recommended ones are marked; Discord stays listed with no developer badge", off.Count == WidgetStore.Kinds.Length && off.All(x => x.Official && x.Author == "MatanBoo" && x.ByDeveloper == !WidgetStore.HidesDeveloperBadge(x.Key) && x.Verified == (!WidgetStore.HidesDeveloperBadge(x.Key) && !WidgetStore.CreatorOnly.Contains(x.Key)))
                    && off.Where(x => x.Recommended).Select(x => x.Key).SequenceEqual(WidgetStore.Recommended) && off.First(x => x.Key == "clock").Added && !off.First(x => x.Key == "timer").Added
                    && !off.First(x => x.Key == "discord").ByDeveloper && !off.First(x => x.Key == "discord").Recommended && !off.First(x => x.Key == "discord").Verified && off.Where(x => x.Key != "discord").All(x => x.ByDeveloper));
                chk("store app: filter shows all / only official / only community", StoreQuery.Filter(all, "all", null).Count == all.Count && StoreQuery.Filter(all, "official", null).All(x => x.Official)
                    && StoreQuery.Filter(all, "community", null).Count == 3);
                chk("store app: chips filter by recommended / created by the developer / verified (together = all of them)", StoreQuery.Filter(all, "community", new[] { "verified" }).Count == 2
                    && StoreQuery.Filter(all, "community", new[] { "recommended", "developer" }).Single().Key == "cw:b.two" && StoreQuery.Filter(all, "all", new[] { "recommended" }).Count == WidgetStore.Recommended.Length + 1);
                Func<string, int> fakeStars = rq => rq == "someone/alpha" ? 5 : rq == "other/mike" ? 40 : -1;
                var byStars = StoreQuery.Sort(com, "stars", fakeStars, 1).Select(x => x.Name).ToList();
                var byName = StoreQuery.Sort(com, "name", null, 1).Select(x => x.Name).ToList();
                var byUpd = StoreQuery.Sort(com, "updated", null, 1).Select(x => x.Name).ToList();
                var r1 = StoreQuery.Sort(all, "random", null, 7).Select(x => x.Key).ToList(); var r2 = StoreQuery.Sort(all, "random", null, 7).Select(x => x.Key).ToList(); var r3 = StoreQuery.Sort(all, "random", null, 8).Select(x => x.Key).ToList();
                chk("store app: sort by GitHub stars (no repo = last), recently updated, name, random", byStars.SequenceEqual(new[] { "Mike", "Alpha", "Zulu" }) && byName.SequenceEqual(new[] { "Alpha", "Mike", "Zulu" })
                    && byUpd.SequenceEqual(new[] { "Zulu", "Alpha", "Mike" }) && r1.SequenceEqual(r2) && r1.OrderBy(x => x).SequenceEqual(all.Select(x => x.Key).OrderBy(x => x)) && !r1.SequenceEqual(r3));
                StarCache.PathOverride = System.IO.Path.Combine(tmp, "stars-test.json"); try { File.Delete(StarCache.PathOverride); } catch { } StarCache.ResetForTest();
                try
                {
                    DateTime until; var now = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
                    StarCache.Put("Someone/Alpha", 12, now);
                    chk("GitHub stars: only real owner/name repos are asked; counts are cached for 6 hours", StarCache.RepoOk("MatanBoo/DeskPods") && !StarCache.RepoOk("bad") && !StarCache.RepoOk("a/b/c") && !StarCache.RepoOk("x/..") && !StarCache.RepoOk("-x/y")
                        && StarCache.Get("someone/alpha") == 12 && StarCache.Fresh("someone/alpha", now.AddHours(5)) && !StarCache.Fresh("someone/alpha", now.AddHours(7)) && StarCache.Get("nobody/none") == -1
                        && StarCache.Stale(new[] { "someone/alpha", "other/mike", "bad" }, now).SequenceEqual(new[] { "other/mike" }));
                    bool rl1 = StarCache.RateLimited(403, "0", "1797336000", now, out until); DateTime u1 = until;
                    bool rl2 = StarCache.RateLimited(403, "12", "1797336000", now, out until);
                    bool rl3 = StarCache.RateLimited(429, null, null, now, out until); DateTime u3 = until;
                    chk("GitHub stars: when the hourly limit is used up it waits until GitHub's reset time (no retry storm)", rl1 && u1 > now && !rl2 && rl3 && u3 == now.AddHours(1) && !StarCache.RateLimited(200, "0", null, now, out until));
                }
                finally { StarCache.PathOverride = null; StarCache.ResetForTest(); }
                var ents = new List<CwEntry> { new CwEntry { Id = "test.one", Name = "One", Recommended = true, ByDeveloper = true, Verified = true, Repo = "a/b" } };
                chk("store app: community badges are trusted only from the official catalog (another catalog can't claim them)", StoreQuery.Community(ents, CwCatalog.DefaultUrl, cfgS).Single().Verified
                    && !StoreQuery.Community(ents, "https://evil.example/index.json", cfgS).Single().Verified && !StoreQuery.Community(ents, "https://evil.example/index.json", cfgS).Single().Recommended);
                var uncheckedW = StoreQuery.Community(new[] { new CwEntry { Id = "test.unchecked", Name = "Unchecked" } }, CwCatalog.DefaultUrl, cfgS).Single();
                chk("store app: a community widget that was not checked is not verified and not recommended (those badges mean it was downloaded and checked)", !uncheckedW.Verified && !uncheckedW.Recommended && !uncheckedW.ByDeveloper);
                int missStore = 0; foreach (var ks in StoreLang.KeysForTest) foreach (var cs in L.Codes) { string vs = L.In(cs, ks); if (string.IsNullOrEmpty(vs) || (cs != "he" && vs == ks)) missStore++; if (ks.Contains("{0}") && (vs == null || !vs.Contains("{0}"))) missStore++; }
                chk("store: Download and the delete confirmation exist in all 9 languages", missStore == 0 && StoreLang.KeysForTest.Length == 4 && L.In("en", "הורד") == "Download" && L.In("zh", "מחיקת ווידג'ט") == "删除小组件"
                    && StoreQuery.ActionText(false, false) == L.T("הורד") && StoreQuery.ActionText(true, false) == L.T("הוסף") && StoreQuery.ActionText(true, true) == L.T("הסר") && StoreQuery.ActionText(false, true) == L.T("הסר"));
                string cperr; var parsedE = CwCatalog.Parse("{\"format\":1,\"widgets\":[{\"id\":\"test.one\",\"repo\":\"MatanBoo/DeskPods-Widgets\",\"recommended\":true,\"verified\":true},{\"id\":\"test.two\",\"repo\":\"not a repo\"}]}", out cperr);
                chk("store app: the catalog's optional repo / badge fields are read (bad repo ignored)", parsedE.Count == 2 && parsedE[0].Repo == "MatanBoo/DeskPods-Widgets" && parsedE[0].Recommended && parsedE[0].Verified && !parsedE[0].ByDeveloper && parsedE[1].Repo == "");
                List<string> pre; var rp = CwPackage.Parse(goodPkg.Replace("\"author\":\"t\"", "\"author\":\"t\",\"repo\":\"bad repo\""), out pre);
                List<string> pre2; var rp2 = CwPackage.Parse(goodPkg.Replace("\"author\":\"t\"", "\"author\":\"t\",\"repo\":\"MatanBoo/DeskPods-Widgets\""), out pre2);
                chk("store app: a package's repo must be a GitHub owner/name", rp == null && pre.Any(x => x.Contains("repo")) && rp2 != null && rp2.Repo == "MatanBoo/DeskPods-Widgets");
                chk("store app: My widgets lists only what was added", StoreQuery.Mine(cfgS).Contains("clock") && StoreQuery.Mine(cfgS).Contains("note") && !StoreQuery.Mine(cfgS).Contains("timer"));
                // notes
                var nc = new WidgetsCfg(); WidgetStore.Fix(nc); nc.note.added = true; nc.note.on = true; nc.note.placed = true; nc.note.x = 100; nc.note.y = 200; nc.note.text = "first";
                string k1 = NoteWidget.Add(nc, nc.note, false, 0, 0), k2 = NoteWidget.Add(nc, nc.note, true, 900, 300);
                var n1 = nc.Get(k1); var n2 = nc.Get(k2);
                chk("notes: as many notes as you like, each its own widget with its own spot (new ones cascade from the first)", k1 != null && k2 != null && k1 != k2 && k1.StartsWith("note:") && nc.notes.Count == 2 && n1.on && n1.text == ""
                    && n1.placed && n1.x == 140 && n1.y == 240 && n2.x == 900 && n2.y == 300 && WidgetHost.MakeForTest(k1, n1) is NoteWidget);
                var ncJ = WidgetStore.Parse(WidgetStore.Serialize(nc));
                chk("notes: every note (text and position) is saved and read back", ncJ.notes.Count == 2 && ncJ.Get(k1) != null && ncJ.Get(k2).x == 900 && ncJ.note.text == "first");
                NoteWidget.Delete(nc, k1);
                bool delOne = nc.notes.Count == 1 && nc.Get(k1) == null;
                NoteWidget.Delete(nc, "note");
                chk("notes: deleting removes that note; deleting the first one clears it (others stay)", delOne && nc.note.text == "" && !nc.note.on && nc.notes.Count == 1);
                var manyN = new WidgetsCfg(); WidgetStore.Fix(manyN); int addedN = 0; for (int i = 0; i < 40; i++) if (NoteWidget.Add(manyN, null, false, 0, 0) != null) addedN++;
                var colN = WidgetStore.Parse("{\"version\":2,\"note\":{\"color\":\"pink\"},\"notes\":[{\"id\":\"ab\",\"color\":\"<script>\"}]}");
                chk("notes: each note keeps its own color (unknown colors fall back to the style)", colN.note.color == "pink" && colN.Get("note:ab").color == "" && NoteWidget.Colors.Length == NoteWidget.ColorNames.Length && NoteWidget.ColorNames.All(n => L.Codes.All(c => !string.IsNullOrEmpty(L.In(c, n)))));
                chk("notes: there's a sane limit (" + NoteWidget.MaxNotes + ")", addedN == NoteWidget.MaxNotes - 1 && WidgetStore.Parse(WidgetStore.Serialize(manyN)).notes.Count == NoteWidget.MaxNotes - 1);
                bool inl = false; string inlWhy = ""; bool npN = DeskCard.NoPlace; DeskCard.NoPlace = true;
                try
                {
                    var save = new WidgetsCfg(); WidgetStore.Fix(save); save.note.added = true; save.note.on = true; string nk = NoteWidget.Add(save, null, false, 0, 0); WidgetStore.Save(save);
                    var nwc = WidgetStore.Load().Get(nk); var nw = new NoteWidget(nk, nwc); nw.Apply(nwc); nw.Left = -30000; nw.Top = -30000; nw.ShowActivated = false; nw.Show(); nw.Left = -30000; PumpW(20);
                    nw.BeginEdit(); PumpW(20);
                    var tbx = FindFirst<TextBox>(nw); bool hasBox = nw.Editing && tbx != null && (tbx.Tag as string) == "ia";
                    if (tbx != null) tbx.Text = "Hello from the note"; nw.Apply(nwc); bool keptBox = nw.Editing && FindFirst<TextBox>(nw) == tbx;
                    nw.EndEdit(true); PumpW(20);
                    inl = hasBox && keptBox && !nw.Editing && FindFirst<TextBox>(nw) == null && WidgetStore.Load().Get(nk).text == "Hello from the note";
                    if (!inl) inlWhy = hasBox + "/" + keptBox + "/" + nw.Editing + "/" + WidgetStore.Load().Get(nk).text;
                    nw.Stop(); nw.Close();
                }
                catch (Exception ex) { inlWhy = ex.GetType().Name + ": " + ex.Message; }
                finally { DeskCard.NoPlace = npN; }
                chk("notes: double-click edits the text right inside the note, a save while typing keeps the box, and the text is saved" + (inl ? "" : " (" + inlWhy + ")"), inl);
                chk("badges: the star / check / shield tooltips exist in all 9 languages", ManagerWindow.BadgeTips.All(t => L.Codes.All(c => !string.IsNullOrEmpty(L.In(c, t)))) && L.In("en", ManagerWindow.BadgeTips[0]) == "Recommended by the developer"
                    && L.In("en", ManagerWindow.BadgeTips[1]) == "Created by the developer" && ManagerWindow.BadgeTips[1] == "נוצר על ידי המפתח" && L.In("en", ManagerWindow.BadgeTips[2]) == "Verified and checked");
            }
            ManagerWindow mw = null; string pageErr = ""; int pages = 0;
            try
            {
                mw = new ManagerWindow(true); mw.ShowActivated = false; mw.Left = -20000; mw.Top = 0; mw.Show(); mw.UpdateLayout(); PumpW(60);
                foreach (var k in WidgetStore.Kinds) { mw.OpenWidget(k); mw.UpdateLayout(); PumpW(40); pages++; }
                // v0.13.1 the store as an app store inside the main window
                mw.OpenWidget("mine"); mw.UpdateLayout(); PumpW(40);
                bool minePg = Tagged(mw, t => t == "widget-page:mine").Count == 1 && Tagged(mw, t => t == "widget-nav:mine").Count == 1 && Tagged(mw, t => t == "widget-nav:store").Count == 1;
                mw.OpenWidget("store"); mw.UpdateLayout(); PumpW(60);
                var tips = Tagged(mw, t => t.StartsWith("badge:"));
                bool storePg = Tagged(mw, t => t == "widget-page:store").Count == 1 && Tagged(mw, t => t == "store-sort").Count == 1 && Tagged(mw, t => t.StartsWith("store-chip:")).Count == 3
                    && Tagged(mw, t => t == "store-filter").Count == ((Pkg.CommunityAllowed && Modules.Active(Modules.Community)) ? 1 : 0) && Tagged(mw, t => t.StartsWith("store-item:")).Count >= WidgetStore.Kinds.Length;
                bool tipOk = tips.Count > 0 && tips.All(b => b.ToolTip is ToolTip && ((ToolTip)b.ToolTip).Placement == System.Windows.Controls.Primitives.PlacementMode.Right && ManagerWindow.BadgeTips.Select(L.T).Contains(((ToolTip)b.ToolTip).Content as string))
                    && tips.Any(b => (string)b.Tag == "badge:recommended") && tips.Any(b => (string)b.Tag == "badge:developer") && tips.Any(b => (string)b.Tag == "badge:verified");
                bool viewOk = Tagged(mw, t => t == "store-view:grid").Count == 1 && Tagged(mw, t => t == "store-view:list").Count == 1 && Tagged(mw, t => t == "store-featured").Count == 0 && Tagged(mw, t => t == "store-grid").Count == 1;
                var wcV = WidgetStore.Load(); bool officialFirst = wcV.storeFilter == "official" && Tagged(mw, t => t.StartsWith("store-item:cw:")).Count == 0;
                WidgetStore.Update(c => c.storeView = "list"); mw.OpenWidget("store:clock"); mw.OpenWidget("store"); mw.UpdateLayout(); PumpW(40);
                viewOk = viewOk && officialFirst && Tagged(mw, t => t == "store-list").Count == 1 && Tagged(mw, t => t == "store-grid").Count == 0; WidgetStore.Update(c => c.storeView = "grid");
                if (!viewOk) pageErr += " (store view toggle / official first failed)";
                mw.OpenWidget("store:clock"); mw.UpdateLayout(); PumpW(40);
                bool det = Tagged(mw, t => t == "store-details:clock").Count == 1 && Tagged(mw, t => t.StartsWith("badge:")).Count == 3;
                if (!(minePg && storePg && tipOk && det)) pageErr += " (store app: mine " + minePg + ", store " + storePg + ", badges " + tipOk + ", details " + det + ")";
            }
            catch (Exception ex) { pageErr = " (" + ex.GetType().Name + ": " + ex.Message + ")"; }
            finally { try { if (mw != null) mw.Close(); } catch { } }
            chk("widgets: every widget's page opens in the DeskPods window (on / off, style, position, options), plus My widgets, the store with filters / sort / badges with tooltips, and a details page" + pageErr, pageErr == "" && pages == WidgetStore.Kinds.Length);
            // ---- v0.13.2 world clocks: the user picks the cities
            {
                var d0 = WidgetStore.Parse(WidgetStore.Serialize(new WidgetsCfg()));
                chk("world clocks: a new setup shows Tel Aviv, New York and Tokyo", d0.worldclock != null && d0.worldclock.cities.SequenceEqual(new[] { "tel-aviv", "new-york", "tokyo" }) && WidgetStore.Kinds.Contains("worldclock"));
                var fx = WorldCities.Fix(new List<string> { "tokyo", "nowhere", "tokyo", "london", "paris", "berlin", "rome", "madrid", "athens", "kyiv", "moscow" });
                chk("world clocks: unknown cities and duplicates are dropped, at most " + WorldCities.Max, fx.Count == WorldCities.Max && fx[0] == "tokyo" && fx[1] == "london" && !fx.Contains("nowhere"));
                var c1 = new WidgetsCfg(); c1.worldclock.cities = new List<string>(); var c1b = WidgetStore.Parse(WidgetStore.Serialize(c1));
                var c2 = new WidgetsCfg(); c2.worldclock.cities = new List<string> { "sydney", "tel-aviv" }; var c2b = WidgetStore.Parse(WidgetStore.Serialize(c2));
                chk("world clocks: the chosen cities and their order are saved (removing all of them stays empty)", c1b.worldclock.cities.Count == 0 && c2b.worldclock.cities.SequenceEqual(new[] { "sydney", "tel-aviv" }));
                Func<string, string> first = q => { var sr = WorldCities.Search(q); return sr.Count > 0 ? sr[0].Id : ""; };
                chk("world clocks: search works in every language", first("ניו") == "new-york" && first("tok") == "tokyo" && first("Токио") == "tokyo" && first("东京") == "tokyo" && first("sao") == "sao-paulo" && first("لندن") == "london" && WorldCities.Search("zzzq").Count == 0 && WorldCities.Search("").Count == WorldCities.All.Length);
                bool names = WorldCities.All.All(c => c.Names.Length == L.Codes.Length && c.Names.All(n => !string.IsNullOrWhiteSpace(n))) && WorldCities.All.Select(c => c.Id).Distinct().Count() == WorldCities.All.Length;
                string badTz = string.Join(",", WorldCities.All.Where(c => { try { TimeZoneInfo.FindSystemTimeZoneById(c.Tz); return false; } catch { return true; } }).Select(c => c.Id).ToArray());
                chk("world clocks: every city has a name in all 9 languages and a real time zone" + (badTz == "" ? "" : " (" + badTz + ")"), names && badTz == "");
                var u = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                chk("world clocks: the time in each city is right (Tokyo +9, New York -5, Tel Aviv +2)", WorldCities.TimeIn("tokyo", u).Hour == 9 && WorldCities.TimeIn("new-york", u).Hour == 19 && WorldCities.TimeIn("new-york", u).Day == 31 && WorldCities.TimeIn("tel-aviv", u).Hour == 2);
                var mv = new List<string> { "a", "b", "c" };
                chk("world clocks: move up / down reorders, and the ends stay put", WorldCities.Move(mv, "b", -1).SequenceEqual(new[] { "b", "a", "c" }) && WorldCities.Move(mv, "b", 1).SequenceEqual(new[] { "a", "c", "b" }) && WorldCities.Move(mv, "a", -1).SequenceEqual(mv));
                string cur = L.Code; L.Apply("en"); string en = WorldCities.Name("tel-aviv"); L.Apply("ru"); string ru = WorldCities.Name("tel-aviv"); L.Apply(cur);
                chk("world clocks: city names follow the app language", en == "Tel Aviv" && ru == "Тель-Авив");
            }
            // ---- v0.14.0 calendar: holidays of three religions + international days + the user's own days
            {
                Func<string, int, string> dh8 = (id, y) => string.Join(",", Holidays.Dates(id, y).Select(x => x.ToString("yyyy-MM-dd")));
                var wantH8 = new Dictionary<string, string> {
                    { "jw.roshhashana|2025", "2025-09-23" }, { "jw.yomkippur|2025", "2025-10-02" }, { "jw.sukkot|2025", "2025-10-07" }, { "jw.hanukkah|2025", "2025-12-15" },
                    { "jw.purim|2025", "2025-03-14" }, { "jw.purim|2024", "2024-03-24" }, { "jw.pesach|2025", "2025-04-13" }, { "jw.pesach|2026", "2026-04-02" },
                    { "jw.shoah|2025", "2025-04-24" }, { "jw.zikaron|2025", "2025-04-30" }, { "jw.atzmaut|2025", "2025-05-01" }, { "jw.atzmaut|2024", "2024-05-14" },
                    { "jw.shavuot|2025", "2025-06-02" }, { "jw.tishabeav|2025", "2025-08-03" }, { "jw.lagbaomer|2025", "2025-05-16" },
                    { "ch.easter|2024", "2024-03-31" }, { "ch.easter|2025", "2025-04-20" }, { "ch.easter|2026", "2026-04-05" }, { "ch.orthoeaster|2024", "2024-05-05" },
                    { "ch.orthoeaster|2026", "2026-04-12" }, { "ch.goodfriday|2025", "2025-04-18" }, { "ch.pentecost|2025", "2025-06-08" }, { "ch.ashwed|2025", "2025-03-05" }, { "ch.christmas|2025", "2025-12-25" },
                    { "is.ramadan|2025", "2025-03-01" }, { "is.fitr|2025", "2025-03-30" }, { "is.adha|2025", "2025-06-06" }, { "is.newyear|2025", "2025-06-26" },
                    { "in.mother|2025", "2025-05-11" }, { "in.father|2025", "2025-06-15" }, { "in.beer|2025", "2025-08-01" }, { "in.beer|2026", "2026-08-07" }, { "in.women|2026", "2026-03-08" } };
                var badH8 = wantH8.Where(kv => { var pp = kv.Key.Split('|'); return dh8(pp[0], int.Parse(pp[1])) != kv.Value; }).Select(kv => kv.Key + "=" + dh8(kv.Key.Split('|')[0], int.Parse(kv.Key.Split('|')[1]))).ToList();
                chk("calendar holidays: known dates are right (Jewish incl. Israel's moving days, Western + Orthodox Easter, Islamic, Mother's Day, Beer Day)" + (badH8.Count == 0 ? "" : " (" + string.Join(" ", badH8.Take(4)) + ")"), badH8.Count == 0);
                int emptyH8 = 0; foreach (var h in Holidays.All) foreach (var y in new[] { 2020, 2026, 2035, 2060 }) if (Holidays.Dates(h.Id, y).Count == 0) emptyH8++;
                chk("calendar holidays: every holiday has a date every year (2020-2060), " + Holidays.All.Count + " holidays in 4 groups", emptyH8 == 0 && Holidays.All.Count == 54 && Holidays.All.Select(h => h.Id).Distinct().Count() == 54
                    && Holidays.All.Count(h => h.Group == "jewish") == 15 && Holidays.All.Count(h => h.Group == "christian") == 12 && Holidays.All.Count(h => h.Group == "islamic") == 9 && Holidays.All.Count(h => h.Group == "intl") == 18);
                var trH8 = (Dictionary<string, string[]>)typeof(L).GetField("Tr", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
                var missH8 = HolidayLang.KeysForTest.Concat(Holidays.All.Select(h => h.He)).Where(k => { string[] v; return !trH8.TryGetValue(k, out v) || v == null || v.Length != 8 || v.Any(string.IsNullOrWhiteSpace); }).ToList();
                string curH8 = L.Code; L.Apply("en"); string enH8 = L.T(Holidays.Def("jw.hanukkah").He) + "|" + Holidays.GroupName("islamic"); L.Apply("zh"); string zhH8 = L.T(Holidays.Def("in.beer").He); L.Apply(curH8);
                chk("calendar holidays: every holiday name and every new text exists in all 9 languages" + (missH8.Count == 0 ? "" : " (missing: " + string.Join(" | ", missH8.Take(3)) + ")"), missH8.Count == 0 && enH8 == "Hanukkah|Islam" && zhH8 == "国际啤酒日");
                var c0_8 = new WCfg();
                var dec_8 = new DateTime(2025, 12, 1); var decEnd_8 = new DateTime(2025, 12, 31);
                bool defOk_8 = c0_8.holidays == null && Holidays.GroupsOn(c0_8).SequenceEqual(new[] { "mine" }) && Holidays.Between(dec_8, decEnd_8, c0_8).Count == 0;
                var c1_8 = new WCfg { holidays = Holidays.WithGroup(c0_8, "jewish", true) };
                var e1_8 = Holidays.Between(dec_8, decEnd_8, c1_8);
                c1_8.holidayOff = new List<string> { "jw.hanukkah" }; var e2_8 = Holidays.Between(dec_8, decEnd_8, c1_8);
                var c2_8 = new WCfg { holidays = "christian,islamic,intl" }; var e3_8 = Holidays.Between(dec_8, decEnd_8, c2_8);
                var c3_8 = new WCfg { holidays = "" };
                chk("calendar holidays: by default nothing new shows (my days only); groups and single holidays can be turned on / off", defOk_8 && c1_8.holidays == "jewish,mine" && e1_8.Any(x => x.Id == "jw.hanukkah" && x.Date == new DateTime(2025, 12, 15))
                    && e2_8.Count == 0 && e3_8.Any(x => x.Id == "ch.christmas") && e3_8.Any(x => x.Id == "in.nye") && !e3_8.Any(x => x.Group == "jewish") && Holidays.GroupsOn(c3_8).Count == 0 && Holidays.WithGroup(c3_8, "intl", true) == "intl");
                var my_8 = new WCfg { myDays = new List<MyDay> { new MyDay { id = "a", name = "Mom's birthday", day = 29, month = 2, yearly = true }, new MyDay { id = "b", name = "Wedding", day = 14, month = 6, year = 2026, yearly = false } } };
                var m25_8 = Holidays.Between(new DateTime(2025, 1, 1), new DateTime(2025, 12, 31), my_8); var m28_8 = Holidays.Between(new DateTime(2028, 2, 1), new DateTime(2028, 2, 29), my_8);
                var m26_8 = Holidays.Between(new DateTime(2026, 6, 1), new DateTime(2026, 6, 30), my_8); var myOff_8 = new WCfg { holidays = "jewish", myDays = my_8.myDays };
                chk("calendar my days: yearly days repeat (29 Feb -> 28 Feb in other years), one-time days show only in their year, and they follow the 'My days' choice",
                    m25_8.Count == 1 && m25_8[0].Date == new DateTime(2025, 2, 28) && m25_8[0].Group == "mine" && m28_8.Count == 1 && m28_8[0].Date == new DateTime(2028, 2, 29) && m26_8.Count(x => x.Name == "Wedding") == 1
                    && Holidays.Between(new DateTime(2027, 6, 1), new DateTime(2027, 6, 30), my_8).Count == 0 && Holidays.Between(new DateTime(2025, 2, 1), new DateTime(2025, 2, 28), myOff_8).Count(x => x.Group == "mine") == 0
                    && Holidays.ValidDay(29, 2, 0, true) && !Holidays.ValidDay(29, 2, 2025, false) && !Holidays.ValidDay(31, 4, 0, true) && !Holidays.ValidDay(1, 13, 0, true) && !Holidays.ValidDay(1, 1, 1800, false));
                var sv_8 = new WidgetsCfg(); sv_8.calendar.holidays = "jewish,mine"; sv_8.calendar.holidayOff = new List<string> { "jw.purim" }; sv_8.calendar.myDays = my_8.myDays;
                var sb_8 = WidgetStore.Parse(WidgetStore.Serialize(sv_8)); var old_8 = WidgetStore.Parse("{\"version\":2,\"calendar\":{\"on\":true,\"added\":true,\"hebrew\":true}}");
                chk("calendar my days: the chosen groups, hidden holidays and own days are saved and read back; an older calendar setup reads as before",
                    sb_8.calendar.holidays == "jewish,mine" && sb_8.calendar.holidayOff.SequenceEqual(new[] { "jw.purim" }) && sb_8.calendar.myDays.Count == 2 && sb_8.calendar.myDays[1].name == "Wedding" && !sb_8.calendar.myDays[1].yearly && sb_8.calendar.myDays[1].year == 2026
                    && old_8.calendar.holidays == null && old_8.calendar.myDays == null && old_8.calendar.on);
                // the widget itself: no dots / list by default (looks as before), dots + list when a group is on
                bool npH8 = DeskCard.NoPlace; DeskCard.NoPlace = true; string wH8 = "";
                try
                {
                    var wc0_8 = new WCfg { on = true }; var cw0_8 = new CalendarWidget(wc0_8); cw0_8.Apply(wc0_8); cw0_8.ShowForTest(new DateTime(2025, 12, 10));
                    bool plain_8 = cw0_8.Events.Count == 0 && Tagged(cw0_8, t => t == "cal-dot" || t == "cal-events").Count == 0;
                    var wc1_8 = new WCfg { on = true, holidays = "jewish,christian,intl,mine", myDays = new List<MyDay> { new MyDay { id = "x", name = "Test day", day = 3, month = 12, yearly = true } } };
                    var cw1_8 = new CalendarWidget(wc1_8); cw1_8.Apply(wc1_8); cw1_8.ShowForTest(new DateTime(2025, 12, 10));
                    bool marked_8 = cw1_8.Events.Any(x => x.Id == "jw.hanukkah") && cw1_8.Events.Any(x => x.Name == "Test day") && Tagged(cw1_8, t => t == "cal-dot").Count >= 4 && Tagged(cw1_8, t => t == "cal-events").Count == 1;
                    wc1_8.week = true; cw1_8.Apply(wc1_8); cw1_8.ShowForTest(new DateTime(2025, 12, 24)); bool wk_8 = cw1_8.Events.Any(x => x.Id == "ch.christmas") && cw1_8.Events.All(x => x.Date >= new DateTime(2025, 12, 20) && x.Date <= new DateTime(2025, 12, 28));
                    if (!(plain_8 && marked_8 && wk_8)) wH8 = " (plain " + plain_8 + ", marked " + marked_8 + ", week " + wk_8 + ")";
                    cw0_8.Stop(); cw0_8.Close(); cw1_8.Stop(); cw1_8.Close();
                }
                catch (Exception ex) { wH8 = " (" + ex.GetType().Name + ": " + ex.Message + ")"; }
                finally { DeskCard.NoPlace = npH8; }
                chk("calendar widget: unchanged by default; with holidays on, the days get a dot and the month / week lists them" + wH8, wH8 == "");
                // the settings page: group chips, holiday chips only for chosen groups, my days list + add / edit / remove
                ManagerWindow mwH8 = null; string pH8 = ""; string wpoH8 = WidgetStore.PathOverride; WidgetStore.PathOverride = Path.Combine(tmp, "widgets-cal-test-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".json");
                try
                {
                    WidgetStore.Update(c => { c.calendar.holidays = null; c.calendar.holidayOff = null; c.calendar.myDays = null; });
                    mwH8 = new ManagerWindow(true); mwH8.ShowActivated = false; mwH8.Left = -20000; mwH8.Top = 0; mwH8.Show(); mwH8.OpenWidget("calendar"); mwH8.UpdateLayout(); PumpW(40);
                    bool g5_8 = Tagged(mwH8, t => t.StartsWith("cal-group:")).Count == 5 && Tagged(mwH8, t => t.StartsWith("cal-item:")).Count == 0;
                    var gj_8 = Tagged(mwH8, t => t == "cal-group:jewish").FirstOrDefault();
                    if (gj_8 != null) gj_8.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                    mwH8.UpdateLayout(); PumpW(20);
                    bool jOn_8 = WidgetStore.Load().calendar.holidays == "jewish,mine" && Tagged(mwH8, t => t.StartsWith("cal-item:jw.")).Count == 15;
                    Func<string, TextBox> tbH8 = tag => Tagged(mwH8, t => t == tag).FirstOrDefault() as TextBox;
                    tbH8("cal-name").Text = "Grandpa"; tbH8("cal-dd").Text = "7"; tbH8("cal-mm").Text = "11";
                    ((Button)Tagged(mwH8, t => t == "cal-save").First()).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); PumpW(20);
                    var addH8 = WidgetStore.Load().calendar.myDays; bool added_8 = addH8 != null && addH8.Count == 1 && addH8[0].name == "Grandpa" && addH8[0].day == 7 && addH8[0].month == 11 && addH8[0].yearly;
                    tbH8("cal-name").Text = "Bad"; tbH8("cal-dd").Text = "31"; tbH8("cal-mm").Text = "4";
                    ((Button)Tagged(mwH8, t => t == "cal-save").First()).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); PumpW(20);
                    bool refused_8 = WidgetStore.Load().calendar.myDays.Count == 1 && Tagged(mwH8, t => t == "cal-msg").Count == 1;
                    string idH8 = addH8 != null && addH8.Count > 0 ? addH8[0].id : "";
                    ((Button)Tagged(mwH8, t => t == "cal-edit:" + idH8).First()).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); PumpW(20);
                    bool filled_8 = tbH8("cal-name").Text == "Grandpa" && Tagged(mwH8, t => t == "cal-cancel").Count == 1;
                    tbH8("cal-name").Text = "Grandpa Avi";
                    ((Button)Tagged(mwH8, t => t == "cal-save").First()).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); PumpW(20);
                    var edH8 = WidgetStore.Load().calendar.myDays; bool edited_8 = edH8.Count == 1 && edH8[0].name == "Grandpa Avi" && edH8[0].id == idH8;
                    ((Button)Tagged(mwH8, t => t == "cal-remove:" + idH8).First()).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); PumpW(20);
                    bool removed_8 = WidgetStore.Load().calendar.myDays.Count == 0;
                    if (!(g5_8 && jOn_8 && added_8 && refused_8 && filled_8 && edited_8 && removed_8)) pH8 = " (groups " + g5_8 + ", jewish " + jOn_8 + ", add " + added_8 + ", refuse " + refused_8 + ", edit form " + filled_8 + ", edit " + edited_8 + ", remove " + removed_8 + ")";
                }
                catch (Exception ex) { pH8 = " (" + ex.GetType().Name + ": " + ex.Message + ")"; }
                finally { try { if (mwH8 != null) mwH8.Close(); } catch { } WidgetStore.PathOverride = wpoH8; }
                chk("calendar settings: choose groups and single holidays; add, edit and remove own days (a wrong date is refused)" + pH8, pH8 == "");
            }
            // ---- v0.14.0 camera + microphone widget (dummy microphone + made-up privacy records: the real mic / camera are never touched)
            {
                var d_9 = new WidgetsCfg(); var s_9 = new WidgetsCfg(); s_9.cammic.on = true; s_9.cammic.added = true; s_9.cammic.style = "light"; s_9.cammic.placed = true; s_9.cammic.x = 120; s_9.cammic.y = 80; s_9.cammic.orient = "h";
                var sb_9 = WidgetStore.Parse(WidgetStore.Serialize(s_9)); var old_9 = WidgetStore.Parse("{\"version\":2,\"clock\":{\"on\":true,\"added\":true}}");
                chk("camera + mic widget: OFF by default, one of the official widgets (name, icon, store text), on / off + look + position are saved; older setups read as before",
                    !d_9.cammic.on && !d_9.cammic.added && WidgetStore.Kinds.Contains("cammic") && !WidgetStore.Recommended.Contains("cammic") && WidgetStore.NameOf("cammic") == L.T("מצלמה ומיקרופון") && WidgetStore.GlyphOf("cammic") == "\uE8B8"
                    && ManagerWindow.DescOf("cammic") == L.T("השתק את המיקרופון בלחיצה, וראה אם המצלמה או המיקרופון בשימוש עכשיו, ובאיזו אפליקציה.")
                    && sb_9.cammic.on && sb_9.cammic.style == "light" && sb_9.cammic.placed && sb_9.cammic.x == 120 && sb_9.cammic.y == 80 && sb_9.cammic.orient == "h"
                    && old_9.cammic != null && !old_9.cammic.on && old_9.clock.on);

                var boot_9 = new DateTime(2026, 12, 16, 6, 0, 0, DateTimeKind.Utc); Func<DateTime, long> ft_9 = dt9 => dt9.ToFileTimeUtc();
                var ents_9 = new List<UseEntry> {
                    new UseEntry { Key = "C:#Apps#Discord.exe", Start = ft_9(boot_9.AddHours(1)), Stop = 0 },
                    new UseEntry { Key = "C:#Apps#Old.exe", Start = ft_9(boot_9.AddDays(-2)), Stop = 0 },
                    new UseEntry { Key = "C:#Apps#Closed.exe", Start = ft_9(boot_9.AddHours(1)), Stop = 0 },
                    new UseEntry { Key = "C:#Apps#Done.exe", Start = ft_9(boot_9.AddHours(1)), Stop = ft_9(boot_9.AddHours(2)) },
                    new UseEntry { Key = "Microsoft.WindowsCamera_8wekyb3d8bbwe", Packaged = true, Start = ft_9(boot_9.AddHours(2)), Stop = 0 },
                    new UseEntry { Key = "D:#Other#Discord.exe", Start = ft_9(boot_9.AddHours(3)), Stop = 0 },
                    new UseEntry { Key = "Never.Used_123", Packaged = true, Start = 0, Stop = 0 } };
                var use_9 = PrivacyUse.InUse(ents_9, boot_9, pp9 => pp9 != @"C:\Apps\Closed.exe");
                chk("camera + mic: 'in use now' = started and not stopped, since Windows started, by a program that is still running (old / closed / finished records ignored), one name per app (" + string.Join(", ", use_9) + ")",
                    use_9.SequenceEqual(new[] { "Discord", "WindowsCamera" }) && PrivacyUse.PackagedName("Files_1y0xx7n9077q4") == "Files" && PrivacyUse.InUse(new List<UseEntry>(), boot_9, null).Count == 0);

                // Windows' privacy records, read from a temporary key of our own (deleted right after)
                string rk_9 = @"Software\DeskPodsSelfTest\cm" + Guid.NewGuid().ToString("N").Substring(0, 8); string rErr_9 = "";
                try
                {
                    using (var k9 = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(rk_9 + @"\microphone\NonPackaged\C:#DeskPodsTest#nothere.exe"))
                    { k9.SetValue("LastUsedTimeStart", DateTime.UtcNow.ToFileTimeUtc(), Microsoft.Win32.RegistryValueKind.QWord); k9.SetValue("LastUsedTimeStop", 0L, Microsoft.Win32.RegistryValueKind.QWord); }
                    using (var k9 = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(rk_9 + @"\webcam\Some.CameraApp_abc123"))
                    { k9.SetValue("LastUsedTimeStart", DateTime.UtcNow.AddSeconds(-2).ToFileTimeUtc(), Microsoft.Win32.RegistryValueKind.QWord); k9.SetValue("LastUsedTimeStop", 0L, Microsoft.Win32.RegistryValueKind.QWord); }
                    PrivacyUse.BaseOverride = rk_9;
                    var rm_9 = PrivacyUse.Read("microphone"); var rw_9 = PrivacyUse.Read("webcam");
                    var nm_9 = PrivacyUse.Now("microphone"); var nw_9 = PrivacyUse.Now("webcam");
                    if (!(rm_9.Count == 1 && !rm_9[0].Packaged && rm_9[0].Key == "C:#DeskPodsTest#nothere.exe" && rm_9[0].Start > 0 && rm_9[0].Stop == 0)) rErr_9 += " mic-read";
                    if (!(rw_9.Count == 1 && rw_9[0].Packaged && rw_9[0].Key == "Some.CameraApp_abc123")) rErr_9 += " cam-read";
                    if (nm_9.Count != 0) rErr_9 += " closed-program-counted";
                    if (!nw_9.SequenceEqual(new[] { "CameraApp" })) rErr_9 += " cam-now(" + string.Join(",", nw_9) + ")";
                }
                catch (Exception ex) { rErr_9 += " " + ex.GetType().Name + ": " + ex.Message; }
                finally
                {
                    PrivacyUse.BaseOverride = null;
                    try { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(rk_9, false); } catch { }
                    try { using (var pk9 = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\DeskPodsSelfTest")) if (pk9 != null && pk9.SubKeyCount == 0 && pk9.ValueCount == 0) { pk9.Close(); Microsoft.Win32.Registry.CurrentUser.DeleteSubKey(@"Software\DeskPodsSelfTest", false); } } catch { }
                }
                bool gone_9 = true; using (var k9 = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(rk_9)) gone_9 = k9 == null;
                var real_9 = PrivacyUse.Now("webcam");   // the real records: read only, must not throw
                chk("camera + mic: Windows' privacy records are read (desktop apps + Store apps, microphone + camera); the test key is removed" + rErr_9, rErr_9 == "" && gone_9 && real_9 != null);

                // the widget, with a made-up microphone and made-up apps
                bool npC9 = DeskCard.NoPlace; DeskCard.NoPlace = true; string wC9 = ""; CamMicWidget w_9 = null;
                bool? fake_9 = false; int sets_9 = 0; var micUse_9 = new List<string> { "Discord", "Zoom" }; var camUse_9 = new List<string>();
                MicMute.TestGet = () => fake_9; MicMute.TestSet = v9 => { fake_9 = v9; sets_9++; };
                PrivacyUse.TestUse = cap9 => cap9 == "microphone" ? new List<string>(micUse_9) : new List<string>(camUse_9);
                try
                {
                    var wc_9 = new WCfg { on = true }; WidgetStore.FixOne(wc_9); w_9 = new CamMicWidget(wc_9); w_9.Apply(wc_9); w_9.PollForTest();
                    var t1_9 = Texts9(w_9);
                    bool a_9 = t1_9.Contains(L.T("המיקרופון פועל")) && t1_9.Contains(string.Format(L.T("בשימוש עכשיו: {0}"), "Discord, Zoom")) && t1_9.Contains(L.T("לא בשימוש")) && w_9.MicButton != null && (w_9.MicButton.Tag as string) == "ia";
                    w_9.ClickMic(); var t2_9 = Texts9(w_9); bool b_9 = fake_9 == true && w_9.MutedNow == true && t2_9.Contains(L.T("המיקרופון מושתק")) && t2_9.Contains(L.T("לחץ כדי לבטל השתקה"));
                    w_9.ClickMic(); bool c_9 = fake_9 == false && w_9.MutedNow == false && sets_9 == 2;
                    camUse_9.Add("WindowsCamera"); micUse_9.Clear(); w_9.PollForTest(); var t3_9 = Texts9(w_9);
                    bool d9 = t3_9.Contains(string.Format(L.T("בשימוש עכשיו: {0}"), "WindowsCamera")) && t3_9.Contains(L.T("לא בשימוש")) && w_9.CamApps.Count == 1 && w_9.MicApps.Count == 0;
                    MicMute.TestGet = () => null; w_9.PollForTest(); w_9.ClickMic(); var t4_9 = Texts9(w_9);
                    bool e_9 = w_9.MutedNow == null && t4_9.Contains(L.T("לא נמצא מיקרופון")) && sets_9 == 2;
                    wc_9.orient = "h"; w_9.Apply(wc_9); bool f_9 = Texts9(w_9).Contains(L.T("מצלמה ומיקרופון"));
                    if (!(a_9 && b_9 && c_9 && d9 && e_9 && f_9)) wC9 = " (shows " + a_9 + ", mute " + b_9 + ", unmute " + c_9 + ", camera " + d9 + ", no mic " + e_9 + ", wide " + f_9 + ")";
                }
                catch (Exception ex) { wC9 = " (" + ex.GetType().Name + ": " + ex.Message + ")"; }
                finally { MicMute.TestGet = null; MicMute.TestSet = null; PrivacyUse.TestUse = null; try { if (w_9 != null) { w_9.Stop(); w_9.Close(); } } catch { } DeskCard.NoPlace = npC9; }
                chk("camera + mic widget: shows mic on / muted / no microphone, a click mutes and unmutes, and which apps use the mic or the camera" + wC9, wC9 == "");

                int miss_9 = 0; foreach (var k9 in CamMicLang.KeysForTest) foreach (var c9 in L.Codes) { string v9 = L.In(c9, k9); if (string.IsNullOrEmpty(v9) || (c9 != "he" && v9 == k9)) miss_9++; }
                chk("camera + mic widget: every new text in all 9 languages (missing " + miss_9 + ")", miss_9 == 0 && CamMicLang.KeysForTest.Length == 19 && L.In("en", "מצלמה ומיקרופון") == "Camera & microphone" && L.In("zh", "מצלמה") == "摄像头");

                // its settings page
                ManagerWindow mw_9 = null; string pC9 = ""; string wpo_9 = WidgetStore.PathOverride; WidgetStore.PathOverride = Path.Combine(tmp, "widgets-cammic-test-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".json");
                try
                {
                    mw_9 = new ManagerWindow(true); mw_9.ShowActivated = false; mw_9.Left = -20000; mw_9.Top = 0; mw_9.Show(); mw_9.OpenWidget("cammic"); mw_9.UpdateLayout(); PumpW(40);
                    var tp_9 = Texts9(mw_9);
                    foreach (var need9 in new[] { "מצלמה ומיקרופון", "השתקת המיקרופון", "מה בשימוש עכשיו", "כיבוי המצלמה", "הגדרות פרטיות של המצלמה", "הגדרות פרטיות של המיקרופון", "הצג על שולחן העבודה", "מיקום על המסך" })
                        if (!tp_9.Contains(L.T(need9))) pC9 += " missing '" + need9 + "'";
                }
                catch (Exception ex) { pC9 = " (" + ex.GetType().Name + ": " + ex.Message + ")"; }
                finally { try { if (mw_9 != null) mw_9.Close(); } catch { } WidgetStore.PathOverride = wpo_9; }
                chk("camera + mic settings page: on / off, look, position, and how it works + buttons to Windows' camera / microphone privacy settings" + pC9, pC9 == "");
            }
            // ---- v0.14.0 large Steam widget (made-up Steam files, games, friends and sales: nothing is launched, nothing goes online)
            {
                var d_s = new WidgetsCfg(); var s_s = new WidgetsCfg(); s_s.steam.on = true; s_s.steam.parts = "cont,ach"; s_s.steam.orient = "h";
                var sb_s = WidgetStore.Parse(WidgetStore.Serialize(s_s)); var old_s = WidgetStore.Parse("{\"version\":2,\"clock\":{\"on\":true,\"added\":true}}");
                chk("Steam widget: OFF by default, one of the official widgets (name, icon, store text); all 5 parts on by default; the chosen parts are saved; older setups read as before",
                    !d_s.steam.on && !d_s.steam.added && WidgetStore.Kinds.Contains("steam") && WidgetStore.NameOf("steam") == "Steam" && WidgetStore.GlyphOf("steam") == "\uE7FC"
                    && ManagerWindow.DescOf("steam") == L.T("ווידג'ט Steam גדול: המשך לשחק, זמן משחק, הישגים אחרונים, חברים מחוברים ומבצעים מרשימת המשאלות.")
                    && SteamWidget.On(d_s.steam).SetEquals(SteamWidget.Parts) && SteamWidget.Parts.Length == 5 && sb_s.steam.parts == "cont,ach" && SteamWidget.On(sb_s.steam).SetEquals(new[] { "cont", "ach" })
                    && SteamWidget.On(new WCfg { parts = "" }).Count == 0 && old_s.steam != null && !old_s.steam.on && old_s.steam.parts == null);

                // achievements from Steam's own files (appcache\stats), written here with made-up values
                string sd_s = Path.Combine(tmp, "steam-stats-" + Guid.NewGuid().ToString("N").Substring(0, 6)); Directory.CreateDirectory(sd_s);
                long now_s = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
                var u_s = new List<byte>(); KvN(u_s, "cache"); KvI(u_s, "crc", 1234); KvN(u_s, "1"); KvI(u_s, "data", 11); KvN(u_s, "AchievementTimes");
                KvI(u_s, "0", (int)(now_s - 3 * 86400)); KvI(u_s, "1", (int)(now_s - 3600)); KvI(u_s, "3", (int)(now_s - 2 * 86400)); KvI(u_s, "2", (int)now_s);
                u_s.Add(8); u_s.Add(8); u_s.Add(8); u_s.Add(8);
                File.WriteAllBytes(Path.Combine(sd_s, "UserGameStats_123_500.bin"), u_s.ToArray());
                File.WriteAllBytes(Path.Combine(sd_s, "UserGameStats_999_500.bin"), u_s.ToArray());
                var sc_s = new List<byte>(); KvN(sc_s, "500"); KvN(sc_s, "stats"); KvN(sc_s, "1"); KvN(sc_s, "bits");
                foreach (var bt in new[] { new[] { "0", "Zero", "Zéro" }, new[] { "1", "One", null }, new[] { "3", "Three", null } })
                { KvN(sc_s, bt[0]); KvS(sc_s, "name", "ACH_" + bt[0]); KvN(sc_s, "display"); KvN(sc_s, "name"); KvS(sc_s, "english", bt[1]); if (bt[2] != null) KvS(sc_s, "french", bt[2]); sc_s.Add(8); sc_s.Add(8); sc_s.Add(8); }
                sc_s.Add(8); KvS(sc_s, "type", "ACHIEVEMENTS"); sc_s.Add(8); sc_s.Add(8); KvS(sc_s, "gamename", "Fish Game"); sc_s.Add(8); sc_s.Add(8);
                File.WriteAllBytes(Path.Combine(sd_s, "UserGameStatsSchema_500.bin"), sc_s.ToArray());
                var ra_s = SteamAch.Recent(sd_s, "123", null, "english", 5); var rf_s = SteamAch.Recent(sd_s, "123", id_s => id_s == "500" ? "My Fish" : null, "french", 2);
                chk("Steam achievements: read from Steam's own files on the PC, newest first, a re-locked one left out, names in the app language (English when missing), only this account (" + string.Join(", ", ra_s.Select(aa_s => aa_s.Name)) + ")",
                    ra_s.Select(aa_s => aa_s.Name).SequenceEqual(new[] { "One", "Three", "Zero" }) && ra_s.All(aa_s => aa_s.Game == "Fish Game" && aa_s.AppId == "500") && ra_s[0].Unlocked == now_s - 3600
                    && rf_s.Count == 2 && rf_s[0].Name == "One" && rf_s[0].Game == "My Fish" && SteamAch.Recent(sd_s, "123", null, "french", 5).Last().Name == "Zéro"
                    && SteamAch.Recent(sd_s, "777", null, "english", 5).Count == 0 && SteamAch.Recent(Path.Combine(sd_s, "nope"), "123", null, "english", 5).Count == 0 && SteamAch.SteamLang("pt") == "brazilian" && SteamAch.SteamLang("he") == "english"
                    && BinKv.Parse(new byte[] { 0, 0x41, 0 }) != null);

                // wishlist sales: Steam's public answers (samples)
                var wl_s = SteamWish.ParseWishlist("{\"response\":{\"items\":[{\"appid\":1011670,\"priority\":0},{\"appid\":2253100,\"priority\":0},{\"appid\":4200110}]}}");
                var pr_s = SteamWish.ParsePrices("{\"1011670\":{\"success\":true,\"data\":{\"price_overview\":{\"currency\":\"ILS\",\"initial\":5595,\"final\":5595,\"discount_percent\":0,\"final_formatted\":\"₪55.95\"}}},\"2253100\":{\"success\":true,\"data\":{\"price_overview\":{\"initial\":7995,\"final\":5996,\"discount_percent\":25,\"initial_formatted\":\"₪79.95\",\"final_formatted\":\"₪59.96\"}}},\"4200110\":{\"success\":true,\"data\":[]}}");
                chk("Steam wishlist sales: the wishlist and its prices are read, only games on sale are kept (biggest discount first); a private / empty wishlist gives nothing",
                    wl_s.SequenceEqual(new[] { "1011670", "2253100", "4200110" }) && pr_s.Count == 1 && pr_s[0].AppId == "2253100" && pr_s[0].Pct == 25 && pr_s[0].Price == "₪59.96" && pr_s[0].Was == "₪79.95"
                    && SteamWish.ParseWishlist("{\"response\":{}}").Count == 0 && SteamWish.ParseWishlist("oops").Count == 0 && SteamWish.ParseName("{\"9\":{\"success\":true,\"data\":{\"name\":\"Galaxy Quest\"}}}", "9") == "Galaxy Quest"
                    && SteamData.SteamId64("1079792362") == "76561199040058090");

                // continue playing / play time from the Games folder's Steam data
                var g1_s = new GameInfo { Key = "steam:1", Id = "1", Name = "Space Raiders", Launcher = "Steam", LauncherMinutes = 2520, LauncherLastPlayed = now_s - 3600 };
                var g2_s = new GameInfo { Key = "steam:2", Id = "2", Name = "Farm Story", Launcher = "Steam", LauncherMinutes = 860, LauncherLastPlayed = now_s - 86400 * 2 };
                var g3_s = new GameInfo { Key = "steam:3", Id = "3", Name = "Night Racer", Launcher = "Steam", LauncherMinutes = 4100, LauncherLastPlayed = now_s - 86400 * 6 };
                var g4_s = new GameInfo { Key = "steam:4", Id = "4", Name = "Never Played", Launcher = "Steam", LauncherMinutes = -1, LauncherLastPlayed = 0 };
                var gl_s = new List<GameInfo> { g4_s, g2_s, g3_s, g1_s };
                chk("Steam widget: 'continue playing' = last played first, 'play time' = total + most played (never-played games left out)",
                    SteamData.ContinueList(gl_s, 3).Select(gg_s => gg_s.Id).SequenceEqual(new[] { "1", "2", "3" }) && SteamData.MostPlayed(gl_s, 2).Select(gg_s => gg_s.Id).SequenceEqual(new[] { "3", "1" }) && SteamData.TotalMinutes(gl_s) == 2520 + 860 + 4100 && SteamData.ContinueList(null, 3).Count == 0);

                // the widget itself, with made-up data
                bool npS = DeskCard.NoPlace; DeskCard.NoPlace = true; string wS = ""; SteamWidget w_s = null; GameInfo played_s = null; string opened_s = null;
                string wpoS = WidgetStore.PathOverride; WidgetStore.PathOverride = Path.Combine(tmp, "widgets-steam-test-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".json");
                var snapS = new SteamSnap { Games = gl_s, Account = "123", At = DateTime.UtcNow, Ach = ra_s }; bool noSteam_s = false; List<SteamSale> salesS = new List<SteamSale> { new SteamSale { AppId = "9", Name = "Galaxy Quest", Pct = 40, Price = "$17.99", Was = "$29.99" } };
                SteamData.TestSnap = () => noSteam_s ? new SteamSnap { NoSteam = true, At = DateTime.UtcNow } : snapS; SteamData.TestSales = () => salesS;
                SteamData.PlayOverride = gg_s => played_s = gg_s; SteamData.OpenOverride = uu_s => opened_s = uu_s; SteamData.FriendsSource = null; SteamWidget.ResetForTest();
                try
                {
                    WidgetStore.Update(c => { c.steam.on = true; c.steam.added = true; c.steam.parts = null; });
                    var wc_s = WidgetStore.Load().steam; w_s = new SteamWidget(wc_s); w_s.Apply(wc_s); w_s.LoadForTest();
                    var t1_s = Texts9(w_s);
                    bool a_s = SteamWidget.Parts.All(pp_s => t1_s.Contains(SteamWidget.PartName(pp_s))) && t1_s.Contains("Space Raiders") && t1_s.Contains("One") && t1_s.Contains("Galaxy Quest") && t1_s.Contains("-40%")
                        && t1_s.Contains(L.T("טוען…")) && t1_s.Contains(GameFmt.Playtime(2520 + 860 + 4100, L.T)) && !t1_s.Contains("Never Played") && Tagged(w_s, t => t == "steam-friends-off").Count == 1;
                    w_s.PlayForTest(0); bool b_s = played_s != null && played_s.Key == "steam:1";
                    w_s.ToggleChips(); bool c_s = w_s.ChipsOpen && Tagged(w_s, t => t == "steam-chips").Count == 1;
                    w_s.TogglePart("sales"); w_s.TogglePart("time");
                    bool d_s2 = Tagged(w_s, t => t == "steam-part:sales").Count == 0 && Tagged(w_s, t => t == "steam-part:time").Count == 0 && Tagged(w_s, t => t == "steam-part:cont").Count == 1 && WidgetStore.Load().steam.parts == "cont,ach,friends";
                    w_s.TogglePart("sales"); bool e_s = WidgetStore.Load().steam.parts == "cont,ach,friends,sales" && Tagged(w_s, t => t == "steam-part:sales").Count == 1;
                    SteamData.FriendsSource = () => new List<SteamFriend> { new SteamFriend { Name = "Alex", Game = "Night Racer", Online = true }, new SteamFriend { Name = "Dana", Online = true }, new SteamFriend { Name = "Off", Online = false } };
                    w_s.LoadForTest(); var t2_s = Texts9(w_s);
                    bool f_s = t2_s.Contains("Alex") && t2_s.Any(x9 => x9.Trim('\u202B', '\u202C') == string.Format(L.T("משחק ב-{0}"), "Night Racer")) && t2_s.Any(x9 => x9.Trim('\u202B', '\u202C') == L.T("מחובר")) && !t2_s.Contains("Off") && Tagged(w_s, t => t == "steam-friends-off").Count == 0;
                    SteamData.FriendsSource = () => new List<SteamFriend>(); salesS = null; w_s.LoadForTest(); var t3_s = Texts9(w_s);
                    bool g_s = t3_s.Contains(L.T("אין כרגע חברים מחוברים.")) && t3_s.Contains(L.T("לא ניתן לקרוא את רשימת המשאלות. היא צריכה להיות ציבורית בהגדרות הפרטיות של Steam."));
                    noSteam_s = true; SteamData.FriendsSource = null; w_s.LoadForTest(); var t4_s = Texts9(w_s);
                    bool h_s = t4_s.Contains(L.T("לא נמצא Steam במחשב הזה.")) && t4_s.Contains(L.T("לא מחובר"));
                    foreach (var pp_s in SteamWidget.Parts.ToList()) if (SteamWidget.On(w_s.C).Contains(pp_s)) w_s.TogglePart(pp_s);
                    bool i_s = Texts9(w_s).Contains(L.T("כל החלקים כבויים. לחץ על ⋯ כדי לבחור מה להציג.")) && WidgetStore.Load().steam.parts == "";
                    if (!(a_s && b_s && c_s && d_s2 && e_s && f_s && g_s && h_s && i_s)) wS = " (shows " + a_s + ", play " + b_s + ", chips " + c_s + ", hide " + d_s2 + ", show " + e_s + ", friends " + f_s + ", empty " + g_s + ", no steam " + h_s + ", all off " + i_s + ")";
                }
                catch (Exception ex) { wS = " (" + ex.GetType().Name + ": " + ex.Message + ")"; }
                finally
                {
                    SteamData.TestSnap = null; SteamData.TestSales = null; SteamData.PlayOverride = null; SteamData.OpenOverride = null; SteamData.FriendsSource = null;
                    try { if (w_s != null) { w_s.Stop(); w_s.Close(); } } catch { } SteamWidget.ResetForTest(); WidgetStore.PathOverride = wpoS; DeskCard.NoPlace = npS;
                }
                chk("Steam widget: continue playing (with play buttons), play time, achievements, friends ('not connected' when there is no data, never made up), wishlist sales; parts turn on / off right from the widget and are saved" + wS, wS == "");

                var real_s = SteamData.Read();   // this PC's real Steam files: read only, must not throw
                int miss_s = 0; foreach (var k9 in SteamLang.KeysForTest) foreach (var c9 in L.Codes) { string v9 = L.In(c9, k9); if (string.IsNullOrEmpty(v9) || (c9 != "he" && v9 == k9)) miss_s++; }
                chk("Steam widget: every text in all 9 languages (missing " + miss_s + "); reading this PC's Steam data works (" + (real_s.NoSteam ? "no Steam here" : real_s.Games.Count + " games, " + real_s.Ach.Count + " recent achievements") + ")",
                    miss_s == 0 && SteamLang.KeysForTest.Length == 31 && L.In("en", "חברים מחוברים") == "Friends online" && real_s != null);

                ManagerWindow mw_s = null; string pS = ""; string wpoS2 = WidgetStore.PathOverride; WidgetStore.PathOverride = Path.Combine(tmp, "widgets-steam-page-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".json");
                try
                {
                    mw_s = new ManagerWindow(true); mw_s.ShowActivated = false; mw_s.Left = -20000; mw_s.Top = 0; mw_s.Show(); mw_s.OpenWidget("steam"); mw_s.UpdateLayout(); PumpW(40);
                    var tp_s = Texts9(mw_s);
                    foreach (var need9 in SteamWidget.Parts.Select(SteamWidget.PartName).Concat(new[] { L.T("איך זה עובד"), L.T("הצג על שולחן העבודה"), L.T("מיקום על המסך") }))
                        if (!tp_s.Contains(need9)) pS += " missing '" + need9 + "'";
                    if (Tagged(mw_s, t => t == "toggle").Count < 6) pS += " toggles";
                }
                catch (Exception ex) { pS = " (" + ex.GetType().Name + ": " + ex.Message + ")"; }
                finally { try { if (mw_s != null) mw_s.Close(); } catch { } WidgetStore.PathOverride = wpoS2; }
                chk("Steam settings page: on / off, look, position, and a switch for each part + how it works" + pS, pS == "");
            }
            // ---- v0.13.2 layout: badges never clipped, grids follow the window width
            {
                Func<FlowDirection, double, bool> fits = (fd, ww) =>
                {
                    var nm = new TextBlock { Text = "A very very long widget name that never ends at all and goes on", FontSize = 15 };
                    var bgs = new StackPanel { Orientation = Orientation.Horizontal }; for (int i = 0; i < 3; i++) bgs.Children.Add(new Border { Width = 16, Height = 16, Margin = new Thickness(4, 0, 0, 0) });
                    var row = ManagerWindow.NameRow(nm, bgs); var host = new Border { Width = ww, Child = row, FlowDirection = fd };
                    host.Measure(new Size(ww, 60)); host.Arrange(new Rect(0, 0, ww, 60)); host.UpdateLayout();
                    var p = bgs.TranslatePoint(new Point(0, 0), host);
                    return bgs.ActualWidth >= 59 && p.X >= -0.5 && p.X <= ww + 0.5 && nm.ActualWidth < ww - 50;
                };
                chk("layout: a long name is shortened but the badges stay fully visible (LTR and RTL)", fits(FlowDirection.LeftToRight, 200) && fits(FlowDirection.RightToLeft, 200) && fits(FlowDirection.LeftToRight, 120));
                var g = new AutoGrid { MinItemWidth = 260, Gap = 14 }; for (int i = 0; i < 6; i++) g.Children.Add(new Border { Height = 100 });
                g.Measure(new Size(1100, double.PositiveInfinity)); g.Arrange(new Rect(0, 0, 1100, g.DesiredSize.Height)); int c4 = g.Columns; double w4 = ((Border)g.Children[0]).ActualWidth;
                g.Measure(new Size(600, double.PositiveInfinity)); g.Arrange(new Rect(0, 0, 600, g.DesiredSize.Height)); int c2 = g.Columns; double w2 = ((Border)g.Children[0]).ActualWidth;
                g.Measure(new Size(1900, double.PositiveInfinity)); g.Arrange(new Rect(0, 0, 1900, g.DesiredSize.Height)); int c6 = g.Columns;
                chk("layout: widget grids add columns as the window grows and the cards stretch to fill the row", c4 == 4 && c2 == 2 && c6 == 6 && Math.Abs(w4 - (1100 - 3 * 14) / 4.0) < 1 && Math.Abs(w2 - (600 - 14) / 2.0) < 1);
                var ug = new AutoGrid { MinItemWidth = 260, Gap = 14, Uniform = true }; ug.Children.Add(new Border { Height = 100 }); ug.Children.Add(new Border { Height = 140 }); ug.Children.Add(new Border { Height = 90 }); ug.Children.Add(new Border { MinHeight = 60 });
                foreach (UIElement uc in ug.Children) ((FrameworkElement)uc).VerticalAlignment = VerticalAlignment.Stretch;
                ug.Measure(new Size(600, double.PositiveInfinity)); ug.Arrange(new Rect(0, 0, 600, ug.DesiredSize.Height));
                chk("layout: every card in My widgets / the store is the same height, so names and buttons line up across rows", ug.Children.Cast<FrameworkElement>().All(x => Math.Abs(x.ActualHeight - 140) < 1 || (x.Height == 100 || x.Height == 90)) && Math.Abs(ug.DesiredSize.Height - (140 * 2 + 14)) < 1 && Math.Abs(((FrameworkElement)ug.Children[3]).ActualHeight - 140) < 1);
                chk("layout: the 'new locked folder' button is translated in every language", L.Codes.Where(x => x != "he").All(x => L.In(x, "＋  תיקייה נעולה חדשה") != "＋  תיקייה נעולה חדשה"));
            }
            // ---- v0.13.4 community widgets in every language (backward compatible)
            {
                string pj = "{\"format\":1,\"type\":\"declarative\",\"id\":\"tt.i18n\",\"name\":{\"en\":\"Clocks\",\"ru\":\"Часы\"},\"description\":\"d\",\"author\":\"a\",\"version\":\"1.0.0\",\"media\":[{\"type\":\"image\",\"url\":\"s.png\",\"caption\":\"Shot\",\"caption_i18n\":{\"es\":\"Captura\"}}],"
                    + "\"layout\":[{\"type\":\"text\",\"text\":\"Forks: {r.f|int}\",\"text_i18n\":{\"he\":\"פורקים: {r.f|int}\",\"es\":\"Forks: {r.f|int}\"}},{\"type\":\"clock\",\"label\":{\"en\":\"Tokyo\",\"de\":\"Tokio\"}}]}";
                List<string> ie1; var p1 = CwPackage.Parse(pj, out ie1); string cur = L.Code; string he = "", en = "", ru = "", es = "", de = "", nm = "";
                if (p1 != null) { L.Apply("he"); he = p1.Layout[0].Here("text", p1.Layout[0].Text); L.Apply("ru"); ru = p1.Layout[0].Here("text", p1.Layout[0].Text); nm = p1.Name; L.Apply("es"); es = p1.Media[0].Here(); L.Apply("de"); de = p1.Layout[1].Here("label", p1.Layout[1].Label); L.Apply("en"); en = p1.Layout[0].Here("text", p1.Layout[0].Text); }
                L.Apply(cur);
                chk("community i18n: texts, labels and captions show in the app language, English when a language is missing" + (p1 == null ? " (" + string.Join("; ", ie1) + ")" : ""), p1 != null && he == "פורקים: {r.f|int}" && ru == "Forks: {r.f|int}" && en == "Forks: {r.f|int}" && es == "Captura" && de == "Tokio" && nm == "Часы");
                List<string> ie2; var p2 = CwPackage.Parse(pj.Replace("\"he\":\"פורקים: {r.f|int}\"", "\"he\":\"פורקים: {r.x}\""), out ie2);
                List<string> ie3; var p3 = CwPackage.Parse(pj.Replace("\"es\":\"Captura\"", "\"xx\":\"Captura\""), out ie3);
                chk("community i18n: a translation with other {placeholders} or an unknown language is refused", p2 == null && ie2.Any(x => x.Contains("placeholders")) && p3 == null && ie3.Any(x => x.Contains("unknown language")));
                List<string> ie4; var p4 = CwPackage.Parse(pj.Replace(",\"text_i18n\":{\"he\":\"פורקים: {r.f|int}\",\"es\":\"Forks: {r.f|int}\"}", ""), out ie4);
                chk("community i18n: an old widget without translations still works (English everywhere)", p4 != null && p4.Layout[0].Here("text", p4.Layout[0].Text) == "Forks: {r.f|int}");
                string idx = "{\"format\":1,\"widgets\":[{\"id\":\"tt.i18n\",\"name\":\"Clocks\",\"description\":\"Times\",\"name_i18n\":{\"fr\":\"Horloges\"},\"description_i18n\":{\"fr\":\"Heures\"},\"package\":\"widgets/tt.i18n/widget.json\",\"sha256\":\"00\",\"version\":\"1.0.0\",\"author\":\"a\"}]}";
                string ierr; var il = CwCatalog.Parse(idx, out ierr); string fr = "", en2 = "";
                if (il != null && il.Count == 1) { L.Apply("fr"); fr = il[0].NameHere() + "|" + il[0].DescHere(); L.Apply("en"); en2 = il[0].NameHere(); L.Apply(cur); }
                chk("community i18n: the store name and description from the catalog are translated", fr == "Horloges|Heures" && en2 == "Clocks");
                string cu4 = L.Code; L.Apply("de"); string gde = PerfInfo.Gb(3.2); L.Apply("ru"); string gru = PerfInfo.Gb(3.2); L.Apply(cu4);
                chk("widgets: sizes use the language's number format and unit (3,2 GB / 3,2 ГБ)", gde == "3,2 GB" && gru == "3,2 ГБ");
            }
            // ---- v0.13.6 bug fixes
            {
                var me6 = System.Diagnostics.Process.GetCurrentProcess(); var other6 = System.Diagnostics.Process.GetProcesses().FirstOrDefault(x => { try { return !string.Equals(x.ProcessName, me6.ProcessName, StringComparison.OrdinalIgnoreCase); } catch { return false; } });
                chk("fix: stopping the host can only end DeskPods itself, never another app with a reused id", Store.IsDeskPods(me6) && other6 != null && !Store.IsDeskPods(other6) && !Store.IsDeskPods(null));
                string wf6 = Path.Combine(tmp, "cw-w6-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".json");
                CommunityStore.WriteFile(wf6, System.Text.Encoding.UTF8.GetBytes("one")); bool w6a = File.ReadAllText(wf6) == "one"; CommunityStore.WriteFile(wf6, System.Text.Encoding.UTF8.GetBytes("two"));
                chk("fix: installing a community widget writes its package in one step (no half-written package, no temp left)", w6a && File.ReadAllText(wf6) == "two" && !File.Exists(wf6 + ".tmp"));
                string d6 = Path.Combine(tmp, "atomic6-" + Guid.NewGuid().ToString("N").Substring(0, 6)); Directory.CreateDirectory(d6);
                foreach (var n6 in new[] { "takeover.json", "choices.json", "playtime.json" }) { Store.WriteAtomic(Path.Combine(d6, n6), "{\"v\":1}"); Store.WriteAtomic(Path.Combine(d6, n6), "{\"v\":2}"); }
                chk("fix: desktop icon layout, game choices and play time are saved in one step", Directory.GetFiles(d6).Length == 3 && Directory.GetFiles(d6).All(x => File.ReadAllText(x) == "{\"v\":2}"));
            }
            // ---- v0.13.5 bug fixes
            {
                string cur5 = L.Code; L.Apply("en");
                string tl1 = ManagerWindow.TrustLine(false, true), tl2 = ManagerWindow.TrustLine(false, false), tl3 = ManagerWindow.TrustLine(true, false);
                L.Apply(cur5);
                chk("fix: a verified community widget's details page no longer says 'not checked by the developer'", !tl1.Contains("not checked") && tl1.Contains("verified") && tl2.Contains("not checked") && tl3.Contains("Official"));
                string oldDir = CommunityStore.DirOverride; string cdir5 = Path.Combine(tmp, "cw-upd-" + Guid.NewGuid().ToString("N").Substring(0, 6)); CommunityStore.DirOverride = cdir5;
                try
                {
                    Directory.CreateDirectory(cdir5);
                    Func<string, string> pkgJ = v => "{\"format\":1,\"type\":\"declarative\",\"id\":\"tt.upd\",\"name\":\"Upd\",\"description\":\"d\",\"author\":\"a\",\"version\":\"" + v + "\",\"layout\":[{\"type\":\"title\",\"text\":\"v" + v + "\"}]}";
                    File.WriteAllText(Path.Combine(cdir5, "tt.upd.json"), pkgJ("1.0.0"));
                    Func<string, bool, CwEntry> ent = (v, ok) => { List<string> pe5; var b = System.Text.Encoding.UTF8.GetBytes(pkgJ(v)); return new CwEntry { Id = "tt.upd", Version = v, Bytes = ok ? b : null, Pkg = ok ? CwPackage.Parse(pkgJ(v), out pe5) : null }; };
                    var u0 = CommunityStore.UpdateFrom(new[] { ent("1.0.0", true) });
                    var u1 = CommunityStore.UpdateFrom(new[] { ent("1.1.0", false) });   // checksum failed: never installed
                    var u2 = CommunityStore.UpdateFrom(new[] { ent("1.1.0", true), new CwEntry { Id = "tt.other", Version = "9.0.0" } });
                    var after = CommunityStore.Load("tt.upd");
                    chk("fix: installed community widgets update to a newer checked catalog version (same version / failed checksum / not installed: untouched)", u0.Count == 0 && u1.Count == 0 && u2.Count == 1 && after != null && after.Version == "1.1.0" && !CommunityStore.Installed("tt.other") && !File.Exists(Path.Combine(cdir5, "tt.upd.json.tmp")));
                }
                finally { CommunityStore.DirOverride = oldDir; }
                string ap = Path.Combine(tmp, "atomic-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".json");
                Store.WriteAtomic(ap, "{\"a\":1}"); bool first = File.ReadAllText(ap) == "{\"a\":1}"; Store.WriteAtomic(ap, "{\"a\":2}");
                chk("fix: folders and settings are saved in one step (a crash mid-save can't leave a broken file), no temp file left", first && File.ReadAllText(ap) == "{\"a\":2}" && !File.Exists(ap.Substring(0, ap.Length - 5) + ".tmp~"));
            }
            // ---- fresh-install defaults, full delete (with confirmation) and toggle off / on
            {
                string lifeF = Path.Combine(tmp, "wt-life-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".json");
                string lifePo = WidgetStore.PathOverride; string lifeCd = CommunityStore.DirOverride; string lifeMd = StoreMedia.DirOverride;
                WidgetStore.PathOverride = lifeF; CommunityStore.DirOverride = Path.Combine(tmp, "wt-life-cw"); StoreMedia.DirOverride = Path.Combine(tmp, "wt-life-media");
                ManagerWindow mwLife = null;
                try
                {
                    var freshLife = WidgetStore.Load();
                    bool freshOk = freshLife.clock.on && freshLife.calendar.on && freshLife.clock.added && freshLife.calendar.added && !freshLife.stocks.on && freshLife.stocks.added && !freshLife.listen.on && freshLife.listen.added;
                    WidgetStore.Update(c => { c.clock.style = "dark"; c.clock.design = "analog"; c.clock.placed = true; c.clock.x = 77; c.clock.on = true; c.stocks.added = true; c.watch.Clear(); c.watch.Add("NVDA"); c.compare.Add("NVDA"); c.pins.Add(new WCfg { id = "p9", sym = "AAPL", on = true, added = true }); });
                    WidgetStore.Update(c => { c.clock.on = false; });
                    var tog = WidgetStore.Load();
                    bool togOff = tog.clock.added && !tog.clock.on && tog.clock.style == "dark" && tog.clock.design == "analog" && tog.clock.placed && tog.clock.x == 77 && File.Exists(lifeF);
                    WidgetStore.Update(c => { c.clock.on = true; });
                    var tog2 = WidgetStore.Load().clock;
                    bool togOn = tog2.on && tog2.added && tog2.style == "dark" && tog2.design == "analog" && tog2.x == 77;
                    mwLife = new ManagerWindow(true); mwLife.ShowActivated = false; mwLife.Left = -20000; mwLife.Top = 0; mwLife.Show(); mwLife.UpdateLayout();
                    int asks = 0; string askedTitle = "", askedMsg = "";
                    ManagerWindow.TestConfirmDelete = (ti, m) => { asks++; askedTitle = ti; askedMsg = m; return false; };
                    mwLife.DeleteWidget("clock");
                    var cancelled = WidgetStore.Load().clock;
                    bool cancelOk = asks == 1 && askedTitle == L.T("מחיקת ווידג'ט") && cancelled.added && cancelled.on && cancelled.style == "dark" && cancelled.design == "analog" && cancelled.x == 77;
                    string clockName = WidgetStore.NameOf("clock");
                    string wantBuiltin = string.Format(L.T("למחוק את \"{0}\"? הוא יוסר מהווידג'טים שלך וההגדרות שלו יתאפסו. אפשר להוסיף אותו שוב מהחנות."), clockName);
                    ManagerWindow.TestConfirmDelete = (ti, m) => { asks++; askedMsg = m; return m == wantBuiltin; };
                    mwLife.DeleteWidget("clock");
                    var cleared = WidgetStore.Load();
                    bool clockReset = asks == 2 && askedMsg == wantBuiltin && !cleared.clock.added && !cleared.clock.on && cleared.clock.style == "glass" && cleared.clock.design == "digital" && !cleared.clock.placed && cleared.clock.x == 0
                        && !StoreQuery.Mine(cleared).Contains("clock") && cleared.watch.Contains("NVDA") && cleared.calendar.added && cleared.calendar.on && cleared.Get("pin:p9") != null && cleared.Get("pin:p9").on;
                    string wantStocks = string.Format(L.T("למחוק את \"{0}\"? הוא יוסר מהווידג'טים שלך וההגדרות שלו יתאפסו. אפשר להוסיף אותו שוב מהחנות."), WidgetStore.NameOf("stocks"));
                    ManagerWindow.TestConfirmDelete = (ti, m) => { asks++; askedMsg = m; return m == wantStocks; };
                    mwLife.DeleteWidget("stocks");
                    var afterStocks = WidgetStore.Load();
                    bool stocksReset = askedMsg == wantStocks && !afterStocks.stocks.added && !afterStocks.stocks.on && afterStocks.stocks.style == "glass" && !afterStocks.watch.Contains("NVDA") && afterStocks.watch.Contains("AAPL") && afterStocks.compare.Count == 0 && afterStocks.Get("pin:p9") != null && afterStocks.Get("pin:p9").on;
                    bool deleted = clockReset && stocksReset;
                    WidgetStore.Update(c => { c.clock.added = true; c.clock.on = true; });
                    var again = WidgetStore.Load().clock;
                    bool freshAgain = again.added && again.on && again.style == "glass" && again.design == "digital" && !again.placed;
                    // community: download, toggle off keeps the file and the settings, cancel keeps it, confirm deletes the file, the settings and the cached image
                    string pkgDir = Path.Combine(tmp, "wt-life-pkg"); Directory.CreateDirectory(pkgDir);
                    byte[] png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
                    File.WriteAllBytes(Path.Combine(pkgDir, "logo.png"), png); File.WriteAllBytes(Path.Combine(pkgDir, "shot.png"), png);
                    string delPkg = goodPkg.Replace("\"author\":\"t\",\"version\"", "\"author\":\"t\",\"author_github\":\"MatanBoo\",\"logo\":\"logo.png\",\"media\":[{\"type\":\"image\",\"url\":\"shot.png\"}],\"version\"");
                    List<string> delErr; var delParsed = CwPackage.Parse(delPkg, out delErr);
                    var delEntry = new CwEntry { Id = "test.hello", Version = "1.0.0", Bytes = System.Text.Encoding.UTF8.GetBytes(delPkg), Pkg = delParsed, Loc = Path.Combine(pkgDir, "widget.json") };
                    string delIe; bool delInst = CommunityStore.Install(delEntry, out delIe);
                    string logoLoc = StoreMedia.Resolve(delEntry.Loc, "logo.png"); string shotLoc = StoreMedia.Resolve(delEntry.Loc, "shot.png");
                    string cached = StoreMedia.Image(logoLoc, null); string cachedShot = StoreMedia.Image(shotLoc, null);
                    WidgetStore.Update(c => { var cw = c.Get("cw:test.hello"); cw.on = false; cw.style = "dark"; cw.placed = true; cw.x = 40; });
                    var cwOff = WidgetStore.Load().Get("cw:test.hello");
                    bool cwToggle = delInst && delParsed != null && cwOff != null && cwOff.added && !cwOff.on && cwOff.style == "dark" && cwOff.x == 40 && CommunityStore.Installed("test.hello") && cached != null && File.Exists(cached);
                    WidgetStore.Update(c => { c.Get("cw:test.hello").on = true; });
                    var cwOn = WidgetStore.Load().Get("cw:test.hello");
                    bool cwBack = cwOn != null && cwOn.on && cwOn.style == "dark" && cwOn.x == 40 && CommunityStore.Installed("test.hello") && File.Exists(cached);
                    string cwName = WidgetStore.NameOf("cw:test.hello");
                    string wantCw = string.Format(L.T("למחוק את \"{0}\"? הוא יימחק מהמחשב, כולל הקבצים שהורדו וההגדרות שלו. אפשר להוריד אותו שוב מהחנות."), cwName);
                    ManagerWindow.TestConfirmDelete = (ti, m) => { asks++; return false; };
                    mwLife.DeleteWidget("cw:test.hello");
                    bool cwCancel = CommunityStore.Installed("test.hello") && WidgetStore.Load().Get("cw:test.hello") != null && File.Exists(cached);
                    ManagerWindow.TestConfirmDelete = (ti, m) => { asks++; askedMsg = m; return m == wantCw; };
                    mwLife.DeleteWidget("cw:test.hello");
                    bool cwGone = askedMsg == wantCw && !CommunityStore.Installed("test.hello") && WidgetStore.Load().Get("cw:test.hello") == null && !File.Exists(Path.Combine(CommunityStore.DirOverride, "test.hello.json")) && !File.Exists(Path.Combine(CommunityStore.DirOverride, "test.hello.src")) && cached != null && !File.Exists(cached) && cachedShot != null && !File.Exists(cachedShot);
                    chk("widgets: toggle off keeps a widget and its settings, toggle on brings the same settings back, and full delete asks first (cancel keeps it; confirming removes a built-in and resets it, and deletes a community widget's files, settings and cached images)" + (freshOk && togOff && togOn && cancelOk && deleted && freshAgain && cwToggle && cwBack && cwCancel && cwGone ? "" : " (fresh " + freshOk + ", off " + togOff + ", on " + togOn + ", cancel " + cancelOk + ", clock " + clockReset + ", stocks " + stocksReset + ", again " + freshAgain + ", cw off " + cwToggle + ", cw on " + cwBack + ", cw cancel " + cwCancel + ", cw gone " + cwGone + ", asks " + asks + ")"),
                        freshOk && togOff && togOn && cancelOk && deleted && freshAgain && cwToggle && cwBack && cwCancel && cwGone);
                }
                finally { ManagerWindow.TestConfirmDelete = null; try { if (mwLife != null) mwLife.Close(); } catch { } WidgetStore.PathOverride = lifePo; CommunityStore.DirOverride = lifeCd; StoreMedia.DirOverride = lifeMd; }
            }
            // ---- live language switch: every open desktop widget, and the widget pages, follow the new language without losing state or position
            {
                string langWas = L.Setting; bool npWas = DeskCard.NoPlace;
                var open = new List<DeskCard>(); ManagerWindow mwLang = null;
                string setupErr = "", heWhy = "", enWhy = "", pageWhy = "", arWhy = "";
                bool heOk = false, enOk = false, pageOk = false, arOk = false;
                string dlWas = DlFolder.DirOverride, capWas = ScreenCap.DirOverride;
                var pingWas = NetProbe.TestPing; var infoWas = NetProbe.TestInfo; var orefWas = Oref.TestFetch; var battWas = Batteries.TestRead;
                var newsWas = News.TestGet; var playWas = RadioWidget.TestPlay; var beepWas = CookingWidget.TestBeep; var snapWas = SteamData.TestSnap;
                var wxWas = WeatherWidget.DemoData; var shotWas = ScreenCap.TestShot; var launchWas = ScreenCap.TestLaunch;
                var micGetWas = MicMute.TestGet; var micSetWas = MicMute.TestSet; var useWas = PrivacyUse.TestUse;
                int plays = 0, newsGets = 0;
                try
                {
                    DeskCard.NoPlace = true; L.Apply("en"); Market.StopAll();
                    string dlDir = Path.Combine(tmp, "lang-dl"); string capDir = Path.Combine(tmp, "lang-cap"); Directory.CreateDirectory(dlDir); Directory.CreateDirectory(capDir);
                    DlFolder.DirOverride = dlDir; ScreenCap.DirOverride = capDir; ScreenCap.TestShot = (shotRect, shotPath) => false; ScreenCap.TestLaunch = p => { };
                    NetProbe.TestPing = h => 42; NetProbe.TestInfo = () => new NetInfo { Up = true, Kind = "wifi", Speed = 100000000, Name = "Test" };
                    Oref.TestFetch = () => ""; Batteries.TestRead = () => new List<BattItem> { new BattItem { Name = "Desk Mouse", Level = 80, Kind = "mouse" } };
                    string rss = "<?xml version=\"1.0\"?><rss version=\"2.0\"><channel><title>T</title><item><title>Lang headline</title><link>https://news.example/lang</link><pubDate>Tue, 15 Dec 2026 08:00:00 +0200</pubDate></item></channel></rss>";
                    News.TestGet = u => { newsGets++; return rss; }; RadioWidget.TestPlay = u => plays++; CookingWidget.TestBeep = () => { };
                    MicMute.TestGet = () => { bool? v = false; return v; }; PrivacyUse.TestUse = useKind => new List<string>();
                    SteamWidget.ResetForTest(); SteamData.TestSnap = () => new SteamSnap { NoSteam = true, At = DateTime.UtcNow, Games = new List<GameInfo>(), Ach = new List<SteamAchItem>() };
                    WeatherWidget.DemoData = new WxData { City = "Paris", Temp = 21, Feels = 19, Hum = 40, Wind = 5, Code = 0, Day = true, Days = new List<WxDay> { new WxDay { Date = DateTime.Today, Code = 0, Max = 24, Min = 12 } } };
                    Market.PutDemo(new Quote { Sym = "AAPL", Name = "Apple", Price = 123.45, Cur = "USD", Pct = 1.5, State = "live", Spark = new double[] { 1, 2, 3 }, Prev = 120 });
                    string pj = "{\"format\":1,\"type\":\"declarative\",\"id\":\"tt.lang\",\"name\":{\"en\":\"Clocks\"},\"description\":\"d\",\"author\":\"a\",\"version\":\"1.0.0\",\"sample\":{\"r\":{\"f\":7}},\"layout\":[{\"type\":\"title\",\"text\":\"Hello\",\"text_i18n\":{\"he\":\"שלום\",\"ar\":\"مرحبا\"}},{\"type\":\"text\",\"text\":\"Forks: {r.f|int}\",\"text_i18n\":{\"he\":\"פורקים: {r.f|int}\",\"ar\":\"شوك: {r.f|int}\"}}]}";
                    List<string> pkgErr; var pkg = CwPackage.Parse(pj, out pkgErr);
                    if (pkg == null) throw new InvalidOperationException(string.Join("; ", pkgErr.ToArray()));
                    var clock = new ClockWidget(new WCfg { on = true, design = "digital", h24 = true, seconds = false, placed = true, x = -18100, y = 40 });
                    var cal = new CalendarWidget(new WCfg { on = true, hebrew = false, placed = true, x = -18240, y = 60 });
                    var note = new NoteWidget(new WCfg { on = true, text = "Buy milk", placed = true, x = -18380, y = 80 });
                    var timerW = new TimerWidget(new WCfg { on = true, minutes = 25, placed = true, x = -18520, y = 100 });
                    var water = new WaterWidget(new WCfg { on = true, count = 3, goal = 8, day = HabitLog.Day(DateTime.Today) });
                    var habits = new HabitsWidget(new WCfg { on = true, items = new List<string> { "Read" }, log = new List<string> { "Read|" + HabitLog.Day(DateTime.Today) } });
                    var cook = new CookingWidget(new WCfg { on = true, mute = true });
                    var radio = new RadioWidget(new WCfg { on = true, station = "Jazz FM", stationUrl = "https://example.com/jazz" });
                    var world = new WorldClockWidget(new WCfg { on = true, cities = new List<string> { "tel-aviv" } });
                    var daily = new DailyWidget(new WCfg { on = true });
                    var comm = CommunityHost.MakePkg("tt.lang", pkg, new WCfg { on = true });
                    var stocks = new StocksWidget(new WCfg { on = true });
                    var pin = new PinWidget("pin:lang", new WCfg { on = true, sym = "AAPL" });
                    var ping = new PingWidget(new WCfg { on = true, host = "1.1.1.1" });
                    var weather = new WeatherWidget(new WCfg { on = true });
                    var news = new NewsWidget(new WCfg { on = true, feed = "https://example.com/news.xml" });
                    var alerts = new AlertsWidget(new WCfg { on = true });
                    var dl = new DownloadsWidget(new WCfg { on = true });
                    var batt = new BatteryWidget(new WCfg { on = true });
                    var cap = new CaptureWidget(new WCfg { on = true });
                    var disc = new DiscordWidget(new WCfg { on = true, server = "" });
                    var listen = new ListenWidget(new WCfg { on = true, period = "month" });
                    var perf = new PerfWidget(new WCfg { on = true, metrics = "cpu" });
                    var music = new MusicWidget(new WCfg { on = true });
                    var cam = new CamMicWidget(new WCfg { on = true });
                    var steam = new SteamWidget(new WCfg { on = true }); steam.LoadForTest();
                    foreach (var card in new DeskCard[] { clock, cal, note, timerW, water, habits, cook, radio, world, daily, comm, stocks, pin, ping, weather, news, alerts, dl, batt, cap, disc, listen, perf, music, cam, steam }) { open.Add(card); card.Apply(card.C); ShowOff(card, -20000, 40); }
                    cal.ShowForTest(new DateTime(2026, 3, 15));
                    string loadErr = "";
                    try { news.LoadNow(); } catch (Exception ex) { loadErr += " news " + ex.GetType().Name + ": " + ex.Message; }
                    try { batt.LoadNow(); } catch (Exception ex) { loadErr += " battery " + ex.GetType().Name + ": " + ex.Message; }
                    int spins = 0;
                    while (spins < 30 && (ping.Hist.Count == 0 || !Texts9(news).Contains("Lang headline") || !Texts9(weather).Contains("Paris") || !Texts9(batt).Contains("Desk Mouse") || alerts.State == "wait")) { PumpW(50); spins++; }
                    string seen = (Texts9(news).Contains("Lang headline") ? "" : " news") + (Texts9(weather).Contains("Paris") ? "" : " weather") + (Texts9(batt).Contains("Desk Mouse") ? "" : " battery") + (LtrTime(clock) && Texts9(clock).Contains(DateTime.Now.ToString("dddd, d MMMM", WCulture.Get())) ? "" : " clock");
                    if (loadErr != "" || seen != "") setupErr = (loadErr + (seen == "" ? "" : " missing-before:" + seen)).Trim();
                    string camKey = Texts9(cam).Contains(L.T("המיקרופון מושתק")) ? "המיקרופון מושתק" : Texts9(cam).Contains(L.T("המיקרופון פועל")) ? "המיקרופון פועל" : "לא נמצא מיקרופון";
                    string discKey = Texts9(disc).Contains(L.T("Discord פתוח")) ? "Discord פתוח" : "Discord סגור";
                    bool musicEmpty = Texts9(music).Contains(L.T("שום דבר לא מתנגן")) || Texts9(music).Contains(L.T("לא נתמך בגרסת Windows הזו"));
                    string musicMark = ""; if (!musicEmpty) foreach (var line in Texts9(music)) if (line.Length > musicMark.Length) musicMark = line;
                    bool musicBroken = Texts9(music).Contains(L.T("לא נתמך בגרסת Windows הזו"));
                    int newsAtRest = newsGets;
                    TextBox box = null;
                    timerW.State.Start(DateTime.Now);
                    var pasta = Cooking.Presets(null).First(p => p.Name == "פסטה");
                    cook.Start(pasta); var pastaEnd = cook.Runs[0].End; cook.TickAt(pastaEnd.AddSeconds(1));
                    cook.Start(new CookPreset { Name = "My soup", Min = 12, BuiltIn = false }); var soupEnd = cook.Runs[1].End;
                    radio.PlayStop();
                    clock.Left = -18100; clock.Top = 40; clock.C.x = -18100; clock.C.y = 40;
                    note.Left = -18380; note.Top = 80; note.C.x = -18380; note.C.y = 80;
                    timerW.Left = -18520; timerW.Top = 100; timerW.C.x = -18520; timerW.C.y = 100;
                    cal.Left = -18240; cal.Top = 60; cal.C.x = -18240; cal.C.y = 60;
                    Func<string> problems = () =>
                    {
                        var b = new List<string>();
                        string march = new DateTime(2026, 3, 15).ToString("MMMM yyyy", WCulture.Get());
                        string num = 7.ToString("#,0", WCulture.Get());
                        string hello = L.Code == "he" ? "שלום" : L.Code == "ar" ? "مرحبا" : "Hello";
                        string forks = (L.Code == "he" ? "פורקים: " : L.Code == "ar" ? "شوك: " : "Forks: ") + num;
                        string price = Market.Price(123.45, "USD");
                        if (!note.Editing || box.Text != "Buy milk please" || box.CaretIndex != 4) b.Add("note");
                        if (box.FlowDirection != L.Flow) b.Add("note-flow");
                        if (!HasTip(note, L.T("פתק חדש"))) b.Add("note-tip");
                        if (timerW.State == null || !timerW.State.Running || timerW.State.Left.TotalMinutes <= 20 || timerW.State.Left.TotalMinutes > 25) b.Add("timer");
                        if (!Texts9(timerW).Contains(L.T("טיימר"))) b.Add("timer-text");
                        if (water.C.count != 3 || !Texts9(water).Contains("3/8") || !Texts9(water).Contains(L.T("מעקב מים"))) b.Add("water");
                        if (!HabitLog.Done(habits.C.log, "Read", DateTime.Today) || !Texts9(habits).Contains("Read")) b.Add("habits");
                        if (cook.Runs.Count != 2 || cook.Runs[0].Name != "פסטה" || !cook.Runs[0].BuiltIn || !cook.Runs[0].Done || cook.Runs[0].End != pastaEnd) b.Add("pasta");
                        if (cook.Runs[1].Name != "My soup" || cook.Runs[1].BuiltIn || cook.Runs[1].Done || cook.Runs[1].End != soupEnd) b.Add("soup");
                        if (!Texts9(cook).Contains(L.T("פסטה")) || !Texts9(cook).Contains("My soup") || !Texts9(cook).Contains(L.T("מוכן!"))) b.Add("cook-text");
                        if (radio.State != "play" || plays != 1 || !Texts9(radio).Contains("Jazz FM") || !Texts9(radio).Contains(L.T("מנגן עכשיו")) || !HasTip(radio, L.T("עצור"))) b.Add("radio");
                        if (newsGets != newsAtRest || news.Items == null || news.Items.Count != 1 || news.Items[0].Title != "Lang headline") b.Add("news");
                        if (!HasText(news, "Lang headline") || !HasText(news, L.T("חדשות"))) b.Add("news-text");
                        if (!HasText(weather, "Paris") || !HasText(weather, "21") || !HasText(weather, L.T("בהיר")) || !HasText(weather, L.T("מרגיש כמו"))) b.Add("weather");
                        if (ping.Hist.Count < 1 || ping.Hist[0] != 42 || !Texts9(ping).Contains("42") || !Texts9(ping).Contains(L.T("פינג ורשת")) || !LtrText(ping, "42")) b.Add("ping");
                        if (!Texts9(cal).Contains(march)) b.Add("cal");
                        string clockDate = DateTime.Now.ToString("dddd, d MMMM", WCulture.Get());
                        if (!HasText(clock, clockDate) || !LtrTime(clock)) b.Add("clock");
                        if (!Texts9(world).Contains(WorldCities.Name("tel-aviv"))) b.Add("world");
                        if (!Texts9(daily).Contains(L.T("מילה וציטוט יומי"))) b.Add("daily");
                        if (!Texts9(stocks).Contains(L.T("מניות וקריפטו"))) b.Add("stocks");
                        if (!Texts9(pin).Contains("Apple") || !Texts9(pin).Contains(price) || !LtrText(pin, price)) b.Add("pin");
                        if (alerts.State != "ok" || !Texts9(alerts).Contains(L.T("אין התרעות פעילות"))) b.Add("alerts");
                        if (!Texts9(dl).Contains(L.T("אין עדיין קבצים בתיקיית ההורדות."))) b.Add("downloads");
                        if (!HasText(batt, "Desk Mouse") || !HasText(batt, "80%") || !HasText(batt, L.T("סוללת אביזרים"))) b.Add("battery");
                        if (!Texts9(cap).Contains(L.T("צילום מסך והקלטה"))) b.Add("capture");
                        if (!Texts9(disc).Contains(L.T(discKey))) b.Add("discord");
                        if (!Texts9(comm).Contains(hello) || !Texts9(comm).Contains(forks)) b.Add("community");
                        if (listen.C.period != "month" || !Texts9(listen).Contains(L.T("חודש"))) b.Add("listen");
                        if (!Texts9(perf).Contains(L.T("מעבד"))) b.Add("perf");
                        if (musicEmpty ? !(musicBroken ? Texts9(music).Contains(L.T("לא נתמך בגרסת Windows הזו")) : Texts9(music).Contains(L.T("שום דבר לא מתנגן"))) : !Texts9(music).Contains(musicMark)) b.Add("music");
                        if (!Texts9(cam).Contains(L.T("מצלמה ומיקרופון")) || !Texts9(cam).Contains(L.T(camKey))) b.Add("cam");
                        if (!Texts9(steam).Contains(L.T("לא נמצא Steam במחשב הזה.")) || steam.ChipsOpen) b.Add("steam");
                        if (Math.Abs(clock.Left - (-18100)) > 0.5 || Math.Abs(clock.Top - 40) > 0.5 || clock.C.x != -18100 || clock.C.y != 40) b.Add("pos-clock");
                        if (Math.Abs(note.Left - (-18380)) > 0.5 || Math.Abs(note.Top - 80) > 0.5 || note.C.x != -18380 || note.C.y != 80) b.Add("pos-note");
                        if (Math.Abs(timerW.Left - (-18520)) > 0.5 || timerW.C.x != -18520 || timerW.C.y != 100) b.Add("pos-timer");
                        if (Math.Abs(cal.Left - (-18240)) > 0.5 || cal.C.x != -18240 || cal.C.y != 60) b.Add("pos-cal");
                        foreach (var card in open) if (card.FlowDirection != L.Flow) { b.Add("flow-" + card.Kind); break; }
                        return b.Count == 0 ? "" : string.Join(", ", b.ToArray());
                    };
                    mwLang = new ManagerWindow(true); mwLang.ShowActivated = false; mwLang.WindowStartupLocation = WindowStartupLocation.Manual; mwLang.Left = -20000; mwLang.Top = 0; mwLang.Show(); mwLang.OpenWidget("mine"); PumpW(80);
                    if (!HasText(mwLang, L.T("הווידג'טים שלי")) || mwLang.FlowDirection != FlowDirection.LeftToRight) pageWhy = "mine-en";
                    note.BeginEdit(); box = FindFirst<TextBox>(note);
                    if (box == null) throw new InvalidOperationException("note editor missing");
                    box.Text = "Buy milk please"; box.CaretIndex = 4;
                    note.Left = -18380; note.Top = 80; note.C.x = -18380; note.C.y = 80;
                    L.Apply("he"); heWhy = problems(); PumpW(100);
                    bool mineHe = HasText(mwLang, L.T("הווידג'טים שלי")) && Tagged(mwLang, t => t == "widget-page:mine").Count == 1 && mwLang.FlowDirection == FlowDirection.RightToLeft;
                    heOk = heWhy == "" && mineHe; if (!mineHe && heWhy == "") heWhy = "mine-he";
                    mwLang.OpenWidget("store");
                    L.Apply("en"); enWhy = problems(); PumpW(100);
                    bool storeEn = HasText(mwLang, L.T("חנות ווידג'טים")) && Tagged(mwLang, t => t == "widget-page:store").Count == 1 && mwLang.FlowDirection == FlowDirection.LeftToRight;
                    enOk = enWhy == "" && storeEn; if (!storeEn && enWhy == "") enWhy = "store-en";
                    mwLang.OpenWidget("store:clock");
                    if (!HasText(mwLang, L.T("חזרה לחנות"))) pageWhy += " back-en";
                    L.Apply("he"); string detWhy = problems(); PumpW(100);
                    bool detHe = HasText(mwLang, L.T("חזרה לחנות")) && HasText(mwLang, L.T("שעון על שולחן העבודה בכמה עיצובים.")) && Tagged(mwLang, t => t == "store-details:clock").Count == 1 && mwLang.FlowDirection == FlowDirection.RightToLeft;
                    mwLang.OpenWidget("clock"); L.Apply("en"); string setWhy = problems(); PumpW(100);
                    bool setEn = HasText(mwLang, L.T("הצג על שולחן העבודה")) && Tagged(mwLang, t => t == "widget-page:clock").Count == 1 && mwLang.FlowDirection == FlowDirection.LeftToRight;
                    pageOk = pageWhy == "" && detWhy == "" && detHe && setWhy == "" && setEn;
                    if (!pageOk) pageWhy += (detWhy == "" ? "" : " det " + detWhy) + (detHe ? "" : " det-page") + (setWhy == "" ? "" : " set " + setWhy) + (setEn ? "" : " set-page");
                    L.Apply("ar"); arWhy = problems(); bool arRtl = open.All(card => card.FlowDirection == FlowDirection.RightToLeft) && Texts9(daily).Contains(L.T("מילה וציטוט יומי"));
                    L.Apply("en"); string backWhy = problems(); bool backLtr = open.All(card => card.FlowDirection == FlowDirection.LeftToRight);
                    arOk = arWhy == "" && arRtl && backWhy == "" && backLtr;
                    if (!arRtl && arWhy == "") arWhy = "rtl"; if (backWhy != "") arWhy += " back " + backWhy; if (!backLtr) arWhy += " ltr";
                }
                catch (Exception ex) { setupErr = ex.GetType().Name + ": " + ex.Message; }
                finally
                {
                    try { foreach (var card in open) { try { card.Stop(); } catch { } try { card.Close(); } catch { } } } catch { }
                    try { if (mwLang != null) mwLang.Close(); } catch { }
                    WeatherWidget.DemoData = wxWas; NetProbe.TestPing = pingWas; NetProbe.TestInfo = infoWas; Oref.TestFetch = orefWas; Batteries.TestRead = battWas;
                    DlFolder.DirOverride = dlWas; ScreenCap.DirOverride = capWas; ScreenCap.TestShot = shotWas; ScreenCap.TestLaunch = launchWas;
                    RadioWidget.TestPlay = playWas; News.TestGet = newsWas; CookingWidget.TestBeep = beepWas; SteamData.TestSnap = snapWas; SteamWidget.ResetForTest();
                    MicMute.TestGet = micGetWas; MicMute.TestSet = micSetWas; PrivacyUse.TestUse = useWas;
                    Market.StopAll(); DeskCard.NoPlace = npWas;
                    try { L.Apply(langWas); } catch { }
                }
                string tail = setupErr == "" ? "" : " [" + setupErr + "]";
                chk("language switch en -> he: every open widget redraws in Hebrew, right to left, and keeps its text, timers, notes and position" + (heWhy == "" ? "" : " (" + heWhy + ")") + tail, heOk && setupErr == "");
                chk("language switch he -> en: every open widget returns to English, left to right, with the same state and position" + (enWhy == "" ? "" : " (" + enWhy + ")") + tail, enOk && setupErr == "");
                chk("language switch: My widgets, the store, a store details page and a widget's settings page follow the language immediately" + (pageWhy == "" ? "" : " (" + pageWhy + ")") + tail, pageOk && setupErr == "");
                chk("language switch en -> ar -> en: Arabic is right to left, then English and the widget state come back" + (arWhy == "" ? "" : " (" + arWhy + ")") + tail, arOk && setupErr == "");
            }
            RadioEngineTests(chk);
            // ---- v0.13.2 the Recycle Bin goes into folders by dragging (read-only: nothing is emptied or deleted)
            {
                chk("recycle bin: its shortcut is recognised in every language (also 'Recycle Bin (2)')", RecycleBin.IsShortcut(@"C:\x\Recycle Bin.lnk") && RecycleBin.IsShortcut(@"C:\x\סל מיחזור (2).lnk") && RecycleBin.IsShortcut(@"C:\x\" + L.In("ru", "סל מיחזור") + ".lnk") && !RecycleBin.IsShortcut(@"C:\x\Notes.lnk") && !RecycleBin.IsShortcut(@"C:\x\Recycle Bin.exe"));
                chk("recycle bin: on the desktop unless it was put in a folder (it can't get lost)", RecycleBin.OnDesktop(false) && !RecycleBin.OnDesktop(true));
                string bd = Path.Combine(tmp, "binfolder-" + Guid.NewGuid().ToString("N").Substring(0, 6)); Directory.CreateDirectory(bd);
                var bf = new FolderCfg { id = "t", name = "T", dir = bd, apps = new List<AppCfg>() };
                bool a1 = RecycleBin.AddToFolder(bf, false), a2 = RecycleBin.AddToFolder(bf, false); int nl = Directory.GetFiles(bd, "*.lnk").Count(RecycleBin.IsShortcut);
                chk("recycle bin: dropping it on a folder makes one real shortcut there (never twice)", a1 && a2 && nl == 1);
            }
            OwnerPackTests(chk, tmp);
        }
        catch (Exception ex) { chk("widgets: unexpected error " + ex, false); }
        finally { WidgetStore.PathOverride = old; }
    }
    // Microsoft Store build: no widget store. His three widgets are inside the exe. For now every widget is
    // already listed on one Widgets page, and Add / Remove are hidden. The GitHub build still has the store.
    // Nothing here contacts a catalog.
    static void OwnerPackTests(Action<string, bool> chk, string tmp)
    {
        string oldPo = WidgetStore.PathOverride, oldDir = CommunityStore.DirOverride, langWas = L.Setting;
        bool? oldForce = Pkg.ForceForTest;
        ManagerWindow mw = null, plain = null;
        try
        {
            int miss = 0;
            foreach (var ks in StoreLang.PackKeysForTest) foreach (var cs in L.Codes)
            {
                string vs = L.In(cs, ks);
                if (string.IsNullOrEmpty(vs) || (cs != "he" && vs == ks)) miss++;
                if (ks.Contains("{0}") && (vs == null || !vs.Contains("{0}"))) miss++;
            }
            string addEn = L.In("en", OwnerWidgets.AddNote);
            chk("store build: the widget texts exist in all 9 languages, and none of them is the widget-store wording", miss == 0 && StoreLang.KeysForTest.Length == 4 && L.In("en", "ווידג'טים") == "Widgets" && L.In("en", OwnerWidgets.PageNote).IndexOf("Turn each widget", StringComparison.Ordinal) >= 0 && L.In("zh", OwnerWidgets.SearchNote).IndexOf("商店") < 0
                && addEn.IndexOf("download", StringComparison.OrdinalIgnoreCase) < 0 && addEn.IndexOf("store", StringComparison.OrdinalIgnoreCase) < 0 && addEn.IndexOf("installed with the app", StringComparison.Ordinal) >= 0
                && !OwnerWidgets.StoreAddRemove);

            List<string> pe;
            var plainPkg = CwPackage.Parse("{\"format\":1,\"type\":\"declarative\",\"id\":\"matanboo.plain\",\"name\":\"Plain\",\"description\":\"d\",\"author\":\"MatanBoo\",\"version\":\"1.0.0\",\"layout\":[{\"type\":\"title\",\"text\":\"Hi\"}]}", out pe);
            var adaPkg = CwPackage.Parse("{\"format\":1,\"type\":\"declarative\",\"id\":\"ada.hello\",\"name\":\"Hello\",\"description\":\"d\",\"author\":\"Ada\",\"author_github\":\"Ada\",\"version\":\"1.0.0\",\"layout\":[{\"type\":\"title\",\"text\":\"Hi\"}]}", out pe);
            var spoofPkg = CwPackage.Parse("{\"format\":1,\"type\":\"declarative\",\"id\":\"matanboo.spoof\",\"name\":\"Spoof\",\"description\":\"d\",\"author\":\"MatanBoo\",\"author_github\":\"Ada\",\"version\":\"1.0.0\",\"layout\":[{\"type\":\"title\",\"text\":\"No\"}]}", out pe);
            chk("store build: a widget is his when he authored it, and a community submission stays out even if it is marked by the developer",
                plainPkg != null && OwnerWidgets.IsHis(new CwEntry { Id = "matanboo.plain", Author = "MatanBoo", ByDeveloper = false, Pkg = plainPkg })
                && adaPkg != null && !OwnerWidgets.IsHis(new CwEntry { Id = "ada.hello", Author = "Ada", ByDeveloper = true, Verified = true, Pkg = adaPkg })
                && spoofPkg != null && !OwnerWidgets.IsHis(new CwEntry { Id = "matanboo.spoof", Author = "MatanBoo", Pkg = spoofPkg })
                && CwCatalog.DefaultUrl == "https://raw.githubusercontent.com/MatanBoo/DeskPods-Widgets/main/index.json");

            byte[] clocksB = OwnerWidgets.Package("matanboo.world-clocks"), cryptoB = OwnerWidgets.Package("matanboo.crypto-trending"), repoB = OwnerWidgets.Package("matanboo.github-repo");
            chk("store build: the three uploaded widgets are built into the exe and match the catalog files",
                clocksB != null && cryptoB != null && repoB != null && OwnerWidgets.Ids.Length == 3
                && CwCatalog.Sha(clocksB) == "1c3c66afa5ffbf2a8c05a2aef850631bb9696717b65fc3c65388de57dc2f993f"
                && CwCatalog.Sha(cryptoB) == "fc3de79adaf6ed7f2df3807e2e82d8f423b5d8e5d1d8252dbcc9b7f501897309"
                && CwCatalog.Sha(repoB) == "b01017133f277a052363ffa4eb7f80e69336d93f04337bc5a6ecdadac1e236a5"
                && OwnerWidgets.Package("ada.hello") == null);

            CommunityStore.DirOverride = Path.Combine(tmp, "owner-installed");
            WidgetStore.PathOverride = Path.Combine(tmp, "owner-widgets.json");
            OwnerWidgets.ResetForTest();
            int skipped = OwnerWidgets.Seed();
            chk("store build: the GitHub build does not install his widgets", !Pkg.IsPackaged && skipped == -1
                && !File.Exists(Path.Combine(CommunityStore.DirOverride, "matanboo.world-clocks.json"))
                && !File.Exists(Path.Combine(CommunityStore.DirOverride, "matanboo.crypto-trending.json"))
                && !File.Exists(Path.Combine(CommunityStore.DirOverride, "matanboo.github-repo.json")));

            Pkg.ForceForTest = true;
            OwnerWidgets.ResetForTest();
            int seeded = OwnerWidgets.Seed();
            var cfg0 = WidgetStore.Load();
            var mine0 = StoreQuery.Mine(cfg0);
            var ready0 = OwnerWidgets.Ready(cfg0);
            chk("store build: his widgets are installed from the app, with no download, and stay off the desktop until the user adds one",
                seeded == 3 && CommunityStore.Installed("matanboo.world-clocks") && CommunityStore.Installed("matanboo.crypto-trending") && CommunityStore.Installed("matanboo.github-repo")
                && !CommunityStore.Installed("ada.hello") && !CommunityStore.Installed("matanboo.spoof")
                && OwnerWidgets.IsAllowed("matanboo.world-clocks") && OwnerWidgets.IsAllowed("matanboo.crypto-trending") && OwnerWidgets.IsAllowed("matanboo.github-repo")
                && !OwnerWidgets.IsAllowed("ada.hello") && !OwnerWidgets.IsAllowed("matanboo.spoof") && !OwnerWidgets.IsAllowed("test.hello")
                && ready0.Count == 3 && ready0.Contains("matanboo.world-clocks") && cfg0.community.Count == 0
                && !mine0.Contains("cw:matanboo.world-clocks") && !mine0.Contains("cw:matanboo.crypto-trending") && !mine0.Contains("cw:matanboo.github-repo"));
            string tamper = Path.Combine(CommunityStore.DirOverride, "matanboo.world-clocks.json");
            File.WriteAllText(tamper, "{\"format\":1,\"id\":\"matanboo.world-clocks\"}");
            bool tampered = !OwnerWidgets.IsAllowed("matanboo.world-clocks");
            int restored = OwnerWidgets.Seed();
            var back = CommunityStore.Load("matanboo.world-clocks");
            chk("store build: a changed copy is refused, and seeding puts the bundled widget back without putting it on the desktop", tampered && restored == 3 && back != null && back.Version == "1.1.0" && back.Author == "MatanBoo" && OwnerWidgets.IsAllowed("matanboo.world-clocks") && WidgetStore.Load().community.Count == 0);
            WidgetStore.Update(c => c.community.Add(new WCfg { id = "ada.hello", on = true, added = true }));
            bool np = DeskCard.NoPlace; DeskCard.NoPlace = true; DeskCard made = null;
            try { made = WidgetHost.MakeForTest("cw:ada.hello", new WCfg { id = "ada.hello", on = true }); }
            finally { DeskCard.NoPlace = np; try { if (made != null) made.Close(); } catch { } }
            chk("store build: a community widget is not listed and cannot run, even if it was written into the config",
                made == null && !StoreQuery.Mine(WidgetStore.Load()).Contains("cw:ada.hello") && WidgetHost.MakeForTest("cw:test.hello", new WCfg { id = "test.hello" }) == null);
            chk("store build: the add and remove code still works, and the installed file stays", OwnerWidgets.Add("matanboo.world-clocks") && StoreQuery.Mine(WidgetStore.Load()).Contains("cw:matanboo.world-clocks"));
            OwnerWidgets.Unadd("matanboo.world-clocks");
            chk("store build: remove takes his widget out of the list and keeps the installed file so it can be added again",
                !StoreQuery.Mine(WidgetStore.Load()).Contains("cw:matanboo.world-clocks") && CommunityStore.Installed("matanboo.world-clocks") && OwnerWidgets.IsAllowed("matanboo.world-clocks"));
            WidgetStore.Update(delegate(WidgetsCfg c) { foreach (var k in WidgetStore.Kinds) { var w = c.Get(k); if (w != null) { w.added = false; w.on = false; } } c.community.Clear(); c.clock.on = true; c.calendar.on = true; });
            OwnerWidgets.EnsureAdded();
            var listed = WidgetStore.Load();
            var mineListed = StoreQuery.Mine(listed);
            bool allBuilt = WidgetStore.Kinds.All(k => listed.Get(k) != null && listed.Get(k).added && mineListed.Contains(k));
            bool desk = listed.clock.on && listed.calendar.on && WidgetStore.Kinds.Where(k => k != "clock" && k != "calendar").All(k => !listed.Get(k).on);
            bool bundled = mineListed.Contains("cw:matanboo.world-clocks") && mineListed.Contains("cw:matanboo.crypto-trending") && mineListed.Contains("cw:matanboo.github-repo")
                && listed.Get("cw:matanboo.world-clocks") != null && !listed.Get("cw:matanboo.world-clocks").on
                && listed.Get("cw:matanboo.crypto-trending") != null && !listed.Get("cw:matanboo.crypto-trending").on
                && listed.Get("cw:matanboo.github-repo") != null && !listed.Get("cw:matanboo.github-repo").on;
            chk("store build: every built-in widget and his three widgets are already listed, and only the clock and the calendar are on",
                allBuilt && desk && bundled && mineListed.Count == WidgetStore.Kinds.Length + 3 && !mineListed.Contains("cw:ada.hello"));
            DeskCard ran = null; np = DeskCard.NoPlace; DeskCard.NoPlace = true;
            var opened = CommunityStore.Load("matanboo.world-clocks");
            try { ran = WidgetHost.MakeForTest("cw:matanboo.world-clocks", listed.Get("cw:matanboo.world-clocks")); chk("store build: his bundled widget opens", ran != null && ran.Kind == "cw:matanboo.world-clocks" && opened != null && opened.Network.Count == 0); }
            finally { DeskCard.NoPlace = np; try { if (ran != null) { ran.Stop(); ran.Close(); } } catch { } }

            mw = new ManagerWindow(true); mw.ShowActivated = false; mw.WindowStartupLocation = WindowStartupLocation.Manual; mw.Left = -20000; mw.Top = 0; mw.Show(); mw.UpdateLayout(); PumpW(40);
            mw.OpenWidget("mine"); mw.UpdateLayout();
            bool pageOk = Tagged(mw, t => t == "widget-page:mine").Count == 1 && Tagged(mw, t => t == "widget-nav:mine").Count == 1
                && Tagged(mw, t => t == "widget-nav:add").Count == 0 && Tagged(mw, t => t == "widget-nav:store").Count == 0
                && Tagged(mw, t => t == "mine-open-add").Count == 0 && Tagged(mw, t => t == "mine-open-store").Count == 0
                && Tagged(mw, t => t != null && t.StartsWith("mine-remove:")).Count == 0
                && Tagged(mw, t => t != null && t.StartsWith("add-do:")).Count == 0
                && HasText(mw, L.T("ווידג'טים")) && !HasText(mw, L.T("הווידג'טים שלי")) && !HasText(mw, L.T("הוסף ווידג'ט")) && !HasText(mw, L.T("הוסף ווידג'טים"))
                && Tagged(mw, t => t == "mine-item:discord").Count == 1 && Tagged(mw, t => t == "mine-item:note").Count == 1
                && Tagged(mw, t => t == "mine-item:cw:matanboo.world-clocks").Count == 1 && Tagged(mw, t => t == "mine-item:cw:matanboo.crypto-trending").Count == 1 && Tagged(mw, t => t == "mine-item:cw:matanboo.github-repo").Count == 1
                && Tagged(mw, t => t == "search-bar:mine").Count == 1 && Tagged(mw, t => t == "search-bar:add").Count == 0 && Tagged(mw, t => t == "search-bar:store").Count == 0;
            mw.OpenWidget("add"); mw.UpdateLayout(); bool reAdd = mw.WidgetPageForTest == "mine" && Tagged(mw, t => t == "widget-page:add").Count == 0 && Tagged(mw, t => t == "widget-page:mine").Count == 1;
            mw.OpenWidget("store"); mw.UpdateLayout(); bool reStore = mw.WidgetPageForTest == "mine" && Tagged(mw, t => t == "widget-page:mine").Count == 1;
            mw.OpenWidget("store:clock"); mw.UpdateLayout(); bool reDet = mw.WidgetPageForTest == "mine" && Tagged(mw, t => t == "widget-page:store" || t == "store-details:clock" || (t != null && (t.StartsWith("store-") || t == "widget-nav:store" || t == "search:store" || t == "mine-open-store"))).Count == 0;
            mw.OpenWidget("cw:matanboo.world-clocks"); mw.UpdateLayout();
            bool noRemovePage = Tagged(mw, t => t == "widget-page:cw:matanboo.world-clocks").Count == 1 && !HasText(mw, L.T("הסר"));
            chk("store build: one Widgets page lists every widget, with no Add page, no Remove, and no widget store",
                pageOk && reAdd && reStore && reDet && noRemovePage);

            string[] banned = {
                "חנות ווידג'טים", "רשמיים וקהילה", "רשמי ומאומת", "כוכבים ב-GitHub", "חזרה לחנות", "פתח את החנות", "חיפוש בחנות הווידג'טים…",
                "עוד לא הוספת ווידג'טים. אפשר להוסיף אותם מהחנות.",
                "הוסף ווידג'טים לשולחן העבודה. הרשמיים נבנו ונבדקו על ידי DeskPods; ווידג'טים מהקהילה נוצרו על ידי משתמשים.",
                "הוסף ווידג'טים לשולחן העבודה. כל הווידג'טים כאן רשמיים, נבנו ונבדקו על ידי DeskPods.",
                "ווידג'טים מהקהילה", "הצג ווידג'טים מהקהילה", "כתובת הקטלוג",
                "קהילה · נבדק ואומת על ידי המפתח", "קהילה · לא נבדק על ידי המפתח",
                "ווידג'ט מהקהילה: לא רשמי ולא נבדק על ידי המפתח.", "ווידג'ט מהקהילה",
                "למחוק את \"{0}\"? הוא יוסר מהווידג'טים שלך וההגדרות שלו יתאפסו. אפשר להוסיף אותו שוב מהחנות.",
                "למחוק את \"{0}\"? הוא יימחק מהמחשב, כולל הקבצים שהורדו וההגדרות שלו. אפשר להוריד אותו שוב מהחנות.",
                "הווידג'טים שלי", "הוסף ווידג'ט", "הוסף ווידג'טים",
                "הווידג'טים שהוספת. אפשר להדליק ולכבות, לשנות הגדרות או להסיר.",
                Release0143.LangKeys[0],
                Release0144.LangKeys[0], Release0144.LangKeys[1], Release0144.LangKeys[3],
                Release0145.LangKeys[0], Release0145.LangKeys[1]
            };
            string dirty = "";
            foreach (var code in L.Codes)
            {
                L.Apply(code); PumpW(30);
                var blobs = new List<string>();
                foreach (var page in new[] { "add", "mine", "clock", "cw:matanboo.world-clocks" }) { mw.OpenWidget(page); mw.UpdateLayout(); blobs.Add(string.Join("\n", Texts9(mw))); }
                PumpW(30);
                blobs.Add(string.Join("\n", Texts9(mw)));
                string blob = string.Join("\n", blobs);
                foreach (var key in banned) { string phrase = L.In(code, key); if (!string.IsNullOrEmpty(phrase) && blob.IndexOf(phrase, StringComparison.Ordinal) >= 0) dirty += " " + code + ":" + phrase; }
                // GitHub repo stats is listed on the Widgets page, and its network label names api.github.com. That is the widget's own host, not the widget store.
                string storeScan = blob.Replace("api.github.com", "");
                if (storeScan.IndexOf("GitHub: ", StringComparison.Ordinal) >= 0 || storeScan.IndexOf("github.com", StringComparison.OrdinalIgnoreCase) >= 0) dirty += " " + code + ":GitHub";
                if (blob.IndexOf("widget store", StringComparison.OrdinalIgnoreCase) >= 0 || blob.IndexOf("Widget-Store", StringComparison.Ordinal) >= 0) dirty += " " + code + ":widget store";
                var notes = UpdateNotice.Notes(Updater.Current);
                string oldNote = L.In(code, Release0143.LangKeys[0]), newNote = L.In(code, Release0146.LangKeys[0]);
                if (notes.Count == 0 || notes[0] != newNote) dirty += " " + code + ":notes";
                foreach (var line in notes) if (line != null && (line.IndexOf("GitHub", StringComparison.Ordinal) >= 0 || (oldNote != newNote && line.IndexOf(oldNote, StringComparison.Ordinal) >= 0) || line.IndexOf(L.In(code, "ווידג'טים מהקהילה"), StringComparison.Ordinal) >= 0)) dirty += " " + code + ":old-note";
            }
            chk("store build: the Widgets page, a widget's page and What's new have no widget-store, My widgets, Add, or GitHub-store wording in any language" + dirty, dirty == "");

            try { L.Apply(langWas); } catch { }
            PumpW(40);
            string seen = "";
            ManagerWindow.TestConfirmDelete = delegate(string ti, string m) { seen = m; return true; };
            mw.DeleteWidget("note");
            mw.DeleteWidget("cw:matanboo.world-clocks");
            var keptListed = StoreQuery.Mine(WidgetStore.Load());
            chk("store build: Remove is hidden, and a delete request leaves the widget in the list",
                seen == "" && keptListed.Contains("note") && keptListed.Contains("cw:matanboo.world-clocks") && CommunityStore.Installed("matanboo.world-clocks"));
            try { if (mw != null) mw.Close(); } catch { } mw = null;

            Pkg.ForceForTest = null;
            chk("GitHub build: What's new keeps the original line", OwnerWidgets.Highlight(Release0143.LangKeys[0]) == Release0143.LangKeys[0] && OwnerWidgets.Highlight(Release0144.LangKeys[0]) == Release0144.LangKeys[0] && OwnerWidgets.Highlight(Release0144.LangKeys[1]) == Release0144.LangKeys[1] && OwnerWidgets.Highlight(Release0144.LangKeys[3]) == Release0144.LangKeys[3] && OwnerWidgets.Highlight(Release0145.LangKeys[0]) == Release0145.LangKeys[0] && OwnerWidgets.Highlight(Release0145.LangKeys[1]) == Release0145.LangKeys[1] && OwnerWidgets.Highlight(Release0146.LangKeys[0]) == Release0146.LangKeys[0] && OwnerWidgets.Highlight(Release0146.LangKeys[1]) == Release0146.LangKeys[1] && !Pkg.IsPackaged && Pkg.CommunityAllowed && OwnerWidgets.AddRemove);
            try { if (File.Exists(WidgetStore.PathOverride)) File.Delete(WidgetStore.PathOverride); } catch { }
            var ghFresh = WidgetStore.Load();
            OwnerWidgets.EnsureAdded();
            var ghAfter = WidgetStore.Load();
            chk("GitHub build: a fresh install still adds only the default widgets, and EnsureAdded does not list the rest",
                WidgetStore.DefaultAdded.All(k => ghFresh.Get(k).added) && !ghFresh.discord.added && !ghAfter.discord.added && ghAfter.community.Count == 0
                && WidgetStore.Kinds.Except(WidgetStore.DefaultAdded).All(k => !ghAfter.Get(k).added));
            WidgetStore.Update(delegate(WidgetsCfg c) { var w = c.Get("clock"); if (w != null) { w.added = true; w.on = true; } });
            plain = new ManagerWindow(true); plain.ShowActivated = false; plain.WindowStartupLocation = WindowStartupLocation.Manual; plain.Left = -20000; plain.Top = 0; plain.Show(); plain.UpdateLayout(); PumpW(40);
            plain.OpenWidget("store"); plain.UpdateLayout(); PumpW(40);
            bool storeBack = Tagged(plain, t => t == "widget-nav:store").Count == 1 && Tagged(plain, t => t == "widget-page:store").Count == 1 && Tagged(plain, t => t == "widget-nav:add").Count == 0 && plain.WidgetPageForTest == "store";
            plain.OpenWidget("mine"); plain.UpdateLayout();
            bool mineBack = Tagged(plain, t => t == "widget-page:mine").Count == 1 && HasText(plain, L.T("הווידג'טים שלי")) && HasText(plain, L.T("הוסף ווידג'טים"))
                && Tagged(plain, t => t == "mine-remove:clock").Count == 1 && Tagged(plain, t => t == "widget-nav:mine").Count == 1;
            string asked = "";
            ManagerWindow.TestConfirmDelete = delegate(string ti, string m) { asked = m; return false; };
            plain.DeleteWidget("clock");
            string oldDel = string.Format(L.T("למחוק את \"{0}\"? הוא יוסר מהווידג'טים שלך וההגדרות שלו יתאפסו. אפשר להוסיף אותו שוב מהחנות."), WidgetStore.NameOf("clock"));
            chk("GitHub build: My widgets, the widget store, Add, Remove, and the delete wording are unchanged", storeBack && mineBack && asked == oldDel && StoreQuery.Mine(WidgetStore.Load()).Contains("clock"));
        }
        catch (Exception ex) { chk("store build: unexpected error " + ex.GetType().Name + ": " + ex.Message, false); }
        finally
        {
            try { if (mw != null) mw.Close(); } catch { }
            try { if (plain != null) plain.Close(); } catch { }
            ManagerWindow.TestConfirmDelete = null;
            Pkg.ForceForTest = oldForce;
            OwnerWidgets.ResetForTest();
            WidgetStore.PathOverride = oldPo;
            CommunityStore.DirOverride = oldDir;
            try { L.Apply(langWas); } catch { }
        }
    }
    // Playback engine, playlist resolution and the loopback relay. Offline: no socket leaves the machine.
    static void RadioEngineTests(Action<string, bool> chk)
    {
        try
        {
            chk("radio engine: nothing is playing before the tests", RadioSession.Alive == 0 && RadioRelay.Alive == 0 && RadioMf.Engines == 0);
            bool urls = RadioDir.OkUrl("https://27943.live.streamtheworld.com/KAN_88.mp3") && RadioDir.OkUrl("http://example.com/a") && RadioDir.OkUrl("HTTP://Example.com/a")
                && !RadioDir.OkUrl("file:///c:/a.mp3") && !RadioDir.OkUrl("ftp://example.com/a") && !RadioDir.OkUrl("javascript:alert(1)") && !RadioDir.OkUrl("/relative") && !RadioDir.OkUrl("") && !RadioDir.OkUrl(null);
            chk("radio directory: only http and https station URLs are accepted (Kan 88 included)", urls);
            bool codecs = RadioDir.CodecOk("") && RadioDir.CodecOk("UNKNOWN") && RadioDir.CodecOk("mp3") && RadioDir.CodecOk("aac") && RadioDir.CodecOk("AAC+") && RadioDir.CodecOk("hls")
                && RadioDir.CodecOk("ogg") && RadioDir.CodecOk("opus") && RadioDir.CodecOk("flac") && RadioDir.CodecOk("wma") && RadioDir.CodecOk("wav") && !RadioDir.CodecOk("MIDI") && !RadioDir.CodecOk("VIDEO");
            string json = "["
                + "{\"name\":\"MP3\",\"url\":\"https://ex.example/a.mp3\",\"codec\":\"MP3\"},"
                + "{\"name\":\"AAC\",\"url\":\"https://ex.example/b.aac\",\"codec\":\"aac\"},"
                + "{\"name\":\"AACP\",\"url\":\"https://ex.example/c.aacp\",\"codec\":\"AAC+\"},"
                + "{\"name\":\"HLS\",\"url\":\"https://ex.example/d.m3u8\",\"codec\":\"HLS\"},"
                + "{\"name\":\"OGG\",\"url\":\"https://ex.example/e.ogg\",\"codec\":\"OGG\"},"
                + "{\"name\":\"OPUS\",\"url\":\"https://ex.example/f.opus\",\"codec\":\"OPUS\"},"
                + "{\"name\":\"FLAC\",\"url\":\"https://ex.example/g.flac\",\"codec\":\"FLAC\"},"
                + "{\"name\":\"WMA\",\"url\":\"https://ex.example/h.wma\",\"codec\":\"WMA\"},"
                + "{\"name\":\"WAV\",\"url\":\"https://ex.example/i.wav\",\"codec\":\"WAV\"},"
                + "{\"name\":\"UNK\",\"url\":\"https://ex.example/j\",\"codec\":\"UNKNOWN\"},"
                + "{\"name\":\"Blank\",\"url\":\"https://ex.example/k\"},"
                + "{\"name\":\"Midi\",\"url\":\"https://ex.example/m.mid\",\"codec\":\"MIDI\"},"
                + "{\"name\":\"File\",\"url\":\"file:///c:/x.mp3\",\"codec\":\"MP3\"},"
                + "{\"name\":\"\",\"url\":\"https://ex.example/empty.mp3\",\"codec\":\"MP3\"},"
                + "{\"name\":\"Dup\",\"url\":\"https://ex.example/a.mp3\",\"codec\":\"MP3\"}"
                + "]";
            var parsed = RadioDir.Parse(json);
            var names = new HashSet<string>(); foreach (var s in parsed) names.Add(s.Name);
            bool kept = parsed.Count == 11 && names.Contains("MP3") && names.Contains("AAC") && names.Contains("AACP") && names.Contains("HLS") && names.Contains("OGG") && names.Contains("OPUS") && names.Contains("FLAC") && names.Contains("WMA") && names.Contains("WAV") && names.Contains("UNK") && names.Contains("Blank") && !names.Contains("Midi") && !names.Contains("File") && !names.Contains("Dup");
            var cap = new StringBuilder("[");
            for (int i = 0; i < 13; i++) { if (i > 0) cap.Append(','); cap.Append("{\"name\":\"N").Append(i).Append("\",\"url\":\"https://cap.example/").Append(i).Append(".mp3\",\"codec\":\"MP3\"}"); }
            cap.Append(']');
            var capped = RadioDir.Parse(cap.ToString());
            chk("radio directory: MP3, AAC, AAC+, HLS, OGG, Opus, FLAC, WMA, WAV and unknown stay; other codecs, file URLs, empty names and duplicate URLs go, and the list stops at 12" + (kept && capped.Count == 12 ? "" : " (kept " + parsed.Count + ", cap " + capped.Count + ")"), codecs && kept && capped.Count == 12 && capped[0].Name == "N0" && capped[11].Name == "N11");

            string pls = "[playlist]\r\nFile1=file:///c:/x.mp3\r\nFile2=javascript:alert(1)\r\nTitle1=Kan\r\nFile3=https://stream.example/kan.mp3\r\n";
            var plsUrls = RadioLists.Urls(pls, "https://cdn.example/live/list.pls");
            string rel = RadioLists.FirstStream("#EXTM3U\n# a comment\n../KAN_88.mp3\n", "https://cdn.example/live/list.m3u");
            chk("radio playlists: .pls keeps the first real http(s) entry and .m3u resolves a relative path", plsUrls.Count == 1 && plsUrls[0] == "https://stream.example/kan.mp3" && rel == "https://cdn.example/KAN_88.mp3");

            string master = "#EXTM3U\n#EXT-X-STREAM-INF:BANDWIDTH=128000,CODECS=\"avc1.4d401e,mp4a.40.2\"\nv.m3u8\n#EXT-X-STREAM-INF:BANDWIDTH=64000,CODECS=\"mp4a.40.2\"\na.m3u8\n";
            string picked = RadioLists.PickVariant(master, "https://kan.example/live/master.m3u8");
            int target; bool end;
            var segs = RadioLists.Segments("#EXTM3U\n#EXT-X-TARGETDURATION:6\n#EXT-X-MEDIA-SEQUENCE:10\n#EXTINF:6.0,\nseg10.ts\n#EXTINF:5.5,\nseg11.ts\n", "https://kan.example/live/a.m3u8", out target, out end);
            chk("radio HLS: a master playlist prefers the audio-only variant, and a media playlist keeps sequence, duration and the live flag", picked == "https://kan.example/live/a.m3u8" && target == 6 && !end && segs.Count == 2 && segs[0].Seq == 10 && segs[0].Url == "https://kan.example/live/seg10.ts" && segs[1].Seq == 11 && Math.Abs(segs[1].Dur - 5.5) < 0.01);

            int hops = 0;
            string kind;
            string resolved = RadioLists.Resolve("https://cdn.example/live/kan.m3u", delegate (string u) { hops++; return u.EndsWith(".m3u") ? "#EXTM3U\nhttps://cdn.example/list.pls\n" : "[playlist]\nFile1=https://stream.example/kan.mp3\n"; }, out kind);
            int hlsHops = 0; string hlsKind;
            string hlsUrl = RadioLists.Resolve("https://cdn.example/live/kan.m3u8", delegate (string u) { hlsHops++; return ""; }, out hlsKind);
            string wrappedKind;
            string wrapped = RadioLists.Resolve("https://cdn.example/live/kan.m3u", delegate (string u) { return "#EXTM3U\n#EXT-X-TARGETDURATION:6\nseg.ts\n"; }, out wrappedKind);
            string loopKind;
            string loop = RadioLists.Resolve("https://cdn.example/loop.pls", delegate (string u) { return "[playlist]\nFile1=https://cdn.example/loop.pls\n"; }, out loopKind);
            chk("radio playlists: .m3u to .pls resolves to the stream, .m3u8 is HLS without a fetch, an .m3u body that is HLS stays HLS, and a loop stops", hops == 2 && kind == "stream" && resolved == "https://stream.example/kan.mp3" && hlsHops == 0 && hlsKind == "hls" && hlsUrl == "https://cdn.example/live/kan.m3u8" && wrappedKind == "hls" && wrapped == "https://cdn.example/live/kan.m3u" && loop == null);

            var icy = new RadioIcy(4);
            var raw = new List<byte>();
            raw.AddRange(Encoding.ASCII.GetBytes("ABCD")); raw.Add(0);
            raw.AddRange(Encoding.ASCII.GetBytes("EFGH")); raw.Add(1);
            for (int i = 0; i < 16; i++) raw.Add((byte)'m');
            raw.AddRange(Encoding.ASCII.GetBytes("IJKL"));
            var dst = new byte[raw.Count];
            int w = icy.Strip(raw.ToArray(), raw.Count, dst);
            var icy2 = new RadioIcy(4);
            byte[] part1 = new byte[] { (byte)'A', (byte)'B', (byte)'C', (byte)'D', 0, (byte)'E', (byte)'F' };
            byte[] part2 = new byte[] { (byte)'G', (byte)'H', 0, (byte)'I', (byte)'J', (byte)'K', (byte)'L' };
            byte[] d1 = new byte[16], d2 = new byte[16];
            int w1 = icy2.Strip(part1, part1.Length, d1), w2 = icy2.Strip(part2, part2.Length, d2);
            var icy0 = new RadioIcy(0); byte[] plain = Encoding.ASCII.GetBytes("XYZ"); byte[] d0 = new byte[8]; int w0 = icy0.Strip(plain, 3, d0);
            string icyGot = Encoding.ASCII.GetString(dst, 0, w);
            string icySplit = Encoding.ASCII.GetString(d1, 0, w1) + Encoding.ASCII.GetString(d2, 0, w2);
            chk("radio metadata: Shoutcast ICY blocks are removed, including when they split across reads", icyGot == "ABCDEFGHIJKL" && icySplit == "ABCDEFGHIJKL" && w0 == 3 && Encoding.ASCII.GetString(d0, 0, w0) == "XYZ");

            bool magic = RadioType.Magic(new byte[] { (byte)'I', (byte)'D', (byte)'3', 4 }, 4) == ".mp3"
                && RadioType.Magic(new byte[] { (byte)'f', (byte)'L', (byte)'a', (byte)'C' }, 4) == ".flac"
                && RadioType.Magic(new byte[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' }, 4) == ".wav"
                && RadioType.Magic(new byte[] { (byte)'O', (byte)'g', (byte)'g', (byte)'S' }, 4) == ".ogg"
                && RadioType.Magic(new byte[] { 0x30, 0x26, 0xB2, 0x75 }, 4) == ".wma"
                && RadioType.Magic(new byte[] { 0xFF, 0xF1 }, 2) == ".aac"
                && RadioType.Magic(new byte[] { 0xFF, 0xFB }, 2) == ".mp3"
                && RadioType.Ext("audio/flac", "https://x/a.mp3", new byte[] { (byte)'I', (byte)'D', (byte)'3' }, 3) == ".flac"
                && RadioType.Mime(".opus") == "audio/opus" && RadioType.Fmp4("https://x/a.m4s") && !RadioType.Fmp4("https://x/a.ts");
            chk("radio types: MP3, AAC, FLAC, WAV, WMA, OGG and Opus are recognised, and fMP4 is left to the system player", magic);

            var ts = new RadioTs();
            byte[] packets = RadioTsSample();
            byte[] audio = ts.Push(packets, packets.Length);
            string hello = audio == null ? "" : Encoding.ASCII.GetString(audio);
            byte[] junk = new byte[188];
            chk("radio HLS: MPEG-TS PAT/PMT yields the audio elementary stream, and a non-TS buffer is left alone", hello == "HELLO" && ts.AudioPid == 0x101 && ts.StreamType == 0x0F && ts.Push(junk, junk.Length) == null && new RadioTs().Push(new byte[] { 1, 2, 3, 4 }, 4) == null);

            RadioRelayChecks(chk);
            RadioSessionChecks(chk);
            chk("radio player: session tests leave no session, relay or engine", RadioSession.Alive == 0 && RadioRelay.Alive == 0 && RadioMf.Engines == 0);
            string probeErr;
            bool probe = RadioMf.Probe(out probeErr);
            chk("radio engine: Media Foundation opens an audio engine, accepts a volume and shuts it down" + (probe ? "" : " (" + probeErr + ")"), probe);
            chk("radio engine: the probe leaves no Media Foundation engine behind", RadioMf.Engines == 0);
        }
        catch (Exception ex) { chk("radio engine: unexpected error " + ex.Message, false); }
        finally
        {
            RadioSession.TestFetch = null; RadioSession.TestBytes = null; RadioSession.TestNoAudio = false;
            try { RadioSession.StopAll(); } catch { }
        }
    }
    static void RadioRelayChecks(Action<string, bool> chk)
    {
        RadioRelay a = null, b = null; int port = 0;
        try
        {
            a = RadioRelay.Open(".mp3", "audio/mpeg");
            b = RadioRelay.Open(".aac", "audio/aac");
            port = a.Port;
            byte[] payload = Encoding.ASCII.GetBytes("HELLO-RADIO-BYTES");
            a.Write(payload, payload.Length); a.End();
            int code; string ctype; byte[] body = RadioHttpRead(a.Url, out code, out ctype);
            int bad; string badType; byte[] denied = RadioHttpRead("http://127.0.0.1:" + a.Port.ToString() + "/not-the-token/live.mp3", out bad, out badType);
            bool bodyOk = body.Length == payload.Length; if (bodyOk) { for (int i = 0; i < payload.Length; i++) if (body[i] != payload[i]) bodyOk = false; }
            bool secret = Encoding.ASCII.GetString(denied).IndexOf("HELLO-RADIO") < 0;
            chk("radio relay: 127.0.0.1 serves the bytes on a random path and refuses any other path",
                a.Listening && b.Listening && a.Token != b.Token && a.Token.Length == 32 && a.Url.StartsWith("http://127.0.0.1:") && a.Url.IndexOf("/" + a.Token + "/live.mp3") > 0 && b.Url.IndexOf("/live.aac") > 0
                && RadioRelay.Alive == 2 && code == 200 && ctype == "audio/mpeg" && bodyOk && bad == 404 && denied.Length == 0 && secret);
        }
        catch (Exception ex) { chk("radio relay: unexpected error " + ex.Message, false); }
        finally { if (a != null) a.Stop(); if (b != null) b.Stop(); }
        bool stopped = RadioRelay.Alive == 0;
        if (a != null) { a.Stop(); stopped = stopped && RadioRelay.Alive == 0; }
        chk("radio relay: stop closes the port, a second stop is safe, and no listener is left", stopped && port != 0 && !RadioPortOpen(port));
    }
    static void RadioSessionChecks(Action<string, bool> chk)
    {
        RadioSession s = null; int port = 0;
        try
        {
            var marker = Encoding.ASCII.GetBytes("RADIO-MARKER");
            var data = new byte[32 * 1024];
            data[0] = (byte)'I'; data[1] = (byte)'D'; data[2] = (byte)'3';
            Buffer.BlockCopy(marker, 0, data, 64, marker.Length);
            RadioSession.TestNoAudio = true;
            RadioSession.TestBytes = delegate { return data; };
            RadioSession.TestFetch = delegate (string u) { throw new Exception("network " + u); };
            string state = "";
            s = RadioSession.Start("https://27943.live.streamtheworld.com/KAN_88.mp3", 40, Dispatcher.CurrentDispatcher, delegate (string st) { state = st; });
            var until = DateTime.UtcNow.AddMilliseconds(3000);
            while (DateTime.UtcNow < until && state != "play" && state != "err") PumpW(40);
            bool up = state == "play" && s.RelayUrl != null && s.RelayUrl.StartsWith("http://127.0.0.1:") && s.RelayUrl.IndexOf("/live.mp3") > 0;
            int code = 0; string ctype = ""; byte[] body = new byte[0];
            if (up) { port = new Uri(s.RelayUrl).Port; body = RadioHttpRead(s.RelayUrl, out code, out ctype); }
            s.SetVolume(150); bool hi = s.Volume == 100; s.SetVolume(-4); bool lo = s.Volume == 0;
            bool heard = Encoding.ASCII.GetString(body).IndexOf("RADIO-MARKER") >= 0;
            chk("radio player: a StreamTheWorld-style URL is served from the loopback relay without opening the network, and volume stays inside 0..100", up && code == 200 && heard && hi && lo && RadioSession.Clamp(150) == 100 && RadioSession.Clamp(-4) == 0);
            s.StopWait(); s.StopWait();
            bool gone = RadioSession.Alive == 0 && RadioRelay.Alive == 0 && RadioMf.Engines == 0 && port != 0 && !RadioPortOpen(port);
            chk("radio player: stop joins the worker, closes the relay and leaves nothing running", gone);

            int fetches = 0; string asked = null;
            RadioSession.TestFetch = delegate (string u) { fetches++; asked = u; return "[playlist]\r\nNumberOfEntries=1\r\nFile1=https://stream.example/kan.mp3\r\n"; };
            RadioSession.TestBytes = delegate { return data; };
            RadioSession.TestNoAudio = true;
            string state2 = "";
            s = RadioSession.Start("https://cdn.example/kan.pls", 80, Dispatcher.CurrentDispatcher, delegate (string st) { state2 = st; });
            until = DateTime.UtcNow.AddMilliseconds(3000);
            while (DateTime.UtcNow < until && state2 != "play" && state2 != "err") PumpW(40);
            chk("radio player: a .pls URL is resolved through the test hook and then played from local bytes", fetches == 1 && asked == "https://cdn.example/kan.pls" && state2 == "play" && s.Volume == 80);
        }
        catch (Exception ex) { chk("radio player: unexpected error " + ex.Message, false); }
        finally { if (s != null) try { s.StopWait(); } catch { } RadioSession.TestFetch = null; RadioSession.TestBytes = null; RadioSession.TestNoAudio = false; }
    }
    static byte[] RadioTsSample()
    {
        byte[] pat = RadioTsPad(new byte[] { 0x47, 0x40, 0x00, 0x10, 0x00, 0x00, 0xB0, 0x0D, 0x00, 0x01, 0xC1, 0x00, 0x00, 0x00, 0x01, 0xE1, 0x00 });
        byte[] pmt = RadioTsPad(new byte[] { 0x47, 0x41, 0x00, 0x10, 0x00, 0x02, 0xB0, 0x12, 0x00, 0x01, 0xC1, 0x00, 0x00, 0xE1, 0x00, 0xF0, 0x00, 0x0F, 0xE1, 0x01, 0xF0, 0x00 });
        var audio = new byte[188];
        for (int i = 0; i < audio.Length; i++) audio[i] = 0xFF;
        audio[0] = 0x47; audio[1] = 0x41; audio[2] = 0x01; audio[3] = 0x30; audio[4] = 169;
        byte[] pes = new byte[] { 0x00, 0x00, 0x01, 0xC0, 0x00, 0x00, 0x80, 0x00, 0x00, (byte)'H', (byte)'E', (byte)'L', (byte)'L', (byte)'O' };
        Buffer.BlockCopy(pes, 0, audio, 174, pes.Length);
        var all = new byte[188 * 3];
        Buffer.BlockCopy(pat, 0, all, 0, 188); Buffer.BlockCopy(pmt, 0, all, 188, 188); Buffer.BlockCopy(audio, 0, all, 376, 188);
        return all;
    }
    static byte[] RadioTsPad(byte[] head)
    {
        var p = new byte[188];
        for (int i = 0; i < p.Length; i++) p[i] = 0xFF;
        Buffer.BlockCopy(head, 0, p, 0, head.Length);
        return p;
    }
    static byte[] RadioHttpRead(string url, out int code, out string ctype)
    {
        code = 0; ctype = "";
        var u = new Uri(url);
        using (var c = new TcpClient())
        {
            c.ReceiveTimeout = 1200; c.SendTimeout = 1200;
            c.Connect(u.Host, u.Port);
            var ns = c.GetStream(); ns.ReadTimeout = 1200; ns.WriteTimeout = 1200;
            byte[] req = Encoding.ASCII.GetBytes("GET " + u.PathAndQuery + " HTTP/1.1\r\nHost: 127.0.0.1\r\nConnection: close\r\n\r\n");
            ns.Write(req, 0, req.Length);
            var ms = new MemoryStream(); var buf = new byte[4096];
            while (ms.Length < 256 * 1024)
            {
                int n; try { n = ns.Read(buf, 0, buf.Length); } catch { break; }
                if (n <= 0) break; ms.Write(buf, 0, n);
            }
            byte[] all = ms.ToArray(); int split = -1;
            for (int i = 0; i + 3 < all.Length; i++) if (all[i] == '\r' && all[i + 1] == '\n' && all[i + 2] == '\r' && all[i + 3] == '\n') { split = i; break; }
            if (split < 0) return new byte[0];
            string head = Encoding.ASCII.GetString(all, 0, split);
            string[] lines = head.Split('\n');
            if (lines.Length > 0) { var sp = lines[0].Trim().Split(' '); if (sp.Length >= 2) int.TryParse(sp[1], out code); }
            foreach (var line in lines) { string t = line.Trim(); if (t.StartsWith("Content-Type:", StringComparison.OrdinalIgnoreCase)) ctype = t.Substring(13).Trim(); }
            int at = split + 4; var body = new byte[all.Length - at]; if (body.Length > 0) Buffer.BlockCopy(all, at, body, 0, body.Length); return body;
        }
    }
    static bool RadioPortOpen(int port)
    {
        TcpClient c = null;
        try
        {
            c = new TcpClient();
            var ar = c.BeginConnect(IPAddress.Loopback, port, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(400)) return false;
            c.EndConnect(ar); return c.Connected;
        }
        catch { return false; }
        finally { if (c != null) try { c.Close(); } catch { } }
    }
    static T FindFirst<T>(DependencyObject d) where T : DependencyObject
    {
        if (d == null) return null; if (d is T) return (T)d;
        int n = 0; try { n = VisualTreeHelper.GetChildrenCount(d); } catch { }
        for (int i = 0; i < n; i++) { var r = FindFirst<T>(VisualTreeHelper.GetChild(d, i)); if (r != null) return r; }
        if (n == 0) foreach (var c in LogicalTreeHelper.GetChildren(d)) { var dc = c as DependencyObject; if (dc != null) { var r = FindFirst<T>(dc); if (r != null) return r; } }
        return null;
    }
    static void KvT(List<byte> b, string s) { b.AddRange(System.Text.Encoding.UTF8.GetBytes(s)); b.Add(0); }
    static void KvN(List<byte> b, string k) { b.Add(0); KvT(b, k); }
    static void KvI(List<byte> b, string k, int v) { b.Add(2); KvT(b, k); b.AddRange(BitConverter.GetBytes(v)); }
    static void KvS(List<byte> b, string k, string v) { b.Add(1); KvT(b, k); KvT(b, v); }
    static HashSet<string> Texts9(DependencyObject d)
    {
        var r = new HashSet<string>(); var seen = new HashSet<DependencyObject>(); var st = new Stack<DependencyObject>(); st.Push(d);
        while (st.Count > 0)
        {
            var x = st.Pop(); if (x == null || !seen.Add(x)) continue;
            var tb = x as TextBlock; if (tb != null && !string.IsNullOrEmpty(tb.Text)) r.Add(tb.Text);
            var cc = x as ContentControl; if (cc != null && cc.Content is string) r.Add((string)cc.Content);
            int n = 0; try { n = (x is Visual) ? VisualTreeHelper.GetChildrenCount(x) : 0; } catch { }
            for (int i = 0; i < n; i++) st.Push(VisualTreeHelper.GetChild(x, i));
            foreach (var c in LogicalTreeHelper.GetChildren(x)) { var dc = c as DependencyObject; if (dc != null) st.Push(dc); }
        }
        return r;
    }
    static bool HasText(DependencyObject d, string part)
    {
        if (string.IsNullOrEmpty(part)) return false;
        foreach (var t in Texts9(d)) if (t != null && t.IndexOf(part, StringComparison.Ordinal) >= 0) return true;
        return false;
    }
    static void ShowOff(Window w, double x, double y)
    {
        w.ShowActivated = false; w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = x; w.Top = y; w.Show(); w.Left = x; w.Top = y;
    }
    static bool HasTip(DependencyObject d, string tip)
    {
        var seen = new HashSet<DependencyObject>(); var st = new Stack<DependencyObject>(); st.Push(d);
        while (st.Count > 0)
        {
            var x = st.Pop(); if (x == null || !seen.Add(x)) continue;
            var fe = x as FrameworkElement; if (fe != null && fe.ToolTip is string && (string)fe.ToolTip == tip) return true;
            int n = 0; try { n = (x is Visual) ? VisualTreeHelper.GetChildrenCount(x) : 0; } catch { }
            for (int i = 0; i < n; i++) st.Push(VisualTreeHelper.GetChild(x, i));
            foreach (var c in LogicalTreeHelper.GetChildren(x)) { var dc = c as DependencyObject; if (dc != null) st.Push(dc); }
        }
        return false;
    }
    static bool LtrText(DependencyObject d, string text)
    {
        var seen = new HashSet<DependencyObject>(); var st = new Stack<DependencyObject>(); st.Push(d);
        while (st.Count > 0)
        {
            var x = st.Pop(); if (x == null || !seen.Add(x)) continue;
            var tb = x as TextBlock; if (tb != null && tb.Text == text && tb.FlowDirection == FlowDirection.LeftToRight) return true;
            int n = 0; try { n = (x is Visual) ? VisualTreeHelper.GetChildrenCount(x) : 0; } catch { }
            for (int i = 0; i < n; i++) st.Push(VisualTreeHelper.GetChild(x, i));
            foreach (var c in LogicalTreeHelper.GetChildren(x)) { var dc = c as DependencyObject; if (dc != null) st.Push(dc); }
        }
        return false;
    }
    static bool LtrTime(DependencyObject d)
    {
        var seen = new HashSet<DependencyObject>(); var st = new Stack<DependencyObject>(); st.Push(d);
        while (st.Count > 0)
        {
            var x = st.Pop(); if (x == null || !seen.Add(x)) continue;
            var tb = x as TextBlock;
            if (tb != null && tb.FlowDirection == FlowDirection.LeftToRight && tb.Text != null && tb.Text.Length >= 4 && tb.Text.IndexOf(':') > 0)
            {
                bool digits = true;
                for (int i = 0; i < tb.Text.Length; i++) { char ch = tb.Text[i]; if (ch != ':' && (ch < '0' || ch > '9')) { digits = false; break; } }
                if (digits) return true;
            }
            int n = 0; try { n = (x is Visual) ? VisualTreeHelper.GetChildrenCount(x) : 0; } catch { }
            for (int i = 0; i < n; i++) st.Push(VisualTreeHelper.GetChild(x, i));
            foreach (var c in LogicalTreeHelper.GetChildren(x)) { var dc = c as DependencyObject; if (dc != null) st.Push(dc); }
        }
        return false;
    }
    static List<FrameworkElement> Tagged(DependencyObject d, Func<string, bool> want)
    {
        var r = new List<FrameworkElement>(); var seen = new HashSet<DependencyObject>(); var st = new Stack<DependencyObject>(); st.Push(d);
        while (st.Count > 0)
        {
            var x = st.Pop(); if (x == null || !seen.Add(x)) continue;
            var fe = x as FrameworkElement; if (fe != null && fe.Tag is string && want((string)fe.Tag)) r.Add(fe);
            int n = 0; try { n = (x is Visual) ? VisualTreeHelper.GetChildrenCount(x) : 0; } catch { }
            for (int i = 0; i < n; i++) st.Push(VisualTreeHelper.GetChild(x, i));
            foreach (var c in LogicalTreeHelper.GetChildren(x)) { var dc = c as DependencyObject; if (dc != null) st.Push(dc); }
        }
        return r;
    }
}
