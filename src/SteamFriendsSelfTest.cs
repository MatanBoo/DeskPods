using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Steam widget, friends online: self-test on saved HTML (no network), the off-screen screenshot and a privacy-safe check of the real list.
static class SteamFriendsTest
{
    static string Block(string state, string id, string name, string game)
    {   // the exact structure of a block on steamcommunity.com/.../friends/ (saved 16.12.2026), names made up
        return "<div data-panel=\"{&quot;flow-children&quot;:&quot;row&quot;}\" class=\"selectable friend_block_v2 persona " + state + "  \"\n\t\t\t\tid=\"fr_" + id + "\"\n\t\t\t\tdata-steamid=\"7656119" + id.PadLeft(10, '0') + "\"\n\t\t\t\t\t\t\t\t\tdata-miniprofile=\"" + id + "\"\n\t\t\t\t\tdata-search=\"x ; y ; \"\n\t\t\t\t\t\t\t\t\t\t\t\t>\n\n\t\t\t<div class=\"indicator select_friend\">\n\t\t\t\t<input class=\"select_friend_checkbox\" type=\"checkbox\">\n\t\t\t</div>\n\n\t\t\t\t\t\t\t<a class=\"selectable_overlay\" data-container=\"#fr_" + id + "\" href=\"https://steamcommunity.com/profiles/7656119" + id.PadLeft(10, '0') + "\"></a>\n\t\t\t\n\t\t\t<div class=\"player_avatar friend_block_link_overlay " + state + "\">\n\t\t\t\t<img src=\"https://avatars.fastly.steamstatic.com/x_medium.jpg\">\n\t\t\t</div>\n\n\t\t\t<div class=\"friend_block_content\">" + name + "<br>\n\t\t\t\t<span class=\"friend_small_text\">\n\t\t\t\t\t" + (game == null ? "" : "<span class=\"friend_game_link\">" + game + "</span>") + "\t\t\t\t</span>\n\n\t\t\t\t\t\t\t</div>\n        </div>";
    }
    public static string SampleHtml()
    {
        return "<html><body class=\"flat_page profile_page responsive_page\"><div class=\"profile_friends search_results\" id=\"search_results\"><div id=\"search_results_empty\" class=\"search_results_none\" style=\"display:none\">Sorry, there are no players to show.</div>\n"
            + "<div id=\"state_in-game\" data-group=\"in-game\" class=\"state_block\">Playing</div>"
            + Block("in-game", "1000001", "Noa", "Counter-Strike 2") + Block("in-game", "1000002", "Tom &amp; Jerry", "Baldur&#39;s Gate 3")
            + "<div id=\"state_online\" data-group=\"online\" class=\"state_block\">Online</div>"
            + Block("online", "1000003", "Maya", null) + Block("online", "1000004", "Yoni", null) + Block("online", "1000005", "Lior", null)
            + "<div id=\"state_offline\" data-group=\"offline\" class=\"state_block\">Offline</div>"
            + Block("offline", "1000006", "Gil", null) + Block("offline", "1000007", "Dan", null)
            + "</div></body></html>";
    }
    public const string PrivateHtml = "<html><body class=\"flat_page profile_page private_profile responsive_page \" ><div class=\"profile_private_info\">This profile is private.</div></body></html>";
    public const string EmptyHtml = "<html><body><div class=\"profile_friends search_results\" id=\"search_results\"><div id=\"search_results_empty\" class=\"search_results_none\">Sorry, there are no players to show.</div></div></body></html>";
    public const string ErrorHtml = "<html><body><div class=\"error_ctn\"><h3>The specified profile could not be found.</h3></div></body></html>";

