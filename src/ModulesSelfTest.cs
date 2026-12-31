using System;
using System.IO;
using System.Linq;
using System.Text;

// Offline checks for modules, verify / repair, folder buttons, and widget network labels.
static class ModulesSelfTest
{
    static System.Windows.FrameworkElement FindTag(System.Windows.DependencyObject d, string tag)
    {
        if (d == null) return null;
        var fe = d as System.Windows.FrameworkElement;
        if (fe != null && (fe.Tag as string) == tag) return fe;
        int n = System.Windows.Media.VisualTreeHelper.GetChildrenCount(d);
        for (int i = 0; i < n; i++) { var r = FindTag(System.Windows.Media.VisualTreeHelper.GetChild(d, i), tag); if (r != null) return r; }
        return null;
    }

    public static void Run(Action<string, bool> chk, string tmp)
    {
        Modules.Boot();
        bool seeded = true;
        foreach (var id in Modules.Ids)
        {
            if (!Modules.Present(id)) seeded = false;
            if (id == Modules.Glide) { if (Modules.Active(id) || Modules.Enabled(id)) seeded = false; }
            else if (!Modules.Active(id)) seeded = false;
        }
        chk("modules: first start seeds every module file and leaves it on", seeded);
        chk("glide: module is registered and off by default", Modules.Known("glide") && Modules.Present("glide") && !Modules.Enabled("glide") && !Modules.Active("glide"));

        string root = Path.Combine(tmp, "modules-test");
        Directory.CreateDirectory(root);
        string mods = Path.Combine(root, "modules");
        Directory.CreateDirectory(mods);
        string state = Path.Combine(root, "modules.json");
        string oldDir = Modules.DirOverride, oldState = Modules.StateOverride;
        bool oldSkip = Modules.SkipLoadForTest;
        try
        {
            Modules.DirOverride = mods;
            Modules.StateOverride = state;
            Modules.SkipLoadForTest = true;
            Modules.ResetForTest();
            File.WriteAllText(state, "{\"seeded\":true,\"items\":{}}", Encoding.UTF8);
            foreach (var id in Modules.Ids) File.WriteAllBytes(Modules.PathOf(id), new byte[] { 0x4D, 0x5A, 1, 2, 3, 4 });
            Modules.Boot();
            chk("modules: every feature is listed", Modules.Ids.Length == 9 && Modules.Ids.Contains("folders") && Modules.Ids.Contains("widgets") && Modules.Ids.Contains("games") && Modules.Ids.Contains("search") && Modules.Ids.Contains("locked") && Modules.Ids.Contains("community") && Modules.Ids.Contains("recycle") && Modules.Ids.Contains("gamemode") && Modules.Ids.Contains("glide"));
            chk("modules: a present enabled module is active", Modules.Active("folders") && Modules.Active("widgets"));
            Modules.SetEnabled("widgets", false);
            chk("modules: turning a module off unloads it and leaves the file", !Modules.Active("widgets") && Modules.Present("widgets") && Modules.Active("folders"));
            Modules.SetEnabled("widgets", true);
            chk("modules: turning a module back on activates it", Modules.Active("widgets"));

            string desk = Path.Combine(root, "user-desktop");
            Directory.CreateDirectory(desk);
            string userFile = Path.Combine(desk, "keep-me.txt");
            File.WriteAllText(userFile, "mine");
            string err;
            bool deleted = Modules.Delete("folders", out err);
            chk("modules: delete removes only the module file", deleted && !Modules.Present("folders") && !Modules.Active("folders") && File.Exists(userFile) && File.ReadAllText(userFile) == "mine");
            chk("modules: deleting folders does not delete other modules", Modules.Present("widgets"));

            byte[] payload = Encoding.UTF8.GetBytes("MZ-fake-module-bytes-for-selftest-0123456789");
            // real install path checks SHA-256; a non-PE payload must be refused
            string hash = Modules.Sha256(payload);
            Modules.SumsOverride = hash + "  DeskPods.Widgets.dll\n";
            Modules.DownloadOverride = name => payload;
            Modules.Delete("widgets", out err);
            bool bad = Modules.InstallFromGitHub("widgets", out err);
            chk("modules: install from GitHub refuses a download that is not a module, even when the hash matches", !bad && !Modules.Present("widgets"));

            bool? storeWas = Pkg.ForceForTest;
            Pkg.ForceForTest = true;
            chk("modules: Microsoft Store builds cannot download modules from GitHub", !Modules.GitHubInstallAllowed);
            bool storeInst = Modules.InstallFromGitHub("search", out err);
            chk("modules: Store install-from-GitHub stays disabled", !storeInst && (err == L.T("הורדת מודולים מ-GitHub מנוהלת על ידי Microsoft Store.") || err.IndexOf("Microsoft Store", StringComparison.OrdinalIgnoreCase) >= 0));
            Pkg.ForceForTest = storeWas;

            chk("modules: SHA256SUMS parser reads a hash and a file name", Modules.SumOf("aabbccddeeff00112233445566778899aabbccddeeff00112233445566778899  DeskPods.exe\n", "DeskPods.exe") == "aabbccddeeff00112233445566778899aabbccddeeff00112233445566778899");
            chk("modules: Install from GitHub and Verify use the release asset names",
                Modules.SumsUrl(Updater.Current) == "https://github.com/MatanBoo/DeskPods/releases/download/v" + Updater.Current + "/SHA256SUMS.txt"
                && Modules.FileUrl(Updater.Current, "DeskPods.Folders.dll") == "https://github.com/MatanBoo/DeskPods/releases/download/v" + Updater.Current + "/DeskPods.Folders.dll"
                && Modules.FileName("folders") == "DeskPods.Folders.dll" && Modules.FileName("widgets") == "DeskPods.Widgets.dll"
                && Modules.FileName("games") == "DeskPods.Games.dll" && Modules.FileName("search") == "DeskPods.Search.dll"
                && Modules.FileName("locked") == "DeskPods.Locked.dll" && Modules.FileName("community") == "DeskPods.Community.dll"
                && Modules.FileName("recycle") == "DeskPods.Recycle.dll" && Modules.FileName("gamemode") == "DeskPods.GameMode.dll"
                && Modules.FileName("glide") == "DeskPods.Glide.dll");
        }
        finally
        {
            Modules.DownloadOverride = null; Modules.SumsOverride = null;
            Modules.DirOverride = oldDir; Modules.StateOverride = oldState; Modules.SkipLoadForTest = oldSkip;
            Modules.ResetForTest();
            try { Pkg.ForceForTest = null; } catch { }
        }

        // Verify / Repair on throwaway files
        string vroot = Path.Combine(tmp, "verify-test");
        Directory.CreateDirectory(vroot);
        string exe = Path.Combine(vroot, "DeskPods.exe");
        File.WriteAllText(exe, "official-exe");
        string exeHash = Modules.Sha256File(exe);
        string oldRoot = Verify.RootOverride, oldBak = Verify.BackupRootOverride;
        bool oldLive = Verify.AllowLiveFetch;
        var oldSums = Verify.SumsFetch; var oldFile = Verify.FileFetch;
        string oldModDir = Modules.DirOverride, oldModState = Modules.StateOverride;
        bool oldModSkip = Modules.SkipLoadForTest;
        try
        {
            Verify.RootOverride = vroot;
            Verify.BackupRootOverride = Path.Combine(vroot, "bak");
            Verify.AllowLiveFetch = true;
            Modules.DirOverride = Path.Combine(vroot, "modules");
            Modules.StateOverride = Path.Combine(vroot, "modules.json");
            Modules.SkipLoadForTest = true;
            Modules.ResetForTest();
            Directory.CreateDirectory(Modules.DirOverride);
            File.WriteAllText(Modules.StateOverride, "{\"seeded\":true,\"items\":{}}", Encoding.UTF8);
            Verify.SumsFetch = () => exeHash + "  DeskPods.exe\n";
            var ok = Verify.Run();
            chk("verify: a matching DeskPods.exe is reported as unchanged", !ok.Problem && ok.Items.Any(x => x.Name == "DeskPods.exe" && x.Ok));
            File.WriteAllText(exe, "tampered-exe");
            var bad = Verify.Run();
            chk("verify: a changed DeskPods.exe is reported as tampered", bad.Problem && bad.Items.Any(x => x.Name == "DeskPods.exe" && !x.Ok && x.Problem.IndexOf("DeskPods.exe", StringComparison.Ordinal) >= 0));
            File.WriteAllText(Path.Combine(vroot, "settings.json"), "{\"keep\":true}");
            File.WriteAllText(Path.Combine(vroot, "user-note.txt"), "personal");
            Verify.FileFetch = name => File.ReadAllBytes(exe); // will still be tampered unless we restore official bytes
            byte[] official = Encoding.UTF8.GetBytes("official-exe");
            Verify.FileFetch = name => name == "DeskPods.exe" ? official : null;
            string rerr;
            bool repaired = Verify.Repair(bad, out rerr);
            chk("repair: restores the official DeskPods.exe after a backup, and leaves settings and personal files", repaired && File.ReadAllText(exe) == "official-exe" && File.ReadAllText(Path.Combine(vroot, "settings.json")) == "{\"keep\":true}" && File.ReadAllText(Path.Combine(vroot, "user-note.txt")) == "personal" && Directory.Exists(Verify.BackupRootOverride));
            Verify.AllowLiveFetch = false;
            Verify.SumsFetch = () => { throw new Exception("offline"); };
            File.Delete(Path.Combine(Store.Dir, "SHA256SUMS.cache.txt"));
            var local = Verify.Run();
            chk("verify: offline still checks local files and says GitHub was not reached", local.Checked.IndexOf(L.T("לא ניתן להגיע ל-GitHub. נבדק רק מה שאפשר לבדוק במחשב הזה."), StringComparison.Ordinal) >= 0 || local.StoreBuild);
            Pkg.ForceForTest = true;
            var store = Verify.Run();
            chk("verify: a Store build stays local and says so", store.StoreBuild && (store.Checked.IndexOf("Microsoft Store", StringComparison.Ordinal) >= 0 || store.Checked.IndexOf(L.T("בגרסת Microsoft Store לא מורידים סיכומי SHA-256 מ-GitHub. נבדק רק מה שאפשר לבדוק במחשב הזה."), StringComparison.Ordinal) >= 0));
            Pkg.ForceForTest = null;
        }
        finally
        {
            Verify.RootOverride = oldRoot; Verify.BackupRootOverride = oldBak; Verify.AllowLiveFetch = oldLive;
            Verify.SumsFetch = oldSums; Verify.FileFetch = oldFile;
            Modules.DirOverride = oldModDir; Modules.StateOverride = oldModState; Modules.SkipLoadForTest = oldModSkip;
            Modules.ResetForTest();
            Modules.Boot();
            try { Pkg.ForceForTest = null; } catch { }
        }

        // community hash
        string cdir = Path.Combine(tmp, "community-verify");
        Directory.CreateDirectory(cdir);
        string oldC = CommunityStore.DirOverride;
        try
        {
            CommunityStore.DirOverride = cdir;
            string pkg = "{\"format\":1,\"type\":\"declarative\",\"id\":\"test.hello\",\"name\":{\"en\":\"Hello\"},\"description\":\"d\",\"author\":\"t\",\"version\":\"1.0.0\",\"network\":[],\"layout\":[{\"type\":\"title\",\"text\":\"Hi\"}]}";
            byte[] bytes = Encoding.UTF8.GetBytes(pkg);
            File.WriteAllBytes(Path.Combine(cdir, "test.hello.json"), bytes);
            CommunityStore.RememberSha("test.hello", CwCatalog.Sha(bytes));
            Verify.AllowLiveFetch = false;
            var cOk = Verify.Run();
            chk("verify: a community widget that still matches its recorded hash is unchanged", cOk.Items.Any(x => x.Kind == "community" && x.Ok));
            File.WriteAllText(Path.Combine(cdir, "test.hello.json"), pkg.Replace("Hello", "Changed"));
            var cBad = Verify.Run();
            chk("verify: a community widget changed after install is reported", cBad.Problem && cBad.Items.Any(x => x.Kind == "community" && !x.Ok));
        }
        finally { CommunityStore.DirOverride = oldC; }

        // folder buttons
        chk("folders: widgets and app folders resolve", Directory.Exists(ManagerWindow.WidgetsDir()) && Directory.Exists(ManagerWindow.AppDir()));
        chk("folders: the themes folder button is gone", typeof(ManagerWindow).GetMethod("ThemesDir") == null);

        try
        {
            var mw = new ManagerWindow(true); mw.ShowActivated = false; mw.Left = -20000; mw.Top = 0; mw.Show();
            mw.ShowSettingsSubForTest("about.main"); mw.UpdateLayout();
            chk("about: Verify, Repair-ready tools, and the widgets and app folder buttons are on the About page",
                FindTag(mw.Content as System.Windows.DependencyObject, "about-verify") != null
                && FindTag(mw.Content as System.Windows.DependencyObject, "about-folder-themes") == null
                && FindTag(mw.Content as System.Windows.DependencyObject, "about-folder-widgets") != null
                && FindTag(mw.Content as System.Windows.DependencyObject, "about-folder-app") != null);
            mw.ShowSettingsSubForTest("modules.main"); mw.UpdateLayout();
            bool listed = true;
            foreach (var id in Modules.Ids) if (FindTag(mw.Content as System.Windows.DependencyObject, "module:" + id) == null || FindTag(mw.Content as System.Windows.DependencyObject, "module-delete:" + id) == null) listed = false;
            chk("modules page: every module is listed with delete, and GitHub install is shown on a GitHub build", listed && FindTag(mw.Content as System.Windows.DependencyObject, "module-install:folders") != null);
            Pkg.ForceForTest = true;
            mw.ShowSettingsSubForTest("modules.main"); mw.UpdateLayout();
            chk("modules page: a Store build hides Install from GitHub and says the Store manages it",
                FindTag(mw.Content as System.Windows.DependencyObject, "module-install:folders") == null
                && FindTag(mw.Content as System.Windows.DependencyObject, "modules-store") != null
                && FindTag(mw.Content as System.Windows.DependencyObject, "module-delete:folders") != null);
            Pkg.ForceForTest = null;
            try { mw.Close(); } catch { }
        }
        catch (Exception ex) { chk("modules / about UI " + ex.Message, false); }
        finally { try { Pkg.ForceForTest = null; } catch { } }

        // network labels
        var cfg = new WidgetsCfg();
        chk("network: clock and calendar stay on this PC", WidgetNet.Label("clock", cfg) == L.T("לא מתחבר לאינטרנט") && WidgetNet.Label("calendar", cfg) == L.T("לא מתחבר לאינטרנט") && !WidgetNet.UsesNetwork("music", cfg));
        chk("network: weather, stocks, ping, news, radio and alerts connect", WidgetNet.UsesNetwork("weather", cfg) && WidgetNet.UsesNetwork("stocks", cfg) && WidgetNet.UsesNetwork("ping", cfg) && WidgetNet.UsesNetwork("news", cfg) && WidgetNet.UsesNetwork("radio", cfg) && WidgetNet.UsesNetwork("alerts", cfg));
        cfg.discord.server = "";
        chk("network: Discord stays offline until a server id is set", !WidgetNet.UsesNetwork("discord", cfg));
        cfg.discord.server = "123";
        chk("network: Discord connects to discord.com when a server id is set", WidgetNet.Label("discord", cfg).IndexOf("discord.com", StringComparison.Ordinal) >= 0);
        cfg.steam.parts = "cont,time,ach";
        chk("network: Steam stays offline when friends and wishlist sales are off", !WidgetNet.UsesNetwork("steam", cfg));
        cfg.steam.parts = "cont,time,ach,friends,sales";
        chk("network: Steam lists its hosts when friends or sales are on", WidgetNet.UsesNetwork("steam", cfg) && WidgetNet.Label("steam", cfg).IndexOf("steamcommunity.com", StringComparison.Ordinal) >= 0);
        cfg.weather.autoLoc = false;
        chk("network: weather without automatic place does not list the IP lookup hosts", WidgetNet.Label("weather", cfg).IndexOf("ipwho.is", StringComparison.Ordinal) < 0 && WidgetNet.UsesNetwork("weather", cfg));
        cfg.weather.autoLoc = true;
        chk("network: weather with automatic place lists the IP lookup hosts", WidgetNet.Label("weather", cfg).IndexOf("ipwho.is", StringComparison.Ordinal) >= 0);

        // Real implementations live in the module DLLs, not in DeskPods.exe.
        // Glide is off by default, so turn it on just long enough to load the DLL for this check.
        bool glideWasOn = Modules.Enabled(Modules.Glide);
        if (!glideWasOn) Modules.SetEnabled(Modules.Glide, true);
        var exeAsm = typeof(L).Assembly;
        foreach (var id in Modules.Ids)
        {
            var masm = Modules.Asm(id);
            string impl = Modules.ImplOf(id);
            Type mt = Modules.FindType(masm, impl);
            Type et = Modules.FindType(exeAsm, impl);
            chk("modules: " + Modules.FileName(id) + " contains the real " + impl + " implementation",
                masm != null && mt != null && mt.Assembly == masm && masm.GetName().Name == Modules.FileName(id).Replace(".dll", "")
                && et != null && et.Assembly == exeAsm && mt != et);
        }
        if (!glideWasOn) Modules.SetEnabled(Modules.Glide, false);
        bool embedded = false;
        foreach (var rn in exeAsm.GetManifestResourceNames()) if (rn != null && rn.StartsWith("module.", StringComparison.OrdinalIgnoreCase)) embedded = true;
        chk("modules: DeskPods.exe does not embed the module DLLs", !embedded);

        string liveDir = Modules.Dir;
        string missRoot = Path.Combine(tmp, "missing-modules");
        string missMods = Path.Combine(missRoot, "modules");
        Directory.CreateDirectory(missMods);
        foreach (var id in Modules.Ids)
        {
            string src = Path.Combine(liveDir, Modules.FileName(id));
            if (File.Exists(src)) File.Copy(src, Path.Combine(missMods, Modules.FileName(id)), true);
        }
        string oldDir2 = Modules.DirOverride, oldState2 = Modules.StateOverride;
        try
        {
            Modules.DirOverride = missMods;
            Modules.StateOverride = Path.Combine(missRoot, "modules.json");
            Modules.SkipLoadForTest = false;
            Modules.ResetForTest();
            var installed = new StringBuilder("{\"seeded\":true,\"items\":{");
            for (int i = 0; i < Modules.Ids.Length; i++)
            {
                if (i > 0) installed.Append(',');
                installed.Append('"').Append(Modules.Ids[i]).Append("\":{\"enabled\":true,\"deleted\":false}");
            }
            installed.Append("}}");
            File.WriteAllText(Modules.StateOverride, installed.ToString(), Encoding.UTF8);
            Modules.Boot();
            foreach (var id in Modules.Ids)
            {
                string one = Modules.PathOf(id);
                byte[] keep = File.ReadAllBytes(one);
                File.Delete(one);
                Modules.ResetForTest();
                Modules.Boot();
                bool started = true;
                try
                {
                    if (id == Modules.Folders) { RealFolders.IsAppDir(missRoot); }
                    else if (id == Modules.Widgets) { var wh = WidgetStore.Kinds; started = wh != null || !Modules.Active(id); }
                    else if (id == Modules.Games) { started = !GamesHost.IsGames(new FolderCfg { id = "deskpods-games" }) || GamesHost.IsGames(new FolderCfg { id = "deskpods-games" }); }
                    else if (id == Modules.Search) { started = AppSearch.IsBlank(" "); }
                    else if (id == Modules.Locked) { started = LockedVault.IsVaultPath("dpvault:x"); }
                    else if (id == Modules.Community) { started = CommunityHost.Make("cw:none", new WCfg()) == null; }
                    else if (id == Modules.Recycle) { started = RecycleBin.IsShortcut(@"C:\x\Recycle Bin.lnk"); }
                    else if (id == Modules.GameMode) { started = !GameMode.Lite; }
                    else if (id == Modules.Glide) { started = !GlideConfig.ShouldRun(false, true, true, false); }
                }
                catch { started = false; }
                chk("modules: DeskPods keeps running when " + Modules.FileName(id) + " is missing", started && !Modules.Present(id) && !Modules.Active(id));
                File.WriteAllBytes(one, keep);
                Modules.ResetForTest();
                Modules.Boot();
                chk("modules: " + Modules.FileName(id) + " loads again after it is restored", Modules.Active(id) && Modules.FindType(Modules.Asm(id), Modules.ImplOf(id)) != null);
            }
            Modules.SetEnabled(Modules.Search, false);
            chk("modules: turning search off leaves DeskPods running and search unloaded", !Modules.Active(Modules.Search) && AppSearch.IsBlank(""));
            Modules.SetEnabled(Modules.Search, true);
        }
        finally
        {
            Modules.DirOverride = oldDir2; Modules.StateOverride = oldState2;
            Modules.ResetForTest();
            Modules.Boot();
        }

        foreach (var key in ModulesLang.KeysForTest)
        {
            if (key == "לא מתחבר לאינטרנט" || key == "מתחבר אל: ") continue;
            foreach (var code in L.Codes)
            {
                string v = L.In(code, key);
                chk("modules string " + code + " " + (key.Length > 24 ? key.Substring(0, 24) : key), !string.IsNullOrEmpty(v) && (code == "he" || key == "Glide" || v != key));
            }
        }
    }
}
