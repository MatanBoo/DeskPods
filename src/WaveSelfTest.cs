using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

static class WaveSelfTest
{
    public static void Run(Action<string, bool> chk, string tmp)
    {
        chk("auto-file: off by default, day/night off by default",
            !new Settings().autoFile && DayNight.NormMode(new Settings().dayNight) == DayNight.Off
            && !Store.ParseSettings("{}").autoFile && DayNight.NormMode(Store.ParseSettings("{}").dayNight) == DayNight.Off);

        var img = new AutoFileRule { on = true, group = "images", folderId = "f1" };
        var inst = new AutoFileRule { on = true, group = "installers", folderId = "f2" };
        var custom = new AutoFileRule { on = true, group = "custom", ext = "foo, .BAR", folderId = "f3" };
        var named = new AutoFileRule { on = true, group = "images", nameHas = "shot", folderId = "f1" };
        var noFolder = new AutoFileRule { on = true, group = "images", folderId = "" };
        chk("auto-file: image / installer / custom extension matching",
            AutoFile.Matches(img, "pic.PNG") && AutoFile.Matches(inst, "setup.msi") && AutoFile.Matches(inst, "app.exe")
            && AutoFile.Matches(custom, "a.foo") && AutoFile.Matches(custom, "b.bar") && !AutoFile.Matches(custom, "c.txt")
            && AutoFile.Matches(named, "Screenshot-shot.png") && !AutoFile.Matches(named, "pic.png")
            && !AutoFile.Matches(noFolder, "pic.png") && !AutoFile.Matches(img, "notes.txt"));
        chk("auto-file: first matching rule wins",
            AutoFile.FirstMatch(new[] { img, inst }, "a.jpg") == img && AutoFile.FirstMatch(new[] { img, inst }, "a.msi") == inst
            && AutoFile.FirstMatch(new[] { img, inst }, "a.txt") == null);

        chk("auto-file: temp / in-progress names are ignored",
            AutoFile.IsTempName("file.crdownload") && AutoFile.IsTempName("file.part") && AutoFile.IsTempName("file.tmp")
            && AutoFile.IsTempName("file.download") && AutoFile.IsTempName("~$doc.docx") && AutoFile.IsTempName("x.partial")
            && !AutoFile.IsTempName("photo.png") && !AutoFile.Matches(img, "photo.png.crdownload"));

        string desk = Path.Combine(tmp, "af-desk"); Directory.CreateDirectory(desk);
        string destDir = Path.Combine(desk, "Shots"); Directory.CreateDirectory(destDir);
        File.WriteAllText(Path.Combine(destDir, "keep.png"), "old");
        string uniq = AutoFile.CollisionName(destDir, "keep.png");
        chk("auto-file: collision uses name (2).ext and never overwrites",
            Path.GetFileName(uniq) == "keep (2).png" && File.Exists(Path.Combine(destDir, "keep.png")));

        string wasRoot = RealFolders.Root;
        string wasDesk = AutoFile.DeskOverride;
        bool wasTest = AutoFile.TestMode;
        var wasSettings = AutoFile.TestSettings;
        var createdIds = new List<string>();
        try
        {
            RealFolders.Root = desk;
            AutoFile.DeskOverride = desk;
            AutoFile.TestMode = true;
            AutoFile.QuietToast = true;

            File.WriteAllText(Path.Combine(desk, "already.png"), "existed");
            var folder = new FolderCfg { id = "af_" + Guid.NewGuid().ToString("N").Substring(0, 8), name = "Shots" };
            folder.dir = destDir;
            RealFolders.WriteMarker(destDir, folder.id);
            Store.SaveJson(folder); createdIds.Add(folder.id);

            var st = new Settings();
            st.autoFile = true;
            st.autoFileRules = new List<AutoFileRule> { new AutoFileRule { on = true, group = "images", folderId = folder.id } };
            st.autoFileSeen = new List<string> { "already.png" };
            AutoFile.TestSettings = st;

            var skipOld = AutoFile.FileNowForTest(Path.Combine(desk, "already.png"), st);
            chk("auto-file: a file that was already on the desktop is not moved",
                skipOld == AutoFile.FileResult.Skip && File.Exists(Path.Combine(desk, "already.png")));

            File.WriteAllText(Path.Combine(desk, "fresh.png"), "new-bytes");
            var moved = AutoFile.FileNowForTest(Path.Combine(desk, "fresh.png"), st);
            string landed = Path.Combine(destDir, "fresh.png");
            chk("auto-file: a new matching file moves into the chosen folder",
                moved == AutoFile.FileResult.Moved && File.Exists(landed) && !File.Exists(Path.Combine(desk, "fresh.png")));

            File.WriteAllText(Path.Combine(desk, "fresh.png"), "again");
            var moved2 = AutoFile.FileNowForTest(Path.Combine(desk, "fresh.png"), st);
            chk("auto-file: a second file with the same name lands as name (2).ext",
                moved2 == AutoFile.FileResult.Moved && File.Exists(Path.Combine(destDir, "fresh (2).png")) && File.ReadAllText(landed) == "new-bytes");

            File.WriteAllText(Path.Combine(desk, "wait.crdownload"), "partial");
            var temp = AutoFile.FileNowForTest(Path.Combine(desk, "wait.crdownload"), st);
            chk("auto-file: a .crdownload file is left on the desktop",
                temp == AutoFile.FileResult.Skip && File.Exists(Path.Combine(desk, "wait.crdownload")));

            Directory.CreateDirectory(Path.Combine(desk, "SomeFolder"));
            chk("auto-file: a desktop folder is not treated as a file to move",
                !AutoFile.IsDesktopFile(Path.Combine(desk, "SomeFolder")));

            string empty = Path.Combine(desk, "writing.png"); File.WriteAllBytes(empty, new byte[0]);
            chk("auto-file: a zero-byte file that is still being written is not stable yet",
                !AutoFile.IsStable(empty) && File.Exists(empty));

            var log = AutoFile.Log.FirstOrDefault(m => m != null && m.to != null && m.to.EndsWith("fresh.png", StringComparison.OrdinalIgnoreCase) && !m.undone);
            bool undid = log != null && AutoFile.Undo(log);
            chk("auto-file: Undo moves the file back to the desktop",
                undid && File.Exists(Path.Combine(desk, "fresh.png")) && !File.Exists(landed));
        }
        finally
        {
            AutoFile.TestMode = wasTest; AutoFile.TestSettings = wasSettings; AutoFile.DeskOverride = wasDesk; AutoFile.QuietToast = false;
            RealFolders.Root = wasRoot;
            foreach (var id in createdIds) { try { var f = Store.Load(id); if (f != null) Store.Delete(f, false); } catch { } }
        }

        chk("day/night: schedule day window and overnight wrap",
            DayNight.ScheduleIsDay(new TimeSpan(8, 0, 0), new TimeSpan(7, 0, 0), new TimeSpan(19, 0, 0))
            && !DayNight.ScheduleIsDay(new TimeSpan(20, 0, 0), new TimeSpan(7, 0, 0), new TimeSpan(19, 0, 0))
            && DayNight.ScheduleIsDay(new TimeSpan(23, 0, 0), new TimeSpan(22, 0, 0), new TimeSpan(6, 0, 0))
            && !DayNight.ScheduleIsDay(new TimeSpan(12, 0, 0), new TimeSpan(22, 0, 0), new TimeSpan(6, 0, 0)));

        var off = new Settings { dayNight = "off" };
        var win = new Settings { dayNight = "windows" };
        var sch = new Settings { dayNight = "schedule", dayStart = "07:00", nightStart = "19:00" };
        var noon = new DateTime(2026, 6, 1, 12, 0, 0);
        var night = new DateTime(2026, 6, 1, 21, 0, 0);
        chk("day/night: Off is always night (today's look); Windows follows the parsed light flag; Schedule uses the clock",
            !DayNight.ResolveIsDay(off, noon, true) && DayNight.ResolveIsDay(win, noon, true) && !DayNight.ResolveIsDay(win, noon, false)
            && DayNight.ResolveIsDay(sch, noon, false) && !DayNight.ResolveIsDay(sch, night, true));

        chk("day/night: registry AppsUseLightTheme parsing (1/true = day, 0/missing/junk = night)",
            DayNight.ParseLightTheme(1) && DayNight.ParseLightTheme("1") && DayNight.ParseLightTheme(true)
            && !DayNight.ParseLightTheme(0) && !DayNight.ParseLightTheme("0") && !DayNight.ParseLightTheme(null) && !DayNight.ParseLightTheme("nope"));

        chk("day/night: time parse accepts HH:mm and rejects junk",
            DayNight.NormTime("7:05", "07:00") == "07:05" && DayNight.NormTime("bad", "07:00") == "07:00");

        var wait = DayNight.NextSwitchWait(sch, noon);
        chk("day/night: schedule wait is at least 15 seconds and at most 6 hours (no 1-second poll)",
            wait >= TimeSpan.FromSeconds(15) && wait <= TimeSpan.FromHours(6));

        int miss = 0; var bad = new List<string>();
        foreach (var k in AutoFile.LangKeys.Concat(DayNight.LangKeys))
            foreach (var c in L.Codes)
            {
                string v = L.In(c, k);
                if (string.IsNullOrEmpty(v) || (c != "he" && v == k) || (k.Contains("{0}") && (v == null || !v.Contains("{0}"))) || (k.Contains("{1}") && (v == null || !v.Contains("{1}"))))
                { miss++; bad.Add(c); }
            }
        chk("i18n: auto-file and day/night strings exist in all 9 languages (missing " + miss + ")",
            miss == 0 && AutoFile.LangKeys.Length > 20 && DayNight.LangKeys.Length >= 10
            && L.In("en", "סידור אוטומטי") == "Auto-file" && L.In("en", "מצב יום ולילה") == "Day and night"
            && L.Codes.Length == 9);

        chk("settings tree: Desktop has Auto-file and Day and night pages",
            SettingsCatalog.IndexOf("desk.autofile") >= 0 && SettingsCatalog.IndexOf("desk.daynight") >= 0
            && SettingsCatalog.CatOf(SettingsCatalog.IndexOf("desk.autofile")) == "desk");

        bool resetKeeps = Fx.ResetVisual(new Settings { autoFile = true, dayNight = "windows" }).autoFile
            && Fx.ResetVisual(new Settings { autoFile = true, dayNight = "windows" }).dayNight == "windows";
        chk("reset keeps auto-file and day/night choices", resetKeeps);
    }
}
