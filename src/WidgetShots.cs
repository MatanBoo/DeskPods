using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// v0.13.1 --officialshots <outdir>: real screenshots of every official widget for its store page, drawn off-screen with demo data
// (no personal data: made-up prices, a sample city, a sample song, sample notes). They are built into DeskPods.exe (store.<kind>.png).
static class OfficialShots
{
    static void Pump(int ms)
    {
        var end = DateTime.UtcNow.AddMilliseconds(ms);
        while (DateTime.UtcNow < end) { var f = new System.Windows.Threading.DispatcherFrame(); System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => f.Continue = false)); System.Windows.Threading.Dispatcher.PushFrame(f); System.Threading.Thread.Sleep(15); }
    }
    static Quote Q(string sym, string name, double price, double pct, string cur)
    {
        var rnd = new Random(sym.GetHashCode()); var sp = new double[40]; double v = price / (1 + pct / 100);
        for (int i = 0; i < sp.Length; i++) { v += (price - v) / (sp.Length - i) + (rnd.NextDouble() - 0.5) * price * 0.004; sp[i] = v; } sp[sp.Length - 1] = price;
        return new Quote { Sym = sym, Name = name, Cur = cur, Type = "EQUITY", Exch = "NMS", Price = price, Prev = price / (1 + pct / 100), Pct = pct, Time = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds, Spark = sp, State = "live" };
    }
    // every text a rendered widget shows (TextBlocks, tooltips, button captions)
    public static IEnumerable<string> AllTexts(DependencyObject d)
    {
        var tb = d as TextBlock; if (tb != null && !string.IsNullOrWhiteSpace(tb.Text)) yield return tb.Text;
        var fe = d as FrameworkElement; if (fe != null && fe.ToolTip is string) yield return (string)fe.ToolTip;
        var cc = d as ContentControl; if (cc != null && cc.Content is string) yield return (string)cc.Content;
        int n = 0; try { n = VisualTreeHelper.GetChildrenCount(d); } catch { }
        for (int i = 0; i < n; i++) foreach (var x in AllTexts(VisualTreeHelper.GetChild(d, i))) yield return x;
    }
    public static int Cli(string[] a)
    {
        string outDir = a.Length > 1 ? a[1] : Path.Combine(Path.GetTempPath(), "dp-officialshots"); Directory.CreateDirectory(outDir);
        string work = Path.Combine(Path.GetTempPath(), "dp-officialshots-work"); Directory.CreateDirectory(work);
        var log = new List<string>(); int made = 0; var texts = new List<string>();
        string lang = a.Length > 2 ? a[2] : "en"; string pre = a.Length > 2 ? lang + "-" : "";   // v0.13.4 any app language (+ a folder of community widget.json files)
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += (s, e) =>
        {
            try
            {
                L.Apply(lang);
                WidgetStore.PathOverride = Path.Combine(work, "widgets.json"); try { File.Delete(WidgetStore.PathOverride); } catch { }
                ListenLog.PathOverride = Path.Combine(work, "listening.tsv");
                DeskCard.NoPlace = true; DeskCard.Demo = true;
                // demo data
                foreach (var q in new[] { Q("AAPL", "Apple", 231.42, 1.24, "USD"), Q("NVDA", "NVIDIA", 142.87, 2.91, "USD"), Q("MSFT", "Microsoft", 447.10, -0.38, "USD"), Q("BTC-USD", "Bitcoin", 98250, 3.4, "USD"), Q("SPY", "S&P 500 ETF", 601.35, 0.52, "USD") }) Market.PutDemo(q);
                var days = new List<WxDay>(); int[] codes = { 1, 2, 3, 61, 0 };
                for (int i = 0; i < 5; i++) days.Add(new WxDay { Date = DateTime.Today.AddDays(i), Code = codes[i], Max = 21 + i % 3, Min = 13 + i % 2 });
                WeatherWidget.DemoData = new WxData { City = "Sample City", Temp = 19, Feels = 18, Hum = 62, Wind = 11, Code = 1, Day = true, Days = days, Got = DateTime.Now };
                MusicWidget.DemoSnap = new MediaSnap { Has = true, Playing = true, Title = "Sample Song", Artist = "Demo Artist", Album = "Demo Album", App = "Spotify", Key = "demo" };
                var plays = new List<ListenPlay>(); var songs = new[] { new[] { "Sample Song", "Demo Artist" }, new[] { "Night Drive", "The Examples" }, new[] { "Blue Hour", "Demo Artist" }, new[] { "Paper Planes", "Placeholder" }, new[] { "Echoes", "The Examples" } };
                for (int i = 0; i < 46; i++) { var sg = songs[(i * 7) % 5 == 4 && i % 3 == 0 ? 4 : (i % 9 < 4 ? 0 : i % 9 < 7 ? 1 : (i % 2 == 0 ? 2 : 3))]; plays.Add(new ListenPlay { At = DateTime.Now.AddHours(-i * 3.1), Song = sg[0], Artist = sg[1], Album = "Demo Album", App = "Spotify", Sec = 150 + (i * 37) % 120 }); }
                File.WriteAllLines(ListenLog.PathOverride, plays.Select(ListenLog.Line), new System.Text.UTF8Encoding(false));
                var cfg = new WidgetsCfg(); cfg.watch = new List<string> { "AAPL", "NVDA", "MSFT", "BTC-USD", "SPY" };
                var shots = new List<Tuple<string, string, Action<WCfg>>>
                {
                    Tuple.Create<string, string, Action<WCfg>>("stocks", "", w => { w.rows = 5; }),
                    Tuple.Create<string, string, Action<WCfg>>("music", "", w => { w.orient = "h"; }),
                    Tuple.Create<string, string, Action<WCfg>>("clock", "", w => { w.design = "digital"; }),
                    Tuple.Create<string, string, Action<WCfg>>("clock", "-2", w => { w.design = "analog"; w.style = "light"; }),
                    Tuple.Create<string, string, Action<WCfg>>("weather", "", w => { w.orient = "h"; w.city = "Sample City"; }),
                    Tuple.Create<string, string, Action<WCfg>>("perf", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("note", "", w => { w.text = "Buy milk\nCall the dentist at 10:00\nFinish the slides"; }),
                    Tuple.Create<string, string, Action<WCfg>>("note", "-2", w => { w.text = "Ideas for the weekend:\n- Bike ride\n- Board games night"; w.color = "yellow"; }),
                    Tuple.Create<string, string, Action<WCfg>>("timer", "", w => { w.pomodoro = true; w.minutes = 25; }),
                    Tuple.Create<string, string, Action<WCfg>>("calendar", "", w => { w.holidays = "jewish,christian,islamic,intl,mine"; }),   // screenshots only: show the holidays
                    Tuple.Create<string, string, Action<WCfg>>("calendar", "-2", w => { w.week = true; w.style = "light"; w.holidays = "jewish,christian,islamic,intl,mine"; }),
                    Tuple.Create<string, string, Action<WCfg>>("listen", "", w => { w.period = "all"; }),
                    Tuple.Create<string, string, Action<WCfg>>("worldclock", "", w => { w.cities = new List<string> { "tel-aviv", "new-york", "tokyo", "london" }; }),
                    Tuple.Create<string, string, Action<WCfg>>("cammic", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("steam", "", w => { w.orient = "h"; }),
                    Tuple.Create<string, string, Action<WCfg>>("ping", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("downloads", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("battery", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("capture", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("alerts", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("water", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("daily", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("habits", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("radio", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("news", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("cooking", "", w => { }),
                    Tuple.Create<string, string, Action<WCfg>>("discord", "", w => { }),
                };
                var cws = new List<Tuple<string, CwPackage>>();
                if (a.Length > 3 && Directory.Exists(a[3]))
                    foreach (var wf in Directory.GetFiles(a[3], "widget.json", SearchOption.AllDirectories)) { List<string> er; var pk = CwPackage.Parse(File.ReadAllText(wf), out er); if (pk != null) cws.Add(Tuple.Create(pk.Id, pk)); else log.Add("FAIL parse " + wf + ": " + string.Join("; ", er)); }
                foreach (var cw in cws) { var c0 = cw; shots.Add(Tuple.Create<string, string, Action<WCfg>>("cw:" + c0.Item1, "", w => { })); }
                foreach (var sh in shots)
                {
                    try
                    {
                        var wc = new WCfg { on = true, added = true }; WidgetStore.FixOne(wc); wc.style = "dark"; wc.opacity = 100; wc.scale = 100; sh.Item3(wc); WidgetStore.FixOne(wc);
                        DeskCard dw = sh.Item1.StartsWith("cw:") ? (DeskCard)new CommunityWidget(sh.Item1.Substring(3), cws.First(x => "cw:" + x.Item1 == sh.Item1).Item2, wc) : WidgetHost.MakeForTest(sh.Item1, wc); dw.FlowDirection = FlowDirection.LeftToRight;
                        dw.Apply(wc); dw.Refresh(cfg); dw.Left = -30000; dw.Top = -30000; dw.ShowActivated = false; dw.Show(); dw.Left = -30000; dw.FlowDirection = FlowDirection.LeftToRight;
                        Pump(sh.Item1 == "perf" ? 4500 : 900);
                        var fe = (FrameworkElement)dw.Content; fe.UpdateLayout();
                        foreach (var t in AllTexts(fe)) texts.Add(sh.Item1 + sh.Item2 + "\t" + t.Replace("\n", " ").Replace("\t", " "));
                        int pw = (int)Math.Ceiling(fe.ActualWidth * 2), ph = (int)Math.Ceiling(fe.ActualHeight * 2);
                        // the widget on a soft desktop-like background, so glass and light styles read well
                        var dv = new DrawingVisual(); int pad = 48;
                        using (var dc = dv.RenderOpen())
                        {
                            dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x1D, 0x3B, 0x6E), Color.FromRgb(0x6A, 0x2C, 0x70), 35), null, new Rect(0, 0, (pw + pad * 2) / 2.0, (ph + pad * 2) / 2.0));
                            dc.DrawRectangle(new VisualBrush(fe), null, new Rect(pad / 2.0, pad / 2.0, fe.ActualWidth, fe.ActualHeight));
                        }
                        var rtb = new RenderTargetBitmap(pw + pad * 2, ph + pad * 2, 192, 192, PixelFormats.Pbgra32); rtb.Render(dv);
                        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
                        using (var fs = File.Create(Path.Combine(outDir, pre + "store." + sh.Item1.Replace(":", "_") + sh.Item2 + ".png"))) enc.Save(fs);
                        dw.Stop(); dw.Close(); made++; log.Add("shot " + sh.Item1 + sh.Item2 + " " + pw + "x" + ph);
                    }
                    catch (Exception ex) { log.Add("FAIL " + sh.Item1 + sh.Item2 + ": " + ex.Message); }
                }
            }
            catch (Exception ex) { log.Add("FAIL " + ex); }
            finally { File.WriteAllLines(Path.Combine(outDir, pre + "shots.log"), log); File.WriteAllLines(Path.Combine(outDir, pre + "texts.tsv"), texts, new System.Text.UTF8Encoding(false)); app.Shutdown(made >= 13 ? 0 : 1); }
        };
        return app.Run();
    }

    // --storeshots <outdir> [lang]: the "My widgets" page, the store and two details pages, drawn off-screen with a throwaway widget setup
    public static int StoreCli(string[] a)
    {
        string outDir = a.Length > 1 ? a[1] : Path.Combine(Path.GetTempPath(), "dp-storeshots"); Directory.CreateDirectory(outDir);
        string lang = a.Length > 2 ? a[2] : "he";
        string work = Path.Combine(Path.GetTempPath(), "dp-storeshots-work-" + lang); Directory.CreateDirectory(work);
        var log = new List<string>(); int made = 0;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += (s, e) =>
        {
            ManagerWindow mw = null;
            try
            {
                L.Apply(lang);
                WidgetStore.PathOverride = Path.Combine(work, "widgets.json"); try { File.Delete(WidgetStore.PathOverride); } catch { }
                CommunityStore.DirOverride = Path.Combine(work, "community"); StoreMedia.DirOverride = Path.Combine(work, "media"); StarCache.PathOverride = Path.Combine(work, "stars.json");
                OfficialInfo.ShotDirOverride = Path.Combine(work, "shots");
                DeskCard.NoPlace = true;
                WidgetStore.Update(c => { foreach (var k in new[] { "stocks", "music", "clock", "weather", "perf", "note" }) { var w = c.Get(k); w.added = true; w.on = k != "weather"; } c.communityWarnSkip = true; NoteWidget.Add(c, c.note, false, 0, 0); });
                mw = new ManagerWindow(true); mw.ShowActivated = false; mw.Width = 1280; mw.Height = 860; mw.Left = -30000; mw.Top = 0; mw.Show(); mw.Left = -30000;
                Action<string, string, int> shot = (page, name, wait) =>
                {
                    mw.OpenWidget(page); var end = DateTime.UtcNow.AddMilliseconds(wait);
                    while (DateTime.UtcNow < end) { var f = new System.Windows.Threading.DispatcherFrame(); System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => f.Continue = false)); System.Windows.Threading.Dispatcher.PushFrame(f); System.Threading.Thread.Sleep(20); }
                    if (page == "store")
                    {   // again, now with the catalog + stars loaded, then give the card screenshots time to load
                        mw.OpenWidget(page); var end2 = DateTime.UtcNow.AddMilliseconds(3000);
                        while (DateTime.UtcNow < end2) { var f2 = new System.Windows.Threading.DispatcherFrame(); System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => f2.Continue = false)); System.Windows.Threading.Dispatcher.PushFrame(f2); System.Threading.Thread.Sleep(20); }
                    }
                    mw.UpdateLayout(); var fe = (FrameworkElement)mw.Content; fe.UpdateLayout();
                    var rtb = new RenderTargetBitmap((int)Math.Ceiling(fe.ActualWidth), (int)Math.Ceiling(fe.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                    var dv = new DrawingVisual(); using (var dc = dv.RenderOpen()) { dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x24)), null, new Rect(0, 0, fe.ActualWidth, fe.ActualHeight)); dc.DrawRectangle(new VisualBrush(fe), null, new Rect(0, 0, fe.ActualWidth, fe.ActualHeight)); }
                    rtb.Render(dv); var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
                    using (var fs = File.Create(Path.Combine(outDir, lang + "-" + name + ".png"))) enc.Save(fs);
                    made++; log.Add("shot " + name);
                };
                shot("mine", "1-my-widgets", 800);
                shot("store", "2-store", 9000);
                shot("store:clock", "3-details-clock", 2500);
                shot("store:cw:matanboo.world-clocks", "4-details-community", 4000);
                shot("note", "5-notes-settings", 600);
            }
            catch (Exception ex) { log.Add("FAIL " + ex); }
            finally { try { if (mw != null) mw.Close(); } catch { } File.WriteAllLines(Path.Combine(outDir, lang + "-shots.log"), log); app.Shutdown(made == 5 ? 0 : 1); }
        };
        return app.Run();
    }
}
