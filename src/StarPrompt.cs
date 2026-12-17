using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

// A quiet "enjoying DeskPods?" card in the hub window. It waits for a few hours of real running time,
// never shows on a first launch, and never shows while Game Mode is on. Star, a Microsoft Store rating, or X
// dismiss it for good; Later brings it back after a few more hours. The choice is kept in settings.json.
static class StarPrompt
{
    public const int FirstSec = 3 * 60 * 60;    // cumulative running time before the first prompt
    public const int SnoozeSec = 4 * 60 * 60;   // Later waits this many more seconds of use
    public const string StoreSearchUrl = "ms-windows-store://search/?query=DeskPods";
    public static string GitHubUrl { get { return UpdateNotice.RepoUrl; } }
    public static string LastOpened;            // selftest: the last link a button asked to open
    public static Action<string> TestOpen;      // selftest: set to skip the real browser / Store
    public static event Action GameModeChanged;
    public static event Action<Settings> UsageSaved;

    static readonly object gate = new object();
    static DispatcherTimer clock;
    static int lastTick, carryMs;

    public static bool ShouldShow(Settings s, bool gameMode)
    {
        if (s == null || s.starDone || !s.firstRunDone || gameMode) return false;
        int need = s.starDueSec > 0 ? s.starDueSec : FirstSec;
        return s.usageSec >= need;
    }
    public static void AddUsage(Settings s, int sec)
    {
        if (s == null || sec <= 0 || s.starDone) return;
        long sum = (long)s.usageSec + sec;
        s.usageSec = sum > int.MaxValue ? int.MaxValue : (int)sum;
    }
    // "Later": come back after SnoozeSec more seconds of use, counted from now (or from the current threshold if we are not there yet)
    public static void Later(Settings s)
    {
        if (s == null || s.starDone) return;
        int baseSec = s.usageSec;
        int need = s.starDueSec > 0 ? s.starDueSec : FirstSec;
        if (baseSec < need) baseSec = need;
        long due = (long)baseSec + SnoozeSec;
        s.starDueSec = due > int.MaxValue ? int.MaxValue : (int)due;
    }
    public static void DismissForever(Settings s) { if (s != null) s.starDone = true; }
    // ms-windows-store://review/?PFN=... when we have a real package family name; otherwise a Store search that cannot be a bad link
    public static string ReviewUrl(string pfn)
    {
        if (!SafeFamily(pfn)) return StoreSearchUrl;
        return "ms-windows-store://review/?PFN=" + pfn;
    }
    static bool SafeFamily(string pfn)
    {
        if (string.IsNullOrEmpty(pfn) || pfn.Length > 128) return false;
        for (int i = 0; i < pfn.Length; i++)
        {
            char c = pfn[i];
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '.' || c == '_' || c == '-') continue;
            return false;
        }
        return true;
    }
    public static void Open(string url)
    {
        if (string.IsNullOrEmpty(url)) return;
        LastOpened = url;
        if (TestOpen != null) { try { TestOpen(url); } catch { } return; }
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }
    public static void NotifyGameMode() { var h = GameModeChanged; if (h != null) try { h(); } catch { } }

    // elapsed wall time -> seconds of use. A jump longer than 90s is treated as one minute (sleep, or a stalled dispatcher), not as hours of use.
    public static int TakeSeconds(int elapsedMs, ref int carry)
    {
        if (elapsedMs <= 0) return 0;
        if (elapsedMs > 90000) elapsedMs = 60000;
        carry += elapsedMs;
        if (carry < 1000) return 0;
        int sec = carry / 1000;
        carry -= sec * 1000;
        return sec;
    }

    public static void StartClock(Dispatcher d)
    {
        if (clock != null || d == null) return;
        lastTick = Environment.TickCount;
        clock = new DispatcherTimer(DispatcherPriority.Background, d) { Interval = TimeSpan.FromSeconds(60) };
        clock.Tick += delegate { Pulse(); };
        clock.Start();
        try { var app = Application.Current; if (app != null) app.Exit += delegate { try { Pulse(); } catch { } }; } catch { }
    }
    static bool ShouldCount()
    {
        if (Program.IsHost) return true;
        try { return !Store.HostRunning(); } catch { return true; }
    }
    static void Pulse()
    {
        int now = Environment.TickCount;
        int dt = unchecked(now - lastTick);
        lastTick = now;
        int sec = TakeSeconds(dt, ref carryMs);
        if (sec <= 0 || !ShouldCount()) return;
        Settings saved = null;
        lock (gate)
        {
            Settings s;
            try { s = Store.LoadSettings(); } catch { return; }
            if (s.starDone) { try { if (clock != null) clock.Stop(); } catch { } return; }
            AddUsage(s, sec);
            try { Store.SaveSettings(s); } catch { return; }
            CopyHost(s);
            saved = s;
        }
        Raise(saved);
    }
    // every settings save from the hub merges the usage clock so a click cannot write an older hour-count back over settings.json
    public static void SaveUser(Settings edited)
    {
        if (edited == null) return;
        lock (gate)
        {
            Settings fresh = null;
            try { fresh = Store.LoadSettings(); } catch { }
            if (fresh != null && !object.ReferenceEquals(fresh, edited))
            {
                if (fresh.usageSec > edited.usageSec) edited.usageSec = fresh.usageSec;
                if (fresh.starDone) edited.starDone = true;
                if (fresh.starDueSec > edited.starDueSec) edited.starDueSec = fresh.starDueSec;
            }
            Store.SaveSettings(edited);
            CopyHost(edited);
        }
        Raise(edited);
    }
    static void CopyHost(Settings s)
    {
        try
        {
            var h = HostApp.Current;
            if (h == null || h.Settings == null || object.ReferenceEquals(h.Settings, s)) return;
            if (s.usageSec > h.Settings.usageSec) h.Settings.usageSec = s.usageSec;
            if (s.starDone) h.Settings.starDone = true;
            if (s.starDueSec > h.Settings.starDueSec) h.Settings.starDueSec = s.starDueSec;
        }
        catch { }
    }
    static void Raise(Settings s) { var h = UsageSaved; if (h != null) try { h(s); } catch { } }
}