    static void Pump(int ms)
    {
        var end = DateTime.Now.AddMilliseconds(ms);
        while (DateTime.Now < end) { var f = new System.Windows.Threading.DispatcherFrame(); System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => f.Continue = false)); System.Windows.Threading.Dispatcher.PushFrame(f); Thread.Sleep(5); }
    }
    static List<FrameworkElement> Tagged(DependencyObject d, Func<string, bool> ok)
    {
        var r = new List<FrameworkElement>(); var fe = d as FrameworkElement; if (fe != null && fe.Tag is string && ok((string)fe.Tag)) r.Add(fe);
        int n = 0; try { n = VisualTreeHelper.GetChildrenCount(d); } catch { }
        for (int i = 0; i < n; i++) r.AddRange(Tagged(VisualTreeHelper.GetChild(d, i), ok));
        return r;
    }
    static SteamSnap Snap()
    {
        long now = GameScan.Unix(DateTime.UtcNow);
        return new SteamSnap { Account = "123", At = DateTime.UtcNow, Games = new List<GameInfo> {
            new GameInfo { Key = "steam:1", Id = "1", Name = "Space Raiders", Launcher = "Steam", LauncherMinutes = 2520, LauncherLastPlayed = now - 3600 },
            new GameInfo { Key = "steam:2", Id = "2", Name = "Farm Story", Launcher = "Steam", LauncherMinutes = 860, LauncherLastPlayed = now - 86400 * 2 } },
            Ach = new List<SteamAchItem> { new SteamAchItem { AppId = "2", Game = "Farm Story", Name = "First Harvest", Unlocked = now - 7200 } } };
    }

    public static void Run(Action<string, bool> chk, string tmp)
    {
        string e = "", err;
        var all = SteamFriends.Parse(SampleHtml(), out err);
        var on = SteamFriends.Online(all);
        if (all == null || err != null || all.Count != 7 || on.Count != 5 || on[0].Game == null || on[1].Game == null || on[2].Game != null) e += " parse";
        if (all != null && (!all.Any(f => f.Name == "Tom & Jerry" && f.Game == "Baldur's Gate 3") || !all.Any(f => f.Name == "Noa" && f.Game == "Counter-Strike 2") || all.Where(f => !f.Online).Select(f => f.Name).OrderBy(x => x).SequenceEqual(new[] { "Dan", "Gil" }) == false)) e += " fields";
        if (SteamFriends.Parse(PrivateHtml, out err) != null || err != "private") e += " private";
        var em = SteamFriends.Parse(EmptyHtml, out err); if (em == null || em.Count != 0 || err != null) e += " empty";
        if (SteamFriends.Parse(ErrorHtml, out err) != null || err != "page") e += " errorpage";
        if (SteamFriends.Parse("", out err) != null || err != "page") e += " blank";
        if (SteamFriends.Url("76561197960265851") != "https://steamcommunity.com/profiles/76561197960265851/friends/") e += " url";
        if (SteamFriends.Fetch("123", out err) != null || err != "noacct") e += " badid";
        var t0 = new DateTime(2026, 12, 16, 12, 0, 0);
        if (!SteamFriends.Due(DateTime.MinValue, null, t0) || SteamFriends.Due(t0, null, t0.AddMinutes(2)) || !SteamFriends.Due(t0, null, t0.AddMinutes(3)) || SteamFriends.Due(t0, "net", t0.AddMinutes(4)) || !SteamFriends.Due(t0, "net", t0.AddMinutes(5)) || SteamFriends.Due(t0, "noacct", t0.AddHours(5))) e += " due";
        try { SteamFriends.TestGet = u => { throw new System.Net.WebException("offline"); }; if (SteamFriends.Fetch("76561197960265851", out err) != null || err != "net") e += " net"; } finally { SteamFriends.TestGet = null; }
        int miss = 0; foreach (var k in SteamFriendsLang.KeysForTest) foreach (var c in L.Codes) { string v = L.In(c, k); if (string.IsNullOrEmpty(v) || (c != "he" && v == k)) miss++; }
        if (miss > 0) e += " i18n(" + miss + ")";
        chk("Steam friends: the public friends page (saved sample HTML) is read - in a game with the game's name, online, offline left out; private list, empty list, error page and no network are told apart; refresh every 3 min (5 after a failure); 9 languages" + e, e == "");

        // the widget: real path (FriendsSource null), the page read through the test hook
        string w = ""; bool np = DeskCard.NoPlace; DeskCard.NoPlace = true; string wpo = WidgetStore.PathOverride; WidgetStore.PathOverride = Path.Combine(tmp, "widgets-steamfr-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".json");
        SteamWidget sw = null; string asked = null; int uiThread = Thread.CurrentThread.ManagedThreadId, fetchThread = -1; string page = SampleHtml(); bool fail = false;
        try
        {
            SteamData.FriendsSource = null; SteamData.TestSnap = Snap; SteamData.TestSales = () => new List<SteamSale>(); SteamWidget.ResetForTest();
            SteamFriends.TestGet = u => { asked = u; fetchThread = Thread.CurrentThread.ManagedThreadId; if (fail) throw new System.Net.WebException("offline"); return page; };
            WidgetStore.Update(c => { c.steam.on = true; c.steam.added = true; c.steam.parts = "friends"; });
            var wc = WidgetStore.Load().steam; sw = new SteamWidget(wc); sw.Apply(wc);
            // 1. the live path: shown off-screen, the page is read on a pool thread, never on the UI thread
            sw.Left = -30000; sw.Top = -30000; sw.ShowActivated = false; sw.Show();
            for (int i = 0; i < 60 && !Tagged(sw, t => t == "steam-friends-more" || t.StartsWith("steam-friends-why:x")).Any() && fetchThread < 0; i++) Pump(50);
            Pump(300);
            var tx = OfficialShots.AllTexts(sw).ToList();
            if (asked != "https://steamcommunity.com/profiles/76561197960265851/friends/") w += " url(" + asked + ")";
            if (fetchThread < 0 || fetchThread == uiThread) w += " ui-thread";
            if (!tx.Contains("Noa") || !tx.Any(x9 => x9.Trim('\u202B', '\u202C') == string.Format(L.T("משחק ב-{0}"), "Counter-Strike 2")) || !tx.Contains("Tom & Jerry") || !tx.Contains("Maya") || tx.Contains("Gil") || tx.Contains("Alex")) w += " list";
            // 2. a failed refresh keeps the last good list and says it's not up to date
            fail = true; sw.LoadForTest(); tx = OfficialShots.AllTexts(sw).ToList();
            if (!tx.Contains("Noa") || Tagged(sw, t => t == "steam-friends-stale").Count != 1) w += " stale";
            // 3. private / offline with no list yet: an honest short message, no names
            SteamWidget.ResetForTest(); fail = false; page = PrivateHtml; sw.LoadForTest(); tx = OfficialShots.AllTexts(sw).ToList();
            if (!tx.Contains(L.T("רשימת החברים פרטית")) || tx.Contains("Noa") || Tagged(sw, t => t == "steam-friends-why:private").Count != 1) w += " private";
            SteamWidget.ResetForTest(); fail = true; sw.LoadForTest(); tx = OfficialShots.AllTexts(sw).ToList();
            if (!tx.Contains(L.T("אין חיבור ל-Steam")) || Tagged(sw, t => t == "steam-friends-why:net").Count != 1) w += " offline";
            SteamWidget.ResetForTest(); fail = false; page = EmptyHtml; sw.LoadForTest(); if (!OfficialShots.AllTexts(sw).Contains(L.T("אין כרגע חברים מחוברים."))) w += " none";
            // 4. friends part off: nothing is read
            SteamWidget.ResetForTest(); asked = null; page = SampleHtml(); sw.TogglePart("friends"); Pump(300);
            if (asked != null || Tagged(sw, t => t == "steam-part:friends").Count != 0) w += " toggle";
        }
        catch (Exception ex) { w += " " + ex.GetType().Name + ": " + ex.Message; }
        finally
        {
            SteamFriends.TestGet = null; SteamData.TestSnap = null; SteamData.TestSales = null;
            try { if (sw != null) { sw.Stop(); sw.Close(); } } catch { } SteamWidget.ResetForTest(); WidgetStore.PathOverride = wpo; DeskCard.NoPlace = np;
        }
        chk("Steam widget friends: online friends and their games from the public page (read off the UI thread, every few minutes), last good list kept with a note when a refresh fails, short honest messages for a private list / no connection, the part's toggle still works" + w, w == "");
    }

    // --steamfriendsshot <outdir> [lang]: the Steam widget with the friends part read from the SAVED SAMPLE page (made-up names), off-screen
    public static int ShotCli(string[] a)
    {
        string outDir = a.Length > 1 ? a[1] : Path.Combine(Path.GetTempPath(), "dp-steamfriends"); Directory.CreateDirectory(outDir);
        string lang = a.Length > 2 ? a[2] : "en"; int made = 0; var log = new List<string>();
        string work = Path.Combine(Path.GetTempPath(), "dp-steamfriends-work-" + lang); Directory.CreateDirectory(work);
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += (s, e) =>
        {
            SteamWidget sw = null;
            try
            {
                L.Apply(lang); WidgetStore.PathOverride = Path.Combine(work, "widgets.json"); try { File.Delete(WidgetStore.PathOverride); } catch { }
                DeskCard.NoPlace = true; SteamData.TestSnap = Snap; SteamData.TestSales = () => new List<SteamSale> { new SteamSale { AppId = "9", Name = "Galaxy Quest", Pct = 40, Price = "$17.99", Was = "$29.99" } };
                SteamFriends.TestGet = u => SampleHtml(); SteamWidget.ResetForTest();
                foreach (var parts in new[] { "friends", "cont,time,ach,friends,sales" })
                {
                    var wc = new WCfg { on = true, added = true }; WidgetStore.FixOne(wc); wc.style = "dark"; wc.opacity = 100; wc.scale = 100; wc.parts = parts; WidgetStore.FixOne(wc);
                    sw = new SteamWidget(wc); sw.FlowDirection = FlowDirection.LeftToRight; sw.Apply(wc); sw.LoadForTest();
                    sw.Left = -30000; sw.Top = -30000; sw.ShowActivated = false; sw.Show(); sw.Left = -30000; sw.FlowDirection = FlowDirection.LeftToRight; Pump(900);   // like the store shots: a VisualBrush of a right-to-left window comes out mirrored
                    var fe = (FrameworkElement)sw.Content; fe.UpdateLayout();
                    int pw = (int)Math.Ceiling(fe.ActualWidth * 2), ph = (int)Math.Ceiling(fe.ActualHeight * 2), pad = 48;
                    var dv = new DrawingVisual();
                    using (var dc = dv.RenderOpen())
                    {
                        dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x1D, 0x3B, 0x6E), Color.FromRgb(0x6A, 0x2C, 0x70), 35), null, new Rect(0, 0, (pw + pad * 2) / 2.0, (ph + pad * 2) / 2.0));
                        dc.DrawRectangle(new VisualBrush(fe), null, new Rect(pad / 2.0, pad / 2.0, fe.ActualWidth, fe.ActualHeight));
                    }
                    var rtb = new RenderTargetBitmap(pw + pad * 2, ph + pad * 2, 192, 192, PixelFormats.Pbgra32); rtb.Render(dv);
                    var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
                    string name = lang + "-steam-" + (parts == "friends" ? "friends-only" : "full") + "-sample.png";
                    using (var fs = File.Create(Path.Combine(outDir, name))) enc.Save(fs);
                    sw.Stop(); sw.Close(); sw = null; made++; log.Add("shot " + name);
                }
            }
            catch (Exception ex) { log.Add("FAIL " + ex); }
            finally { try { if (sw != null) sw.Close(); } catch { } SteamFriends.TestGet = null; SteamData.TestSnap = null; SteamData.TestSales = null; File.WriteAllLines(Path.Combine(outDir, lang + "-steamfriends.log"), log); app.Shutdown(made == 2 ? 0 : 1); }
        };
        return app.Run();
    }

    // --steamfriendscheck <outfile>: reads the Steam account remembered on this PC and its public friends page ONCE; writes counts only (no names)
    public static int CheckCli(string[] a)
    {
        string outFile = a.Length > 1 ? a[1] : Path.Combine(Path.GetTempPath(), "dp-steamfriends-check.txt"); var log = new List<string>();
        try
        {
            var snap = SteamData.Read();
            log.Add("steam installed: " + !snap.NoSteam);
            log.Add("account found: " + (snap.Account != null));
            string id = SteamData.SteamId64(snap.Account);
            if (id != null)
            {
                string err; var l = SteamFriends.Fetch(id, out err);
                log.Add("result: " + (err ?? "ok"));
                if (l != null) { var on = SteamFriends.Online(l); log.Add("friends: " + l.Count + ", online: " + on.Count + ", in a game: " + on.Count(f => f.Game != null)); }
            }
        }
        catch (Exception ex) { log.Add("error: " + ex.GetType().Name); }
        File.WriteAllLines(outFile, log);
        return 0;
    }
}
