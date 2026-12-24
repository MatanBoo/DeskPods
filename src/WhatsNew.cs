using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

// ---------------------------------------------------------------- v0.9.3-beta: "Update succeeded" banner (once per update) + "What's new" (Info) window
// DeskPods always starts normally; the banner is a small non-blocking window in the corner, painted with the user's accent color.
static class UpdateNotice
{
    public const string RepoUrl = "https://github.com/MatanBoo/DeskPods";
    public static string ReleaseUrl(string version) { return Updater.ReleasesPage + "/tag/v" + Uri.EscapeDataString(version ?? Updater.Current); }

    // every new string of this feature (the self-test checks all 9 languages have them)
    public static readonly string[] LangKeys = {
        "DeskPods עודכן ל-v{0} בהצלחה!",
        "הכל עובד כרגיל. רוצה לראות מה חדש?",
        "מידע",
        "מסך פתיחה",
        "מה חדש ב-v{0}",
        "פתח ב-GitHub",
        "סגור",
        "שולחן העבודה שלך, סוף סוף נקי. כל תיקייה היא תיקייה אמיתית עם הקבצים שלך, ואפשר לגרור סמלים פנימה, החוצה או מתיקייה לתיקייה.",
        "צבע הדגשה",
        "הצבע של הכפתורים, הבחירה וההדגשות.",
        "הודעת \"העדכון עבר בהצלחה\" בצבע ההדגשה שלך, עם חלון \"מה חדש\" וכפתור מעבר ל-GitHub.",
        "מסך הפתיחה כולל עכשיו בחירת צבע הדגשה והסבר קצר על DeskPods.",
        "אפשר לפתוח שוב את מסך הפתיחה מההודעה ולשנות שפה, צבע ועדכונים בכל רגע.",
        "קל במיוחד על המחשב: כמעט 0% מעבד במנוחה, בלי Electron ובלי דפדפן מוסתר.",
    };
    // v0.9.5-beta highlights (Welcome button in Settings, live refresh) + the faster startup from v0.9.4 + the always-true "featherweight" line
    // v0.9.5: type-to-search, smart sort, folder color + symbol, settings backup, smooth mixed-refresh-rate animations
    // v0.10.0: Games folder, Game Mode, All folders view, smoothness, safe folder delete, Recycle Bin
    public static readonly string[] Highlights = Release0146.LangKeys;   // v0.14.6

    // pure decision (self-tested):
    //  * same lastSeenVersion as this build            -> no notice
    //  * relaunched by the updater (--just-updated)    -> notice
    //  * no settings.json before this start = fresh    -> no notice (the welcome screen handles a new user)
    //  * settings.json with an older lastSeenVersion   -> notice
    //  * settings.json from v0.9.0 - v0.9.2 (no lastSeenVersion) of a user who already set DeskPods up (firstRunDone or folders) -> notice
    public static bool ShouldShow(bool settingsExisted, Settings s, bool hadFolders, bool justUpdated, string current)
    {
        string last = s == null ? "" : (s.lastSeenVersion ?? "");
        if (string.Equals(last, current, StringComparison.OrdinalIgnoreCase)) return false;
        if (justUpdated) return true;
        if (!settingsExisted || s == null) return false;
        if (last.Length > 0) { try { return Updater.CompareVersions(current, last) > 0; } catch { return false; } }
        return s.firstRunDone || hadFolders;
    }

