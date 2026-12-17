using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

// ---------------------------------------------------------------- first run: about + language + accent color + opt-in automatic updates (fresh install; can be reopened from the update banner)
class WelcomeWindow : Window
{
    public readonly Settings St;
    public Action<Settings> Saver = s => Store.SaveSettings(s);
    public bool Done;
    public bool Reopened;   // opened again from the "update succeeded" banner or from Settings (firstRunDone already true)
    public Action Saved;    // v0.9.5: Save was clicked and the choices are in settings.json (Settings refreshes itself)
    public Action AccentChanged;   // v0.9.5: an accent swatch was picked and saved (Settings repaints with it right away)
    static WelcomeWindow openOne;  // v0.9.5: at most one reopened welcome window at a time
    // the same accent swatches as Settings
    public static readonly string[] Accents = { "#0A84FF", "#BF5AF2", "#FF375F", "#FF9F0A", "#30D158", "#64D2FF" };
    public Color CurrentAccent { get { return Accent; } }
    public Button GoButton;
    readonly ResourceDictionary rd = UI.Dict();
    readonly Border card = new Border();
    static Color W(byte a) { return Color.FromArgb(a, 255, 255, 255); }
    Color Accent { get { return Gfx.Parse(St.accent); } }

    // a fresh install = no settings.json yet (an upgrade from v0.9.0 / v0.9.1 gets firstRunDone = true from Store.LoadSettings) and no folders
    public static bool Needed(Settings s)
    {
        if (s == null || s.firstRunDone) return false;
        try { if (Store.LoadAll().Count > 0) return false; } catch { }
        return true;
    }
    public static void RunIfNeeded()
    {
        Settings s; try { s = Store.LoadSettings(); } catch { return; }
        if (!Needed(s)) { if (s != null && !s.firstRunDone) { s.firstRunDone = true; try { Store.SaveSettings(s); } catch { } } return; }
        var w = new WelcomeWindow(s);
        w.ShowDialog();
        if (!w.Done) w.Finish();   // closed with Esc / Alt+F4: keep the defaults (offline) and never ask again
    }

