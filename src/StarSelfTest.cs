using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

// Star prompt: usage threshold, snooze, permanent dismiss, Game Mode, the Store build, and all 9 languages. Part of --selftest.
static class StarSelfTest
{
    static void Pump(int ms)
    {
        var frame = new DispatcherFrame();
        var t = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(ms) };
        t.Tick += delegate { t.Stop(); frame.Continue = false; };
        t.Start();
        Dispatcher.PushFrame(frame);
    }
    static Settings Due(int sec) { return new Settings { firstRunDone = true, usageSec = sec, starDueSec = 0, starDone = false }; }
    static void Click(System.Windows.Controls.Button b) { b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent)); }
    public static void Run(Action<string, bool> chk, string tmp)
    {
        string lang = L.Setting; bool lite = GameMode.ForceLite; bool? pkg = Pkg.ForceForTest; string fam = Pkg.TestFamilyName;
        Action<string> openWas = StarPrompt.TestOpen; string openedWas = StarPrompt.LastOpened;
        Settings keep = null; try { keep = Store.LoadSettings(); } catch { }
        StarPrompt.TestOpen = delegate { };
        try { Logic(chk); } catch (Exception ex) { chk("star prompt: logic threw " + ex.GetType().Name + " " + ex.Message, false); }
        try { Persist(chk, keep); } catch (Exception ex) { chk("star prompt: persistence threw " + ex.GetType().Name + " " + ex.Message, false); }
        try { Languages(chk); } catch (Exception ex) { chk("star prompt: languages threw " + ex.GetType().Name + " " + ex.Message, false); }
        try { Hub(chk); } catch (Exception ex) { chk("star prompt: hub card threw " + ex.GetType().Name + " " + ex.Message, false); }
        finally
        {
            StarPrompt.TestOpen = openWas; StarPrompt.LastOpened = openedWas;
            Pkg.ForceForTest = pkg; Pkg.TestFamilyName = fam; GameMode.ForceLite = lite;
            try { L.Apply(lang); } catch { }
            try { if (keep != null) Store.SaveSettings(keep); } catch { }
        }
    }
    static void Logic(Action<string, bool> chk)
    {
        var fresh = new Settings();
        var early = Due(StarPrompt.FirstSec - 1);
        var ready = Due(StarPrompt.FirstSec);
        chk("star prompt: hidden on first launch and before 3 hours of running time, shown once that time is reached",
            !StarPrompt.ShouldShow(null, false) && !StarPrompt.ShouldShow(fresh, false)
            && !StarPrompt.ShouldShow(new Settings { firstRunDone = false, usageSec = StarPrompt.FirstSec + 100 }, false)
            && !StarPrompt.ShouldShow(early, false) && StarPrompt.ShouldShow(ready, false)
            && StarPrompt.GitHubUrl == "https://github.com/MatanBoo/DeskPods");
        chk("star prompt: Game Mode suppresses the prompt while it is active, and it is eligible again when Game Mode ends",
            !StarPrompt.ShouldShow(ready, true) && StarPrompt.ShouldShow(ready, false));

        var snooze = Due(StarPrompt.FirstSec + 30);
        StarPrompt.Later(snooze);
        bool hid = !snooze.starDone && snooze.starDueSec == snooze.usageSec + StarPrompt.SnoozeSec && !StarPrompt.ShouldShow(snooze, false);
        snooze.usageSec = snooze.starDueSec - 1;
        bool still = !StarPrompt.ShouldShow(snooze, false);
        snooze.usageSec = snooze.starDueSec;
        bool back = StarPrompt.ShouldShow(snooze, false);
        StarPrompt.Later(snooze);
        int second = snooze.starDueSec;
        snooze.usageSec = second;
        bool again = StarPrompt.ShouldShow(snooze, false) && second == StarPrompt.FirstSec + 30 + StarPrompt.SnoozeSec + StarPrompt.SnoozeSec;
        chk("star prompt: Later snoozes for 4 more hours of use and the prompt returns after that, including a second snooze", hid && still && back && again);

        var starred = Due(StarPrompt.FirstSec);
        StarPrompt.LastOpened = null;
        var card = new StarPromptBanner(Color.FromRgb(0xFF, 0x9F, 0x0A), false, () => starred, null);
        Click(card.StarBtn);
        starred.usageSec = starred.usageSec + StarPrompt.SnoozeSec * 3;
        int dueBefore = starred.starDueSec;
        StarPrompt.Later(starred);
        chk("star prompt: Star on GitHub opens https://github.com/MatanBoo/DeskPods and the prompt never returns",
            card.StarBtn.Tag as string == "star:github" && StarPrompt.LastOpened == "https://github.com/MatanBoo/DeskPods" && starred.starDone
            && !StarPrompt.ShouldShow(starred, false) && starred.starDueSec == dueBefore && !card.Focusable && !(card is Window));

        var closed = Due(StarPrompt.FirstSec);
        StarPrompt.LastOpened = null;
        var cardX = new StarPromptBanner(Color.FromRgb(0x0A, 0x84, 0xFF), false, () => closed, null);
        var down = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent };
        cardX.CloseBtn.RaiseEvent(down);
        closed.usageSec += 100000;
        chk("star prompt: the X button permanently dismisses the prompt and does not open a link",
            down.Handled && cardX.CloseBtn.Tag as string == "star:close" && closed.starDone && StarPrompt.LastOpened == null && !StarPrompt.ShouldShow(closed, false));

        int carry = 0;
        int a = StarPrompt.TakeSeconds(400, ref carry); int afterA = carry;
        int b = StarPrompt.TakeSeconds(700, ref carry); int afterB = carry;
        int slept = StarPrompt.TakeSeconds(5 * 60 * 60 * 1000, ref carry);
        var doneUse = new Settings { usageSec = 5, starDone = true };
        StarPrompt.AddUsage(doneUse, 10);
        chk("star prompt: running time counts seconds, a long sleep counts as one minute, and a dismissed prompt stops the clock",
            a == 0 && afterA == 400 && b == 1 && afterB == 100 && slept == 60 && carry == 100 && doneUse.usageSec == 5);

        Pkg.TestFamilyName = null; Pkg.ForceForTest = null;
        string live = Pkg.FamilyName();
        string liveUrl = StarPrompt.ReviewUrl(live);
        bool liveOk = string.IsNullOrEmpty(live) ? liveUrl == StarPrompt.StoreSearchUrl : liveUrl == "ms-windows-store://review/?PFN=" + live;
        bool built = StarPrompt.ReviewUrl("Contoso.DeskPods_8wekyb3d8bbwe") == "ms-windows-store://review/?PFN=Contoso.DeskPods_8wekyb3d8bbwe"
            && StarPrompt.ReviewUrl(null) == StarPrompt.StoreSearchUrl && StarPrompt.ReviewUrl("bad name") == StarPrompt.StoreSearchUrl && StarPrompt.ReviewUrl("") == StarPrompt.StoreSearchUrl;
        var plain = Due(StarPrompt.FirstSec);
        var noStore = new StarPromptBanner(Color.FromRgb(0x0A, 0x84, 0xFF), false, () => plain, null);
        StarPrompt.LastOpened = null;
        Click(noStore.StoreBtn);
        bool plainOk = noStore.StoreBtn.Visibility == Visibility.Collapsed && noStore.StoreText.Visibility == Visibility.Collapsed && !plain.starDone && StarPrompt.LastOpened == null;
        var rated = Due(StarPrompt.FirstSec);
        Pkg.TestFamilyName = "DeskPods_test123";
        var storeCard = new StarPromptBanner(Color.FromRgb(0x0A, 0x84, 0xFF), true, () => rated, null);
        StarPrompt.LastOpened = null;
        Click(storeCard.StoreBtn);
        bool rateOk = storeCard.StoreBuild && storeCard.StoreBtn.Visibility == Visibility.Visible && storeCard.StoreText.Text == L.T(StarLang.StoreLine)
            && StarPrompt.LastOpened == "ms-windows-store://review/?PFN=DeskPods_test123" && rated.starDone && !StarPrompt.ShouldShow(rated, false);
        var fb = Due(StarPrompt.FirstSec);
        Pkg.TestFamilyName = "";
        var fbCard = new StarPromptBanner(Color.FromRgb(0x0A, 0x84, 0xFF), true, () => fb, null);
        StarPrompt.LastOpened = null;
        Click(fbCard.StoreBtn);
        bool fbOk = StarPrompt.LastOpened == StarPrompt.StoreSearchUrl && fb.starDone;
        Pkg.TestFamilyName = null;
        chk("star prompt: the Store build adds the rating line and a rate button (review link when packaged, safe search fallback otherwise); other builds do not",
            liveOk && built && plainOk && rateOk && fbOk);
    }
    static void Persist(Action<string, bool> chk, Settings keep)
    {
        var js = new System.Web.Script.Serialization.JavaScriptSerializer();
        var round = new Settings { firstRunDone = true, usageSec = StarPrompt.FirstSec, starDueSec = StarPrompt.FirstSec + StarPrompt.SnoozeSec, starDone = true };
        var back = Store.ParseSettings(js.Serialize(round));
        var old = Store.ParseSettings("{\"firstRunDone\":true,\"language\":\"en\"}");
        var reset = Fx.ResetVisual(new Settings { starDone = true, usageSec = 9, starDueSec = 12, hoverOn = false, firstRunDone = true, language = "fr" });
        var merged = SettingsBackup.Merge(new Settings { starDone = false, usageSec = 10, starDueSec = 0, firstRunDone = true }, new Settings { starDone = true, usageSec = 50, starDueSec = 80, firstRunDone = true });
        var merged2 = SettingsBackup.Merge(new Settings { starDone = true, usageSec = 100, starDueSec = 0, firstRunDone = true }, new Settings { starDone = false, usageSec = 10, starDueSec = StarPrompt.FirstSec, firstRunDone = true });
        bool disk = false;
        try
        {
            var s = Store.LoadSettings();
            s.usageSec = StarPrompt.FirstSec - 1; s.starDueSec = 0; s.starDone = false; s.firstRunDone = true;
            Store.SaveSettings(s);
            var loaded = Store.LoadSettings();
            bool before = loaded.usageSec == StarPrompt.FirstSec - 1 && !loaded.starDone && !StarPrompt.ShouldShow(loaded, false);
            loaded.usageSec = StarPrompt.FirstSec;
            Store.SaveSettings(loaded);
            var again = Store.LoadSettings();
            disk = before && again.usageSec == StarPrompt.FirstSec && StarPrompt.ShouldShow(again, false);
        }
        finally { try { if (keep != null) Store.SaveSettings(keep); } catch { } }
        chk("star prompt: usage and the dismiss/snooze choice survive settings.json, an old file, a visual reset, and a settings import",
            back.usageSec == round.usageSec && back.starDueSec == round.starDueSec && back.starDone && !StarPrompt.ShouldShow(back, false)
            && old.usageSec == 0 && old.starDueSec == 0 && !old.starDone && !StarPrompt.ShouldShow(old, false)
            && reset.starDone && reset.usageSec == 9 && reset.starDueSec == 12 && reset.hoverOn && reset.language == "fr"
            && merged.starDone && merged.usageSec == 50 && merged.starDueSec == 80
            && merged2.starDone && merged2.usageSec == 100 && merged2.starDueSec == StarPrompt.FirstSec
            && disk);
    }
    static void Languages(Action<string, bool> chk)
    {
        int miss = 0;
        foreach (var k in StarLang.KeysForTest)
            foreach (var c in L.Codes)
            {
                string v = L.In(c, k);
                if (string.IsNullOrEmpty(v) || (c != "he" && v == k)) miss++;
            }
        string was = L.Setting;
        bool flow = false;
        try
        {
            L.Apply("he");
            var he = new StarPromptBanner(Color.FromRgb(0x0A, 0x84, 0xFF), true, () => Due(0), null);
            L.Apply("en");
            var en = new StarPromptBanner(Color.FromRgb(0x0A, 0x84, 0xFF), false, () => Due(0), null);
            L.Apply("ar");
            var ar = new StarPromptBanner(Color.FromRgb(0x0A, 0x84, 0xFF), false, () => Due(0), null);
            var brush = en.BorderBrush as SolidColorBrush;
            bool heOk = he.FlowDirection == FlowDirection.RightToLeft && he.BodyText.Text == StarLang.Body && he.StarBtn.Content as string == StarLang.StarBtn;
            bool enOk = en.FlowDirection == FlowDirection.LeftToRight && en.BodyText.Text == "Enjoying the app? We'd love a star on GitHub" && en.StarBtn.Content as string == "Star on GitHub" && en.LaterBtn.Content as string == "Later";
            bool arOk = ar.FlowDirection == FlowDirection.RightToLeft && ar.BodyText.Text == L.In("ar", StarLang.Body) && ar.BodyText.Text != StarLang.Body;
            bool colorOk = brush != null && brush.Color == Color.FromArgb(0x80, 0x0A, 0x84, 0xFF);
            flow = heOk && enOk && arOk && colorOk;
            string why = (heOk ? "" : " he") + (enOk ? "" : " en") + (arOk ? "" : " ar") + (colorOk ? "" : " color");
            chk("star prompt: all 9 languages have non-empty text for every new line, with RTL for Hebrew and Arabic and the accent color on the card (missing " + miss + why + ")",
                miss == 0 && StarLang.KeysForTest.Length == 4 && L.Codes.Length == 9 && flow && L.In("zh", StarLang.StarBtn) == "在 GitHub 上加星" && L.In("de", StarLang.StoreBtn) == "Im Microsoft Store bewerten");
        }
        finally { try { L.Apply(was); } catch { } }
    }
    static void Hub(Action<string, bool> chk)
    {
        ManagerWindow mw = null;
        string was = L.Setting;
        try
        {
            mw = new ManagerWindow(false); mw.ShowActivated = false; mw.ShowInTaskbar = false; mw.Left = -20000; mw.Top = 0; mw.Show(); mw.UpdateLayout();
            L.Apply("en"); mw.ApplyLang();
            mw.SetStarStateForTest(StarPrompt.FirstSec - 1, 0, false, true);
            bool early = mw.StarPromptHost.Visibility == Visibility.Collapsed && mw.StarBanner == null;
            mw.SetStarStateForTest(StarPrompt.FirstSec, 0, false, false);
            bool first = mw.StarPromptHost.Visibility == Visibility.Collapsed;
            mw.SetStarStateForTest(StarPrompt.FirstSec, 0, false, true);
            var shown = mw.StarBanner;
            bool up = mw.StarPromptHost.Visibility == Visibility.Visible && shown != null && shown.Tag as string == "star-prompt" && shown.BodyText.Text == L.In("en", StarLang.Body) && !shown.StarBtn.IsFocused;
            GameMode.ForceLite = true; mw.RefreshStarPrompt();
            bool quiet = mw.StarPromptHost.Visibility == Visibility.Collapsed;
            int notes = 0; Action hook = () => notes++;
            StarPrompt.GameModeChanged += hook;
            try { StarPrompt.NotifyGameMode(); Pump(40); }
            finally { StarPrompt.GameModeChanged -= hook; }
            GameMode.ForceLite = false; mw.RefreshStarPrompt();
            bool woke = mw.StarPromptHost.Visibility == Visibility.Visible && mw.StarBanner != null;
            bool wasStore = Pkg.IsPackaged;
            Pkg.ForceForTest = null; mw.RefreshStarPrompt();
            bool nativeStore = mw.StarBanner != null && (mw.StarBanner.StoreBtn.Visibility == Visibility.Visible) == wasStore && (mw.StarBanner.StoreText.Visibility == Visibility.Visible) == wasStore;
            Pkg.ForceForTest = true; mw.RefreshStarPrompt();
            bool storeOn = mw.StarBanner != null && mw.StarBanner.StoreBuild && mw.StarBanner.StoreBtn.Visibility == Visibility.Visible && mw.StarBanner.StoreText.Visibility == Visibility.Visible && mw.StarBanner.StoreText.Text.Length > 0;
            Pkg.ForceForTest = false; mw.RefreshStarPrompt();
            bool storeOff = mw.StarBanner != null && !mw.StarBanner.StoreBuild && mw.StarBanner.StoreBtn.Visibility == Visibility.Collapsed && mw.StarBanner.StoreText.Visibility == Visibility.Collapsed;
            L.Apply("ar"); mw.ApplyLang();
            bool rtl = mw.FlowDirection == FlowDirection.RightToLeft && mw.StarBanner != null && mw.StarBanner.FlowDirection == FlowDirection.RightToLeft && mw.StarBanner.BodyText.Text == L.In("ar", StarLang.Body);
            L.Apply("en"); mw.ApplyLang();
            bool ltr = mw.FlowDirection == FlowDirection.LeftToRight && mw.StarBanner != null && mw.StarBanner.BodyText.Text == "Enjoying the app? We'd love a star on GitHub";
            string why = (early ? "" : " early") + (first ? "" : " first") + (up ? "" : " show") + (quiet ? "" : " quiet") + (notes == 1 ? "" : " notify") + (woke ? "" : " wake") + (nativeStore ? "" : " native-store") + (storeOn ? "" : " store-on") + (storeOff ? "" : " store-off") + (rtl ? "" : " rtl") + (ltr ? "" : " ltr");

            bool xOk = false, xStays = false, later = false, laterWait = false, laterBack = false, star = false, starStays = false, rate = false;
            if (mw.StarBanner != null)
            {
            StarPrompt.LastOpened = null;
            var x = mw.StarBanner.CloseBtn;
            var down = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent };
            x.RaiseEvent(down);
            xOk = down.Handled && mw.StarDoneForTest && StarPrompt.LastOpened == null && mw.StarPromptHost.Visibility == Visibility.Collapsed;
            mw.SetStarStateForTest(StarPrompt.FirstSec + 5000, 0, true, true);
            xStays = mw.StarPromptHost.Visibility == Visibility.Collapsed;

            mw.SetStarStateForTest(StarPrompt.FirstSec + 10, 0, false, true);
            int used = mw.UsageForTest;
            StarPrompt.LastOpened = null;
            if (mw.StarBanner != null) Click(mw.StarBanner.LaterBtn);
            later = !mw.StarDoneForTest && mw.DueForTest == used + StarPrompt.SnoozeSec && StarPrompt.LastOpened == null && mw.StarPromptHost.Visibility == Visibility.Collapsed;
            mw.SetStarStateForTest(mw.DueForTest - 1, mw.DueForTest, false, true);
            laterWait = mw.StarPromptHost.Visibility == Visibility.Collapsed;
            mw.SetStarStateForTest(mw.DueForTest, mw.DueForTest, false, true);
            laterBack = mw.StarPromptHost.Visibility == Visibility.Visible;

            StarPrompt.LastOpened = null;
            if (mw.StarBanner != null) Click(mw.StarBanner.StarBtn);
            star = StarPrompt.LastOpened == StarPrompt.GitHubUrl && mw.StarDoneForTest && mw.StarPromptHost.Visibility == Visibility.Collapsed;
            mw.SetStarStateForTest(StarPrompt.FirstSec * 2, 0, true, true);
            starStays = mw.StarPromptHost.Visibility == Visibility.Collapsed;

            Pkg.ForceForTest = true; Pkg.TestFamilyName = "DeskPods_hub123";
            mw.SetStarStateForTest(StarPrompt.FirstSec, 0, false, true);
            StarPrompt.LastOpened = null;
            if (mw.StarBanner != null) Click(mw.StarBanner.StoreBtn);
            rate = StarPrompt.LastOpened == "ms-windows-store://review/?PFN=DeskPods_hub123" && mw.StarDoneForTest && mw.StarPromptHost.Visibility == Visibility.Collapsed;
            }
            why += (xOk ? "" : " x") + (xStays ? "" : " x-stays") + (later ? "" : " later") + (laterWait ? "" : " later-wait") + (laterBack ? "" : " later-back") + (star ? "" : " star") + (starStays ? "" : " star-stays") + (rate ? "" : " rate");
            chk("star prompt: the hub card waits out the threshold and first launch, hides for Game Mode, follows the Store flag, and Star / Later / X do what they say" + why,
                early && first && up && quiet && notes == 1 && woke && nativeStore && storeOn && storeOff && rtl && ltr && xOk && xStays && later && laterWait && laterBack && star && starStays && rate);
        }
        finally
        {
            try { L.Apply(was); } catch { }
            try { if (mw != null) mw.Close(); } catch { }
        }
    }
}
