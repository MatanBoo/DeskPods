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
            chk("stocks: change % text", Market.Pct(1.234) == "+1.23%" && Market.Pct(-2) == "\u22122.00%");

            string wx = "{\"current\":{\"temperature_2m\":21.4,\"apparent_temperature\":20,\"relative_humidity_2m\":55,\"weather_code\":3,\"is_day\":0,\"wind_speed_10m\":12},\"daily\":{\"time\":[\"2026-12-15\",\"2026-12-16\"],\"weather_code\":[3,61],\"temperature_2m_max\":[22,19],\"temperature_2m_min\":[12,11]}}";
            var w = Weather.Parse(wx);
            chk("weather: current weather and the next days are read", Math.Abs(w.Temp - 21.4) < 1e-9 && w.Code == 3 && !w.Day && w.Days.Count == 2 && w.Days[1].Code == 61 && w.Days[1].Max == 19);
            bool threw = false; try { Weather.Parse("{}"); } catch { threw = true; }
            chk("weather: an empty answer is an error, never a fake 0°", threw);
            var geo = Weather.ParseGeo("{\"results\":[{\"name\":\"Tel Aviv\",\"admin1\":\"Tel Aviv\",\"country\":\"Israel\",\"latitude\":32.08,\"longitude\":34.78}]}");
            chk("weather: city search results are read", geo.Count == 1 && geo[0].Name == "Tel Aviv" && Math.Abs(geo[0].Lat - 32.08) < 1e-9);
            chk("weather: every weather code has a text", new[] { 0, 1, 2, 3, 45, 51, 61, 71, 80, 95 }.All(c => !string.IsNullOrEmpty(Weather.Text(c))));

            var tr = (Dictionary<string, string[]>)typeof(L).GetField("Tr", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
            var miss = WidgetLang.KeysForTest.Where(k => { string[] v; return !(tr.TryGetValue(k, out v) && v.Length == 8 && v.All(x => !string.IsNullOrEmpty(x))); }).ToList();
            chk("widgets: all widget texts exist in all 9 languages" + (miss.Count > 0 ? " (missing: " + string.Join(" | ", miss.Take(3)) + ")" : ""), miss.Count == 0 && WidgetLang.KeysForTest.Length > 50);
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