    static string SettingsPath { get { return Path.Combine(Store.Dir, "settings.json"); } }
    // called once at startup (host, or the manager when no host runs), before anything else writes settings.json
    public static bool Decide(bool justUpdated)
    {
        bool existed = false; try { existed = File.Exists(SettingsPath); } catch { }
        Settings s = null; try { s = Store.LoadSettings(); } catch { }
        bool folders = false; try { folders = Store.LoadAll().Count > 0; } catch { }
        bool show = ShouldShow(existed, s, folders, justUpdated, Updater.Current);
        // stamp this version: every later save of settings.json keeps it, so the banner appears once per update
        Store.SeenVersion = Updater.Current;
        // v0.9.5: the notice is kept in settings.json and shown inside the DeskPods window (no corner popup)
        string pending = s == null ? "" : (s.pendingUpdateNotice ?? "");
        if (show) pending = Updater.Current;
        Store.PendingNotice = pending;
        bool stamped = false;
        try { if (s != null) stamped = AboutInfo.NoteVersion(s, Updater.Current, DateTime.UtcNow); } catch { }
        if (existed && s != null && (s.lastSeenVersion != Updater.Current || (s.pendingUpdateNotice ?? "") != pending || stamped)) { try { Store.SaveSettings(Store.LoadSettings()); } catch { } }
        return show;
    }
    public static void OpenUrl(string url)
    {
        if (!Updater.IsTrustedUpdateUrl(url) && url != RepoUrl) url = RepoUrl;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }
    // markdown release notes -> the bullet lines only (plain text, max 10)
    public static List<string> ParseNotes(string md)
    {
        var r = new List<string>(); if (string.IsNullOrEmpty(md)) return r;
        foreach (var raw in md.Replace("\r", "").Split('\n'))
        {
            var x = raw.Trim(); if (!(x.StartsWith("- ") || x.StartsWith("* "))) continue;
            x = x.Substring(2).Replace("**", "").Replace("`", "").Trim();
            if (x.Length > 0) r.Add(x.Length > 220 ? x.Substring(0, 217) + "..." : x);
            if (r.Count >= 10) break;
        }
        return r;
    }
    // release notes saved by the updater next to the settings (optional); otherwise the built-in localized highlights
    public static List<string> Notes(string version)
    {
        // Store build: built-in lines only, with the widget-store sentence replaced. It never reads a GitHub release note.
        if (!Pkg.IsPackaged)
        {
            try
            {
                var f = Path.Combine(Store.Dir, "whatsnew-v" + version + ".txt");
                if (File.Exists(f))
                {
                    var l = ParseNotes(File.ReadAllText(f, System.Text.Encoding.UTF8));
                    if (l.Count > 0) return l;
                }
            }
            catch { }
        }
        return Highlights.Select(h => L.T(OwnerWidgets.Highlight(h))).ToList();
    }
}

class UpdateBanner : Window
{
    public readonly string Version;
    public readonly Color Accent;
    public readonly Border Card;
    public readonly Button InfoBtn, WelcomeBtn;
    readonly DispatcherTimer life = new DispatcherTimer { Interval = TimeSpan.FromSeconds(25) };
    static Color W(byte a) { return Color.FromArgb(a, 255, 255, 255); }

    public UpdateBanner(string version)
    {
        Version = version; Accent = Gfx.Parse(Store.LoadSettings().accent);
        Title = "DeskPods"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; Topmost = true;
        ResizeMode = ResizeMode.NoResize; ShowActivated = false; SizeToContent = SizeToContent.WidthAndHeight; FlowDirection = L.Flow; UseLayoutRounding = true;
        FontFamily = Glass.Face("Segoe UI"); TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        var rd = UI.Dict(); Resources.MergedDictionaries.Add(rd);

        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var chk = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(17), Background = new SolidColorBrush(Accent), Margin = new Thickness(0, 2, 14, 0), VerticalAlignment = VerticalAlignment.Top,
            Effect = new DropShadowEffect { Color = Accent, BlurRadius = 16, ShadowDepth = 0, Opacity = 0.7 },
            Child = new TextBlock { Text = "\u2713", Foreground = Brushes.White, FontSize = 17, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        g.Children.Add(chk);
        var tx = new StackPanel { MaxWidth = 300 };
        var t1 = UI.Lbl(string.Format(L.T("DeskPods עודכן ל-v{0} בהצלחה!"), version), 15.5, true, 1); tx.Children.Add(t1);
        var t2 = UI.Lbl(L.T("הכל עובד כרגיל. רוצה לראות מה חדש?"), 12.5, false, 0.65); t2.Margin = new Thickness(0, 3, 0, 12); tx.Children.Add(t2);
        var btns = new StackPanel { Orientation = Orientation.Horizontal };
        InfoBtn = UI.Btn(rd, L.T("מידע"), Accent, Colors.White); InfoBtn.Padding = new Thickness(16, 7, 16, 7); InfoBtn.FontSize = 13.5; InfoBtn.FontWeight = FontWeights.SemiBold; InfoBtn.Tag = "info";
        InfoBtn.Click += (s, e) => { try { new WhatsNewWindow(version).Present(); } catch (Exception ex) { Crash.Log("WhatsNew", ex); } Dismiss(); };
        WelcomeBtn = UI.Btn(rd, L.T("מסך פתיחה"), W(0x26), Colors.White); WelcomeBtn.Padding = new Thickness(16, 7, 16, 7); WelcomeBtn.FontSize = 13.5; WelcomeBtn.Margin = new Thickness(8, 0, 8, 0); WelcomeBtn.Tag = "welcome";
        WelcomeBtn.Click += (s, e) => { try { WelcomeWindow.OpenFromBanner(); } catch (Exception ex) { Crash.Log("Welcome(banner)", ex); } Dismiss(); };
        btns.Children.Add(InfoBtn); btns.Children.Add(WelcomeBtn); tx.Children.Add(btns);
        Grid.SetColumn(tx, 1); g.Children.Add(tx);
        var x = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = new SolidColorBrush(W(0x14)), Cursor = Cursors.Hand, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Top, Tag = "close",
            Child = new TextBlock { Text = "\u00D7", Foreground = new SolidColorBrush(W(0xCC)), FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -2, 0, 0) } };
        x.MouseEnter += (s, e) => x.Background = new SolidColorBrush(W(0x30)); x.MouseLeave += (s, e) => x.Background = new SolidColorBrush(W(0x14));
        // v0.9.5 fix: the banner itself is not draggable, but handle the press anyway so the x closes on the press
        x.MouseLeftButtonDown += (s, e) => { e.Handled = true; Dismiss(); };
        x.MouseLeftButtonUp += (s, e) => { e.Handled = true; };
        Grid.SetColumn(x, 2); g.Children.Add(x);

