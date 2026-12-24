using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

// Wave 1 Design Pack: preset themes, wallpaper-adaptive accent, per-folder cover (grid / emoji / image).
static class ThemePack
{
    public static readonly string[] LangKeys = {
        "גלריית ערכות נושא", "ערכות נושא מוכנות בלחיצה אחת. אפשר לשנות כל מחוון אחר כך.",
        "זכוכית כהה", "זכוכית בהירה", "ניאון", "מינימליסטי", "Mica",
        "זכוכית כהה קלאסית עם טשטוש", "זכוכית בהירה ואוורירית עם טקסט כהה", "זכוכית כהה עם מסגרת זוהרת",
        "מראה נקי עם מסגרת עדינה", "גוון Mica רך בהשראת Windows 11",
        "ערכת הנושא הוחלה ✓", "זוהר המסגרת", "עוצמת המסגרת וההילה סביב לוח התיקייה",
        "התאמה אוטומטית לצבע הטפט", "קורא את צבעי הטפט ומחיל צבע הדגשה נעים. כיבוי מחזיר את הצבע שבחרת.",
        "רענון מהטפט", "צבע הטפט עודכן ✓", "לא נמצא טפט. נעשה שימוש בצבע הרקע של Windows.",
        "כיסוי התיקייה", "רשת אייקונים", "אמוג'י גדול", "תמונה או סמל מותאם",
        "איך התיקייה נראית על שולחן העבודה ובתוך תיקייה פתוחה.",
        "בחר אמוג'י", "הקלד אמוג'י", "בחר קובץ סמל", "חזרה לרשת אייקונים",
        "הכיסוי עודכן ✓", "לא ניתן להשתמש בקובץ הזה ככיסוי.",
        "סמלים ותמונות (*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.exe)|*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.exe|כל הקבצים (*.*)|*.*",
        "ערכת נושא", "צבעים חכמים לפי הטפט"
    };

    public static readonly string[] PresetIds = { "dark-glass", "light-glass", "neon", "minimalist", "mica" };
    public static readonly string[] PresetKeys = { "זכוכית כהה", "זכוכית בהירה", "ניאון", "מינימליסטי", "Mica" };
    public static readonly string[] PresetBlurbs = {
        "זכוכית כהה קלאסית עם טשטוש", "זכוכית בהירה ואוורירית עם טקסט כהה", "זכוכית כהה עם מסגרת זוהרת",
        "מראה נקי עם מסגרת עדינה", "גוון Mica רך בהשראת Windows 11"
    };
    public static readonly string[] CoverModes = { "grid", "emoji", "image" };
    public static readonly string[] Emojis = {
        "\U0001F4C1", "\U0001F3AE", "\U0001F3B5", "\U0001F4F7", "\U0001F4BC", "\U0001F310", "\u2B50", "\u2764",
        "\U0001F525", "\U0001F4DA", "\U0001F3E0", "\U0001F6D2", "\U0001F3AC", "\U0001F4BB", "\U0001F3A8", "\U0001F512",
        "\U0001F4E7", "\u2601", "\U0001F5C2", "\U0001F680", "\U0001F3AF", "\U0001F9E9", "\U0001F319", "\u2600"
    };

    public static string NormPreset(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = s.Trim().ToLowerInvariant();
        return Array.IndexOf(PresetIds, s) >= 0 ? s : "";
    }
    public static string NormStyle(string s)
    {
        if (string.IsNullOrEmpty(s)) return "dark";
        s = s.Trim().ToLowerInvariant();
        if (s == "light" || s == "neon" || s == "minimal" || s == "mica" || s == "dark") return s;
        return "dark";
    }
    public static string NormContrast(string s)
    {
        if (string.IsNullOrEmpty(s)) return "light";
        s = s.Trim().ToLowerInvariant();
        return s == "dark" ? "dark" : "light";
    }
    public static string NormCover(string s)
    {
        if (string.IsNullOrEmpty(s)) return "grid";
        s = s.Trim().ToLowerInvariant();
        if (s == "emoji" || s == "image" || s == "grid") return s;
        return "grid";
    }
    public static string NormEmoji(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = s.Trim();
        if (s.Length == 0) return "";
        if (s.Length > 16) s = s.Substring(0, 16);
        return s;
    }
    public static int ClampGlow(int v) { if (v < 0) return 0; if (v > 100) return 100; return v; }

