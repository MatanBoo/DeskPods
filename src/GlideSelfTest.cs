using System;
using System.IO;
using System.Text;

// Offline checks for the optional Glide cursor module. Never starts a real Glide process.
static class GlideSelfTest
{
    public static void Run(Action<string, bool> chk, string tmp)
    {
        Modules.Boot();
        chk("glide: module is registered", Modules.Known("glide") && Array.IndexOf(Modules.Ids, "glide") >= 0 && Modules.FileName("glide") == "DeskPods.Glide.dll");
        chk("glide: off by default after first seed", Modules.Present("glide") && !Modules.Enabled("glide") && !Modules.Active("glide"));
        chk("glide: default settings keep the cursor off", new Settings().glideOn == false && new Settings().glideMaterial == 0 && (new Settings().glideSize == 0 || new Settings().glideSize == 100));

        chk("glide: runs only when the module, the toggle, and the host are on, and Game Mode is off",
            GlideConfig.ShouldRun(true, true, true, false)
            && !GlideConfig.ShouldRun(true, true, true, true)
            && !GlideConfig.ShouldRun(true, false, true, false)
            && !GlideConfig.ShouldRun(false, true, true, false)
            && !GlideConfig.ShouldRun(true, true, false, false));
        chk("glide: Game Mode stop rule", !GlideConfig.ShouldRun(true, true, true, true) && GlideConfig.ShouldRun(true, true, true, false));

        string dir = Path.Combine(tmp, "glide-settings");
        Directory.CreateDirectory(dir);
        string oldDir = GlideConfig.SettingsDirOverride;
        bool hadRun = GlideConfig.HasGlideAutostart();
        int restoreBefore = CursorRestore.Calls;
        try
        {
            GlideConfig.SettingsDirOverride = dir;
            string text = GlideConfig.WriteSettings(2, 150);
            string path = Path.Combine(dir, "settings.txt");
            chk("glide: settings file is written", File.Exists(path) && text.IndexOf("updates 0", StringComparison.Ordinal) >= 0);
            string body = File.ReadAllText(path, Encoding.UTF8);
            chk("glide: updates are forced off", body.IndexOf("updates 0", StringComparison.Ordinal) >= 0 && body.IndexOf("updates 1", StringComparison.Ordinal) < 0);
            chk("glide: material and size are written", body.IndexOf("material 2", StringComparison.Ordinal) >= 0 && body.IndexOf("size 150", StringComparison.Ordinal) >= 0);
            chk("glide: writing settings does not add a Glide HKCU Run autostart", GlideConfig.HasGlideAutostart() == hadRun);

            bool wasOn = Modules.Enabled("glide");
            Modules.SetEnabled("glide", true);
            GlideHost.SkipProcessForTest = true;
            int beforeStop = CursorRestore.Calls;
            GlideHost.Stop();
            chk("glide: cursor-restore helper is called on stop", CursorRestore.Calls > beforeStop);
            Modules.SetEnabled("glide", wasOn);
            GlideHost.SkipProcessForTest = false;
            CursorRestore.IfGlideNotRunning();
            chk("glide: cursor-restore helper runs when Glide is not running", CursorRestore.Calls > restoreBefore);
        }
        finally
        {
            GlideConfig.SettingsDirOverride = oldDir;
            try { GlideHost.SkipProcessForTest = false; } catch { }
            try { if (Modules.Enabled("glide")) Modules.SetEnabled("glide", false); } catch { }
        }

        foreach (var key in GlideLang.KeysForTest)
        {
            foreach (var code in L.Codes)
            {
                string v = L.In(code, key);
                bool ok = !string.IsNullOrEmpty(v);
                if (code != "he" && key != GlideLang.Credit && key != "Glide") ok = ok && v != key;
                if (key == GlideLang.Credit) ok = ok && v.IndexOf("https://github.com/fr4gout/glide", StringComparison.Ordinal) >= 0 && v.IndexOf("fr4gout", StringComparison.Ordinal) >= 0;
                chk("glide string " + code + " " + (key.Length > 24 ? key.Substring(0, 24) : key), ok);
            }
        }
        chk("glide: credit line names fr4gout, MIT, and the GitHub URL",
            GlideLang.Credit.IndexOf("fr4gout", StringComparison.Ordinal) >= 0
            && GlideLang.Credit.IndexOf("MIT", StringComparison.Ordinal) >= 0
            && GlideLang.Credit.IndexOf("https://github.com/fr4gout/glide", StringComparison.Ordinal) >= 0);
        string exeDir = "";
        try { exeDir = Path.GetDirectoryName(Store.Exe) ?? ""; } catch { }
        chk("glide: LICENSE-Glide.txt is in the repo or next to the app",
            File.Exists("LICENSE-Glide.txt")
            || File.Exists(Path.Combine(exeDir, "LICENSE-Glide.txt"))
            || File.Exists(Path.Combine(exeDir, "modules", "glide", "LICENSE-Glide.txt"))
            || File.Exists(Path.Combine(Modules.Dir, "glide", "LICENSE-Glide.txt")));
    }
}