        Card = new Border
        {
            CornerRadius = new CornerRadius(20), Padding = new Thickness(18, 16, 14, 16), Margin = new Thickness(24), Child = g,
            Background = new LinearGradientBrush(Color.FromArgb(0xF2, 0x2C, 0x2C, 0x36), Color.FromArgb(0xF4, 0x17, 0x17, 0x1D), 90),
            BorderBrush = new SolidColorBrush(Accent), BorderThickness = new Thickness(1.6),
            Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 8, Direction = 270, Opacity = 0.55 },
            RenderTransformOrigin = new Point(0.5, 1)
        };
        var tt = new TranslateTransform(0, 26); Card.RenderTransform = tt;
        Content = Card;
        MouseEnter += (s, e) => life.Stop(); MouseLeave += (s, e) => life.Start();
        life.Tick += (s, e) => Dismiss();
        Loaded += (s, e) =>
        {
            var wa = SystemParameters.WorkArea;
            Left = L.IsRtl ? wa.Left + 6 : wa.Right - ActualWidth - 6; Top = wa.Bottom - ActualHeight - 6;
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            tt.BeginAnimation(TranslateTransform.YProperty, Motion.P(new DoubleAnimation(26, 0, TimeSpan.FromMilliseconds(380)) { EasingFunction = ease }));
            BeginAnimation(OpacityProperty, Motion.P(new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))));
            life.Start();
        };
    }
    public void Present() { Show(); }
    bool gone;
    public void Dismiss()
    {
        if (gone) return; gone = true; life.Stop();
        var f = Motion.P(new DoubleAnimation(0, TimeSpan.FromMilliseconds(220))); f.Completed += (s, e) => { try { Close(); } catch { } };
        BeginAnimation(OpacityProperty, f);
    }
}

class WhatsNewWindow : Window
{
    public readonly string Version;
    public readonly Button GitHubBtn;
    public readonly List<string> Items;
    static Color W(byte a) { return Color.FromArgb(a, 255, 255, 255); }