    public static void Defaults(Settings s)
    {
        if (s == null) return;
        if (s.themePreset == null) s.themePreset = "";
        s.themePreset = NormPreset(s.themePreset);
        if (string.IsNullOrEmpty(s.backdropStyle)) s.backdropStyle = "dark";
        s.backdropStyle = NormStyle(s.backdropStyle);
        if (string.IsNullOrEmpty(s.textContrast)) s.textContrast = s.backdropStyle == "light" ? "dark" : "light";
        s.textContrast = NormContrast(s.textContrast);
        if (s.manualAccent == null) s.manualAccent = "";
        if (s.wallpaperAccent == null) s.wallpaperAccent = "";
        if (FolderLook.NormTint(s.manualAccent).Length == 0) s.manualAccent = "";
        if (FolderLook.NormTint(s.wallpaperAccent).Length == 0) s.wallpaperAccent = "";
    }

    public static void ApplyPreset(Settings s, string id)
    {
        if (s == null) return;
        id = NormPreset(id);
        if (id.Length == 0) return;
        s.themePreset = id;
        s.backdropBlur = true;
        if (id == "dark-glass")
        {
            s.backdropStyle = "dark"; s.panelOpacity = 0.75; s.glowIntensity = 100; s.borderGlow = 40; s.textContrast = "light";
            SuggestAccent(s, "#0A84FF");
        }
        else if (id == "light-glass")
        {
            s.backdropStyle = "light"; s.panelOpacity = 0.62; s.glowIntensity = 70; s.borderGlow = 28; s.textContrast = "dark";
            SuggestAccent(s, "#0078D4");
        }
        else if (id == "neon")
        {
            s.backdropStyle = "neon"; s.panelOpacity = 0.82; s.glowIntensity = 100; s.borderGlow = 100; s.textContrast = "light";
            SuggestAccent(s, "#BF5AF2");
        }
        else if (id == "minimalist")
        {
            s.backdropStyle = "minimal"; s.panelOpacity = 0.48; s.glowIntensity = 22; s.borderGlow = 8; s.textContrast = "light";
            SuggestAccent(s, "#8E8E93");
        }
        else if (id == "mica")
        {
            s.backdropStyle = "mica"; s.panelOpacity = 0.70; s.glowIntensity = 55; s.borderGlow = 32; s.textContrast = "light";
            string win = WallpaperColors.WindowsAccentHex();
            SuggestAccent(s, win.Length > 0 ? win : "#0078D4");
        }
        Defaults(s);
    }

    static void SuggestAccent(Settings s, string hex)
    {
        hex = FolderLook.NormTint(hex);
        if (hex.Length == 0) return;
        if (s.matchWallpaper) return;
        s.accent = hex;
        s.manualAccent = hex;
    }

    public static bool MatchesPreset(Settings s, string id)
    {
        if (s == null) return false;
        id = NormPreset(id);
        if (id.Length == 0) return false;
        var t = new Settings();
        ApplyPreset(t, id);
        return Math.Abs(s.panelOpacity - t.panelOpacity) < 0.011
            && s.backdropBlur == t.backdropBlur
            && NormStyle(s.backdropStyle) == t.backdropStyle
            && ClampGlow(s.borderGlow) == t.borderGlow
            && NormContrast(s.textContrast) == t.textContrast;
    }
}

static class ThemeLook
{
    public static Settings Live()
    {
        try
        {
            if (HostApp.Current != null && HostApp.Current.Settings != null) { ThemePack.Defaults(HostApp.Current.Settings); return HostApp.Current.Settings; }
            var s = Store.LoadSettings(); ThemePack.Defaults(s); return s;
        }
        catch { var d = new Settings(); ThemePack.Defaults(d); return d; }
    }
    public static string Style(Settings s) { return ThemePack.NormStyle(s == null ? "" : s.backdropStyle); }
    public static bool DarkText(Settings s) { return ThemePack.NormContrast(s == null ? "" : s.textContrast) == "dark"; }
    public static Color Text(Settings s) { return DarkText(s) ? Color.FromRgb(0x1C, 0x1C, 0x22) : Colors.White; }
    public static Color TextMuted(Settings s) { return DarkText(s) ? Color.FromArgb(0xCC, 0x1C, 0x1C, 0x22) : Color.FromArgb(0xCC, 255, 255, 255); }
    public static Brush TextBrush(Settings s) { return new SolidColorBrush(Text(s)); }
    public static Brush MutedBrush(Settings s) { return new SolidColorBrush(TextMuted(s)); }
    public static int BorderGlow(Settings s) { return ThemePack.ClampGlow(s == null ? 40 : s.borderGlow); }