// Hebrew is the key. en, ru, ar, es, fr, de, pt, zh. "אחר כך" and "סגור" already exist in Lang.cs.
static class StarLang
{
    public const string Body = "אהבתם את האפליקציה? נשמח שתביאו לנו כוכב בגיטהאב";
    public const string StoreLine = "נשמח גם לדירוג בחנות של Microsoft.";
    public const string StarBtn = "כוכב ב-GitHub";
    public const string StoreBtn = "דירוג בחנות Microsoft";
    public static readonly string[] KeysForTest = { Body, StoreLine, StarBtn, StoreBtn };
    public static void Add(Dictionary<string, string[]> tr)
    {
        if (!tr.ContainsKey(Body)) tr[Body] = new[] {
            "Enjoying the app? We'd love a star on GitHub",
            "Нравится приложение? Будем рады звезде на GitHub",
            "أعجبكم التطبيق؟ يسعدنا أن تمنحونا نجمة على GitHub",
            "¿Os gusta la aplicación? Nos encantaría una estrella en GitHub",
            "Vous aimez l'application ? Une étoile sur GitHub nous ferait plaisir",
            "Gefällt Ihnen die App? Über einen Stern auf GitHub würden wir uns freuen",
            "Gostaram do aplicativo? Ficaríamos felizes com uma estrela no GitHub",
            "喜欢这个应用吗？欢迎在 GitHub 上给我们一颗星" };
        if (!tr.ContainsKey(StoreLine)) tr[StoreLine] = new[] {
            "We'd also love a rating in the Microsoft Store.",
            "Будем рады и оценке в Microsoft Store.",
            "ويسعدنا أيضًا تقييم في متجر Microsoft.",
            "También nos encantaría una valoración en Microsoft Store.",
            "Un avis dans le Microsoft Store nous ferait aussi plaisir.",
            "Über eine Bewertung im Microsoft Store würden wir uns auch freuen.",
            "Também ficaríamos felizes com uma avaliação na Microsoft Store.",
            "也欢迎在 Microsoft Store 里给我们一个评分。" };
        if (!tr.ContainsKey(StarBtn)) tr[StarBtn] = new[] {
            "Star on GitHub",
            "Звезда на GitHub",
            "نجمة على GitHub",
            "Estrella en GitHub",
            "Étoile sur GitHub",
            "Stern auf GitHub",
            "Estrela no GitHub",
            "在 GitHub 上加星" };
        if (!tr.ContainsKey(StoreBtn)) tr[StoreBtn] = new[] {
            "Rate in the Microsoft Store",
            "Оценить в Microsoft Store",
            "تقييم في متجر Microsoft",
            "Valorar en Microsoft Store",
            "Noter dans le Microsoft Store",
            "Im Microsoft Store bewerten",
            "Avaliar na Microsoft Store",
            "在 Microsoft Store 中评分" };
    }
}

// Glass card inside the DeskPods window. It is not its own window, so showing it never activates anything and never takes focus.
class StarPromptBanner : Border
{
    public readonly Color Accent;
    public readonly bool StoreBuild;
    public readonly string Lang;
    public readonly Button StarBtn, LaterBtn, StoreBtn;
    public readonly Border CloseBtn;
    public readonly TextBlock BodyText, StoreText;
    readonly Func<Settings> live;
    readonly Action persist;
    static Color W(byte a) { return Color.FromArgb(a, 255, 255, 255); }