    public WhatsNewWindow(string version)
    {
        Version = version; var acc = Gfx.Parse(Store.LoadSettings().accent);
        Title = string.Format(L.T("מה חדש ב-v{0}"), version); try { var ic = AppIcon.Wpf(); if (ic != null) Icon = ic; } catch { }
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize; Topmost = true;
        Width = 520; SizeToContent = SizeToContent.Height; WindowStartupLocation = WindowStartupLocation.CenterScreen; UseLayoutRounding = true;
        FontFamily = Glass.Face("Segoe UI"); FlowDirection = L.Flow; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        var rd = UI.Dict(); Resources.MergedDictionaries.Add(rd);
        var card = new Border { CornerRadius = new CornerRadius(22), Margin = new Thickness(24), BorderThickness = new Thickness(1), BorderBrush = new SolidColorBrush(W(0x22)),
            Background = new LinearGradientBrush(Color.FromArgb(0xF5, 0x26, 0x26, 0x30), Color.FromArgb(0xF7, 0x14, 0x14, 0x19), 90),
            Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 0, Opacity = 0.55 } };
        card.MouseLeftButtonDown += (o, e) => { try { if (!e.Handled && e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed && !Glass.Offscreen) DragMove(); } catch { } };
        var sp = new StackPanel { Margin = new Thickness(32, 28, 32, 26) };
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
        try { var src = AppIcon.Wpf(); if (src != null) { var img = new System.Windows.Controls.Image { Source = src, Width = 44, Height = 44, Margin = new Thickness(0, 0, 14, 0) }; RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality); head.Children.Add(img); } } catch { }
        var ht = UI.Lbl(Title, 22, true, 1); ht.VerticalAlignment = VerticalAlignment.Center; head.Children.Add(ht);
        sp.Children.Add(head);
        Items = UpdateNotice.Notes(version);
        foreach (var it in Items)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var dot = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(acc), Margin = new Thickness(0, 7, 12, 0), VerticalAlignment = VerticalAlignment.Top };
            row.Children.Add(dot);
            var t = UI.Lbl(it, 14, false, 0.88); Grid.SetColumn(t, 1); row.Children.Add(t);
            sp.Children.Add(row);
        }
        var bar = new Grid { Margin = new Thickness(0, 14, 0, 0) };
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        GitHubBtn = UI.Btn(rd, L.T("פתח ב-GitHub"), acc, Colors.White); GitHubBtn.FontSize = 15; GitHubBtn.FontWeight = FontWeights.SemiBold; GitHubBtn.Padding = new Thickness(22, 11, 22, 11);
        GitHubBtn.Tag = UpdateNotice.ReleaseUrl(version); GitHubBtn.HorizontalAlignment = HorizontalAlignment.Stretch; GitHubBtn.IsDefault = true;
        GitHubBtn.Click += (s, e) => UpdateNotice.OpenUrl((string)GitHubBtn.Tag);
        bar.Children.Add(GitHubBtn);
        var close = UI.Btn(rd, L.T("סגור"), W(0x22), Colors.White); close.FontSize = 15; close.Padding = new Thickness(22, 11, 22, 11); close.Margin = new Thickness(10, 0, 0, 0); close.IsCancel = true;
        close.Click += (s, e) => Close(); Grid.SetColumn(close, 1); bar.Children.Add(close);
        sp.Children.Add(bar);
        card.Child = sp; Content = card;
        PreviewKeyDown += (o, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
    }
    public void Present() { if (Glass.Offscreen) { ShowActivated = false; Show(); } else { Show(); Activate(); } }
}

// ---------------------------------------------------------------- v0.9.5-beta: the "update succeeded" notice as an in-app banner inside the DeskPods window
class InAppUpdateBanner : Border
{
    public readonly string Version;
    public readonly Color Accent;
    public readonly string Lang = L.Code;
    public readonly Button InfoBtn, WelcomeBtn;
    public readonly Border CloseBtn;
    static Color W(byte a) { return Color.FromArgb(a, 255, 255, 255); }

