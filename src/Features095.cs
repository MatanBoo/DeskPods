using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// ---------------------------------------------------------------- v0.9.5-beta: type-to-search, smart sort, per-folder look, settings backup

// type-to-search inside an open folder: case-insensitive substring match on the app's display name (any language)
static class FolderSearch
{
    public const int MaxLen = 64;
    public static string NameOf(AppCfg a)
    {
        if (a == null) return "";
        if (!string.IsNullOrEmpty(a.name)) return a.name;
        try { return string.IsNullOrEmpty(a.path) ? "" : System.IO.Path.GetFileNameWithoutExtension(a.path); } catch { return ""; }
    }
    public static bool Matches(AppCfg a, string q)
    {
        if (q == null) return true; q = q.Trim(); if (q.Length == 0) return true;
        if (a == null) return false;
        return CultureInfo.CurrentCulture.CompareInfo.IndexOf(NameOf(a), q, CompareOptions.IgnoreCase) >= 0
            || CultureInfo.InvariantCulture.CompareInfo.IndexOf(NameOf(a), q, CompareOptions.IgnoreCase) >= 0;
    }
    public static List<AppCfg> Filter(IList<AppCfg> apps, string q)
    {
        var r = new List<AppCfg>(); if (apps == null) return r;
        foreach (var a in apps) if (Matches(a, q)) r.Add(a);
        return r;
    }
    // only printable characters (no control chars); never longer than MaxLen
    public static string Printable(string t)
    {
        if (string.IsNullOrEmpty(t)) return "";
        var sb = new StringBuilder(); foreach (var ch in t) if (!char.IsControl(ch)) sb.Append(ch);
        return sb.ToString();
    }
    public static string Append(string q, string t)
    {
        string r = (q ?? "") + Printable(t);
        return r.Length > MaxLen ? r.Substring(0, MaxLen) : r;
    }
    public static string Back(string q) { return string.IsNullOrEmpty(q) ? "" : q.Substring(0, q.Length - 1); }
}

// smart sort inside a folder (A-Z / most used); stable, culture-aware, null-safe
static class FolderSort
{
    public static void ByName(FolderCfg c)
    {
        if (c == null || c.apps == null) return;
        Set(c, c.apps.Select((a, i) => new { a, i }).OrderBy(x => FolderSearch.NameOf(x.a), StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.i).Select(x => x.a).ToList());
    }
    public static void ByMostUsed(FolderCfg c)
    {
        if (c == null || c.apps == null) return;
        Set(c, c.apps.Select((a, i) => new { a, i }).OrderByDescending(x => x.a == null ? 0 : x.a.uses).ThenBy(x => FolderSearch.NameOf(x.a), StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.i).Select(x => x.a).ToList());
    }
    // a locked folder's list is the vault session's own list: sorted in place so it stays the same object
    static void Set(FolderCfg c, List<AppCfg> sorted) { if (c.locked) { c.apps.Clear(); c.apps.AddRange(sorted); } else c.apps = sorted; }
    // an app was launched from a DeskPods folder: count it and persist the folder json (best effort, never throws)
    public static void CountLaunch(FolderCfg c, AppCfg a) { CountLaunch(c, a, true); }
    public static void CountLaunch(FolderCfg c, AppCfg a, bool save)
    {
        if (a == null) return;
        if (a.uses < int.MaxValue) a.uses++;
        if (!save || c == null || string.IsNullOrEmpty(c.id)) return;
        try { Store.SaveJson(c); } catch (Exception ex) { Crash.Log("FolderSort.CountLaunch", ex); }
    }
    // keep the launch counts from the saved json (the settings window may hold an older copy of the folder)
    public static void MergeUses(FolderCfg target, FolderCfg saved)
    {
        if (target == null || saved == null || target.apps == null || saved.apps == null) return;
        foreach (var a in target.apps)
        {
            if (a == null) continue;
            var s = saved.apps.FirstOrDefault(x => x != null && string.Equals(x.path, a.path, StringComparison.OrdinalIgnoreCase));
            if (s != null && s.uses > a.uses) a.uses = s.uses;
        }
    }
}

