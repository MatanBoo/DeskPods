using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Wave 1 Design Pack: preset themes, wallpaper colors, folder covers. Part of --selftest.
static class ThemeSelfTest
{
    public static void Run(Action<string, bool> chk, string tmp)
    {
        string keepJson = null;
        string settingsPath = Path.Combine(Store.Dir, "settings.json");
        try { if (File.Exists(settingsPath)) keepJson = File.ReadAllText(settingsPath); } catch { }
        try
        {
            TestPresets(chk);
            TestWallpaper(chk, tmp);
            TestCovers(chk, tmp);
            TestLang(chk);
            TestUi(chk);
        }
        catch (Exception ex) { chk("design pack: self-test " + (ex.InnerException ?? ex), false); }
        finally
        {
            try
            {
                if (keepJson != null) File.WriteAllText(settingsPath, keepJson);
                else if (File.Exists(settingsPath)) File.Delete(settingsPath);
            }
            catch { }
        }
    }

    static void TestPresets(Action<string, bool> chk)
    {
        chk("theme: five preset ids", ThemePack.PresetIds.Length == 5 && ThemePack.PresetIds[0] == "dark-glass" && ThemePack.PresetIds[4] == "mica");
        var old = Store.ParseSettings("{\"hostMode\":true,\"panelOpacity\":0.81,\"accent\":\"#FF9F0A\",\"glowIntensity\":44}");
        chk("theme: old settings.json keeps custom look (no preset, dark glass defaults, custom opacity/accent)",
            old.themePreset == "" && old.backdropStyle == "dark" && old.textContrast == "light" && old.borderGlow == 40
            && Math.Abs(old.panelOpacity - 0.81) < 1e-9 && old.accent == "#FF9F0A" && old.glowIntensity == 44 && !old.matchWallpaper);

        foreach (var id in ThemePack.PresetIds)
        {
            var s = new Settings { accent = "#30D158", matchWallpaper = false };
            ThemePack.ApplyPreset(s, id);
            Store.SaveSettings(s);
            var back = Store.LoadSettings();
            bool ok = back.themePreset == id && back.backdropBlur && ThemePack.MatchesPreset(back, id)
                && back.backdropStyle == ThemePack.NormStyle(back.backdropStyle)
                && back.borderGlow >= 0 && back.borderGlow <= 100
                && (id == "light-glass" ? back.textContrast == "dark" : back.textContrast == "light");
            chk("theme: apply " + id + " persists in settings.json (style " + back.backdropStyle + ", opacity " + back.panelOpacity.ToString("0.00") + ", contrast " + back.textContrast + ")", ok);
        }

        var tweak = Store.LoadSettings();
        ThemePack.ApplyPreset(tweak, "neon");
        tweak.panelOpacity = 0.55; tweak.borderGlow = 12; tweak.accent = "#FF375F";
        Store.SaveSettings(tweak);
        var tweaked = Store.LoadSettings();
        chk("theme: sliders and accent can be changed after a preset without losing the custom values",
            tweaked.themePreset == "neon" && Math.Abs(tweaked.panelOpacity - 0.55) < 1e-9 && tweaked.borderGlow == 12 && tweaked.accent == "#FF375F");

        var light = new Settings(); ThemePack.ApplyPreset(light, "light-glass");
        chk("theme: light glass uses dark text", ThemeLook.DarkText(light) && ThemeLook.Text(light).R < 40);
        var dark = new Settings(); ThemePack.ApplyPreset(dark, "dark-glass");
        chk("theme: dark glass uses light text", !ThemeLook.DarkText(dark) && ThemeLook.Text(dark) == Colors.White);

        Color top, bot, border; double bw;
        ThemeLook.TileColors(light, Gfx.Parse(light.accent), false, Gfx.Parse(light.accent), out top, out bot, out border, out bw);
        chk("theme: light glass tile is light (top luminance)", top.R > 200 && top.G > 200 && top.B > 200);
        ThemeLook.TileColors(dark, Gfx.Parse(dark.accent), false, Gfx.Parse(dark.accent), out top, out bot, out border, out bw);
        chk("theme: dark glass tile stays dark", top.R < 120 && bot.R < 50);

        var reset = Fx.ResetVisual(new Settings { themePreset = "neon", matchWallpaper = true, accent = "#FF0000", hostMode = true });
        chk("theme: visual reset returns dark glass defaults and keeps hostMode", reset.themePreset == "" && reset.backdropStyle == "dark" && !reset.matchWallpaper && reset.hostMode && reset.accent == "#0A84FF");
    }