    public InAppUpdateBanner(string version, Color accent)
    {
        Version = version; Accent = accent; Tag = "update-banner";
        CornerRadius = new CornerRadius(16); Margin = new Thickness(28, 22, 28, 0); Padding = new Thickness(16, 13, 12, 13);
        BorderThickness = new Thickness(1.5); BorderBrush = new SolidColorBrush(accent);
        Background = new SolidColorBrush(Color.FromArgb(0x38, accent.R, accent.G, accent.B));
        FlowDirection = L.Flow;
        var rd = UI.Dict();

        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.Children.Add(new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(accent), Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = "\u2713", Foreground = Brushes.White, FontSize = 16, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
        var tx = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
        tx.Children.Add(UI.Lbl(string.Format(L.T("DeskPods עודכן ל-v{0} בהצלחה!"), version), 15, true, 1));
        var t2 = UI.Lbl(L.T("הכל עובד כרגיל. רוצה לראות מה חדש?"), 12.5, false, 0.7); t2.Margin = new Thickness(0, 2, 0, 0); tx.Children.Add(t2);
        Grid.SetColumn(tx, 1); g.Children.Add(tx);
        var btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        InfoBtn = UI.Btn(rd, L.T("מידע"), accent, Colors.White); InfoBtn.Padding = new Thickness(16, 7, 16, 7); InfoBtn.FontSize = 13.5; InfoBtn.FontWeight = FontWeights.SemiBold; InfoBtn.Tag = "banner:info";
        WelcomeBtn = UI.Btn(rd, L.T("מסך פתיחה"), W(0x26), Colors.White); WelcomeBtn.Padding = new Thickness(16, 7, 16, 7); WelcomeBtn.FontSize = 13.5; WelcomeBtn.Margin = new Thickness(8, 0, 0, 0); WelcomeBtn.Tag = "banner:welcome";
        btns.Children.Add(InfoBtn); btns.Children.Add(WelcomeBtn);
        Grid.SetColumn(btns, 2); g.Children.Add(btns);
        CloseBtn = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(W(0x14)), Cursor = Cursors.Hand, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Tag = "banner:close", ToolTip = L.T("סגור"),
            Child = new TextBlock { Text = "\u00D7", Foreground = new SolidColorBrush(W(0xDD)), FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -2, 0, 0) } };
        CloseBtn.MouseEnter += (s, e) => CloseBtn.Background = new SolidColorBrush(W(0x30)); CloseBtn.MouseLeave += (s, e) => CloseBtn.Background = new SolidColorBrush(W(0x14));
        Grid.SetColumn(CloseBtn, 3); g.Children.Add(CloseBtn);
        Child = g;
    }
}

// ---------------------------------------------------------------- v0.10.0-beta: built-in "What's new" lines (all 9 languages, self-tested)
static class Release010
{
    public static readonly string[] LangKeys = {
        "תיקיית משחקים: כל המשחקים שלך במקום אחד, עם חלון פרטים ומיון לפי שם או לפי המשחק האחרון.",
        "מצב משחק: בזמן משחק הסמלים נשארים על המסך, בלי אפקטים, כדי שהמחשב יישאר מהיר.",
        "תצוגת \"כל התיקיות\": עריכה וסידור של כמה תיקיות בבת אחת.",
        "גלילה חלקה, וכל האנימציות (כולל ריבוע הגרירה) רצות בקצב הרענון של המסך.",
        "מחיקת תיקייה מחזירה את הקבצים שלך לשולחן העבודה ושולחת את קיצורי הדרך לסל המיחזור.",
        "סל המיחזור בתפריט וגם כאריח, ופחות זיכרון בזמן מנוחה.",
    };
}

// ---------------------------------------------------------------- v0.13.7-beta: built-in "What's new" lines (all 9 languages, self-tested)
static class Release0137
{
    // the version these lines describe: the self-test fails if the app version moves on without new lines
    public const string Version = "0.13.7-beta";
    public static readonly string[] LangKeys = {
        "ווידג'טים על שולחן העבודה: שעון, מזג אוויר, מניות, מוזיקה, ביצועי מחשב, טיימר, לוח שנה ופתקים.",
        "חנות ווידג'טים: ווידג'טים רשמיים ושל הקהילה, עם סימון אימות.",
        "תיקייה נעולה: הקבצים בה מוצפנים ונפתחים רק עם סיסמה או עם Windows Hello.",
        "אפשר לגרור את סל המיחזור לתוך תיקיות.",
        "שעונים בעולם: בוחרים ערים מכל העולם, בכל שפה, ומסדרים אותן.",
        "כל הווידג'טים וכל הטקסטים החדשים ב־9 שפות.",
        "תיקוני יציבות ובאגים: שמירה בטוחה יותר של תיקיות והגדרות, ועדכון אוטומטי של ווידג'טים מהקהילה.",
        "הסלוגן החדש שלנו: \"שולחן העבודה שלך, סוף סוף נקי.\""
    };
}