// per-folder color tint + badge symbol
static class FolderLook
{
    public static readonly string[] Tints = { "#0A84FF", "#BF5AF2", "#FF375F", "#FF9F0A", "#30D158", "#64D2FF" };
    public static readonly string[] Badges = { "\uE7FC", "\uE774", "\uE821", "\uE90F", "\uE8D6", "\uE714", "\uE943", "\uE734",
        "\uE722", "\uE8BD", "\uE715", "\uE756", "\uE753", "\uE896", "\uE736", "\uE787", "\uEB51", "\uE945", "\uE790", "\uEA18", "\uE80F", "\uE7BF", "\uE7F6", "\uE8B7" };
    public static readonly string[] BadgeNames = { "משחקים", "אינטרנט", "עבודה", "כלים", "מוזיקה", "וידאו", "קוד", "מועדפים",
        "תמונות", "צ׳אט", "דואר", "מסוף", "ענן", "הורדות", "ספרים ומסמכים", "יומן", "אהובים", "מהיר", "עיצוב", "אבטחה", "בית", "קניות", "אוזניות", "ארכיון" };
    public const string SymbolFont = "Segoe Fluent Icons, Segoe MDL2 Assets";
    static FontFamily symFamily;
    public static FontFamily Symbols { get { if (symFamily == null) symFamily = new FontFamily(SymbolFont); return symFamily; } }
    // "#RRGGBB" (upper case) or "" (default look)
    public static string NormTint(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = s.Trim(); if (!s.StartsWith("#")) return "";
        string h = s.Substring(1); if (h.Length != 6) return "";
        foreach (var ch in h) if (!Uri.IsHexDigit(ch)) return "";
        return "#" + h.ToUpperInvariant();
    }
    public static string NormBadge(string s) { return (s != null && (Array.IndexOf(Badges, s) >= 0 || s == LockedVault.LockGlyph)) ? s : ""; }
    public static bool HasTint(FolderCfg c) { return c != null && NormTint(c.tint).Length > 0; }
    public static bool HasBadge(FolderCfg c) { return c != null && NormBadge(c.badge).Length > 0; }
    public static Color TintOr(FolderCfg c, Color fallback) { return HasTint(c) ? Gfx.Parse(NormTint(c.tint)) : fallback; }
    public static Color Mix(Color a, Color b, double t)
    {
        t = Math.Max(0, Math.Min(1, t));
        return Color.FromArgb(a.A, (byte)Math.Round(a.R + (b.R - a.R) * t), (byte)Math.Round(a.G + (b.G - a.G) * t), (byte)Math.Round(a.B + (b.B - a.B) * t));
    }
    public static List<BitmapSource> Icons(FolderCfg c) { return c == null || c.apps == null || c.locked ? new List<BitmapSource>() : c.apps.Take(9).Select(a => IconCache.ForApp(a)).ToList(); }
    // Closed tiles paint a 3x3 mosaic inside a ~48-72 px icon; decode those thumbs at display size, not 256 px.
    public static List<BitmapSource> IconsForTile(FolderCfg c)
    {
        if (c == null || c.apps == null || c.locked) return new List<BitmapSource>();
        int px = 32;
        try { px = Math.Max(16, (int)Math.Ceiling(Math.Max(16, Metrics.M.Icon / 3.0) * Math.Max(1, Glass.Dpi()))); } catch { }
        var list = new List<BitmapSource>();
        foreach (var a in c.apps.Take(9))
        {
            if (a == null) { list.Add(null); continue; }
            if (!string.IsNullOrEmpty(a.icon) && File.Exists(a.icon)) { var custom = IconCache.Custom(a.icon); list.Add(custom); continue; }
            if (LockedVault.IsVaultPath(a.path)) { list.Add(LockedVault.IconFor(a)); continue; }
            list.Add(IconCache.Get(a.path, px));
        }
        return list;
    }
    public static BitmapSource Render(int s, FolderCfg c, string accent) { return Render(s, Icons(c), c, accent); }
    public static BitmapSource Render(int s, List<BitmapSource> icons, FolderCfg c, string accent)
    {
        string t = c == null ? "" : NormTint(c.tint), b = c == null ? "" : NormBadge(c.badge);
        return Gfx.RenderBitmap(s, icons, t, b, Gfx.Parse(string.IsNullOrEmpty(accent) ? "#0A84FF" : accent));
    }
    // a small round symbol chip (the open folder's title, settings previews)
    public static FrameworkElement Chip(string badge, Color fill, double size)
    {
        var tb = new System.Windows.Controls.TextBlock { Text = NormBadge(badge), FontFamily = Symbols, FontSize = Math.Round(size * 0.5), Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        TextOptions.SetTextRenderingMode(tb, TextRenderingMode.Grayscale);
        return new System.Windows.Controls.Border { Width = size, Height = size, CornerRadius = new CornerRadius(size / 2), Background = new SolidColorBrush(fill),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0xB0, 255, 255, 255)), BorderThickness = new Thickness(Math.Max(1, size / 26)), Child = tb, Tag = "folder-badge" };
    }
}