    static void TestWallpaper(Action<string, bool> chk, string tmp)
    {
        Directory.CreateDirectory(tmp);
        var red = SolidBitmap(48, 48, 220, 32, 48);
        var gray = SolidBitmap(48, 48, 128, 128, 128);
        var black = SolidBitmap(48, 48, 4, 4, 4);
        string redPath = Path.Combine(tmp, "wall-red.png");
        string grayPath = Path.Combine(tmp, "wall-gray.png");
        SaveBmp(red, redPath); SaveBmp(gray, grayPath);

        Color fromRed = WallpaperColors.ExtractFromBitmap(red);
        chk("wallpaper: vibrant red bitmap yields a red-ish accent (" + WallpaperColors.Hex(fromRed) + ")", fromRed.R > fromRed.G + 30 && fromRed.R > fromRed.B + 30 && !WallpaperColors.IsMuddy(fromRed));
        Color fromFile = WallpaperColors.ExtractFromFile(redPath);
        chk("wallpaper: file extract matches the bitmap extract", WallpaperColors.Hex(fromFile) == WallpaperColors.Hex(fromRed));
        Color fromGray = WallpaperColors.ExtractFromBitmap(gray);
        chk("wallpaper: muddy gray falls back to a pleasant non-gray accent (" + WallpaperColors.Hex(fromGray) + ")", !WallpaperColors.IsMuddy(fromGray));
        Color fromBlack = WallpaperColors.ExtractFromBitmap(black);
        chk("wallpaper: near-black falls back to a pleasant accent (" + WallpaperColors.Hex(fromBlack) + ")", !WallpaperColors.IsMuddy(fromBlack));
        Color missing = WallpaperColors.ExtractFromFile(Path.Combine(tmp, "no-such-wallpaper.png"));
        chk("wallpaper: missing file uses the solid-color / accent fallback (" + WallpaperColors.Hex(missing) + ")", !WallpaperColors.IsMuddy(missing) || missing.R + missing.G + missing.B > 0);
        Color fb = WallpaperColors.Fallback();
        chk("wallpaper: fallback is a usable accent", fb.A == 255 && (fb.R + fb.G + fb.B) > 20);

        try { red.Dispose(); } catch { }
        try { gray.Dispose(); } catch { }
        try { black.Dispose(); } catch { }

        var s = new Settings { accent = "#30D158", manualAccent = "" };
        WallpaperColors.Enable(s);
        chk("wallpaper: Enable remembers the manual accent and turns matching on", s.matchWallpaper && s.manualAccent == "#30D158" && s.accent == "#30D158");
        WallpaperColors.ApplyExtracted(s, WallpaperColors.Hex(fromRed));
        Store.SaveSettings(s);
        var on = Store.LoadSettings();
        chk("wallpaper: adaptive mode on stores wallpaper accent and uses it as accent",
            on.matchWallpaper && on.manualAccent == "#30D158" && on.accent == on.wallpaperAccent && on.accent == WallpaperColors.Hex(fromRed));

        WallpaperColors.Disable(on);
        Store.SaveSettings(on);
        var off = Store.LoadSettings();
        chk("wallpaper: turning adaptive mode off restores the manual accent", !off.matchWallpaper && off.accent == "#30D158");

        string path = WallpaperColors.WallpaperPath();
        chk("wallpaper: path lookup does not throw (path length " + (path == null ? -1 : path.Length) + ")", path != null);
        chk("wallpaper: SPI_SETDESKWALLPAPER is the documented value", WallpaperColors.SPI_SETDESKWALLPAPER == 0x0014 && WallpaperColors.SPI_GETDESKWALLPAPER == 0x0073);
    }