    // from the banner: current language / accent / auto-update pre-selected, non-modal, changes applied on Save
    public static WelcomeWindow OpenFromBanner()
    {
        var w = new WelcomeWindow(Store.LoadSettings(), true);
        if (Glass.Offscreen) { w.ShowActivated = false; w.Show(); } else { w.Show(); w.Activate(); }
        return w;
    }
    // v0.9.5: from the bottom of Settings (non-modal, centered on the Settings window). A second click just brings the open one to the front.
    public static WelcomeWindow OpenFrom(Window owner, Action saved, Action accentChanged)
    {
        if (openOne != null && openOne.IsLoaded) { try { openOne.Saved = saved; openOne.AccentChanged = accentChanged; openOne.Activate(); } catch { } return openOne; }
        var w = new WelcomeWindow(Store.LoadSettings(), true);
        w.Saved = saved; w.AccentChanged = accentChanged; openOne = w;
        w.Closed += (o, e) => { if (openOne == w) openOne = null; };
        try { if (owner != null && owner.IsVisible) { w.Owner = owner; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; } } catch { }
        if (Glass.Offscreen) { w.ShowActivated = false; w.Show(); } else { w.Show(); w.Activate(); }
        return w;
    }
    public WelcomeWindow(Settings s) : this(s, false) { }
    public WelcomeWindow(Settings s, bool reopened)
    {
        Reopened = reopened; string origLang = s == null ? "auto" : s.language;
        Closed += (o, e) => { if (Reopened && !Done) { try { L.Apply(origLang); } catch { } } };
        St = s ?? new Settings();
        Title = "DeskPods"; try { var ic = AppIcon.Wpf(); if (ic != null) Icon = ic; } catch { }
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
        Width = 560; SizeToContent = SizeToContent.Height; WindowStartupLocation = WindowStartupLocation.CenterScreen; UseLayoutRounding = true;
        FontFamily = Glass.Face("Segoe UI"); ShowInTaskbar = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        Resources.MergedDictionaries.Add(rd);
        card.CornerRadius = new CornerRadius(22); card.Margin = new Thickness(24); card.BorderThickness = new Thickness(1);
        card.BorderBrush = new SolidColorBrush(W(0x22));
        card.Background = new LinearGradientBrush(Color.FromRgb(0x24, 0x24, 0x2E), Color.FromRgb(0x14, 0x14, 0x19), 90);
        card.Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 0, Opacity = 0.55 };
        // v0.9.5 fix: only drag when the press was not on a clickable control (a DragMove move-loop would swallow the click)
        card.MouseLeftButtonDown += (o, e) => { try { if (!e.Handled && e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed && !Glass.Offscreen) DragMove(); } catch { } };
        Content = card;
        PreviewKeyDown += (o, e) => { if (e.Key == Key.Enter) { e.Handled = true; Finish(); } else if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
        Build();
    }
    // language picked: texts + reading direction change immediately
    public void SelectLanguage(string code)
    {
        St.language = L.Norm(code);
        L.Apply(St.language);
        Build();
    }
    public void SetAutoUpdate(bool on)
    {
        if (Pkg.IsPackaged) on = false;   // Microsoft Store builds have no GitHub auto-update switch
        St.autoUpdate = on; Build();
    }
    public void SetGamesFolder(bool on) { St.gamesFolder = on; Build(); }
    // accent swatch: the window repaints with it right away and it is saved to settings.json
    public void SelectAccent(string hex)
    {
        if (string.IsNullOrEmpty(hex)) return;
        St.accent = hex;
        if (Reopened) { try { var cur = Store.LoadSettings(); cur.accent = hex; Saver(cur); } catch { } }
        else { try { Saver(St); } catch { } }
        Build();
        if (Reopened && AccentChanged != null) { try { AccentChanged(); } catch { } }
    }
    public void Finish()
    {
        if (Pkg.IsPackaged) St.autoUpdate = false;   // the Store updates this build; don't keep a GitHub auto-update switch on
        St.language = L.Norm(St.language); St.firstRunDone = true; St.lastSeenVersion = Updater.Current; Done = true;
        bool gamesWas = false;
        if (Reopened)
        {   // keep everything else the user changed meanwhile (folders, settings window): only the welcome choices are written
            try { var cur = Store.LoadSettings(); gamesWas = cur.gamesFolder; cur.language = St.language; cur.accent = St.accent; cur.autoUpdate = St.autoUpdate; if (gamesWas && !St.gamesFolder && !Glass.Offscreen && !GamesHost.ConfirmOff(this)) St.gamesFolder = true; cur.gamesFolder = St.gamesFolder; if (!St.gamesFolder) cur.gamesOnlineArt = false; cur.firstRunDone = true; cur.lastSeenVersion = Updater.Current; Saver(cur); } catch { }
            if (gamesWas != St.gamesFolder && !Glass.Offscreen) { try { GamesHost.Apply(St.gamesFolder); } catch (Exception ex) { Crash.Log("Welcome(games)", ex); } }
            try { L.Apply(St.language); } catch { }
        }
        else { try { Saver(St); } catch { } }
        if (Saved != null) { try { Saved(); } catch (Exception ex) { Crash.Log("Welcome(saved)", ex); } }
        try { if (IsVisible) Close(); } catch { }
    }
    // v0.9.5 fix: act on the press and mark it handled, so the card's drag handler never starts a window move that eats the click.
    // (acting on the press also keeps the click even if the mouse moves a pixel before it is released)
    public static void Clickable(Border b, Action act)
    {
        b.MouseLeftButtonDown += (o, e) => { e.Handled = true; try { if (act != null) act(); } catch (Exception ex) { Crash.Log("Welcome(click)", ex); } };
        b.MouseLeftButtonUp += (o, e) => { e.Handled = true; };
    }
    void Build()
    {
        FlowDirection = L.Flow;
        var sp = new StackPanel { Margin = new Thickness(34, 30, 34, 28) };
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 18) };
        try
        {
            var src = AppIcon.Wpf();
            if (src != null) { var img = new System.Windows.Controls.Image { Source = src, Width = 56, Height = 56, Margin = new Thickness(0, 0, 16, 0) }; RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality); head.Children.Add(img); }
        }
        catch { }
        var ht = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        ht.Children.Add(UI.Lbl(L.T("ברוכים הבאים ל-DeskPods"), 24, true, 1));
        head.Children.Add(ht); sp.Children.Add(head);
        // what DeskPods is, in plain words
        var about = UI.Lbl(L.T("שולחן העבודה שלך, סוף סוף נקי. כל תיקייה היא תיקייה אמיתית עם הקבצים שלך, ואפשר לגרור סמלים פנימה, החוצה או מתיקייה לתיקייה."), 13.5, false, 0.72);
        about.Margin = new Thickness(0, -4, 0, 20); about.LineHeight = 20; about.Tag = "about"; sp.Children.Add(about);

        // language (same order as Settings: Auto, English, Hebrew, then the rest)
        sp.Children.Add(UI.Lbl(L.T("שפה"), 15.5, true, 1));
        var ld = UI.Lbl(L.T("שפת התוכנה. אוטומטי בוחר לפי שפת התצוגה של Windows."), 12.5, false, 0.55); ld.Margin = new Thickness(0, 3, 0, 10); sp.Children.Add(ld);
        var wrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 18) };
        var codes = new List<string> { "auto", "en" }; foreach (var lc in L.Codes) if (lc != "en") codes.Add(lc);
        string curSet = L.Norm(St.language);
        foreach (var code in codes)
        {
            string cd = code; bool on = cd == curSet;
            string text = cd == "auto" ? L.T("אוטומטי (לפי Windows)") : L.Native[Array.IndexOf(L.Codes, cd)];
            var lbl = UI.Lbl(text, 13.5, on, 1); lbl.TextWrapping = TextWrapping.NoWrap;
            if (cd != "auto") lbl.FlowDirection = L.IsRtlCode(cd) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            var c = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(0, 0, 6, 6), Cursor = Cursors.Hand, Child = lbl, Tag = "lang:" + cd,
                Background = on ? new SolidColorBrush(Accent) : new SolidColorBrush(W(0x1C)) };
            Clickable(c, () => SelectLanguage(cd));
            wrap.Children.Add(c);
        }
        sp.Children.Add(wrap);

        // accent color (same swatches as Settings): live preview + saved right away
        sp.Children.Add(UI.Lbl(L.T("צבע הדגשה"), 15.5, true, 1));
        var adesc = UI.Lbl(L.T("הצבע של הכפתורים, הבחירה וההדגשות."), 12.5, false, 0.55); adesc.Margin = new Thickness(0, 3, 0, 10); sp.Children.Add(adesc);
        var sw = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 18) };
        foreach (var hex in Accents)
        {
            string hx = hex; bool on = string.Equals(hx, St.accent, StringComparison.OrdinalIgnoreCase);
            var o = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(17), BorderThickness = new Thickness(2.5), Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Hand, Padding = new Thickness(2.5),
                BorderBrush = on ? Brushes.White : Brushes.Transparent, Tag = "accent:" + hx,
                Child = new Border { CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(Gfx.Parse(hx)) } };
            Clickable(o, () => SelectAccent(hx));
            sw.Children.Add(o);
        }
        sp.Children.Add(sw);

        // automatic updates (off by default). Hidden in the Microsoft Store build: the Store updates the app.
        if (!Pkg.IsPackaged)
        {
            var box = new Border { Background = new SolidColorBrush(W(0x12)), CornerRadius = new CornerRadius(16), Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 0, 10) };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var tx = new StackPanel();
            tx.Children.Add(UI.Lbl(L.T("עדכונים אוטומטיים"), 15.5, true, 1));
            var pn = UI.Lbl(L.T("בדיקה אוטומטית של GitHub Releases לעדכונים (אפס טלמטריה; כשכבוי, DeskPods נשאר אופליין לגמרי)."), 12.5, false, 0.6); pn.Margin = new Thickness(0, 3, 16, 0); tx.Children.Add(pn);
            g.Children.Add(tx);
            var tog = Toggle(St.autoUpdate, v => { St.autoUpdate = v; }); tog.Tag = "autoUpdate"; Grid.SetColumn(tog, 1); g.Children.Add(tog);
            box.Child = g; sp.Children.Add(box);
        }
        // Games folder (opt-in): asked once here, can be changed anytime in Settings
        var gbox = new Border { Background = new SolidColorBrush(W(0x12)), CornerRadius = new CornerRadius(16), Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 0, 10) };
        var gg = new Grid();
        gg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        gg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var gtx = new StackPanel();
        gtx.Children.Add(UI.Lbl(L.T("רוצה תיקיית משחקים?"), 15.5, true, 1));
        var gpn = UI.Lbl(L.T("DeskPods יכול למצוא לבד את המשחקים שלך מ-Steam, Epic ו-Xbox ולהציג אותם בתיקייה אחת עם התמונות, שעות המשחק ומתי שיחקת לאחרונה. אפשר להדליק ולכבות בכל רגע בהגדרות."), 12.5, false, 0.6); gpn.Margin = new Thickness(0, 3, 16, 0); gtx.Children.Add(gpn);
        gg.Children.Add(gtx);
        var gtog = Toggle(St.gamesFolder, v => { St.gamesFolder = v; }); gtog.Tag = "gamesFolder"; Grid.SetColumn(gtog, 1); gg.Children.Add(gtog);
        gbox.Child = gg; sp.Children.Add(gbox);
        var note = UI.Lbl(L.T("אפשר לשנות הכל בכל רגע בהגדרות."), 12, false, 0.45); note.Margin = new Thickness(2, 0, 0, 20); sp.Children.Add(note);

        card.BorderBrush = new SolidColorBrush(Color.FromArgb(0x88, Accent.R, Accent.G, Accent.B));
        var go = UI.Btn(rd, Reopened ? L.T("שמור") : L.T("בואו נתחיל"), Accent, Colors.White); GoButton = go; go.Padding = new Thickness(30, 11, 30, 11); go.FontSize = 15; go.FontWeight = FontWeights.SemiBold;
        go.HorizontalAlignment = HorizontalAlignment.Stretch; go.IsDefault = true; go.Click += (o, e) => Finish();
        sp.Children.Add(go);
        if (Reopened)
        {   // v0.9.5 fix: a clickable close x (same as Esc: closes without saving the unsaved choices)
            var root = new Grid(); root.Children.Add(sp);
            var x = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(W(0x14)), Cursor = Cursors.Hand, Tag = "close",
                HorizontalAlignment = L.IsRtl ? HorizontalAlignment.Left : HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12),
                Child = new TextBlock { Text = "\u00D7", Foreground = new SolidColorBrush(W(0xCC)), FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -2, 0, 0) } };
            x.MouseEnter += (o, e) => x.Background = new SolidColorBrush(W(0x30)); x.MouseLeave += (o, e) => x.Background = new SolidColorBrush(W(0x14));
            Clickable(x, () => Close());
            root.Children.Add(x); card.Child = root;
        }
        else card.Child = sp;
    }
    FrameworkElement Toggle(bool on, Action<bool> cb)
    {
        var track = new Border { Width = 50, Height = 30, CornerRadius = new CornerRadius(15), Cursor = Cursors.Hand, FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center };
        var knob = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Background = Brushes.White, Margin = new Thickness(3), Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 1, Opacity = 0.4 } };
        track.Child = knob;
        Action paint = () => { track.Background = new SolidColorBrush(on ? Accent : W(0x40)); knob.HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left; };
        paint();
        Clickable(track, () => { on = !on; paint(); cb(on); });
        return track;
    }
}

// ---------------------------------------------------------------- v0.9.5-beta: "Open welcome screen" button at the bottom of Settings
static class WelcomeLink
{
    public static readonly string[] LangKeys = {
        "פתח מסך פתיחה",
        "הצג שוב את מסך הפתיחה: הסבר קצר על DeskPods, שפה, צבע הדגשה ועדכונים אוטומטיים.",
        "כפתור חדש בתחתית ההגדרות פותח את מסך הפתיחה בכל רגע.",
        "שינויים במסך הפתיחה (שפה, צבע, עדכונים) מופיעים מיד גם בהגדרות.",
    };
}
