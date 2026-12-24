using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;

// v0.14.0 self-test: the twelve new widgets, the "created by the developer" badge and the version picker.
// Everything runs on made-up data through the Test* hooks: nothing is pinged, downloaded, captured, played or installed.
static class V14SelfTest
{
    public static readonly string[] New = { "ping", "downloads", "battery", "capture", "alerts", "water", "daily", "habits", "radio", "news", "cooking", "discord" };
    static void Pump(int ms)
    {
        var end = DateTime.Now.AddMilliseconds(ms);
        while (DateTime.Now < end) { var f = new System.Windows.Threading.DispatcherFrame(); System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => f.Continue = false)); System.Windows.Threading.Dispatcher.PushFrame(f); System.Threading.Thread.Sleep(5); }
    }
    static List<FrameworkElement> Tagged(DependencyObject d, Func<string, bool> ok)
    {
        var r = new List<FrameworkElement>(); var fe = d as FrameworkElement; if (fe != null && fe.Tag is string && ok((string)fe.Tag)) r.Add(fe);
        int n = 0; try { n = VisualTreeHelper.GetChildrenCount(d); } catch { }
        for (int i = 0; i < n; i++) r.AddRange(Tagged(VisualTreeHelper.GetChild(d, i), ok));
        return r;
    }
    static bool Has(List<string> t, string heKey) { string v = L.T(heKey); return t.Any(x => x.Contains(v)); }
    // en, ru, ar, es, fr, de, pt, zh — the exact "created by the developer" wording
    static bool Words(string he, params string[] rest)
    {
        if (rest == null || rest.Length != 8 || L.In("he", he) != he) return false;
        for (int i = 0; i < rest.Length; i++) if (L.In(L.Codes[i + 1], he) != rest[i]) return false;
        return true;
    }
    static V14Card Make(string k, WCfg c) { var w = (V14Card)WidgetHost.MakeForTest(k, c); w.Apply(c); return w; }
    static void Done(V14Card w) { try { w.Stop(); w.Close(); } catch { } }

    public static void Run(Action<string, bool> chk, string tmp)
    {
        bool np = DeskCard.NoPlace; DeskCard.NoPlace = true;
        string wpo = WidgetStore.PathOverride; WidgetStore.PathOverride = Path.Combine(tmp, "widgets-v14-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".json");
        try { RunAll(chk, tmp); }
        finally
        {
            NetProbe.TestPing = null; NetProbe.TestInfo = null; DlFolder.DirOverride = null; DlFolder.TestReveal = null; Batteries.TestRead = null; ScreenCap.DirOverride = null; ScreenCap.TestShot = null; ScreenCap.TestLaunch = null;
            Oref.TestFetch = null; AlertDir.TestCountry = null; AlertDir.TestGet = null; AlertDir.TestGet2 = null; RadioDir.TestGet = null; RadioWidget.TestPlay = null; RadioSession.TestFetch = null; RadioSession.TestBytes = null; RadioSession.TestNoAudio = false; News.TestGet = null; News.TestOpen = null; CookingWidget.TestBeep = null; DiscordInfo.TestRunning = null; DiscordInfo.TestGet = null; PrivacyUse.TestUse = null;
            VersionList.TestJson = null; VersionList.DirOverride = null; ManagerWindow.TestAsk = null; ManagerWindow.TestInstall = null;
            WidgetStore.PathOverride = wpo; DeskCard.NoPlace = np;
        }
    }
    static void RunAll(Action<string, bool> chk, string tmp)
    {
        var d = new WidgetsCfg();
        chk("v0.14 widgets: the 12 new widgets exist, are OFF and not added by default, with a name, an icon and a description",
            WidgetStore.Kinds.Length == 24 && New.All(k => WidgetStore.Kinds.Contains(k) && d.Get(k) != null && !d.Get(k).on && !d.Get(k).added && WidgetStore.GlyphOf(k) != "\uE71D" && WidgetStore.NameOf(k) != k && ManagerWindow.DescOf(k).Length > 20 && ManagerWindow.DescOf(k) != ManagerWindow.DescOf("weather"))
            && L.In("en", "פינג ורשת") == "Ping & network" && L.In("en", "התרעות חירום") == "Emergency alerts" && L.In("en", "סטטוס Discord") == "Discord status");
        // badges
        var off = StoreQuery.Official(d);
        chk("badges: new widgets (the 12 + camera / mic + Steam) are only 'created by the developer', not recommended and not verified; older widgets keep their badges; Discord is listed with none of those badges",
            WidgetStore.CreatorOnly.Length == 14 && WidgetStore.CreatorOnly.Contains("cammic") && WidgetStore.CreatorOnly.Contains("steam") && New.All(k => WidgetStore.CreatorOnly.Contains(k))
            && off.Where(x => WidgetStore.CreatorOnly.Contains(x.Key) && !WidgetStore.HidesDeveloperBadge(x.Key)).All(x => x.ByDeveloper && !x.Verified && !x.Recommended)
            && off.First(x => x.Key == "clock").Verified && off.First(x => x.Key == "clock").Recommended && off.First(x => x.Key == "clock").ByDeveloper
            && off.First(x => x.Key == "note").Verified && !off.First(x => x.Key == "note").Recommended && off.First(x => x.Key == "note").ByDeveloper
            && off.First(x => x.Key == "ping").ByDeveloper && !off.First(x => x.Key == "ping").Verified && !off.First(x => x.Key == "ping").Recommended
            && WidgetStore.HidesDeveloperBadge("discord") && WidgetStore.NoDeveloperBadge.SequenceEqual(new[] { "discord" })
            && !off.First(x => x.Key == "discord").ByDeveloper && !off.First(x => x.Key == "discord").Recommended && !off.First(x => x.Key == "discord").Verified
            && off.Where(x => x.Key != "discord").All(x => x.ByDeveloper)
            && ManagerWindow.BadgeTips[1] == "נוצר על ידי המפתח" && L.In("en", "נוצר על ידי המפתח") == "Created by the developer" && ManagerWindow.CreatorLine().Contains(L.T("נוצר על ידי המפתח")));
        string eD = "";
        try
        {
            if (!WidgetStore.Kinds.Contains("discord") || !StoreQuery.Official(d).Any(x => x.Key == "discord" && x.Official)) eD += " catalog";
            var blank = new WidgetsCfg(); WidgetStore.ApplyFreshDefaults(blank);
            if (blank.discord == null || blank.discord.on || blank.discord.added || Array.IndexOf(WidgetStore.DefaultAdded, "discord") >= 0 || Array.IndexOf(WidgetStore.DefaultOn, "discord") >= 0 || !blank.clock.on || !blank.calendar.on) eD += " defaults";
            string wf = Path.Combine(tmp, "discord-defaults-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".json");
            string prev = WidgetStore.PathOverride; WidgetStore.PathOverride = wf;
            try
            {
                if (File.Exists(wf)) File.Delete(wf);
                var first = WidgetStore.Load();
                if (first.discord.on || first.discord.added || !first.clock.on || !WidgetStore.Kinds.Contains("discord")) eD += " fresh";
                WidgetStore.Update(c => { c.discord.added = false; c.discord.on = false; });
                WidgetStore.EnsureFreshDefaults();
                var stayed = WidgetStore.Load();
                if (stayed.discord.on || stayed.discord.added) eD += " kept-off";
                WidgetStore.Update(c => { c.discord.added = true; c.discord.on = true; });
                WidgetStore.DeleteBuiltin("discord");
                var reset = WidgetStore.Load();
                if (reset.discord.on || reset.discord.added || !reset.clock.on) eD += " reset";
                try { File.Delete(wf); } catch { }
                var again = WidgetStore.Load();
                var againItem = StoreQuery.Official(again).First(x => x.Key == "discord");
                if (again.discord.on || again.discord.added || !again.clock.on || againItem.On || againItem.Added || againItem.ByDeveloper || againItem.Recommended || againItem.Verified) eD += " relaunch";
            }
            finally { WidgetStore.PathOverride = prev; }
            var cat = StoreQuery.Official(new WidgetsCfg());
            if (cat.Count(x => x.Key == "discord") != 1) eD += " listed";
            var devOnly = StoreQuery.Filter(cat, "official", new[] { "developer" });
            if (devOnly.Any(x => x.Key == "discord") || !devOnly.Any(x => x.Key == "ping") || !devOnly.Any(x => x.Key == "clock") || !devOnly.Any(x => x.Key == "note")) eD += " chip";
            if (!StoreQuery.Filter(cat, "official", null).Any(x => x.Key == "discord")) eD += " filter";
            if (cat.Where(x => x.Key != "discord").Any(x => !x.ByDeveloper)) eD += " others";
        }
        catch (Exception ex) { eD += " " + ex.GetType().Name + ": " + ex.Message; }
        chk("Discord: stays in the Widget Store, is not enabled on a fresh install, first launch or widget reset, and shows no developer badge while every other built-in widget still does" + eD, eD == "");
        chk("badges: 'Created by the developer' exists in all 9 languages (tooltip, filter and what's new)",
            Words("נוצר על ידי המפתח", "Created by the developer", "Создано разработчиком", "من إنشاء المطوّر", "Creado por el desarrollador", "Créé par le développeur", "Vom Entwickler erstellt", "Criado pelo desenvolvedor", "由开发者创建")
            && Words("נוצרו על ידי המפתח", "Created by the developer", "Созданные разработчиком", "من إنشاء المطوّر", "Creados por el desarrollador", "Créés par le développeur", "Vom Entwickler erstellt", "Criados pelo desenvolvedor", "由开发者创建")
            && Words("ווידג'טים חדשים מסומנים \"נוצר על ידי המפתח\" עד שייבדקו לעומק.", "New widgets are marked \"Created by the developer\" until they are fully tested.", "Новые виджеты помечены «Создано разработчиком», пока их полностью не проверят.", "الأدوات الجديدة مُعلَّمة بـ«من إنشاء المطوّر» حتى تُختبر بالكامل.", "Los widgets nuevos llevan la marca \"Creado por el desarrollador\" hasta que se prueben a fondo.", "Les nouveaux widgets portent la mention « Créé par le développeur » jusqu'à ce qu'ils soient entièrement testés.", "Neue Widgets sind mit „Vom Entwickler erstellt“ markiert, bis sie gründlich getestet sind.", "Widgets novos são marcados como \"Criado pelo desenvolvedor\" até serem totalmente testados.", "新小组件在全面测试前标为“由开发者创建”。"));
        int miss = 0; foreach (var k in V14Lang.KeysForTest) foreach (var c in L.Codes) { string v = L.In(c, k); if (string.IsNullOrEmpty(v) || (c != "he" && v == k)) miss++; }
        chk("v0.14 i18n: every new text (12 widgets, version picker, badge, what's new) in all 9 languages (missing " + miss + ")", miss == 0 && V14Lang.KeysForTest.Length > 140 && L.In("en", "הגרסה העדכנית ביותר") == "the newest version" && L.In("zh", "רדיו") == "收音机");

        // 1. ping
        string e1 = "";
        try
        {
            double avg; int loss; NetProbe.Stats(new List<long> { 10, -1, 30 }, out avg, out loss);
            if (avg != 20 || loss != 33 || NetProbe.Rate(2.5 * 1024 * 1024) != "2.5 MB/s" || NetProbe.Rate(512) != "512 B/s" || NetProbe.Link(866000000) != "866 Mbps" || !NetProbe.HostRx.IsMatch("1.1.1.1") || NetProbe.HostRx.IsMatch("a b")) e1 += " stats";
            long ms = 23; string pinged = null; NetProbe.TestPing = h => { pinged = h; return ms; }; long rx = 1000;
            NetProbe.TestInfo = () => { rx += 2000000; return new NetInfo { Up = true, Kind = "wifi", Speed = 866000000, Rx = rx, Tx = 5000 }; };
            var w = (PingWidget)Make("ping", new WCfg { on = true, added = true });
            w.PollNow(); var t1 = w.TextsForTest();
            if (!t1.Contains("23") || !t1.Contains("ms") || pinged != "1.1.1.1" || !t1.Any(x => x.Contains("Wi-Fi"))) e1 += " show";
            ms = -1; w.PollNow(); if (!Has(w.TextsForTest(), "אין תשובה")) e1 += " lost";
            Done(w);
        }
        catch (Exception ex) { e1 += " " + ex.Message; }
        chk("ping widget: ping in ms (green / yellow / red), average and loss, graph, Wi-Fi or cable and live speed; 'no answer' when lost" + e1, e1 == "");

        // 2. downloads
        string e2 = "";
        try
        {
            string dd = Path.Combine(tmp, "dl-" + Guid.NewGuid().ToString("N").Substring(0, 6)); Directory.CreateDirectory(dd);
            File.WriteAllText(Path.Combine(dd, "old.txt"), "a"); File.SetLastWriteTime(Path.Combine(dd, "old.txt"), DateTime.Now.AddDays(-3)); File.SetCreationTime(Path.Combine(dd, "old.txt"), DateTime.Now.AddDays(-3));
            File.WriteAllText(Path.Combine(dd, "new.zip"), "bb"); File.WriteAllText(Path.Combine(dd, "part.crdownload"), "c");
            var hid = Path.Combine(dd, "hidden.dat"); File.WriteAllText(hid, "h"); File.SetAttributes(hid, FileAttributes.Hidden);
            var rl = DlFolder.Recent(dd, 5);
            if (!rl.Select(x => x.Name).SequenceEqual(new[] { "new.zip", "old.txt" })) e2 += " list(" + string.Join(",", rl.Select(x => x.Name)) + ")";
            DlFolder.DirOverride = dd; string revealed = null; DlFolder.TestReveal = p => revealed = p;
            var w = (DownloadsWidget)Make("downloads", new WCfg { on = true, added = true }); w.LoadNow(); var t2 = w.TextsForTest();
            if (!t2.Contains("new.zip") || !t2.Contains("old.txt") || t2.Contains("part.crdownload")) e2 += " show";
            DlFolder.Reveal(Path.Combine(dd, "new.zip")); if (revealed == null || !revealed.EndsWith("new.zip")) e2 += " reveal";
            if (DlFolder.Size(1536) != "1 KB" || DlFolder.Size(5L * 1024 * 1024) != "5.0 MB") e2 += " size";
            Done(w);
        }
        catch (Exception ex) { e2 += " " + ex.Message; }
        chk("downloads widget: newest files of the Downloads folder (no folders, hidden files or unfinished downloads), a click only shows the file in its folder" + e2, e2 == "");

        // 3. battery
        string e3 = "";
        try
        {
            if (Batteries.KindOf("WH-1000XM4") != "headset" || Batteries.KindOf("MX Master 3") != "mouse" || Batteries.KindOf("Xbox Wireless Controller") != "pad" || Batteries.XLevel(3) != 100 || Batteries.XLevel(0) != 5) e3 += " kinds";
            Batteries.TestRead = () => new List<BattItem> { new BattItem { Name = "Test Buds", Level = 72, Kind = "headset" }, new BattItem { Name = "Test Mouse", Level = 15, Kind = "mouse" } };
            var w = (BatteryWidget)Make("battery", new WCfg { on = true, added = true }); w.LoadNow(); var t3 = w.TextsForTest();
            if (!t3.Contains("Test Buds") || !t3.Contains("72%") || !t3.Contains("15%")) e3 += " show";
            Batteries.TestRead = () => new List<BattItem>(); w.LoadNow(); if (!Has(w.TextsForTest(), "לא נמצאו מכשירים אלחוטיים שמדווחים על סוללה.")) e3 += " empty";
            Done(w);
        }
        catch (Exception ex) { e3 += " " + ex.Message; }
        chk("accessory battery widget: Bluetooth / controller battery levels Windows knows, low ones in red, an honest message when no device reports one" + e3, e3 == "");

        // 4. screenshot + recording
        string e4 = "";
        try
        {
            string sd = Path.Combine(tmp, "shots-" + Guid.NewGuid().ToString("N").Substring(0, 6)); ScreenCap.DirOverride = sd;
            var launched = new List<string>(); ScreenCap.TestLaunch = x => launched.Add(x);
            ScreenCap.TestShot = (b, f) => { File.WriteAllBytes(f, new byte[] { 0x89, 0x50, 0x4E, 0x47 }); return true; };
            var w = (CaptureWidget)Make("capture", new WCfg { on = true, added = true }); w.ShotNowForTest(); var t4 = w.TextsForTest();
            if (!Directory.Exists(sd) || Directory.GetFiles(sd, "DeskPods *.png").Length != 1 || !t4.Any(x => x.StartsWith(L.T("נשמר: {0}").Replace("{0}", "").Trim()))) e4 += " shot";
            ScreenCap.Snip(); ScreenCap.Recorder(); if (!launched.SequenceEqual(new[] { "snip", "record" })) e4 += " launch";
            if (!Has(t4, "צלם מסך") || !Has(t4, "בחר אזור") || !Has(t4, "הקלט")) e4 += " buttons";
            if (ScreenCap.NewName(new DateTime(2026, 12, 16, 9, 5, 7)) != "DeskPods 2026-12-16 09-05-07.png") e4 += " name";
            Done(w);
        }
        catch (Exception ex) { e4 += " " + ex.Message; }
        chk("screenshot widget: saves a PNG of the screen only when clicked (made-up capture here), area snip + recording open the Windows Snipping Tool" + e4, e4 == "");

        // 5. alerts
        string e5 = "";
        try
        {
            string js = "\uFEFF{\"id\":\"134\",\"cat\":\"1\",\"title\":\"ירי רקטות וטילים\",\"data\":[\"תל אביב - מרכז העיר\",\"רמת גן - מערב\"],\"desc\":\"היכנסו למרחב המוגן\"}";
            var a = Oref.Parse(js);
            if (a == null || a.Id != "134" || a.Cat != 1 || a.Areas.Count != 2 || Oref.Parse("\uFEFF\r\n") != null || Oref.Parse("") != null) e5 += " parse";
            if (!Oref.Match(a, Oref.Mine("תל אביב")) || Oref.Match(a, Oref.Mine("חיפה, עכו")) || Oref.Mine(" חיפה ,, עכו ").Count != 2) e5 += " match";
            string feed = js; bool fail = false; Oref.TestFetch = () => { if (fail) throw new System.Net.WebException("x"); return feed; };
            var w = (AlertsWidget)Make("alerts", new WCfg { on = true, added = true, areas = "תל אביב", mute = true, alertSource = "IL" }); w.PollNow();
            if (!Has(w.TextsForTest(), "התרעה באזור שלך") || !w.TextsForTest().Any(x => x.Contains("רמת גן"))) e5 += " alert";
            feed = "\r\n"; w.PollNow(); if (!Has(w.TextsForTest(), "אין התרעות פעילות") || w.Last == null) e5 += " clear";
            fail = true; w.PollNow(); if (!Has(w.TextsForTest(), "אין חיבור לפיקוד העורף")) e5 += " offline";
            Done(w);
        }
        catch (Exception ex) { e5 += " " + ex.Message; }
        chk("emergency alerts widget: reads the Home Front Command public alerts feed, red when there is an alert (marked when it's in your areas), 'no active alerts', and an honest offline message" + e5, e5 == "");

        // 5b. multi-country alert directory (offline fixtures only — no live fetch)
        string eA = "";
        try
        {
            try
            {
                int atoms = 0;
                foreach (var s in AlertDir.All)
                {
                    if (s.Url == null || !s.Url.StartsWith("https://")) eA += " url" + s.Code;
                    if (s.Code != "IL" && (s.PollSec < 60 || s.PollSec > 180)) eA += " poll" + s.Code;
                    if (s.Kind == "atom") atoms++;
                }
                if (atoms < 30) eA += " atoms" + atoms;
                var il = AlertDir.Find("IL"); if (il == null || il.PollSec != 3 || il.Url != Oref.Url || il.Kind != "oref") eA += " il";
                foreach (var code in new[] { "IL", "US", "GB", "DE", "FR", "ES", "IT", "PL", "NL", "CA", "JP", "NZ", "HK", "ID", "BR", "GLOBAL" }) if (AlertDir.Find(code) == null) eA += " miss" + code;
                if (AlertDir.Find("US").Kind != "nws" || AlertDir.Find("DE").Url.IndexOf("germany") < 0) eA += " urls";
                if (AlertDir.Find("NZ").Url2.IndexOf("geonet.org.nz") < 0 || AlertDir.Find("GLOBAL").Url.IndexOf("earthquake.usgs.gov") < 0 || AlertDir.Find("GLOBAL").Url2.IndexOf("gdacs.org") < 0) eA += " pair";
                if (AlertDir.Canon(null) != "auto" || AlertDir.Canon("") != "auto" || AlertDir.Canon("auto") != "auto" || AlertDir.Canon("nope") != "auto" || AlertDir.Canon("XX") != "auto") eA += " canon";
                if (AlertDir.Canon("uk") != "GB" || AlertDir.Canon("el") != "GR" || AlertDir.Canon("us") != "US" || AlertDir.Canon("global") != "GLOBAL") eA += " canon2";
                var oldJ = WidgetStore.Parse("{\"version\":2,\"alerts\":{\"on\":true,\"added\":true,\"areas\":\"תל אביב\"}}");
                if (oldJ.alerts.alertSource != "auto" || oldJ.alerts.areas != "תל אביב") eA += " oldjson";
                if (WidgetStore.Parse("{\"version\":2,\"alerts\":{\"alertSource\":\"de\"}}").alerts.alertSource != "DE") eA += " fixde";
                if (WidgetStore.Parse("{\"version\":2,\"alerts\":{\"alertSource\":\"nope\"}}").alerts.alertSource != "auto") eA += " fixbad";
                AlertDir.TestCountry = () => "US";
                if (AlertDir.Resolve(null, true).Code != "US" || AlertDir.Resolve("", true).Kind != "nws" || AlertDir.Resolve("auto", true).Code != "US") eA += " autoUS";
                AlertDir.TestCountry = () => "DE";
                var deR = AlertDir.Resolve("auto", true); if (deR.Code != "DE" || deR.Kind != "atom" || deR.Url.IndexOf("germany") < 0) eA += " autoDE";
                AlertDir.TestCountry = () => "IL"; if (AlertDir.Resolve("auto", true).Kind != "oref") eA += " autoIL";
                AlertDir.TestCountry = () => "ZZ"; if (AlertDir.Resolve("auto", true).Code != "GLOBAL") eA += " autoZZ";
                AlertDir.TestCountry = () => "US";
                if (AlertDir.Resolve("IL", true).Code != "IL" || AlertDir.Resolve("fr", true).Code != "FR") eA += " manual";
                string nws = "{\"features\":[{\"id\":\"nws1\",\"properties\":{\"id\":\"nws1\",\"event\":\"Tornado Warning\",\"headline\":\"Tornado Warning for Dallas County\",\"description\":\"Take cover in Dallas.\",\"severity\":\"Extreme\",\"areaDesc\":\"Dallas County, TX\",\"status\":\"Actual\",\"messageType\":\"Alert\"}},{\"id\":\"nws2\",\"properties\":{\"id\":\"nws2\",\"event\":\"Flood Watch\",\"headline\":\"Flood Watch for Miami\",\"description\":\"Flooding near Miami.\",\"severity\":\"Moderate\",\"areaDesc\":\"Miami, FL\",\"status\":\"Actual\",\"messageType\":\"Alert\"}},{\"id\":\"nws3\",\"properties\":{\"id\":\"nws3\",\"event\":\"Cancel\",\"headline\":\"Cancelled\",\"description\":\"x\",\"severity\":\"Extreme\",\"areaDesc\":\"X\",\"status\":\"Actual\",\"messageType\":\"Cancel\"}}]}";
                string atom = "<feed><entry><title>Orange Wind warning for Bavaria</title><id>de1</id><areaDesc>Bavaria</areaDesc><severity>Severe</severity><event>wind</event><status>Actual</status><message_type>Alert</message_type></entry><entry><title>Test warning</title><id>de2</id><areaDesc>Bavaria</areaDesc><severity>Extreme</severity><status>Test</status></entry></feed>";
                string eccc = "{\"features\":[{\"properties\":{\"alert_name_en\":\"Snowfall Warning\",\"alert_text_en\":\"Snow in Montreal.\",\"feature_name_en\":\"Montreal\",\"province\":\"QC\",\"status_en\":\"issued\",\"feature_id\":\"ca1\",\"risk_colour_en\":\"yellow\"}},{\"properties\":{\"alert_name_en\":\"Ended warning\",\"alert_text_en\":\"Old.\",\"feature_name_en\":\"Toronto\",\"province\":\"ON\",\"status_en\":\"ended\",\"feature_id\":\"ca2\"}}]}";
                string jma = "[{\"eid\":\"jp1\",\"mag\":5.2,\"maxi\":\"4\",\"en_anm\":\"Near Tokyo\",\"anm\":\"東京\"},{\"eid\":\"jp2\",\"mag\":3.0,\"maxi\":\"1\",\"en_anm\":\"Near Osaka\"}]";
                string hko = "{\"WRAIN\":{\"name\":\"Rainstorm Warning\",\"code\":\"WRAINA\",\"actionCode\":\"ISSUE\",\"type\":\"Amber\"},\"OLD\":{\"name\":\"Old warning\",\"code\":\"X\",\"actionCode\":\"CANCEL\",\"type\":\"Amber\"}}";
                string bmkg = "{\"Infogempa\":{\"gempa\":[{\"Magnitude\":\"5.6\",\"Wilayah\":\"120 km from Jakarta\",\"Potensi\":\"No tsunami\",\"Kedalaman\":\"10 km\",\"DateTime\":\"2026-12-17T00:00:00\"}]}}";
                string inmet = "{\"hoje\":[{\"id\":9,\"descricao\":\"Chuvas Intensas\",\"severidade\":\"Perigo\",\"estados\":\"Rio de Janeiro, Sao Paulo\",\"encerrado\":false,\"instrucoes\":[\"Stay inside\"]},{\"id\":10,\"descricao\":\"Fim\",\"severidade\":\"Perigo\",\"estados\":\"Bahia\",\"encerrado\":true}]}";
                string usgs = "{\"features\":[{\"id\":\"us1\",\"properties\":{\"mag\":5.4,\"place\":\"10 km S of Sample City\",\"title\":\"M 5.4 - 10 km S of Sample City\"}}]}";
                string gdacs = "<rss><channel><item><title>Green earthquake in Nowhere</title><description>skip</description><guid>g0</guid><alertlevel>Green</alertlevel><eventtype>EQ</eventtype></item><item><title>Drought is on going in Sample Land</title><description>dry</description><guid>dr1</guid><alertlevel>Orange</alertlevel><eventtype>DR</eventtype></item><item><title>Red tropical cyclone in Sample Bay</title><description>Cyclone approaching Sample Bay.</description><guid>gd1</guid><alertlevel>Red</alertlevel><eventtype>TC</eventtype></item></channel></rss>";
                string geonet = "{\"features\":[{\"properties\":{\"publicID\":\"g1\",\"magnitude\":5.1,\"locality\":\"20 km east of Wellington\",\"quality\":\"best\"}},{\"properties\":{\"publicID\":\"g2\",\"magnitude\":5.9,\"locality\":\"X\",\"quality\":\"deleted\"}}]}";
                string ms = "<rss><channel><title>Metservice Public CAP Alerts</title><item><title>Strong Wind Warning for Wellington</title><description>Damaging winds.</description><guid>ms1</guid></item></channel></rss>";
                string orefJs = "{\"id\":\"134\",\"cat\":\"1\",\"title\":\"ירי רקטות וטילים\",\"data\":[\"תל אביב - מרכז העיר\",\"רמת גן - מערב\"],\"desc\":\"היכנסו למרחב המוגן\"}";
                var nwsL = AlertDir.Parse(AlertDir.Find("US"), nws, false);
                if (nwsL.Count != 2 || nwsL[0].Title.IndexOf("Dallas") < 0 && nwsL[1].Title.IndexOf("Dallas") < 0) eA += " nws";
                if (!Oref.Match(nwsL[0], Oref.Mine("dallas")) && !Oref.Match(nwsL[1], Oref.Mine("dallas"))) eA += " case";
                if (Oref.Match(nwsL[0], Oref.Mine("miami")) && Oref.Match(nwsL[1], Oref.Mine("miami"))) eA += " bothmiami";
                if (AlertDir.Relevant(nwsL, Oref.Mine("dallas"), false).Count != 1 || AlertDir.Relevant(nwsL, Oref.Mine("Miami"), false).Count != 1) eA += " filter";
                if (AlertDir.Relevant(nwsL, Oref.Mine("Nowhere"), false).Count != 0) eA += " nomatch";
                var atomL = AlertDir.Parse(AlertDir.Find("DE"), atom, false); if (atomL.Count != 1 || atomL[0].Title.IndexOf("Bavaria") < 0 || !Oref.Match(atomL[0], Oref.Mine("bavaria"))) eA += " atom";
                var caL = AlertDir.Parse(AlertDir.Find("CA"), eccc, false); if (caL.Count != 1 || !Oref.Match(caL[0], Oref.Mine("Montreal"))) eA += " eccc";
                var jpL = AlertDir.Parse(AlertDir.Find("JP"), jma, false); if (jpL.Count != 1 || !Oref.Match(jpL[0], Oref.Mine("Tokyo"))) eA += " jma";
                var hkL = AlertDir.Parse(AlertDir.Find("HK"), hko, false); if (hkL.Count != 1 || !Oref.Match(hkL[0], Oref.Mine("Rainstorm"))) eA += " hko";
                if (AlertDir.Parse(AlertDir.Find("HK"), "{}", false).Count != 0) eA += " hkoempty";
                var idL = AlertDir.Parse(AlertDir.Find("ID"), bmkg, false); if (idL.Count != 1 || !Oref.Match(idL[0], Oref.Mine("Jakarta"))) eA += " bmkg";
                var brL = AlertDir.Parse(AlertDir.Find("BR"), inmet, false); if (brL.Count != 1 || !Oref.Match(brL[0], Oref.Mine("Rio")) || brL[0].Desc.IndexOf("Stay inside") < 0 || brL[0].Areas.Count != 2) eA += " inmet";
                var usL = AlertDir.Parse(AlertDir.Find("GLOBAL"), usgs, false); if (usL.Count != 1 || !Oref.Match(usL[0], Oref.Mine("Sample City"))) eA += " usgs";
                var gdL = AlertDir.Parse(AlertDir.Find("GLOBAL"), gdacs, true); if (gdL.Count != 1 || gdL[0].Title.IndexOf("Sample Bay") < 0 || gdL[0].Title.IndexOf("Green") >= 0 || gdL[0].Title.IndexOf("Drought") >= 0) eA += " gdacs";
                var gnL = AlertDir.Parse(AlertDir.Find("NZ"), geonet, true); if (gnL.Count != 1 || !Oref.Match(gnL[0], Oref.Mine("Wellington"))) eA += " geonet";
                var msL = AlertDir.Parse(AlertDir.Find("NZ"), ms, false); if (msL.Count != 1 || !Oref.Match(msL[0], Oref.Mine("Wellington"))) eA += " metservice";
                if (AlertDir.Parse(AlertDir.Find("US"), "  ", false).Count != 0 || AlertDir.Parse(AlertDir.Find("DE"), "<feed></feed>", false).Count != 0) eA += " blank";
                bool badJson = false; try { AlertDir.Parse(AlertDir.Find("US"), "<html>nope</html>", false); } catch { badJson = true; } if (!badJson) eA += " badjson";
                bool failUs = false;
                Oref.TestFetch = () => { throw new InvalidOperationException("alerts selftest blocked a live fetch"); };
                AlertDir.TestGet = src =>
                {
                    if (failUs) throw new InvalidOperationException("nws down");
                    if (src.Code == "US") return nws;
                    if (src.Kind == "atom") return atom;
                    if (src.Code == "GLOBAL") return usgs;
                    if (src.Code == "IL") return orefJs;
                    if (src.Code == "CA") return eccc;
                    if (src.Code == "JP") return jma;
                    if (src.Code == "HK") return hko;
                    if (src.Code == "ID") return bmkg;
                    if (src.Code == "BR") return inmet;
                    if (src.Code == "NZ") return ms;
                    return "";
                };
                AlertDir.TestGet2 = src => src.Code == "GLOBAL" ? gdacs : src.Code == "NZ" ? geonet : "";
                AlertDir.TestCountry = () => "US";
                var aw = (AlertsWidget)Make("alerts", new WCfg { on = true, added = true, alertSource = "auto", areas = "dallas", mute = true });
                aw.PollNow();
                if (aw.Source == null || aw.Source.Code != "US" || !Has(aw.TextsForTest(), "התרעה באזור שלך") || !aw.TextsForTest().Any(x => x.Contains("National Weather Service")) || !aw.TextsForTest().Any(x => x.Contains("Dallas"))) eA += " wUS";
                aw.C.areas = "Nowhere"; aw.PollNow();
                if (aw.State != "ok" || aw.Elsewhere != 2 || !Has(aw.TextsForTest(), "אין התרעות פעילות") || !aw.TextsForTest().Any(x => x.Contains(string.Format(L.T("יש {0} התרעות במקומות אחרים"), aw.Elsewhere)))) eA += " wElse";
                aw.C.areas = ""; aw.PollNow();
                if (aw.More < 1 || !aw.TextsForTest().Any(x => x.Contains(string.Format(L.T("עוד {0} התרעות"), aw.More)))) eA += " wMore";
                aw.C.alertSource = "DE"; aw.C.areas = "Bavaria"; aw.PollNow();
                if (aw.Source == null || aw.Source.Code != "DE" || !aw.TextsForTest().Any(x => x.Contains("Meteoalarm")) || !aw.TextsForTest().Any(x => x.Contains("Bavaria")) || aw.TextsForTest().Any(x => x.Contains("Tornado"))) eA += " wDE";
                aw.C.alertSource = "IL"; aw.C.areas = "חיפה"; aw.PollNow();
                if (!Has(aw.TextsForTest(), "התרעה פעילה") || Has(aw.TextsForTest(), "התרעה באזור שלך")) eA += " wILout";
                aw.C.areas = "תל אביב"; aw.PollNow();
                if (!Has(aw.TextsForTest(), "התרעה באזור שלך") || !aw.TextsForTest().Any(x => x.Contains("רמת גן"))) eA += " wILin";
                AlertDir.TestCountry = () => "ZZ"; aw.C.alertSource = "auto"; aw.C.areas = "Sample Bay"; aw.PollNow();
                if (aw.Source == null || aw.Source.Code != "GLOBAL" || !aw.TextsForTest().Any(x => x.Contains("USGS")) || !aw.TextsForTest().Any(x => x.Contains("Sample Bay")) || aw.TextsForTest().Any(x => x.Contains("Green earthquake"))) eA += " wGlob";
                aw.C.areas = "Sample City"; aw.PollNow();
                if (!aw.TextsForTest().Any(x => x.Contains("Sample City"))) eA += " wQuake";
                failUs = true; aw.C.alertSource = "US"; aw.PollNow();
                if (!Has(aw.TextsForTest(), "אין חיבור למקור ההתרעות")) eA += " wDown";
                Done(aw);
            }
            finally { AlertDir.TestCountry = null; AlertDir.TestGet = null; AlertDir.TestGet2 = null; Oref.TestFetch = null; }
        }
        catch (Exception ex) { eA += " " + ex.Message; }
        chk("emergency alerts: auto country picks IL, US, a European feed or worldwide; a manual source wins; area filter is case-insensitive; Oref, NWS, Meteoalarm, ECCC, JMA, HKO, BMKG, INMET, USGS and GDACS fixtures parse with no network" + eA, eA == "");

        // 6. water
        string e6 = "";
        try
        {
            WidgetStore.Update(c => { c.water.on = true; c.water.added = true; c.water.count = 0; c.water.day = null; });
            var wc = WidgetStore.Load().water; var w = (WaterWidget)Make("water", wc);
            w.Add(1); w.Add(1); w.Add(-1); w.Add(1);
            if (w.Today != 2 || WidgetStore.Load().water.count != 2 || WidgetStore.Load().water.day != HabitLog.Day(DateTime.Today)) e6 += " count";
            if (!w.TextsForTest().Contains("2/8")) e6 += " ring";
            wc.day = HabitLog.Day(DateTime.Today.AddDays(-1)); if (w.Today != 0) e6 += " midnight";
            Done(w);
        }
        catch (Exception ex) { e6 += " " + ex.Message; }
        chk("water widget: +1 / -1 glass, saved for today, resets at midnight, ring shows count / goal" + e6, e6 == "");

        // 7. word + quote
        string e7 = "";
        try
        {
            var day = new DateTime(2026, 12, 16);
            if (DailyText.Word(day)[0] != DailyText.Word(day)[0] || DailyText.Word(day)[0] == DailyText.Word(day.AddDays(1))[0] || DailyText.Words.Length < 30 || DailyText.Quotes.Length < 30) e7 += " pick";
            var w = (DailyWidget)Make("daily", new WCfg { on = true, added = true }); var t7 = w.TextsForTest(); var q = DailyText.Quote(DateTime.Today);
            if (!t7.Contains(DailyText.Word(DateTime.Today)[0]) || !t7.Any(x => x.Contains(q[1]))) e7 += " show";
            Done(w);
        }
        catch (Exception ex) { e7 += " " + ex.Message; }
        chk("word + quote widget: a new English word and a quote each day, built in (no internet)" + e7, e7 == "");

        // 8. habits
        string e8 = "";
        try
        {
            var t = DateTime.Today; var lg = new List<string>(); for (int i = 1; i <= 3; i++) lg.Add("Run|" + HabitLog.Day(t.AddDays(-i)));
            if (HabitLog.Streak(lg, "Run", t) != 3) e8 += " streak1";
            lg = HabitLog.Toggle(lg, "Run", t); if (HabitLog.Streak(lg, "Run", t) != 4 || !HabitLog.Done(lg, "Run", t)) e8 += " streak2";
            lg = HabitLog.Toggle(lg, "Run", t); if (HabitLog.Done(lg, "Run", t)) e8 += " untoggle";
            if (!HabitLog.Clean(new[] { " A ", "A", "", "B|C" }, 8, 40).SequenceEqual(new[] { "A", "B/C" })) e8 += " clean";
            WidgetStore.Update(c => { c.habits.on = true; c.habits.items = new List<string> { "Read", "Walk" }; c.habits.log = null; });
            var w = (HabitsWidget)Make("habits", WidgetStore.Load().habits); w.Toggle("Read");
            if (!HabitLog.Done(WidgetStore.Load().habits.log, "Read", t) || !w.TextsForTest().Contains("1/2")) e8 += " widget";
            Done(w);
            var w2 = (HabitsWidget)Make("habits", new WCfg { on = true }); if (!Has(w2.TextsForTest(), "עוד לא הוספת הרגלים.")) e8 += " empty"; Done(w2);
        }
        catch (Exception ex) { e8 += " " + ex.Message; }
        chk("habits widget: tick today's habits, streak of days in a row, saved, empty state points to settings" + e8, e8 == "");

        // 9. radio
        string e9 = "";
        try
        {
            string rj = "[{\"name\":\"Test FM\",\"url_resolved\":\"https://stream.example/test.mp3\",\"countrycode\":\"IL\",\"codec\":\"MP3\",\"bitrate\":128},{\"name\":\"Lossless\",\"url_resolved\":\"https://x.example/a.flac\",\"codec\":\"FLAC\"},{\"name\":\"Bad\",\"url_resolved\":\"file:///c:/x.mp3\",\"codec\":\"MP3\"}]";
            var st = RadioDir.Parse(rj); if (st.Count != 2 || st[0].Name != "Test FM" || st[0].Country != "IL" || st[1].Name != "Lossless" || st[1].Codec != "FLAC") e9 += " parse";
            string askedUrl = null; RadioDir.TestGet = u => { askedUrl = u; return rj; }; RadioDir.Search("jazz fm"); if (askedUrl == null || !askedUrl.StartsWith("https://") || !askedUrl.Contains("name=jazz%20fm")) e9 += " search";
            string played = null; RadioWidget.TestPlay = u => played = u;
            var w = (RadioWidget)Make("radio", new WCfg { on = true, added = true }); if (!Has(w.TextsForTest(), "לא נבחרה תחנה")) e9 += " empty";
            w.C.station = "Test FM"; w.C.stationUrl = "https://stream.example/test.mp3"; w.BuildForTest(); w.PlayStop();
            if (played != "https://stream.example/test.mp3" || w.State != "play" || !Has(w.TextsForTest(), "מנגן עכשיו")) e9 += " play";
            w.PlayStop(); if (w.State != "stop") e9 += " stop";
            w.C.volume = 95; w.Vol(10); if (w.C.volume != 100) e9 += " vol";
            Done(w);
        }
        catch (Exception ex) { e9 += " " + ex.Message; }
        chk("radio widget: stations from the open Radio Browser directory (mp3, aac, flac and the other formats Windows can play), plays only on click, stop, volume" + e9, e9 == "");

        // 10. news
        string e10 = "";
        try
        {
            string rss = "<?xml version=\"1.0\"?><rss version=\"2.0\"><channel><title>T</title><item><title>First &amp; best</title><link>https://news.example/1</link><pubDate>Tue, 15 Dec 2026 08:00:00 +0200</pubDate></item><item><title>Second</title><link>javascript:alert(1)</link></item></channel></rss>";
            string atom = "<feed xmlns=\"http://www.w3.org/2005/Atom\"><entry><title>Atom one</title><link href=\"https://a.example/x\"/><updated>2026-12-15T06:00:00Z</updated></entry></feed>";
            var n1 = News.Parse(rss, 5); var n2 = News.Parse(atom, 5);
            if (n1.Count != 2 || n1[0].Title != "First & best" || n1[0].Link != "https://news.example/1" || n1[1].Link != "" || n1[0].When.ToUniversalTime() != new DateTime(2026, 12, 15, 6, 0, 0)) e10 += " rss";
            if (n2.Count != 1 || n2[0].Link != "https://a.example/x" || n2[0].When.ToUniversalTime() != new DateTime(2026, 12, 15, 6, 0, 0)) e10 += " atom";
            News.TestGet = u => rss; string opened = null; News.TestOpen = u => opened = u;
            var w = (NewsWidget)Make("news", new WCfg { on = true, added = true }); w.LoadNow();
            if (!w.TextsForTest().Contains("First & best")) e10 += " show";
            News.Open("javascript:x"); News.Open("https://news.example/1"); if (opened != "https://news.example/1") e10 += " open";
            if (News.DefaultFeed("he") != News.Feeds[0][1] || News.DefaultFeed("en") != News.Feeds[1][1] || News.OkUrl("ftp://x")) e10 += " feeds";
            Done(w);
        }
        catch (Exception ex) { e10 += " " + ex.Message; }
        chk("news widget: headlines from RSS / Atom feeds (preset or your own https address), only web links open, in the browser" + e10, e10 == "");

        // 11. cooking
        string e11 = "";
        try
        {
            if (Cooking.Presets(null).Count != 6 || Cooking.ParseLine("Pasta | 10").Min != 10 || Cooking.ParseLine("Eggs 7").Name != "Eggs" || Cooking.ParseLine("x 0") != null || Cooking.ParseLine("nothing") != null) e11 += " presets";
            if (Cooking.Clock(TimeSpan.FromSeconds(125)) != "2:05" || Cooking.Clock(TimeSpan.FromSeconds(3725)) != "1:02:05") e11 += " clock";
            int beeps = 0; CookingWidget.TestBeep = () => beeps++;
            var w = (CookingWidget)Make("cooking", new WCfg { on = true, added = true });
            w.Start(new CookPreset { Name = "Tea", Min = 4 }); w.Start(new CookPreset { Name = "Rice", Min = 18 });
            var r0 = w.Runs[0]; w.TickAt(r0.End.AddSeconds(0.2));
            if (!r0.Done || w.Runs[1].Done || beeps != 1 || !Has(w.TextsForTest(), "מוכן!")) e11 += " done";
            w.AddMinute(r0); if (r0.Done) e11 += " plus1"; w.Remove(r0); if (w.Runs.Count != 1) e11 += " remove";
            Done(w);
        }
        catch (Exception ex) { e11 += " " + ex.Message; }
        chk("cooking timer widget: several timers at once from presets, 'ready!' + sound at the end, +1 minute, cancel" + e11, e11 == "");

        // 12. Discord
        string e12 = "";
        try
        {
            string wj = "{\"id\":\"1\",\"name\":\"Test Server\",\"presence_count\":7,\"members\":[{\"username\":\"Alex\",\"status\":\"online\",\"game\":{\"name\":\"Chess\"}},{\"username\":\"Dana\",\"status\":\"idle\"}]}";
            var s = DiscordInfo.Parse(wj); if (s == null || s.Name != "Test Server" || s.Online != 7 || s.Members.Count != 2 || s.Members[0].Game != "Chess") e12 += " parse";
            string er; if (DiscordInfo.Server("abc", out er) != null || er != "id") e12 += " id";
            DiscordInfo.TestRunning = () => true; DiscordInfo.TestGet = u => { if (!u.StartsWith("https://discord.com/api/guilds/123456789012345678/widget.json")) throw new Exception("url"); return wj; };
            PrivacyUse.TestUse = cap => cap == "microphone" ? new List<string> { "Discord" } : new List<string>();
            var w = (DiscordWidget)Make("discord", new WCfg { on = true, added = true, server = "123456789012345678" }); w.LoadNow(); var t12 = w.TextsForTest();
            if (!Has(t12, "Discord פתוח") || !Has(t12, "המיקרופון בשימוש: כנראה בשיחה קולית") || !t12.Contains("Test Server") || !t12.Contains("Alex")) e12 += " show";
            DiscordInfo.TestRunning = () => false; w.C.server = ""; w.LoadNow(); var t12b = w.TextsForTest();
            if (!Has(t12b, "Discord סגור") || !Has(t12b, "רוצה לראות מי מחובר בשרת? מוסיפים את מזהה השרת בהגדרות הווידג'ט.")) e12 += " off";
            Done(w);
        }
        catch (Exception ex) { e12 += " " + ex.Message; }
        chk("Discord widget: open / closed and 'in a voice call' from Windows' mic record, and who's online from a server's public widget (no account, no password)" + e12, e12 == "");

        // every new widget in every look + orientation, and demo mode (store screenshots)
        string eL = "";
        try
        {
            Batteries.TestRead = () => new List<BattItem>(); Oref.TestFetch = () => ""; News.TestGet = u => "<rss><channel></channel></rss>"; DiscordInfo.TestGet = u => "{}";
            foreach (var k in New) foreach (var stl in WidgetStore.Styles) foreach (var o in new[] { "v", "h" })
            {
                var c = new WCfg { on = true, added = true, style = stl, orient = o }; WidgetStore.FixOne(c);
                var w = Make(k, c); if (w.TextsForTest().Count == 0) eL += " " + k + "/" + stl + "/" + o; Done(w);
            }
            bool dm = DeskCard.Demo; DeskCard.Demo = true;
            try { foreach (var k in New) { var c = new WCfg { on = true, added = true }; WidgetStore.FixOne(c); var w = Make(k, c); if (w.TextsForTest().Count < 3) eL += " demo:" + k; Done(w); } }
            finally { DeskCard.Demo = dm; }
        }
        catch (Exception ex) { eL += " " + ex.GetType().Name + ": " + ex.Message; }
        chk("v0.14 widgets: every new widget builds in all 5 styles and both orientations, and in demo mode (store screenshots)" + eL, eL == "");

        // settings pages of the new widgets
        string eP = "";
        ManagerWindow mw = null;
        try
        {
            mw = new ManagerWindow(true); mw.ShowActivated = false; mw.Left = -20000; mw.Top = 0; mw.Show(); mw.UpdateLayout(); Pump(40);
            var need = new Dictionary<string, string> { { "ping", "לאן לשלוח פינג" }, { "downloads", "כמה קבצים להציג" }, { "battery", "איך זה עובד" }, { "capture", "איפה הקבצים נשמרים" }, { "alerts", "האזורים שלך" }, { "water", "יעד יומי" }, { "daily", "מה להציג" }, { "habits", "ההרגלים שלך" }, { "radio", "בחר תחנה" }, { "news", "מקור החדשות" }, { "cooking", "המתכונים שלך" }, { "discord", "מזהה השרת" } };
            foreach (var kv in need)
            {
                mw.OpenWidget(kv.Key); mw.UpdateLayout(); Pump(30);
                var tx = OfficialShots.AllTexts(mw).ToList();
                foreach (var h in new[] { kv.Value, "הצג על שולחן העבודה", "מיקום על המסך", "עיצוב" }) if (!tx.Contains(L.T(h))) eP += " " + kv.Key + ":'" + h + "'";
            }
            foreach (var k in new[] { "ping", "steam", "cammic" })
            {
                mw.OpenWidget("store:" + k); mw.UpdateLayout(); Pump(30);
                var tx = OfficialShots.AllTexts(mw).ToList();
                if (Tagged(mw, t => t.StartsWith("badge:")).Count != 0 || !tx.Contains(ManagerWindow.CreatorLine()) || !tx.Any(x => x.Contains("16/12/2026") || x.Contains("16.12.2026") || x.Contains("2026/12/16") || x.Contains("12/16/2026"))) eP += " details:" + k;
            }
            mw.OpenWidget("store:clock"); mw.UpdateLayout(); Pump(30); if (Tagged(mw, t => t.StartsWith("badge:")).Count != 3 || Tagged(mw, t => t == "store-trust-line").Count != 1) eP += " details:clock";
            mw.OpenWidget("store:discord"); mw.UpdateLayout(); Pump(30);
            var detD = Tagged(mw, t => t == "store-details:discord").FirstOrDefault();
            string created = L.T("נוצר על ידי המפתח"), recommended = L.T("מומלץ על ידי המפתח"), officialLine = L.T("רשמי ומאומת");
            if (detD == null) eP += " details:discord-missing";
            else
            {
                var txD = OfficialShots.AllTexts(detD).ToList();
                if (!txD.Any(x => x.Contains(L.T("סטטוס Discord")))) eP += " details:discord-missing";
                if (Tagged(detD, t => t.StartsWith("badge:")).Count != 0 || Tagged(detD, t => t == "store-trust-line").Count != 0
                    || txD.Contains(ManagerWindow.CreatorLine()) || txD.Any(x => x.Contains(created) || x.Contains(recommended) || x.Contains(officialLine))) eP += " details:discord-badge";
            }
            mw.OpenWidget("store"); mw.UpdateLayout(); Pump(40);
            Func<string, FrameworkElement> itemOf = key => Tagged(mw, t => t == "store-item:" + key).FirstOrDefault();
            Func<string, int> badgeN = key => { var it = itemOf(key); return it == null ? -1 : Tagged(it, t => t.StartsWith("badge:")).Count; };
            Func<string, int> devN = key => { var it = itemOf(key); return it == null ? -1 : Tagged(it, t => t == "badge:developer").Count; };
            if (itemOf("discord") == null || badgeN("discord") != 0) eP += " store:discord-badge";
            else
            {
                var cardTxt = OfficialShots.AllTexts(itemOf("discord")).ToList();
                if (cardTxt.Any(x => x.Contains(created) || x.Contains(recommended) || x.Contains(officialLine))) eP += " store:discord-text";
            }
            if (devN("ping") != 1 || devN("cammic") != 1 || devN("steam") != 1 || devN("clock") != 1 || devN("note") != 1 || badgeN("clock") != 3) eP += " store:others-badge";
            WidgetStore.Update(c => c.storeView = "list"); mw.OpenWidget("store"); mw.UpdateLayout(); Pump(30);
            if (badgeN("discord") != 0 || devN("ping") != 1 || devN("clock") != 1) eP += " store-list:badges";
            WidgetStore.Update(c => c.storeView = "grid");
        }
        catch (Exception ex) { eP += " (" + ex.GetType().Name + ": " + ex.Message + ")"; }
        finally { try { if (mw != null) mw.Close(); } catch { } }
        chk("v0.14 widgets: each new widget's page has on / off, style, position and its own options" + eP, eP == "");

        // version picker
        string eV = "";
        try
        {
            var l = VersionList.Parse(V014Shots.DemoReleases());
            if (l.Count != 12 || l[0].U.Version != "0.14.6-beta" || l.Last().U.Version != "0.9.0-beta" || !l.All(x => x.U.ZipUrl.StartsWith("https://github.com/MatanBoo/DeskPods/releases/download/") && x.U.Sha256 == new string('a', 64))) eV += " parse";
            if (VersionList.Label(l[0], l) != "v0.14.6-beta (" + L.T("הגרסה העדכנית ביותר") + ")" || VersionList.Label(l[1], l) != "v0.14.5-beta") eV += " label";
            string bad = "[{\"tag_name\":\"v9.9.9\",\"draft\":true,\"assets\":[{\"name\":\"DeskPods-v9.9.9.zip\",\"browser_download_url\":\"https://github.com/MatanBoo/DeskPods/releases/download/v9.9.9/DeskPods-v9.9.9.zip\"}]},{\"tag_name\":\"v8.0.0\",\"assets\":[{\"name\":\"DeskPods-v8.0.0.zip\",\"browser_download_url\":\"https://evil.example/DeskPods-v8.0.0.zip\"}]},{\"tag_name\":\"v7.0.0\",\"assets\":[{\"name\":\"Other.zip\",\"browser_download_url\":\"https://github.com/MatanBoo/DeskPods/releases/download/v7.0.0/Other.zip\"}]}]";
            if (VersionList.Parse(bad).Count != 0) eV += " untrusted";
            if (!VersionList.IsOlder(l[1]) || VersionList.IsOlder(l[0]) || !VersionList.IsCurrent(l[0])) eV += " older";
            // backup before going back: copies, never moves
            string bd = Path.Combine(tmp, "vb-" + Guid.NewGuid().ToString("N").Substring(0, 6)); Directory.CreateDirectory(bd); File.WriteAllText(Path.Combine(bd, "settings.json"), "{\"a\":1}"); File.WriteAllText(Path.Combine(bd, "big.bin"), "x");
            VersionList.DirOverride = bd; string bk = VersionList.BackupSettings("0.13.7-beta");
            if (!File.Exists(Path.Combine(bk, "settings.json")) || File.Exists(Path.Combine(bk, "big.bin")) || !File.Exists(Path.Combine(bd, "settings.json")) || !bk.Contains("before-v0.13.7-beta")) eV += " backup";
            int net0 = Updater.NetCalls; VersionList.TestJson = V014Shots.DemoReleases;
            ManagerWindow pw = null;
            try
            {
                pw = new ManagerWindow(true); pw.ShowActivated = false; pw.Left = -20000; pw.Top = 0; pw.Show(); pw.OpenSettingsForAudit(); pw.ShowSettingsSubForTest("sys.updates"); pw.UpdateLayout(); Pump(40);
                if (Tagged(pw, t => t == "version:pick").Count != 1) eV += " button";
                pw.LoadVersionsNowForTest(); pw.UpdateLayout(); Pump(30);
                if (Tagged(pw, t => t.StartsWith("version-row:")).Count != 12 || Tagged(pw, t => t.StartsWith("version-install:")).Count != 11) eV += " rows";
                var tx = OfficialShots.AllTexts(pw).ToList();
                if (!tx.Contains(VersionList.Label(l[0], l)) || !tx.Any(x => x.Contains(L.T("מותקנת עכשיו"))) || !tx.Contains(L.T("חזור לגרסה הזאת"))) eV += " texts";
                string asked = null; VerEntry inst = null; ManagerWindow.TestInstall = x => inst = x;
                ManagerWindow.TestAsk = (ti, m) => { asked = m; return 1; }; pw.InstallVersion(l[6]);
                if (inst != null || asked == null || !asked.Contains("v0.9.5-beta") || !asked.Contains("v" + Updater.Current)) eV += " cancel";
                ManagerWindow.TestAsk = (ti, m) => { asked = m; return 0; }; pw.InstallVersion(l[6]); if (inst != l[6]) eV += " install";
                inst = null; pw.InstallVersion(l[0]); if (inst != null) eV += " current";
            }
            finally { try { if (pw != null) pw.Close(); } catch { } }
            if (Updater.NetCalls != net0) eV += " net";
        }
        catch (Exception ex) { eV += " (" + ex.GetType().Name + ": " + ex.Message + ")"; }
        chk("version picker: lists every published version from GitHub Releases (official DeskPods-*.zip assets only, drafts and other hosts left out), newest first with '(the newest version)', a warning + settings backup before going back, nothing installed by the test" + eV, eV == "");
    }
}