    public static void TileColors(Settings s, Color accent, bool hasTint, Color tint, out Color top, out Color bot, out Color border, out double borderW)
    {
        string style = Style(s);
        int glow = BorderGlow(s);
        if (style == "light")
        {
            top = Color.FromRgb(0xF4, 0xF6, 0xFA); bot = Color.FromRgb(0xD5, 0xDC, 0xE6);
            border = Color.FromArgb((byte)(0x55 + glow), 0x3A, 0x3A, 0x44);
            borderW = 1.0;
        }
        else if (style == "neon")
        {
            top = Color.FromRgb(0x22, 0x18, 0x32); bot = Color.FromRgb(0x0C, 0x0A, 0x14);
            Color neon = hasTint ? tint : accent;
            border = Color.FromArgb((byte)Math.Min(255, 0x90 + glow), neon.R, neon.G, neon.B);
            borderW = 1.8;
        }
        else if (style == "minimal")
        {
            top = Color.FromRgb(0x3A, 0x3A, 0x44); bot = Color.FromRgb(0x1C, 0x1C, 0x22);
            border = Color.FromArgb((byte)(0x18 + glow / 3), 255, 255, 255);
            borderW = 0.7;
        }
        else if (style == "mica")
        {
            top = Color.FromRgb(0x4A, 0x46, 0x42); bot = Color.FromRgb(0x2A, 0x2C, 0x32);
            Color mica = hasTint ? tint : FolderLook.Mix(accent, Color.FromRgb(0xC8, 0xBE, 0xB4), 0.35);
            border = Color.FromArgb((byte)(0x50 + glow / 2), mica.R, mica.G, mica.B);
            borderW = 1.1;
        }
        else
        {
            top = Color.FromRgb(0x56, 0x56, 0x66); bot = Color.FromRgb(0x1A, 0x1A, 0x22);
            border = hasTint ? Color.FromArgb(0xD8, tint.R, tint.G, tint.B) : Color.FromArgb((byte)(0x40 + glow / 2), 255, 255, 255);
            borderW = hasTint ? 1.4 : 1.0;
        }
        if (hasTint && style != "neon")
        {
            top = FolderLook.Mix(top, tint, style == "light" ? 0.22 : 0.42);
            bot = FolderLook.Mix(bot, tint, style == "light" ? 0.14 : 0.26);
        }
        else if (hasTint && style == "neon")
        {
            top = FolderLook.Mix(top, tint, 0.38);
            bot = FolderLook.Mix(bot, tint, 0.22);
        }
    }

    public static void PanelColors(Settings s, Color accent, out Color top, out Color bot, out byte a1, out byte a2, out Color borderHi, out Color borderLo, out double borderW)
    {
        string style = Style(s);
        double op = s == null ? 0.75 : Math.Max(0.3, Math.Min(1, s.panelOpacity));
        a1 = (byte)Math.Max(0, Math.Min(255, op * 255 * 0.93));
        a2 = (byte)Math.Max(0, Math.Min(255, op * 255));
        int glow = BorderGlow(s);
        if (style == "light")
        {
            top = Color.FromRgb(0xF7, 0xF8, 0xFB); bot = Color.FromRgb(0xE4, 0xE8, 0xF0);
            borderHi = Color.FromArgb((byte)(0x70 + glow / 2), 0x2A, 0x2A, 0x32);
            borderLo = Color.FromArgb(0x28, 0x2A, 0x2A, 0x32);
            borderW = 1.2;
        }
        else if (style == "neon")
        {
            top = Color.FromRgb(0x24, 0x1C, 0x34); bot = Color.FromRgb(0x10, 0x0C, 0x18);
            borderHi = Color.FromArgb((byte)Math.Min(255, 0xA0 + glow / 2), accent.R, accent.G, accent.B);
            borderLo = Color.FromArgb(0x40, accent.R, accent.G, accent.B);
            borderW = 1.8;
        }
        else if (style == "minimal")
        {
            top = Color.FromRgb(0x2A, 0x2A, 0x32); bot = Color.FromRgb(0x16, 0x16, 0x1C);
            a1 = (byte)Math.Max(0, Math.Min(255, a1 * 0.72));
            a2 = (byte)Math.Max(0, Math.Min(255, a2 * 0.78));
            borderHi = Color.FromArgb((byte)(0x22 + glow / 3), 255, 255, 255);
            borderLo = Color.FromArgb(0x0C, 255, 255, 255);
            borderW = 0.8;
        }
        else if (style == "mica")
        {
            top = Color.FromRgb(0x3C, 0x38, 0x36); bot = Color.FromRgb(0x22, 0x24, 0x2A);
            Color mica = FolderLook.Mix(accent, Color.FromRgb(0xC8, 0xBE, 0xB4), 0.4);
            borderHi = Color.FromArgb((byte)(0x58 + glow / 2), mica.R, mica.G, mica.B);
            borderLo = Color.FromArgb(0x18, mica.R, mica.G, mica.B);
            borderW = 1.2;
        }
        else
        {
            top = Color.FromRgb(0x2E, 0x2E, 0x38); bot = Color.FromRgb(0x16, 0x16, 0x1C);
            borderHi = Color.FromArgb((byte)(0x40 + glow / 3), 255, 255, 255);
            borderLo = Color.FromArgb(0x14, 255, 255, 255);
            borderW = 1.2;
        }
    }