// export / import settings.json (pure helpers, testable without any dialog)
static class SettingsBackup
{
    static readonly UTF8Encoding U8 = new UTF8Encoding(false);
    public const string DefaultFileName = "deskpods-settings-backup.json";
    public static void ExportTo(string path) { ExportTo(path, Store.LoadSettings()); }
    public static void ExportTo(string path, Settings s)
    {
        if (string.IsNullOrEmpty(path)) throw new ArgumentException("path");
        if (s == null) s = new Settings();
        string json = new JavaScriptSerializer().Serialize(s);
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, json, U8);
        if (File.Exists(path)) File.Delete(path);
        File.Move(tmp, path);
    }
    // parse + validate (never touches settings.json). false + a readable reason when the text is not a DeskPods settings file
    public static bool TryParse(string json, out Settings s, out string error)
    {
        s = null; error = null;
        try
        {
            if (string.IsNullOrEmpty(json) || json.Trim().Length == 0) { error = L.T("הקובץ אינו קובץ הגדרות תקין של DeskPods. ההגדרות הנוכחיות לא שונו."); return false; }
            var obj = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
            if (obj == null) { error = L.T("הקובץ אינו קובץ הגדרות תקין של DeskPods. ההגדרות הנוכחיות לא שונו."); return false; }
            var known = new HashSet<string>(typeof(Settings).GetProperties().Select(p => p.Name));
            int hits = obj.Keys.Count(k => known.Contains(k));
            if (hits < 3) { error = L.T("הקובץ אינו קובץ הגדרות תקין של DeskPods. ההגדרות הנוכחיות לא שונו."); return false; }
            s = Store.ParseSettings(json);
            Sanitize(s);
            return true;
        }
        catch (Exception)
        {
            s = null; error = L.T("הקובץ אינו קובץ הגדרות תקין של DeskPods. ההגדרות הנוכחיות לא שונו."); return false;
        }
    }
    static void Sanitize(Settings s)
    {
        var d = new Settings();
        s.language = L.Norm(s.language);
        if (FolderLook.NormTint(s.accent).Length == 0) s.accent = d.accent;
        if (s.columns < 0 || s.columns > 8) s.columns = 0;
        if (s.iconSize < 32 || s.iconSize > 160) s.iconSize = d.iconSize;
        if (s.panelOpacity < 0.1 || s.panelOpacity > 1) s.panelOpacity = d.panelOpacity;
        if (string.IsNullOrEmpty(s.position)) s.position = d.position;
        if (string.IsNullOrEmpty(s.hoverStyle)) s.hoverStyle = d.hoverStyle;
        if (string.IsNullOrEmpty(s.widgetSize)) s.widgetSize = d.widgetSize;
        if (s.animRate < 30 || s.animRate > 360) s.animRate = d.animRate;
        s.dayNight = DayNight.NormMode(s.dayNight);
        s.dayStart = DayNight.NormTime(s.dayStart, DayNight.DefaultDayStart);
        s.nightStart = DayNight.NormTime(s.nightStart, DayNight.DefaultNightStart);
        if (s.autoFileRules == null) s.autoFileRules = new List<AutoFileRule>();
        if (s.autoFileSeen == null) s.autoFileSeen = new List<string>();
    }
    // read + validate a backup file (no save). Throws InvalidDataException with a readable message when invalid
    public static Settings ReadFrom(string path)
    {
        string json;
        try { json = File.ReadAllText(path, Encoding.UTF8); }
        catch (Exception ex) { throw new InvalidDataException(ex.Message); }
        Settings s; string err;
        if (!TryParse(json, out s, out err)) throw new InvalidDataException(err);
        return s;
    }
    // this PC's system switches never come from a backup (they are tied to this Windows install)
    public static Settings Merge(Settings imported, Settings current)
    {
        if (current == null) current = new Settings();
        imported.hostMode = current.hostMode; imported.takeover = current.takeover; imported.autostart = current.autostart;
        imported.origDoubleClick = current.origDoubleClick; imported.firstRunDone = current.firstRunDone || imported.firstRunDone;
        imported.lastSeenVersion = current.lastSeenVersion ?? ""; imported.pendingUpdateNotice = current.pendingUpdateNotice ?? ""; imported.lastUpdateCheckUtc = current.lastUpdateCheckUtc ?? "";
        imported.installedVersion = current.installedVersion ?? ""; imported.lastUpdatedUtc = current.lastUpdatedUtc ?? "";
        imported.starDone = current.starDone || imported.starDone;
        if (current.usageSec > imported.usageSec) imported.usageSec = current.usageSec;
        if (current.starDueSec > imported.starDueSec) imported.starDueSec = current.starDueSec;
        return imported;
    }
    // validate, merge and save as settings.json; an invalid file throws before anything is written
    public static Settings ImportFrom(string path)
    {
        var s = Merge(ReadFrom(path), Store.LoadSettings());
        Store.SaveSettings(s);
        return s;
    }
}


