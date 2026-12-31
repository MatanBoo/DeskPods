using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

// Automatic day / night look. Off (default) keeps the current dark glass exactly as it is.
// Follow Windows reads AppsUseLightTheme and reacts to UserPreferenceChanged / WM_SETTINGCHANGE (no polling).
// Schedule uses one timer aimed at the next switch, never a 1-second poll.
static class Theme
{
    public static bool Day;
    public static event Action Changed;

    public static Color Text { get { return Day ? Color.FromRgb(0x1C, 0x1C, 0x22) : Colors.White; } }
    public static Color TextMuted { get { return Day ? Color.FromArgb(0xB0, 0x1C, 0x1C, 0x22) : Color.FromArgb(0x99, 255, 255, 255); } }
    public static Brush TextBrush { get { return new SolidColorBrush(Text); } }
    public static Brush TextMutedBrush { get { return new SolidColorBrush(TextMuted); } }
    public static Color Hairline { get { return Day ? Color.FromArgb(0x28, 0x1C, 0x1C, 0x22) : Color.FromArgb(0x12, 255, 255, 255); } }
    public static Color Overlay(byte nightAlpha) { return Day ? Color.FromArgb(nightAlpha, 0x1C, 0x1C, 0x22) : Color.FromArgb(nightAlpha, 255, 255, 255); }
    public static Color Card { get { return Day ? Color.FromArgb(0x66, 255, 255, 255) : Color.FromArgb(0x12, 255, 255, 255); } }
    public static Color WinTop { get { return Day ? Color.FromRgb(0xF4, 0xF5, 0xF8) : Color.FromRgb(0x1F, 0x1F, 0x28); } }
    public static Color WinBot { get { return Day ? Color.FromRgb(0xE6, 0xE8, 0xEE) : Color.FromRgb(0x14, 0x14, 0x19); } }
    public static Color Side { get { return Day ? Color.FromArgb(0x55, 255, 255, 255) : Color.FromArgb(0x55, 0, 0, 0); } }
    public static Color TileTop { get { return Day ? Color.FromRgb(0xF2, 0xF3, 0xF7) : Color.FromRgb(0x56, 0x56, 0x66); } }
    public static Color TileBot { get { return Day ? Color.FromRgb(0xD4, 0xD7, 0xE0) : Color.FromRgb(0x1A, 0x1A, 0x22); } }
    public static Color TileRim { get { return Day ? Color.FromArgb(0x88, 0x1C, 0x1C, 0x22) : Color.FromArgb(0x66, 255, 255, 255); } }
    public static Color PanelTop { get { return Day ? Color.FromRgb(0xF6, 0xF7, 0xFA) : Color.FromRgb(0x2E, 0x2E, 0x38); } }
    public static Color PanelBot { get { return Day ? Color.FromRgb(0xE4, 0xE6, 0xEE) : Color.FromRgb(0x16, 0x16, 0x1C); } }
    public static Color FrostTop { get { return Day ? Color.FromRgb(0xF7, 0xF8, 0xFB) : Color.FromRgb(0x34, 0x34, 0x3E); } }
    public static Color FrostBot { get { return Day ? Color.FromRgb(0xE8, 0xEA, 0xF0) : Color.FromRgb(0x18, 0x18, 0x1E); } }
    public static Color ToastTop { get { return Day ? Color.FromRgb(0xF7, 0xF8, 0xFB) : Color.FromRgb(0x34, 0x34, 0x3E); } }
    public static Color ToastBot { get { return Day ? Color.FromRgb(0xE8, 0xEA, 0xF0) : Color.FromRgb(0x1A, 0x1A, 0x20); } }
    public static Color Pill { get { return Day ? Color.FromArgb(0xE8, 0xF4, 0xF5, 0xF8) : Color.FromArgb(0xC4, 30, 30, 38); } }
    public static Color Flash { get { return Day ? Color.FromArgb(0xF0, 0xF4, 0xF5, 0xF8) : Color.FromArgb(0xE6, 30, 30, 36); } }
    public static Color Dim { get { return Day ? Color.FromArgb(0x55, 255, 255, 255) : Color.FromArgb(0x66, 0, 0, 0); } }
    public static Color LabelShadow { get { return Day ? Color.FromArgb(0x66, 255, 255, 255) : Colors.Black; } }
    public static Color BtnGhost { get { return Day ? Color.FromArgb(0x22, 0x1C, 0x1C, 0x22) : Color.FromArgb(0x2E, 255, 255, 255); } }
    public static Color BtnFg { get { return Day ? Color.FromRgb(0x1C, 0x1C, 0x22) : Colors.White; } }
    public static Color HoverFill { get { return Day ? Color.FromArgb(0x28, 0x1C, 0x1C, 0x22) : Color.FromArgb(0x30, 255, 255, 255); } }
    public static Color HoverRim { get { return Day ? Color.FromArgb(0x40, 0x1C, 0x1C, 0x22) : Color.FromArgb(0x40, 255, 255, 255); } }