    static void TestCovers(Action<string, bool> chk, string tmp)
    {
        Directory.CreateDirectory(tmp);
        var grid = new FolderCfg { id = "selftest_cover", name = "Cover", coverMode = "grid" };
        var bmpGrid = FolderLook.Render(96, grid, "#0A84FF");
        chk("cover: default grid render has visible alpha (" + FolderCover.VisiblePixels(bmpGrid) + ")", FolderCover.VisiblePixels(bmpGrid) > 200);

        var emo = new FolderCfg { id = "selftest_cover", name = "Cover", coverMode = "emoji", coverEmoji = "\U0001F525" };
        var bmpE = FolderCover.RenderEmoji(emo.coverEmoji, 64);
        int visE = FolderCover.VisiblePixels(bmpE), colE = FolderCover.ColorfulPixels(bmpE);
        chk("cover: large emoji renders visible pixels (" + visE + ", colorful " + colE + ")",
            bmpE != null && visE > 40);
        var bmpGame = FolderCover.RenderEmoji("\U0001F3AE", 64);
        int visG = FolderCover.VisiblePixels(bmpGame), colG = FolderCover.ColorfulPixels(bmpGame);
        chk("cover: color emoji renders Windows color glyphs (" + visG + " px, colorful " + colG + (colG > 0 || string.IsNullOrEmpty(ColorEmoji.LastError) ? "" : "; " + ColorEmoji.LastError) + ")",
            bmpGame != null && visG > 40 && colG > 0);
        var bmpTileE = FolderLook.Render(96, emo, "#0A84FF");
        chk("cover: emoji tile render has visible alpha (" + FolderCover.VisiblePixels(bmpTileE) + ")", FolderCover.VisiblePixels(bmpTileE) > 200);

        string png = Path.Combine(tmp, "cover-src.png");
        var src = SolidBitmap(64, 64, 20, 180, 90);
        SaveBmp(src, png);
        try { src.Dispose(); } catch { }
        var imgF = new FolderCfg { id = "selftest_cover_img", name = "Img" };
        bool imported = FolderCover.ImportImage(imgF, png);
        chk("cover: custom png is cached inside DeskPods data", imported && imgF.coverMode == "image" && File.Exists(imgF.coverImage) && imgF.coverImage.IndexOf("covers", StringComparison.OrdinalIgnoreCase) >= 0);
        var bmpImg = FolderLook.Render(96, imgF, "#0A84FF");
        chk("cover: custom image tile has visible alpha (" + FolderCover.VisiblePixels(bmpImg) + ")", FolderCover.VisiblePixels(bmpImg) > 200);

        FolderCover.Reset(imgF);
        chk("cover: reset returns to icon grid", FolderCover.IsGrid(imgF) && string.IsNullOrEmpty(imgF.coverEmoji));

        Store.SaveJson(emo);
        var loaded = Store.Load(emo.id);
        chk("cover: emoji mode persists in folder json", loaded != null && loaded.coverMode == "emoji" && loaded.coverEmoji == emo.coverEmoji);
        FolderCover.SetEmoji(loaded, "\U0001F3AE");
        Store.SaveJson(loaded);
        var loaded2 = Store.Load(emo.id);
        chk("cover: changing emoji persists", loaded2 != null && loaded2.coverEmoji == "\U0001F3AE");
        try { File.Delete(Path.Combine(Store.FDir, emo.id + ".json")); } catch { }
        try { if (!string.IsNullOrEmpty(imgF.coverImage) && File.Exists(imgF.coverImage)) File.Delete(imgF.coverImage); } catch { }

        for (int w = 0; w < 4; w++) { FolderLook.Render(72, emo, "#0A84FF"); FolderCover.RenderEmoji(emo.coverEmoji, 45); }
        Native.TrimIdle(false);
        uint g0 = Native.GdiCount();
        for (int i = 0; i < 24; i++)
        {
            var t = FolderLook.Render(72, emo, "#0A84FF");
            FolderCover.VisiblePixels(t);
        }
        Native.TrimIdle(false);
        uint g1 = Native.GdiCount();
        chk("cover: repeated emoji tile renders do not leak GDI handles (" + g0 + " -> " + g1 + ")", g1 <= g0 + 12);

        HostApp host = null; Widget tile = null;
        try
        {
            host = new HostApp(Application.Current);
            var cfg = new FolderCfg { id = "selftest_cover_tile", name = "Tile", hasPos = true, px = -20000, py = 80, coverMode = "emoji", coverEmoji = "\U0001F4C1" };
            tile = new Widget(host, cfg, 0);
            tile.ShowActivated = false; tile.Left = -20000; tile.Top = 80;
            tile.Show();
            Pump(50);
            chk("cover: emoji layered tile UpdateLayeredWindow has visible alpha (" + TilePainter.LastVisiblePixels + " px, blit " + TilePainter.LastBlitOk + ")",
                TilePainter.LastBlitOk && TilePainter.LastVisiblePixels > 0);
            cfg.coverMode = "image"; cfg.coverImage = png; cfg.coverEmoji = "";
            FolderCover.ImportImage(cfg, png);
            tile.Refresh(cfg);
            Pump(40);
            chk("cover: image layered tile UpdateLayeredWindow has visible alpha (" + TilePainter.LastVisiblePixels + " px)",
                TilePainter.LastBlitOk && TilePainter.LastVisiblePixels > 0);
            FolderCover.Reset(cfg); tile.Refresh(cfg); Pump(40);
            chk("cover: reset layered tile still paints visible alpha (" + TilePainter.LastVisiblePixels + " px)",
                TilePainter.LastBlitOk && TilePainter.LastVisiblePixels > 0);
        }
        finally
        {
            try { if (tile != null) tile.Close(); } catch { }
            try { TilePainter.ReleaseScratch(); } catch { }
            try { HostApp.Current = null; } catch { }
        }
    }