// HSV <-> RGB (h 0-360, s/v 0-1)
static class ColorMath
{
    public static Color FromHsv(double h, double s, double v)
    {
        h = ((h % 360) + 360) % 360; s = Math.Max(0, Math.Min(1, s)); v = Math.Max(0, Math.Min(1, v));
        double c = v * s, x = c * (1 - Math.Abs((h / 60.0) % 2 - 1)), m = v - c;
        double r = 0, g = 0, b = 0;
        if (h < 60) { r = c; g = x; } else if (h < 120) { r = x; g = c; } else if (h < 180) { g = c; b = x; }
        else if (h < 240) { g = x; b = c; } else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
        return Color.FromRgb((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
    }
    public static void ToHsv(Color c, out double h, out double s, out double v)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        h = 0;
        if (d > 1e-9)
        {
            if (max == r) h = 60 * (((g - b) / d) % 6);
            else if (max == g) h = 60 * ((b - r) / d + 2);
            else h = 60 * ((r - g) / d + 4);
        }
        if (h < 0) h += 360;
        s = max <= 0 ? 0 : d / max; v = max;
    }
    public static string Hex(Color c) { return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }
    // "#RGB", "#RRGGBB", with or without '#', any case -> "#RRGGBB"; "" if invalid
    public static string ParseHex(string t)
    {
        if (t == null) return "";
        t = t.Trim(); if (t.StartsWith("#")) t = t.Substring(1);
        if (t.Length == 3) t = "" + t[0] + t[0] + t[1] + t[1] + t[2] + t[2];
        if (t.Length != 6) return "";
        foreach (var ch in t) if (!Uri.IsHexDigit(ch)) return "";
        return "#" + t.ToUpperInvariant();
    }
}

static class Features095
{
    // every new v0.9.5 string (the self-test checks all 9 languages have them)
    public static readonly string[] LangKeys = {
        "מיין לפי א'-ב'", "מיין לפי שימוש", "אין תוצאות", "עיצוב התיקייה", "צבע וסמל משלה לתיקייה, על שולחן העבודה ובחלון הפתוח. נשמר מיד.",
        "צבע", "סמל", "ללא", "משחקים", "אינטרנט", "עבודה", "כלים", "מוזיקה", "וידאו", "קוד", "מועדפים",
        "גיבוי", "ייצוא וייבוא הגדרות",
        "שומר את כל ההגדרות בקובץ אחד ומשחזר אותן (למשל אחרי פרמוט או במחשב חדש). בייבוא, מתגי המערכת של המחשב הזה (מצב מארח, השתלטות, הפעלה עם Windows) לא משתנים.",
        "ייצוא הגדרות", "ייבוא הגדרות", "ההגדרות יוצאו בהצלחה: {0}", "ההגדרות יובאו והוחלו ✓", "הייבוא נכשל: {0}", "הייצוא נכשל: {0}",
        "הקובץ אינו קובץ הגדרות תקין של DeskPods. ההגדרות הנוכחיות לא שונו.",
        "קצב הרענון של האנימציות. סנכרון אוטומטי מריץ את האנימציות בקצב של המסך המהיר ביותר, כך שהן חלקות בכל המסכים, גם כשיש מסכים בקצבים שונים (למשל 144Hz ו-75Hz).  זוהה: ",
        "חיפוש מהיר: פשוט מקלידים בתוך תיקייה פתוחה, ו-Enter פותח את התוכנה הראשונה.",
        "סידור חכם: מיון התיקייה לפי א'-ב' או לפי התוכנות שאתה הכי משתמש בהן.",
        "צבע וסמל לכל תיקייה, על שולחן העבודה ובחלון הפתוח.",
        "ייצוא וייבוא של כל ההגדרות לקובץ גיבוי אחד.",
        "אנימציות חלקות גם כשמחוברים מסכים בקצבים שונים (למשל 144Hz ו-75Hz).",
    };
    public static readonly string[] Highlights = { LangKeys[27], LangKeys[28], LangKeys[29], LangKeys[30], LangKeys[31] };
}