    public static Color Fg(double alpha)
    {
        byte a = (byte)Math.Max(0, Math.Min(255, alpha * 255));
        return Day ? Color.FromArgb(a, 0x1C, 0x1C, 0x22) : Color.FromArgb(a, 255, 255, 255);
    }

    public static void Raise()
    {
        var h = Changed; if (h != null) try { h(); } catch { }
    }
}

static class DayNight
{
    public const string Off = "off";
    public const string Windows = "windows";
    public const string Schedule = "schedule";
    public const string DefaultDayStart = "07:00";
    public const string DefaultNightStart = "19:00";
    public const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    public const string AppsUseLightTheme = "AppsUseLightTheme";

    public static readonly string[] LangKeys = {
        "מצב יום ולילה",
        "כבוי משאיר את המראה הכהה הנוכחי. אפשר לעקוב אחרי מצב בהיר / כהה של Windows, או לקבוע שעות ליום וללילה.",
        "כבוי",
        "לפי Windows",
        "לפי שעה",
        "תחילת היום",
        "תחילת הלילה",
        "מצב לילה הוא מראה הזכוכית הכהה של היום. מצב יום הוא אותה זכוכית בגוון בהיר, עם טקסט כהה וצבע ההדגשה נשאר.",
        "עכשיו: מצב יום",
        "עכשיו: מצב לילה"
    };

    static HostApp host;
    static DispatcherTimer sched;
    static bool hookedPref, hookedMsg;
    static bool lastDay;
    static bool started;

    public static string NormMode(string s)
    {
        if (s == Windows || s == Schedule) return s;
        return Off;
    }

    public static string NormTime(string s, string fallback)
    {
        TimeSpan t;
        if (TryParseTime(s, out t)) return t.Hours.ToString("00") + ":" + t.Minutes.ToString("00");
        return fallback;
    }

