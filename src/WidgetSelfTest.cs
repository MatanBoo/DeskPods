using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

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
            var d = WidgetStore.Load();
            chk("widgets: everything is OFF by default (nothing runs, nothing goes online)", !d.stocks.on && !d.music.on && !d.clock.on && !d.weather.on && d.pins.Count == 0);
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
            chk("more widgets: PC performance, note, timer and calendar exist and are OFF by default", WidgetStore.Kinds.Length == 9 && !d.perf.on && !d.note.on && !d.timer.on && !d.calendar.on && d.timer.minutes == 25 && d.calendar.hebrew);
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
            bool more = true; string whyM = ""; bool npM = DeskCard.NoPlace; DeskCard.NoPlace = true;
            try
            {
                foreach (var k in new[] { "perf", "note", "timer", "calendar", "listen" })
                {
                    var wc = new WCfg { on = true }; DeskCard dw = k == "perf" ? (DeskCard)new PerfWidget(wc) : k == "note" ? (DeskCard)new NoteWidget(wc) : k == "timer" ? (DeskCard)new TimerWidget(wc) : k == "listen" ? (DeskCard)new ListenWidget(wc) : new CalendarWidget(wc);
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
            ManagerWindow mw = null; string pageErr = ""; int pages = 0;
            try
            {
                mw = new ManagerWindow(true); mw.ShowActivated = false; mw.Left = -20000; mw.Top = 0; mw.Show(); mw.UpdateLayout(); PumpW(60);
                foreach (var k in WidgetStore.Kinds) { mw.OpenWidget(k); mw.UpdateLayout(); PumpW(40); pages++; }
            }
            catch (Exception ex) { pageErr = " (" + ex.GetType().Name + ": " + ex.Message + ")"; }
            finally { try { if (mw != null) mw.Close(); } catch { } }
            chk("widgets: every widget's page opens in the DeskPods window (on / off, style, position, options)" + pageErr, pageErr == "" && pages == WidgetStore.Kinds.Length);
        }
        catch (Exception ex) { chk("widgets: unexpected error " + ex, false); }
        finally { WidgetStore.PathOverride = old; }
    }
}