// ---------------------------------------------------------------- v0.14.0-beta: built-in "What's new" lines (all 9 languages, self-tested)
static class Release0140
{
    // the version these lines describe: the self-test fails if the app version moves on without new lines
    public const string Version = "0.14.0-beta";
    public static readonly string[] LangKeys = {
        "לוח שנה: חגים ומועדים מיהדות, מנצרות ומאסלאם, וימים בין־לאומיים כמו יום האם ויום הבירה.",
        "בוחרים מה להציג בלוח השנה: קבוצות שלמות או חגים בודדים.",
        "הימים שלי: מוסיפים ימים מיוחדים משלך, עורכים ומוחקים אותם, עם אפשרות לחזרה כל שנה.",
        "ווידג'ט מצלמה ומיקרופון: משתיקים את המיקרופון בלחיצה ורואים איזו אפליקציה משתמשת במצלמה או במיקרופון.",
        "ווידג'ט Steam גדול: המשך לשחק, זמן משחק, הישגים אחרונים, חברים מחוברים ומבצעים מרשימת המשאלות, וכל חלק נדלק ונכבה ישר מהווידג'ט.",
        "12 ווידג'טים חדשים: פינג ורשת, הורדות אחרונות, סוללת אביזרים, צילום מסך והקלטה, התרעות חירום, מעקב מים, מילה וציטוט יומי, הרגלים יומיים, רדיו, חדשות, טיימר לבישול וסטטוס Discord.",
        "חזרה לגרסה קודמת: בהגדרות > עדכונים בוחרים כל גרסה שפורסמה, והיא מותקנת אוטומטית.",
        "ווידג'טים חדשים מסומנים \"נוצר על ידי המפתח\" עד שייבדקו לעומק.",
        "רשימת \"מה חדש\" באפליקציה מציגה עכשיו את השינויים של הגרסה הנוכחית.",
    };
}

// ---------------------------------------------------------------- v0.14.1-beta: built-in "What's new" lines (all 9 languages, self-tested)
static class Release0141
{
    // the version these lines describe: the self-test fails if the app version moves on without new lines
    public const string Version = "0.14.1-beta";
    public static readonly string[] LangKeys = {
        "חנות ווידג'טים חדשה בתוך האפליקציה, ומשם גם מורידים ווידג'טים של הקהילה.",
        "בהתקנה חדשה שמונה ווידג'טים מובנים כבר מותקנים: מניות, מוזיקה, שעון, מזג אוויר, ביצועים, טיימר, לוח שנה והאזנה. רק השעון ולוח השנה מופיעים על המסך.",
        "אפשר להוסיף או למחוק כל ווידג'ט בכל רגע, ומחיקה שואלת קודם.",
        "הסימונים \"מאומת\" ו\"מומלץ\" מופיעים רק על ווידג'טים שנבדקו באמת, כולל בדיקת אבטחה.",
        "חברים מחוברים ב-Steam עובדים עכשיו בלי מפתח API ובלי התחברות.",
    };
}

// ---------------------------------------------------------------- v0.14.2-beta: built-in "What's new" lines (all 9 languages, self-tested)
static class Release0142
{
    // the version these lines describe: the self-test fails if the app version moves on without new lines
    public const string Version = "0.14.2-beta";
    public static readonly string[] LangKeys = {
        "שימוש נמוך בהרבה בזיכרון בזמן מנוחה: כ-41 MB במקום כ-91 MB, אחרי שתוקן שעון שחרור הזיכרון במנוחה.",
        "תוקנו 9 באגים של יציבות ודליפות משאבים מאחורי הקלעים, כולל תפריטי מערכת ויעדי גרירה, ניקוי מעקב כרטיס המסך, שמירת גיבוי של הווידג'טים, ניקוי מעקב הקבצים, ועוד.",
        "עבודה קלה ומהירה יותר ברקע: גופנים והשפה נשמרים בזיכרון, פחות ציור מיותר של ווידג'טים, וקוד שלא בשימוש הוסר.",
        "אותו מראה ואותה התנהגות. הכל עובד בדיוק כמו קודם, רק נקי וקל יותר.",
    };
}