    public static Color DimColor(Settings s, bool lite)
    {
        if (lite) return Color.FromArgb(0xC0, 0, 0, 0);
        if (Style(s) == "light") return Color.FromArgb(s != null && s.backdropBlur ? (byte)0x55 : (byte)0x78, 255, 255, 255);
        return Color.FromArgb(s != null && s.backdropBlur ? (byte)0x66 : (byte)0x8C, 0, 0, 0);
    }
}

static class WallpaperColors
{
    public const uint SPI_GETDESKWALLPAPER = 0x0073;
    public const uint SPI_SETDESKWALLPAPER = 0x0014;
    const int COLOR_BACKGROUND = 1;
    static int busy;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool SystemParametersInfo(uint act, uint p, StringBuilder pv, uint winIni);
    [DllImport("user32.dll")] static extern uint GetSysColor(int n);

    public static string WallpaperPath()
    {
        try
        {
            var sb = new StringBuilder(520);
            if (SystemParametersInfo(SPI_GETDESKWALLPAPER, (uint)sb.Capacity, sb, 0))
            {
                string p = sb.ToString();
                if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p;
            }
        }
        catch { }
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"))
            {
                if (k != null)
                {
                    string p = k.GetValue("WallPaper") as string;
                    if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p;
                }
            }
        }
        catch { }
        try
        {
            string trans = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper");
            if (File.Exists(trans)) return trans;
        }
        catch { }
        return "";
    }

    public static Color SysBackground()
    {
        try
        {
            uint c = GetSysColor(COLOR_BACKGROUND);
            return Color.FromRgb((byte)(c & 0xFF), (byte)((c >> 8) & 0xFF), (byte)((c >> 16) & 0xFF));
        }
        catch { return Color.FromRgb(0x0A, 0x84, 0xFF); }
    }

    public static string WindowsAccentHex()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
            {
                if (k != null)
                {
                    object v = k.GetValue("ColorizationColor");
                    if (v is int)
                    {
                        uint u = unchecked((uint)(int)v);
                        byte r = (byte)((u >> 16) & 0xFF), g = (byte)((u >> 8) & 0xFF), b = (byte)(u & 0xFF);
                        if (!(r < 12 && g < 12 && b < 12) && !(r > 243 && g > 243 && b > 243))
                            return Hex(Pleasant(Color.FromRgb(r, g, b)));
                    }
                }
            }
        }
        catch { }
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent"))
            {
                if (k != null)
                {
                    object v = k.GetValue("AccentColorMenu");
                    if (v is int)
                    {
                        uint u = unchecked((uint)(int)v);
                        byte r = (byte)(u & 0xFF), g = (byte)((u >> 8) & 0xFF), b = (byte)((u >> 16) & 0xFF);
                        return Hex(Pleasant(Color.FromRgb(r, g, b)));
                    }
                }
            }
        }
        catch { }
        return "";
    }

    public static Color Fallback()
    {
        string acc = WindowsAccentHex();
        if (acc.Length > 0) return Gfx.Parse(acc);
        Color bg = SysBackground();
        if (IsMuddy(bg)) return Color.FromRgb(0x0A, 0x84, 0xFF);
        return Pleasant(bg);
    }

    public static Color ExtractFromBitmap(System.Drawing.Bitmap src)
    {
        if (src == null) return Fallback();
        System.Drawing.Bitmap small = null;
        try
        {
            small = new System.Drawing.Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = System.Drawing.Graphics.FromImage(small))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                g.DrawImage(src, 0, 0, 32, 32);
            }
            return ExtractFromSmall(small);
        }
        catch { return Fallback(); }
        finally { if (small != null) try { small.Dispose(); } catch { } }
    }

    public static Color ExtractFromFile(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return Fallback();
        System.Drawing.Bitmap bmp = null;
        try
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                bmp = new System.Drawing.Bitmap(fs);
            return ExtractFromBitmap(bmp);
        }
        catch { return Fallback(); }
        finally { if (bmp != null) try { bmp.Dispose(); } catch { } }
    }

    public static Color ExtractNow()
    {
        string path = WallpaperPath();
        if (path.Length == 0) return Fallback();
        return ExtractFromFile(path);
    }

    public static string ExtractHex() { return Hex(ExtractNow()); }

    public static Color ExtractFromPixels(byte[] bgra, int w, int h)
    {
        if (bgra == null || w < 1 || h < 1) return Fallback();
        System.Drawing.Bitmap bmp = null;
        try
        {
            bmp = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(new System.Drawing.Rectangle(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try { Marshal.Copy(bgra, 0, data.Scan0, Math.Min(bgra.Length, Math.Abs(data.Stride) * h)); }
            finally { bmp.UnlockBits(data); }
            return ExtractFromBitmap(bmp);
        }
        catch { return Fallback(); }
        finally { if (bmp != null) try { bmp.Dispose(); } catch { } }
    }

    static Color ExtractFromSmall(System.Drawing.Bitmap small)
    {
        int[] score = new int[24];
        int[] rs = new int[24], gs = new int[24], bs = new int[24], ns = new int[24];
        int w = small.Width, h = small.Height;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var p = small.GetPixel(x, y);
            if (p.A < 16) continue;
            double hue, sat, val;
            ToHsv(p.R, p.G, p.B, out hue, out sat, out val);
            if (val < 0.12 || (val > 0.94 && sat < 0.14) || sat < 0.18) continue;
            int bin = ((int)Math.Floor(hue / 15.0)) % 24;
            if (bin < 0) bin += 24;
            int wgt = 1 + (int)Math.Round(sat * 8 + (val > 0.25 && val < 0.9 ? 2 : 0));
            score[bin] += wgt; rs[bin] += p.R * wgt; gs[bin] += p.G * wgt; bs[bin] += p.B * wgt; ns[bin] += wgt;
        }
        int best = -1, bestS = 0;
        for (int i = 0; i < 24; i++) if (score[i] > bestS) { bestS = score[i]; best = i; }
        if (best < 0 || ns[best] <= 0) return Fallback();
        var c = Color.FromRgb((byte)(rs[best] / ns[best]), (byte)(gs[best] / ns[best]), (byte)(bs[best] / ns[best]));
        if (IsMuddy(c)) return Fallback();
        return Pleasant(c);
    }

    public static bool IsMuddy(Color c)
    {
        double h, s, v; ToHsv(c.R, c.G, c.B, out h, out s, out v);
        if (v < 0.10 || v > 0.96) return true;
        if (s < 0.16) return true;
        return false;
    }

    public static Color Pleasant(Color c)
    {
        double h, s, v; ToHsv(c.R, c.G, c.B, out h, out s, out v);
        if (s < 0.35) s = 0.45;
        if (s > 0.92) s = 0.88;
        if (v < 0.42) v = 0.55;
        if (v > 0.88) v = 0.78;
        return FromHsv(h, s, v);
    }

    public static string Hex(Color c)
    {
        return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
    }

    public static void Enable(Settings s)
    {
        if (s == null) return;
        if (string.IsNullOrEmpty(s.manualAccent) || FolderLook.NormTint(s.manualAccent).Length == 0)
            s.manualAccent = FolderLook.NormTint(s.accent).Length > 0 ? FolderLook.NormTint(s.accent) : "#0A84FF";
        s.matchWallpaper = true;
    }

    public static void Disable(Settings s)
    {
        if (s == null) return;
        s.matchWallpaper = false;
        string man = FolderLook.NormTint(s.manualAccent);
        if (man.Length > 0) s.accent = man;
        else if (FolderLook.NormTint(s.accent).Length == 0) s.accent = "#0A84FF";
    }

    public static void ApplyExtracted(Settings s, string hex)
    {
        if (s == null) return;
        hex = FolderLook.NormTint(hex);
        if (hex.Length == 0) hex = Hex(Fallback());
        s.wallpaperAccent = hex;
        if (s.matchWallpaper) s.accent = hex;
    }

    public static void RememberManual(Settings s, string hex)
    {
        if (s == null) return;
        hex = FolderLook.NormTint(hex);
        if (hex.Length == 0) return;
        s.manualAccent = hex;
        if (!s.matchWallpaper) s.accent = hex;
    }

    public static void RefreshIfNeeded(HostApp host, bool force)
    {
        Settings s;
        try { s = Store.LoadSettings(); } catch { return; }
        if (!s.matchWallpaper && !force) return;
        if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
        ThreadPool.QueueUserWorkItem(delegate
        {
            string hex = "";
            try { hex = ExtractHex(); } catch { hex = Hex(Fallback()); }
            Action apply = delegate
            {
                try
                {
                    var cur = Store.LoadSettings();
                    if (!cur.matchWallpaper && !force) return;
                    if (!force && string.Equals(FolderLook.NormTint(cur.accent), FolderLook.NormTint(hex), StringComparison.OrdinalIgnoreCase)
                        && string.Equals(FolderLook.NormTint(cur.wallpaperAccent), FolderLook.NormTint(hex), StringComparison.OrdinalIgnoreCase))
                        return;
                    ApplyExtracted(cur, hex);
                    Store.SaveSettings(cur);
                    if (host != null) { host.Settings = cur; host.RefreshLooks(); }
                }
                catch (Exception ex) { Crash.Log("WallpaperColors.Refresh", ex); }
                finally { Interlocked.Exchange(ref busy, 0); }
            };
            try
            {
                if (host != null && host.App != null) host.App.Dispatcher.BeginInvoke(apply);
                else apply();
            }
            catch { Interlocked.Exchange(ref busy, 0); }
        });
    }

    public static void OnSettingChange(HostApp host)
    {
        OnSettingChange(host, 0);
    }
    public static void OnSettingChange(HostApp host, int spi)
    {
        try
        {
            // Wallpaper changes usually arrive as SPI_SETDESKWALLPAPER; some shells send wParam 0.
            // Other WM_SETTINGCHANGE values are ignored so a theme/locale ping does not resample.
            if (spi != 0 && spi != (int)SPI_SETDESKWALLPAPER) return;
            var s = Store.LoadSettings();
            if (s.matchWallpaper) RefreshIfNeeded(host, false);
        }
        catch { }
    }

    // Sample the wallpaper on a worker thread, then apply the accent on the UI dispatcher.
    public static void RefreshFromUi(Action done)
    {
        if (Interlocked.CompareExchange(ref busy, 1, 0) != 0)
        {
            if (done != null) try { done(); } catch { }
            return;
        }
        ThreadPool.QueueUserWorkItem(delegate
        {
            string hex = "";
            try { hex = ExtractHex(); } catch { hex = Hex(Fallback()); }
            Action apply = delegate
            {
                try
                {
                    var cur = Store.LoadSettings();
                    if (cur.matchWallpaper)
                    {
                        ApplyExtracted(cur, hex);
                        Store.SaveSettings(cur);
                        if (HostApp.Current != null) { HostApp.Current.Settings = cur; HostApp.Current.RefreshLooks(); }
                    }
                }
                catch (Exception ex) { Crash.Log("WallpaperColors.RefreshFromUi", ex); }
                finally
                {
                    Interlocked.Exchange(ref busy, 0);
                    if (done != null) try { done(); } catch { }
                }
            };
            try
            {
                var disp = Application.Current != null ? Application.Current.Dispatcher : null;
                if (disp != null) disp.BeginInvoke(apply);
                else apply();
            }
            catch { Interlocked.Exchange(ref busy, 0); }
        });
    }

    static void ToHsv(byte r, byte g, byte b, out double h, out double s, out double v)
    {
        double rd = r / 255.0, gd = g / 255.0, bd = b / 255.0;
        double max = Math.Max(rd, Math.Max(gd, bd)), min = Math.Min(rd, Math.Min(gd, bd));
        v = max; double d = max - min;
        s = max <= 0 ? 0 : d / max;
        if (d <= 0.00001) { h = 0; return; }
        if (max == rd) h = 60 * (((gd - bd) / d) % 6);
        else if (max == gd) h = 60 * (((bd - rd) / d) + 2);
        else h = 60 * (((rd - gd) / d) + 4);
        if (h < 0) h += 360;
    }
    static Color FromHsv(double h, double s, double v)
    {
        h = (h % 360 + 360) % 360;
        double c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c;
        double r = 0, g = 0, b = 0;
        if (h < 60) { r = c; g = x; }
        else if (h < 120) { r = x; g = c; }
        else if (h < 180) { g = c; b = x; }
        else if (h < 240) { g = x; b = c; }
        else if (h < 300) { r = x; b = c; }
        else { r = c; b = x; }
        return Color.FromRgb((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
    }
}

static class FolderCover
{
    static readonly Dictionary<string, BitmapSource> emojiCache = new Dictionary<string, BitmapSource>();
    public static string DirPath { get { return Path.Combine(Store.Dir, "covers"); } }

    public static string Mode(FolderCfg c) { return ThemePack.NormCover(c == null ? "" : c.coverMode); }
    public static bool IsGrid(FolderCfg c) { return Mode(c) == "grid"; }
    public static bool IsEmoji(FolderCfg c) { return Mode(c) == "emoji" && ThemePack.NormEmoji(c == null ? "" : c.coverEmoji).Length > 0; }
    public static bool IsImage(FolderCfg c)
    {
        if (Mode(c) != "image") return false;
        string p = ResolveImage(c);
        return !string.IsNullOrEmpty(p) && File.Exists(p);
    }

    public static string CachePath(string folderId)
    {
        if (string.IsNullOrEmpty(folderId)) folderId = "folder";
        foreach (var ch in Path.GetInvalidFileNameChars()) folderId = folderId.Replace(ch, '_');
        return Path.Combine(DirPath, folderId + ".png");
    }

    public static string ResolveImage(FolderCfg c)
    {
        if (c == null) return "";
        if (!string.IsNullOrEmpty(c.coverImage) && File.Exists(c.coverImage)) return c.coverImage;
        string cached = CachePath(c.id);
        if (File.Exists(cached)) return cached;
        return "";
    }

    public static void Reset(FolderCfg c)
    {
        if (c == null) return;
        c.coverMode = "grid"; c.coverEmoji = ""; c.coverImage = "";
        try { string p = CachePath(c.id); if (File.Exists(p)) File.Delete(p); } catch { }
    }

    public static bool SetEmoji(FolderCfg c, string emoji)
    {
        if (c == null) return false;
        emoji = ThemePack.NormEmoji(emoji);
        if (emoji.Length == 0) return false;
        c.coverMode = "emoji"; c.coverEmoji = emoji; c.coverImage = "";
        return true;
    }

    public static bool ImportImage(FolderCfg c, string src)
    {
        if (c == null || string.IsNullOrEmpty(src) || !File.Exists(src)) return false;
        BitmapSource bmp = null;
        try
        {
            string ext = Path.GetExtension(src).ToLowerInvariant();
            if (ext == ".exe" || ext == ".dll" || ext == ".lnk" || ext == ".ico") bmp = IconCache.Get(src, 128);
            else bmp = IconCache.Custom(src);
            if (bmp == null) bmp = IconCache.Get(src, 128);
            if (bmp == null) return false;
            Directory.CreateDirectory(DirPath);
            string dest = CachePath(c.id);
            SavePng(bmp, dest);
            c.coverMode = "image"; c.coverImage = dest; c.coverEmoji = "";
            return File.Exists(dest);
        }
        catch { return false; }
    }

    public static BitmapSource ImageOf(FolderCfg c)
    {
        string p = ResolveImage(c);
        if (string.IsNullOrEmpty(p)) return null;
        try { return IconCache.Custom(p); } catch { return null; }
    }

    public static BitmapSource EmojiOf(string emoji, int size)
    {
        emoji = ThemePack.NormEmoji(emoji);
        if (emoji.Length == 0) return null;
        size = Math.Max(16, size);
        string key = size + "|" + emoji;
        lock (emojiCache)
        {
            BitmapSource hit;
            if (emojiCache.TryGetValue(key, out hit)) return hit;
        }
        var bmp = RenderEmoji(emoji, size);
        if (bmp != null)
        {
            lock (emojiCache)
            {
                if (emojiCache.Count > 48) emojiCache.Clear();
                emojiCache[key] = bmp;
            }
        }
        return bmp;
    }

    public static BitmapSource CopyFrozen(BitmapSource src)
    {
        if (src == null) return null;
        try
        {
            int w = src.PixelWidth, h = src.PixelHeight, stride = w * 4;
            var bits = new byte[stride * h];
            var conv = src.Format == PixelFormats.Pbgra32 || src.Format == PixelFormats.Bgra32 ? src : new FormatConvertedBitmap(src, PixelFormats.Pbgra32, null, 0);
            conv.CopyPixels(bits, stride, 0);
            var wb = new WriteableBitmap(w, h, src.DpiX > 1 ? src.DpiX : 96, src.DpiY > 1 ? src.DpiY : 96, PixelFormats.Pbgra32, null);
            wb.WritePixels(new Int32Rect(0, 0, w, h), bits, stride, 0);
            wb.Freeze();
            return wb;
        }
        catch { return src; }
    }

    public static BitmapSource RenderEmoji(string emoji, int size)
    {
        emoji = ThemePack.NormEmoji(emoji);
        if (emoji.Length == 0 || size < 8) return null;
        BitmapSource color = null;
        try { color = ColorEmoji.Render(emoji, size); }
        catch (Exception ex) { ColorEmoji.LastError = ex.GetType().Name + ": " + ex.Message; }
        if (color != null && ColorfulPixels(color) > 0) return color;
        BitmapSource wpf = RenderEmojiWpf(emoji, size);
        if (wpf != null && (color == null || ColorfulPixels(wpf) >= ColorfulPixels(color))) return wpf;
        return color ?? wpf;
    }

    static BitmapSource RenderEmojiWpf(string emoji, int size)
    {
        try
        {
            var tb = new TextBlock
            {
                Text = emoji,
                FontFamily = Glass.Face("Segoe UI Emoji"),
                FontSize = Math.Max(10, size * 0.72),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
            TextOptions.SetTextFormattingMode(tb, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(tb, TextRenderingMode.Auto);
            var grid = new Grid { Width = size, Height = size, Background = Brushes.Transparent };
            grid.Children.Add(tb);
            grid.Measure(new Size(size, size));
            grid.Arrange(new Rect(0, 0, size, size));
            grid.UpdateLayout();
            var rtb = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(grid);
            rtb.Freeze();
            grid.Children.Clear();
            return CopyFrozen(rtb);
        }
        catch { return null; }
    }

    public static int VisiblePixels(BitmapSource bmp)
    {
        if (bmp == null) return 0;
        try
        {
            int w = bmp.PixelWidth, h = bmp.PixelHeight, stride = w * 4;
            var bits = new byte[stride * h];
            var conv = bmp.Format == PixelFormats.Pbgra32 || bmp.Format == PixelFormats.Bgra32 ? bmp : new FormatConvertedBitmap(bmp, PixelFormats.Pbgra32, null, 0);
            conv.CopyPixels(bits, stride, 0);
            int n = 0;
            for (int i = 3; i < bits.Length; i += 4) if (bits[i] > 8) n++;
            return n;
        }
        catch { return 0; }
    }

    public static int ColorfulPixels(BitmapSource bmp)
    {
        if (bmp == null) return 0;
        try
        {
            int w = bmp.PixelWidth, h = bmp.PixelHeight, stride = w * 4;
            var bits = new byte[stride * h];
            var conv = bmp.Format == PixelFormats.Pbgra32 || bmp.Format == PixelFormats.Bgra32 ? bmp : new FormatConvertedBitmap(bmp, PixelFormats.Pbgra32, null, 0);
            conv.CopyPixels(bits, stride, 0);
            int n = 0;
            for (int i = 0; i + 3 < bits.Length; i += 4)
            {
                if (bits[i + 3] < 16) continue;
                int b = bits[i], g = bits[i + 1], r = bits[i + 2];
                int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
                if (max - min > 18) n++;
            }
            return n;
        }
        catch { return 0; }
    }

    static void SavePng(BitmapSource bmp, string path)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        string tmp = path + ".tmp";
        using (var fs = File.Create(tmp)) enc.Save(fs);
        if (File.Exists(path)) File.Delete(path);
        File.Move(tmp, path);
    }

    public static void Persist(FolderCfg c)
    {
        if (c == null || string.IsNullOrEmpty(c.id)) return;
        try
        {
            var fresh = Store.Load(c.id);
            if (fresh == null) { Store.SaveJson(c); return; }
            fresh.coverMode = ThemePack.NormCover(c.coverMode);
            fresh.coverEmoji = ThemePack.NormEmoji(c.coverEmoji);
            fresh.coverImage = c.coverImage ?? "";
            Store.Regenerate(fresh);
            HostApp.NotifyFolderChanged(fresh.id);
        }
        catch (Exception ex) { Crash.Log("FolderCover.Persist", ex); }
    }

    public static MItem Menu(FolderCfg f, Action after)
    {
        var root = new MItem(L.T("כיסוי התיקייה"), "\uE91B", null) { Sub = new List<MItem>() };
        if (f == null) return root;
        root.Sub.Add(new MItem(L.T("רשת אייקונים"), "\uE80A", () => { Reset(f); Persist(f); if (after != null) after(); }));
        var emo = new MItem(L.T("אמוג'י גדול"), "\uE76E", null) { Sub = new List<MItem>() };
        foreach (var e0 in ThemePack.Emojis)
        {
            string em = e0;
            emo.Sub.Add(new MItem(em, "", () => { SetEmoji(f, em); Persist(f); if (after != null) after(); }));
        }
        emo.Sub.Add(MItem.Separator());
        emo.Sub.Add(new MItem(L.T("הקלד אמוג'י"), "\uE8D2", () =>
        {
            string typed = Dlg.Prompt(null, L.T("בחר אמוג'י"), L.T("הקלד אמוג'י"), ThemePack.NormEmoji(f.coverEmoji));
            if (typed != null && SetEmoji(f, typed)) { Persist(f); if (after != null) after(); }
        }));
        root.Sub.Add(emo);
        root.Sub.Add(new MItem(L.T("תמונה או סמל מותאם"), "\uE8B9", () =>
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Title = L.T("בחר קובץ סמל"), CheckFileExists = true, Filter = L.T("סמלים ותמונות (*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.exe)|*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.exe|כל הקבצים (*.*)|*.*") };
            if (dlg.ShowDialog() == true)
            {
                if (ImportImage(f, dlg.FileName)) { Persist(f); if (after != null) after(); }
                else Dlg.Info(null, L.T("כיסוי התיקייה"), L.T("לא ניתן להשתמש בקובץ הזה ככיסוי."));
            }
        }));
        root.Sub.Add(MItem.Separator());
        root.Sub.Add(new MItem(L.T("חזרה לרשת אייקונים"), "\uE777", () => { Reset(f); Persist(f); if (after != null) after(); }));
        return root;
    }
}