    public static bool TryParseTime(string s, out TimeSpan t)
    {
        t = TimeSpan.Zero;
        if (string.IsNullOrEmpty(s)) return false;
        s = s.Trim();
        DateTime dt;
        if (DateTime.TryParseExact(s, new[] { "H:mm", "HH:mm", "H:mm:ss", "HH:mm:ss" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
        { t = dt.TimeOfDay; return true; }
        return TimeSpan.TryParse(s, CultureInfo.InvariantCulture, out t) && t >= TimeSpan.Zero && t < TimeSpan.FromDays(1);
    }

    // AppsUseLightTheme: 1 / true = light (day), 0 / false = dark (night). Missing or junk = night (today's look).
    public static bool ParseLightTheme(object value)
    {
        if (value == null) return false;
        if (value is int) return (int)value != 0;
        if (value is long) return (long)value != 0;
        if (value is byte) return (byte)value != 0;
        string s = Convert.ToString(value, CultureInfo.InvariantCulture);
        if (string.IsNullOrEmpty(s)) return false;
        s = s.Trim();
        if (s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase)) return true;
        int n; if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n != 0;
        return false;
    }

    public static bool ReadWindowsLight()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(PersonalizeKey))
            {
                if (k == null) return false;
                return ParseLightTheme(k.GetValue(AppsUseLightTheme));
            }
        }
        catch { return false; }
    }

    // Schedule: day from dayStart inclusive until nightStart exclusive. Overnight wrap is supported (e.g. 22:00–06:00).
    public static bool ScheduleIsDay(TimeSpan now, TimeSpan dayStart, TimeSpan nightStart)
    {
        if (dayStart == nightStart) return true;
        if (dayStart < nightStart) return now >= dayStart && now < nightStart;
        return now >= dayStart || now < nightStart;
    }

    public static bool ResolveIsDay(Settings s, DateTime localNow, bool windowsLight)
    {
        if (s == null) return false;
        string mode = NormMode(s.dayNight);
        if (mode == Off) return false;
        if (mode == Windows) return windowsLight;
        TimeSpan day, night;
        if (!TryParseTime(NormTime(s.dayStart, DefaultDayStart), out day)) day = TimeSpan.FromHours(7);
        if (!TryParseTime(NormTime(s.nightStart, DefaultNightStart), out night)) night = TimeSpan.FromHours(19);
        return ScheduleIsDay(localNow.TimeOfDay, day, night);
    }

    public static TimeSpan NextSwitchWait(Settings s, DateTime localNow)
    {
        TimeSpan day, night;
        if (!TryParseTime(NormTime(s == null ? null : s.dayStart, DefaultDayStart), out day)) day = TimeSpan.FromHours(7);
        if (!TryParseTime(NormTime(s == null ? null : s.nightStart, DefaultNightStart), out night)) night = TimeSpan.FromHours(19);
        var tod = localNow.TimeOfDay;
        TimeSpan a = WaitUntil(tod, day), b = WaitUntil(tod, night);
        var w = a < b ? a : b;
        if (w < TimeSpan.FromSeconds(15)) w = TimeSpan.FromSeconds(15);
        if (w > TimeSpan.FromHours(6)) w = TimeSpan.FromHours(6);
        return w;
    }

    static TimeSpan WaitUntil(TimeSpan now, TimeSpan at)
    {
        var d = at - now;
        if (d <= TimeSpan.Zero) d += TimeSpan.FromDays(1);
        return d;
    }

    public static void Attach(HostApp h)
    {
        host = h;
        started = true;
        ApplyFromSettings(false);
        HookWindows(true);
    }

    public static void SettingsChanged()
    {
        if (!started)
        {
            started = true;
            ApplyFromSettings(false);
            if (host == null) HookWindows(true);
            return;
        }
        ApplyFromSettings(true);
    }

    public static void OnSettingChange()
    {
        Settings s = null;
        try { s = host != null ? host.Settings : Store.LoadSettings(); } catch { }
        if (s == null || NormMode(s.dayNight) != Windows) return;
        ApplyFromSettings(true);
    }

    static void HookWindows(bool on)
    {
        if (on && !hookedPref)
        {
            try { SystemEvents.UserPreferenceChanged += OnPref; hookedPref = true; } catch { }
        }
        else if (!on && hookedPref)
        {
            try { SystemEvents.UserPreferenceChanged -= OnPref; } catch { }
            hookedPref = false;
        }
        hookedMsg = on;
    }

    static void OnPref(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category != UserPreferenceCategory.General && e.Category != UserPreferenceCategory.VisualStyle && e.Category != UserPreferenceCategory.Color) return;
        var disp = host != null ? host.App.Dispatcher : Application.Current != null ? Application.Current.Dispatcher : null;
        if (disp == null) { OnSettingChange(); return; }
        try { disp.BeginInvoke(new Action(OnSettingChange)); } catch { }
    }

    public static void ApplyFromSettings(bool animate)
    {
        Settings s = null;
        try { s = host != null ? Store.LoadSettings() : Store.LoadSettings(); } catch { s = new Settings(); }
        if (host != null) { try { host.Settings = s; } catch { } }
        bool day = ResolveIsDay(s, DateTime.Now, ReadWindowsLight());
        ArmSchedule(s);
        SetDay(day, animate);
    }

    static void ArmSchedule(Settings s)
    {
        bool want = s != null && NormMode(s.dayNight) == Schedule;
        if (!want)
        {
            if (sched != null) { try { sched.Stop(); } catch { } }
            return;
        }
        var disp = host != null ? host.App.Dispatcher : (Application.Current != null ? Application.Current.Dispatcher : Dispatcher.CurrentDispatcher);
        if (sched == null)
        {
            sched = new DispatcherTimer(DispatcherPriority.Background, disp);
            sched.Tick += (a, b) => { sched.Stop(); ApplyFromSettings(true); };
        }
        sched.Interval = NextSwitchWait(s, DateTime.Now);
        sched.Stop(); sched.Start();
    }

    public static void SetDay(bool day, bool animate)
    {
        if (Theme.Day == day && started) { lastDay = day; return; }
        bool changed = Theme.Day != day;
        Theme.Day = day; lastDay = day;
        if (!changed && started) return;
        bool lite = false;
        try { lite = GameMode.Lite; } catch { }
        bool fx = animate && !lite;
        try
        {
            Settings st = host != null ? host.Settings : Store.LoadSettings();
            if (st != null && !st.animations) fx = false;
        }
        catch { }
        if (fx) CrossFadeThenApply();
        else ApplyLook();
    }

    static void CrossFadeThenApply()
    {
        var wins = new List<Window>();
        try
        {
            if (Application.Current != null)
                foreach (Window w in Application.Current.Windows) if (w != null && w.IsVisible) wins.Add(w);
        }
        catch { }
        int left = wins.Count;
        Action done = () => { ApplyLook(); foreach (var w in wins) { try { Motion.To(w, UIElement.OpacityProperty, 1, 220, Motion.Out); } catch { } } };
        if (wins.Count == 0) { ApplyLook(); return; }
        foreach (var w in wins)
        {
            try
            {
                var ww = w;
                Motion.To(ww, UIElement.OpacityProperty, 0.35, 140, Motion.Out);
            }
            catch { }
        }
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        t.Tick += (s, e) => { t.Stop(); done(); };
        t.Start();
        if (host != null)
        {
            try
            {
                foreach (var w in host.Widgets)
                {
                    var ww = w;
                    ww.Opacity = 0.35;
                    var back = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) };
                    back.Tick += (a, b) => { back.Stop(); try { ww.Opacity = 1; } catch { } };
                    back.Start();
                }
            }
            catch { }
        }
    }

    public static void ApplyLook()
    {
        Theme.Raise();
        try
        {
            if (host != null)
            {
                foreach (var w in host.Widgets) { try { w.Refresh(w.Cfg); } catch { } }
                try { host.Desk.RefreshTheme(); } catch { }
                var fw = FolderWindow.Visible;
                if (fw != null && fw.IsOpen) { try { fw.RefreshLook(); } catch { } }
            }
        }
        catch { }
        try
        {
            if (Application.Current != null)
                foreach (Window win in Application.Current.Windows)
                {
                    var mw = win as ManagerWindow;
                    if (mw != null) try { mw.ApplyTheme(); } catch { }
                }
        }
        catch { }
    }

    public static void AddLang(Dictionary<string, string[]> tr)
    {
        string[] keys = LangKeys;
        string[][] vals = {
            new[] { "Day and night", "День и ночь", "النهار والليل", "Día y noche", "Jour et nuit", "Tag und Nacht", "Dia e noite", "白天和夜间" },
            new[] { "Off keeps the current dark look. Follow the Windows light / dark mode, or set day and night hours.", "Выкл. оставляет текущий тёмный вид. Можно следовать светлому / тёмному режиму Windows или задать часы дня и ночи.", "الإيقاف يُبقي المظهر الداكن الحالي. يمكن اتباع الوضع الفاتح / الداكن في Windows، أو تحديد ساعات النهار والليل.", "Desactivado mantiene el aspecto oscuro actual. Puedes seguir el modo claro / oscuro de Windows o fijar horas de día y noche.", "Désactivé conserve l'aspect sombre actuel. Suivez le mode clair / sombre de Windows, ou définissez des heures de jour et de nuit.", "Aus behält das aktuelle dunkle Erscheinungsbild. Folgen Sie dem hellen / dunklen Windows-Modus oder legen Sie Tages- und Nachtzeiten fest.", "Desligado mantém o visual escuro atual. Siga o modo claro / escuro do Windows ou defina horários de dia e noite.", "关闭时保持当前的深色外观。可以跟随 Windows 的浅色/深色模式，或设置白天和夜间的时间。" },
            new[] { "Off", "Выкл.", "إيقاف", "Desactivado", "Désactivé", "Aus", "Desligado", "关闭" },
            new[] { "Follow Windows", "Как в Windows", "حسب Windows", "Según Windows", "Selon Windows", "Wie Windows", "Seguir o Windows", "跟随 Windows" },
            new[] { "By time", "По времени", "حسب الوقت", "Por hora", "Selon l'heure", "Nach Uhrzeit", "Por horário", "按时间" },
            new[] { "Day starts", "Начало дня", "بداية النهار", "Empieza el día", "Début du jour", "Tagesbeginn", "Início do dia", "白天开始" },
            new[] { "Night starts", "Начало ночи", "بداية الليل", "Empieza la noche", "Début de la nuit", "Nachtbeginn", "Início da noite", "夜间开始" },
            new[] { "Night is today's dark glass look. Day is the same glass in a light tint, with dark text, and the accent color stays.", "Ночь — сегодняшний тёмный стеклянный вид. День — то же стекло в светлом оттенке, с тёмным текстом, цвет акцента сохраняется.", "الليل هو مظهر الزجاج الداكن الحالي. النهار هو الزجاج نفسه بلون فاتح مع نص داكن، ويبقى لون التمييز.", "La noche es el cristal oscuro actual. El día es el mismo cristal en un tono claro, con texto oscuro, y el color de acento se mantiene.", "La nuit est l'aspect verre sombre actuel. Le jour est le même verre en teinte claire, avec un texte sombre, et la couleur d'accent reste.", "Nacht ist das heutige dunkle Glas. Tag ist dasselbe Glas in heller Tönung mit dunklem Text, die Akzentfarbe bleibt.", "A noite é o visual de vidro escuro atual. O dia é o mesmo vidro em tom claro, com texto escuro, e a cor de destaque permanece.", "夜间是当前的深色玻璃外观。白天是同样的玻璃，改为浅色调、深色文字，并保留强调色。" },
            new[] { "Now: day mode", "Сейчас: дневной режим", "الآن: وضع النهار", "Ahora: modo día", "Maintenant : mode jour", "Jetzt: Tagmodus", "Agora: modo dia", "当前：白天模式" },
            new[] { "Now: night mode", "Сейчас: ночной режим", "الآن: وضع الليل", "Ahora: modo noche", "Maintenant : mode nuit", "Jetzt: Nachtmodus", "Agora: modo noite", "当前：夜间模式" }
        };
        for (int i = 0; i < keys.Length; i++) if (!tr.ContainsKey(keys[i])) tr.Add(keys[i], vals[i]);
    }
}