// ---------------------------------------------------------------- v0.14.3-beta: built-in "What's new" lines (all 9 languages, self-tested)
static class Release0143
{
    // the version these lines describe: the self-test fails if the app version moves on without new lines
    public const string Version = "0.14.3-beta";
    public static readonly string[] LangKeys = {
        "חיפוש בתוך האפליקציה לפי הגדרות, ווידג'טים, תיקיות וחנות. התאמות לשם מופיעות קודם, ומתחתיהן התאמות בתיאור.",
        "מסך ההגדרות ממלא את החלון, עם עץ קטגוריות שנפתח ונסגר בצד.",
        "קטגוריה בהגדרות נפתחת בגלילה למטה ונסגרת בגלילה למעלה. לחיצה על החץ סוגרת את הקטגוריה גם כשהיא העמוד הפתוח.",
        "חיפוש ההגדרות הוא כפתור זכוכית מגדלת ליד הכותרת הגדרות, ומחפש בכל ההגדרות.",
        "תוקן הבאג שבו הדף קפץ חזרה לראש אחרי לחיצה, גם בהגדרות וגם בווידג'טים.",
        "הוסר התג \"מפתח\" מווידג'ט Discord.",
        "תוקנה הבעיה שבה שני עותקים של DeskPods יכלו לרוץ יחד.",
    };
}

// ---------------------------------------------------------------- v0.14.4-beta: built-in "What's new" lines (all 9 languages, self-tested)
static class Release0144
{
    // the version these lines describe: the self-test fails if the app version moves on without new lines
    public const string Version = "0.14.4-beta";
    public static readonly string[] LangKeys = {
        "מודולים בהגדרות: אפשר לכבות, למחוק או להתקין מחדש כל אחת מ-8 התכונות בנפרד (תיקיות שולחן העבודה, ווידג'טים, תיקיית משחקים, חיפוש בתוך התוכנה, תיקיות נעולות, ווידג'טים מהקהילה, סל המיחזור ומצב משחק).",
        "אימות ותיקון בהגדרות, בעמוד אודות: בודק את DeskPods.exe, את קובצי המודולים ואת הווידג'טים מהקהילה שמותקנים, מדווח על בעיה, ומציע תיקון בלחיצה אחת עם גיבוי קודם.",
        "כפתורים מהירים בעמוד אודות לפתיחת תיקיית הווידג'טים ותיקיית התוכנה.",
        "תוויות אוטומטיות על ווידג'טים רשמיים ומהקהילה, שמראות אם הם מתחברים לאינטרנט ולאילו אתרים.",
    };
}

// ---------------------------------------------------------------- v0.14.5-beta: built-in "What's new" lines (all 9 languages, self-tested)
static class Release0145
{
    // the version these lines describe: the self-test fails if the app version moves on without new lines
    public const string Version = "0.14.5-beta";
    public static readonly string[] LangKeys = {
        "פיצול מודולים אמיתי: כל 8 מודולי התכונות (תיקיות שולחן העבודה, ווידג'טים, תיקיית משחקים, חיפוש בתוך התוכנה, תיקיות נעולות, ווידג'טים מהקהילה, סל המיחזור ומצב משחק) נמצאים עכשיו בקובצי DLL נפרדים בתיקייה modules, במקום בתוך DeskPods.exe. DeskPods.exe קטן מכ־5.06 MB לכ־3.91 MB.",
        "כיבוי או מחיקה של מודול מונעים עכשיו באמת את טעינת הקוד שלו. מודול שנמחק נשאר מוסר עד שמשתמשים בתיקון או בהתקנה מ-GitHub.",
    };
}

// ---------------------------------------------------------------- v0.14.6-beta: built-in "What's new" lines (all 9 languages, self-tested)
static class Release0146
{
    // the version these lines describe: the self-test fails if the app version moves on without new lines
    public const string Version = "0.14.6-beta";
    public static readonly string[] LangKeys = {
        "תיקיות בתוך תיקיות: גוררים תיקייה על תיקייה אחרת, והיא גדלה עם טבעת הדגשה ותג +, או יוצרים תיקיית משנה בתוך תיקייה פתוחה. אפשר לקנן בלי הגבלת עומק. חץ החזרה ופירורי הלחם לוקחים צעד אחורה, ולחיצה על שולחן העבודה מחזירה ישר לשולחן העבודה מכל עומק.",
        "שימוש נמוך בהרבה בזיכרון: כ-22–37 MB במנהל המשימות במקום כ-60–70 MB, עם אריחי תיקיות מהירים וחלקים יותר על שולחן העבודה ופחות עבודה ברקע.",
    };
}