    public StarPromptBanner(Color accent, bool store, Func<Settings> live, Action persist)
    {
        Accent = accent; StoreBuild = store; Lang = L.Code; this.live = live; this.persist = persist;
        Tag = "star-prompt"; Focusable = false; FlowDirection = L.Flow;
        CornerRadius = new CornerRadius(16); Margin = new Thickness(28, 16, 28, 0); Padding = new Thickness(16, 13, 12, 13);
        BorderThickness = new Thickness(1); BorderBrush = new SolidColorBrush(Color.FromArgb(0x80, accent.R, accent.G, accent.B));
        Background = new SolidColorBrush(Color.FromArgb(0x24, accent.R, accent.G, accent.B));
        var rd = UI.Dict();
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.Children.Add(new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18), Background = new SolidColorBrush(accent), Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock { Text = "\uE734", FontFamily = Glass.Icons, FontSize = 16, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
        var tx = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        BodyText = UI.Lbl(L.T(StarLang.Body), 14.5, true, 1); tx.Children.Add(BodyText);
        StoreText = UI.Lbl(L.T(StarLang.StoreLine), 12.5, false, 0.75); StoreText.Margin = new Thickness(0, 3, 0, 0); StoreText.Tag = "star:store-copy";
        StoreText.Visibility = store ? Visibility.Visible : Visibility.Collapsed; tx.Children.Add(StoreText);
        var btns = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        StarBtn = UI.Btn(rd, L.T(StarLang.StarBtn), accent, Colors.White); StarBtn.Padding = new Thickness(14, 6, 14, 6); StarBtn.FontSize = 13; StarBtn.FontWeight = FontWeights.SemiBold; StarBtn.Margin = new Thickness(0, 0, 8, 0); StarBtn.Tag = "star:github";
        StarBtn.IsTabStop = false;
        StarBtn.Click += delegate { Act("star"); };
        LaterBtn = UI.Btn(rd, L.T("אחר כך"), W(0x24), Colors.White); LaterBtn.Padding = new Thickness(14, 6, 14, 6); LaterBtn.FontSize = 13; LaterBtn.Margin = new Thickness(0, 0, 8, 0); LaterBtn.Tag = "star:later"; LaterBtn.IsTabStop = false;
        LaterBtn.Click += delegate { Act("later"); };
        StoreBtn = UI.Btn(rd, L.T(StarLang.StoreBtn), Color.FromArgb(0x44, accent.R, accent.G, accent.B), Colors.White); StoreBtn.Padding = new Thickness(14, 6, 14, 6); StoreBtn.FontSize = 13; StoreBtn.Margin = new Thickness(0, 0, 8, 0); StoreBtn.Tag = "star:store"; StoreBtn.IsTabStop = false;
        StoreBtn.Visibility = store ? Visibility.Visible : Visibility.Collapsed;
        StoreBtn.Click += delegate { Act("store"); };
        btns.Children.Add(StarBtn); btns.Children.Add(StoreBtn); btns.Children.Add(LaterBtn);
        tx.Children.Add(btns);
        Grid.SetColumn(tx, 1); root.Children.Add(tx);
        CloseBtn = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(W(0x14)), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Top, Tag = "star:close", ToolTip = L.T("סגור"), Focusable = false,
            Child = new TextBlock { Text = "\u00D7", Foreground = new SolidColorBrush(W(0xDD)), FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -2, 0, 0) } };
        CloseBtn.MouseEnter += delegate { CloseBtn.Background = new SolidColorBrush(W(0x30)); };
        CloseBtn.MouseLeave += delegate { CloseBtn.Background = new SolidColorBrush(W(0x14)); };
        CloseBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; Act("close"); };
        CloseBtn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
        Grid.SetColumn(CloseBtn, 2); root.Children.Add(CloseBtn);
        Child = root;
    }
    void Act(string kind)
    {
        var s = live == null ? null : live();
        if (s == null) return;
        if (kind == "later") StarPrompt.Later(s);
        else if (kind == "store")
        {
            if (!StoreBuild) return;
            StarPrompt.DismissForever(s);
            StarPrompt.Open(StarPrompt.ReviewUrl(Pkg.FamilyName()));
        }
        else if (kind == "star")
        {
            StarPrompt.DismissForever(s);
            StarPrompt.Open(StarPrompt.GitHubUrl);
        }
        else StarPrompt.DismissForever(s);
        if (persist != null) persist();
    }
}