    static void TestLang(Action<string, bool> chk)
    {
        int miss = 0; var bad = new List<string>();
        var all = new HashSet<string>(L.Keys);
        foreach (var k in ThemePack.LangKeys)
        {
            if (!all.Contains(k)) { miss += 9; bad.Add(k); continue; }
            foreach (var c in L.Codes)
            {
                string v = L.In(c, k);
                if (string.IsNullOrEmpty(v) || (c != "he" && v == k)) { miss++; bad.Add(c); }
            }
        }
        chk("i18n: every Design Pack string (" + ThemePack.LangKeys.Length + ") translated in all 9 languages (missing " + miss + (bad.Count > 0 ? " " + string.Join(",", bad.Distinct().Take(6).ToArray()) : "") + ")", miss == 0);
        string keep = L.Code;
        L.Apply("en");
        chk("i18n: Theme gallery is English \"Theme gallery\"", L.T("גלריית ערכות נושא") == "Theme gallery");
        chk("i18n: Match wallpaper colors is English", L.T("התאמה אוטומטית לצבע הטפט") == "Match wallpaper colors");
        L.Apply("he");
        chk("i18n: Hebrew theme gallery stays Hebrew and RTL", L.T("גלריית ערכות נושא") == "גלריית ערכות נושא" && L.IsRtl);
        L.Apply(keep);
    }

    static void TestUi(Action<string, bool> chk)
    {
        ManagerWindow mw = null;
        try
        {
            mw = new ManagerWindow(true); mw.ShowActivated = false; mw.Left = -20000; mw.Top = 0; mw.Show(); mw.UpdateLayout();
            mw.ShowSettingsSubForTest("design.themes"); mw.UpdateLayout();
            chk("theme UI: gallery page is reachable", mw.SettingsSubIdForTest() == "design.themes");
            mw.ShowSettingsSubForTest("design.color"); mw.UpdateLayout();
            chk("theme UI: accent page stays reachable with wallpaper controls", mw.SettingsSubIdForTest() == "design.color");
        }
        catch (Exception ex) { chk("theme UI: " + (ex.InnerException ?? ex), false); }
        finally { try { if (mw != null) mw.Close(); } catch { } }
    }

    static System.Drawing.Bitmap SolidBitmap(int w, int h, byte r, byte g, byte b)
    {
        var bmp = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var gfx = System.Drawing.Graphics.FromImage(bmp)) gfx.Clear(System.Drawing.Color.FromArgb(255, r, g, b));
        return bmp;
    }
    static void SaveBmp(System.Drawing.Bitmap bmp, string path)
    {
        bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }
    static void Pump(int ms)
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        var t = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(ms) };
        t.Tick += (s, e) => { t.Stop(); frame.Continue = false; };
        t.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }
}
