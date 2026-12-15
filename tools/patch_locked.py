
import re,io
R='/workspace/deskpods-locked/src/'
def P(f,old,new,cnt=1):
    p=R+f; s=io.open(p,encoding='utf-8-sig').read()
    n=s.count(old)
    assert n==cnt, (f, n, old[:80])
    s=s.replace(old,new)
    io.open(p,'w',encoding='utf-8').write(s)
# ---- Glass.cs DialogWindow
P('Glass.cs','public int Result = -1; public string Text; TextBox input;','public int Result = -1; public string Text; TextBox input;\n    public Func<int, bool> Validate; public IInputElement FocusOnLoad;   // v0.11: keep the dialog open when Validate says no; focus a custom field')
P('Glass.cs','public DialogWindow(Window owner, string title, string msg, string[] btns, int primary, int danger, string inputInit = null)','public DialogWindow(Window owner, string title, string msg, string[] btns, int primary, int danger, string inputInit = null, FrameworkElement extra = null)')
P('Glass.cs','            inner.Children.Add(input);\n        }','            inner.Children.Add(input);\n        }\n        if (extra != null) inner.Children.Add(extra);')
P('Glass.cs','if (input != null) { input.Focus(); input.SelectAll(); }','if (FocusOnLoad != null) { FocusOnLoad.Focus(); Keyboard.Focus(FocusOnLoad); } else if (input != null) { input.Focus(); input.SelectAll(); }')
P('Glass.cs','        if (closing) return; closing = true; Result = r;','        if (closing) return;\n        if (r >= 0 && Validate != null) { bool ok; try { ok = Validate(r); } catch { ok = false; } if (!ok) return; }\n        closing = true; Result = r;')
# ---- model
D='DeskPods.cs'
P(D,'    public string badge { get; set; }','    public string badge { get; set; }\n    public bool locked { get; set; }          // v0.11: locked folder: items + files live encrypted in LockedVault, never in this json')
P(D,'    public List<string> folderCustom { get; set; }','    public bool lockWarnSkip { get; set; }        // v0.11: "Don\'t show this again" on the locked-folder warning\n    public List<string> folderCustom { get; set; }')
P(D,'        d.gamesFolder = cur.gamesFolder;','        d.lockWarnSkip = cur.lockWarnSkip;\n        d.gamesFolder = cur.gamesFolder;')
P(D,'if (c != null && !string.IsNullOrEmpty(c.id) && c.id != GamesHost.Id) l.Add(c);','if (c != null && !string.IsNullOrEmpty(c.id) && c.id != GamesHost.Id) { LockedVault.Attach(c); l.Add(c); }')
P(D,'        try { return js.Deserialize<FolderCfg>(File.ReadAllText(f, Encoding.UTF8)); } catch { return null; }','        try { var c = js.Deserialize<FolderCfg>(File.ReadAllText(f, Encoding.UTF8)); LockedVault.Attach(c); return c; } catch { return null; }')
P(D,r'''        File.WriteAllText(System.IO.Path.Combine(FDir, c.id + ".json"), js.Serialize(c), U8); lastSelf = Environment.TickCount;''',r'''        if (c.locked) LockedVault.SaveIfOwned(c);   // v0.11: the decrypted list goes only into the encrypted index
        File.WriteAllText(System.IO.Path.Combine(FDir, c.id + ".json"), JsonFor(c), U8); lastSelf = Environment.TickCount;
    }
    // a locked folder's json never holds its items (names, paths, icons)
    public static string JsonFor(FolderCfg c)
    {
        if (c == null || !c.locked) return js.Serialize(c);
        var keep = c.apps; c.apps = new List<AppCfg>();
        try { return js.Serialize(c); } finally { c.apps = keep; }''')
P(D,'        if (!normalized) { try { RealFolders.Normalize(f, false); }','        if (!normalized && !f.locked) { try { RealFolders.Normalize(f, false); }')
P(D,'        var icons = f.apps.Take(9).Select(a => IconCache.ForApp(a)).ToList();','        var icons = f.locked ? new List<BitmapSource>() : f.apps.Take(9).Select(a => IconCache.ForApp(a)).ToList();   // a locked tile never shows what is inside')
P(D,r'''        if (GamesHost.IsGames(f)) { GamesHost.Apply(false); return; }
        if (release)''',r'''        if (GamesHost.IsGames(f)) { GamesHost.Apply(false); return; }
        if (f.locked) { release = false; LockedVault.DeleteVault(f.id); }   // keeps the vault if it still holds encrypted files (the UI asks to remove the lock first)
        if (release)''')
P(D,r'''        if (!string.IsNullOrEmpty(a.icon) && File.Exists(a.icon)) { var c = Custom(a.icon); if (c != null) return c; }
        return Get(a.path);''',r'''        if (!string.IsNullOrEmpty(a.icon) && File.Exists(a.icon)) { var c = Custom(a.icon); if (c != null) return c; }
        if (LockedVault.IsVaultPath(a.path)) return LockedVault.IconFor(a);
        return Get(a.path);''')
P(D,r'''        var added = new List<AppCfg>();
        if (GamesHost.IsGames(f)) return added;   // the Games folder only lists installed games''',r'''        var added = new List<AppCfg>();
        if (GamesHost.IsGames(f)) return added;   // the Games folder only lists installed games
        if (f.locked) { int sk, kp; return LockedVault.AddPaths(f, paths, out sk, out kp); }   // v0.11: encrypted in (only while unlocked)''')
P(D,r'''        if (GamesHost.IsGames(f) || (it != null && GamesHost.IsGamePath(it.path))) return false;''',r'''        if (GamesHost.IsGames(f) || (it != null && GamesHost.IsGamePath(it.path))) return false;
        if (it == null || LockedVault.IsVaultPath(it.path)) return false;   // an encrypted item never leaves its vault this way
        if (f.locked) return LockedVault.Adopt(f, it);''')
# FolderWindow item menu
P(D,r'''        list.Add(new MItem(L.T("פתח"), "\uE8A7", () => Launch(app)));
        list.Add(new MItem(L.T("הפעל כמנהל"), "\uE7EF", () => Launch(app, true)));''',r'''        if (Cfg.locked)
        {   // v0.11 locked folder: no file location / moving out; a file leaves the vault only decrypted, on purpose
            bool vf = LockedVault.IsVaultPath(app.path);
            list.Add(new MItem(L.T("פתח"), "\uE8A7", () => Launch(app)));
            if (!vf) list.Add(new MItem(L.T("הפעל כמנהל"), "\uE7EF", () => Launch(app, true)));
            list.Add(MItem.Separator());
            list.Add(new MItem(L.T("שנה שם"), "\uE8AC", () => RenameApp(app)));
            list.Add(new MItem(L.T("שנה סמל"), "\uE91B", () => ChangeIcon(app)));
            if (!string.IsNullOrEmpty(app.icon)) list.Add(new MItem(L.T("אפס סמל"), "\uE777", () => { app.icon = null; Commit(-1); }));
            list.Add(MItem.Separator());
            if (vf)
            {
                list.Add(new MItem(L.T("הוצא לשולחן העבודה (מפוענח)"), "\uE785", () => LockedExtract(app)));
                list.Add(new MItem(L.T("מחק לצמיתות"), "\uE74D", () => LockedDelete(app)) { Danger = true });
            }
            else list.Add(new MItem(L.T("הסר מהתיקייה"), "\uE74D", () => RemoveItem(app, null, false)) { Danger = true });
            OpenMenu(list); return;
        }
        list.Add(new MItem(L.T("פתח"), "\uE8A7", () => Launch(app)));
        list.Add(new MItem(L.T("הפעל כמנהל"), "\uE7EF", () => Launch(app, true)));''')
P(D,r'''        list.Add(new MItem(L.T("שנה שם לתיקייה"), "\uE8AC", () => RenameTitle()));
        list.Add(new MItem(L.T("הוסף אפליקציה"), "\uE710", () => AddApps()));''',r'''        if (Cfg.locked)
        {
            list.Add(new MItem(L.T("נעל עכשיו"), LockedVault.LockGlyph, () => Quit()));
            list.Add(new MItem(L.T("שנה שם לתיקייה"), "\uE8AC", () => RenameTitle()));
            list.Add(new MItem(L.T("הוסף קבצים"), "\uE710", () => AddApps()));
            if (Cfg.apps.Count > 1) { list.Add(new MItem(L.T("מיין לפי א'-ב'"), "\uE8CB", () => SortBy(false))); list.Add(new MItem(L.T("מיין לפי שימוש"), "\uE81C", () => SortBy(true))); }
            list.Add(MItem.Separator());
            LockedUi.AddSettingsItems(list, Cfg, this, () => busy++, removed => { busy--; if (removed) { if (Deleted != null) Deleted(Cfg.id); Quit(); } else if (visibleNow && !closing) Grab(); });
            list.Add(Ipc.CreatorItem(() => Quit()));
            list.Add(MItem.Separator());
            list.Add(new MItem(L.T("מחק תיקייה"), "\uE74D", () => DeleteFolder()) { Danger = true });
            OpenMenu(list); return;
        }
        list.Add(new MItem(L.T("שנה שם לתיקייה"), "\uE8AC", () => RenameTitle()));
        list.Add(new MItem(L.T("הוסף אפליקציה"), "\uE710", () => AddApps()));''')
P(D,r'''    void DeleteFolder()
    {
        busy++; int r;''',r'''    void LockedExtract(AppCfg app)
    {
        busy++;
        try { var p = LockedVault.Extract(Cfg.id, app, Store.Desktop); if (p != null) { Commit(-1); Flash(L.T("הוצא לשולחן העבודה")); } }
        catch (Exception ex) { Dlg.Info(this, L.T("לא ניתן להוציא"), ex.Message); }
        finally { busy--; }
        if (visibleNow && !closing) Grab();
    }
    void LockedDelete(AppCfg app)
    {
        busy++; int r;
        try { r = Dlg.Show(this, L.T("מחק לצמיתות"), string.Format(L.T("למחוק לצמיתות את \"{0}\"?\nהקובץ המוצפן יימחק מהמחשב ואי אפשר יהיה לשחזר אותו."), app.name), new[] { L.T("מחק"), L.T("ביטול") }, -1, 0); }
        finally { busy--; }
        if (r == 0) { LockedVault.DeleteItem(Cfg.id, app); Commit(-1); }
        if (visibleNow && !closing) Grab();
    }
    // v0.11: files dropped into an open locked folder are encrypted on a background thread (the folder stays smooth), then committed here
    void LockedDrop(string[] paths)
    {
        busy++; string fid = Cfg.id;
        Flash(L.T("מצפין…"));
        System.Threading.Tasks.Task.Factory.StartNew(() => LockedVault.Prepare(fid, paths, (i, n) => Dispatcher.BeginInvoke(new Action(() => { if (n > 1) Flash(string.Format(L.T("מצפין {0} מתוך {1}…"), i, n)); }))))
            .ContinueWith(t => Dispatcher.BeginInvoke(new Action(() =>
            {
                busy--;
                var preps = t.Exception == null ? t.Result : new List<VaultPrep>();
                if (t.Exception != null) Crash.Log("locked drop", t.Exception);
                int sk; var added = LockedVault.Commit(Cfg, preps, out sk);
                if (added.Count > 0) { Commit(Cfg.apps.IndexOf(added[0])); Flash(L.T("＋ הוצפנו ") + added.Count); }
                if (sk > 0) Flash(L.T("חלק מהפריטים לא נוספו (תיקיות לא נתמכות)"));
            })));
    }
    void DeleteFolder()
    {
        if (Cfg.locked) { busy++; bool can; try { can = LockedUi.CanDelete(this, Cfg); } finally { busy--; } if (!can) return; }
        busy++; int r;''')
P(D,r'''        if (GamesHost.IsGames(Cfg) || (app != null && GamesHost.IsGamePath(app.path))) return;   // games are launch entries, not files''',r'''        if (GamesHost.IsGames(Cfg) || (app != null && GamesHost.IsGamePath(app.path))) return;   // games are launch entries, not files
        if (Cfg.locked) return;   // v0.11: nothing is dragged out of a locked folder (use "take out to the desktop")''')
P(D,r'''            Items.Adopt(Cfg, item);
            Items.Mark("move");''',r'''            if (Cfg.locked) { bool okL = Items.Adopt(Cfg, item); Items.Mark(okL ? "move" : "keep"); if (okL) Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { Commit(Cfg.apps.Count - 1); Flash(L.T("＋ נוסף")); })); return; }
            Items.Adopt(Cfg, item);
            Items.Mark("move");''')
P(D,r'''            var paths = Items.Paths(e.Data);
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                var added = Items.AddPaths(Cfg, paths);''',r'''            var paths = Items.Paths(e.Data);
            if (Cfg.locked) { Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => LockedDrop(paths))); return; }
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                var added = Items.AddPaths(Cfg, paths);''')
P(D,r'''    void DoLaunch(AppCfg app, bool admin = false)
    {
        try''',r'''    void DoLaunch(AppCfg app, bool admin = false)
    {
        if (Cfg.locked && LockedVault.IsVaultPath(app.path))
        {   // v0.11: decrypt to a temporary copy on a background thread, then open it
            busy++; string fid = Cfg.id;
            System.Threading.Tasks.Task.Factory.StartNew(() => LockedVault.Materialize(fid, app)).ContinueWith(t => Dispatcher.BeginInvoke(new Action(() =>
            {
                busy--;
                try { if (t.Exception != null || t.Result == null) throw (Exception)t.Exception ?? new FileNotFoundException(app.name); Process.Start(new ProcessStartInfo(t.Result) { UseShellExecute = true }); FolderSort.CountLaunch(Cfg, app); }
                catch (Exception ex) { busy++; Dlg.Info(this, L.T("לא ניתן לפתוח"), app.name + "\n" + (ex.InnerException ?? ex).Message); busy--; }
                Quit();
            })));
            return;
        }
        try''')
P(D,r'''        Cfg = cfg; this.hosted = hosted;''',r'''        Cfg = cfg; this.hosted = hosted;
        PreviewMouseMove += (s0, e0) => { if (Cfg != null && Cfg.locked) LockedVault.Touch(Cfg.id); };
        PreviewKeyDown += (s0, e0) => { if (Cfg != null && Cfg.locked) LockedVault.Touch(Cfg.id); };''')
# HostApp
P(D,r'''        if (id == GamesHost.Id) GamesHost.OnFolderOpened();   // a quick rescan when the list is older than 20 s
        var p = EnsurePopup(id);
        if (p == null) return;''',r'''        if (id == GamesHost.Id) GamesHost.OnFolderOpened();   // a quick rescan when the list is older than 20 s
        Widget lw;
        if (widgets.TryGetValue(id, out lw) && lw.Cfg != null && lw.Cfg.locked && !LockedVault.IsUnlocked(id) && !LockedUi.Unlock(null, lw.Cfg)) return;   // v0.11
        var p = EnsurePopup(id);
        if (p == null) return;
        if (p.Cfg != null && p.Cfg.locked) { var fresh = Store.Load(id); if (fresh != null) p.Cfg = fresh; LockedVault.Touch(id); }''')
P(D,r'''        p.Hidden += () => { trimT.Stop(); trimT.Start(); };''',r'''        p.Hidden += () => { trimT.Stop(); trimT.Start(); if (p.Cfg != null && p.Cfg.locked) LockedVault.Lock(p.Cfg.id); };   // v0.11: closing a locked folder locks it''')
P(D,r'''        try { DeleteFolderItems(f); Store.Delete(f); return true; } catch { return false; }''',r'''        if (f != null && f.locked && LockedVault.HasFiles(f.id)) return false;   // v0.11: never destroys encrypted files
        try { DeleteFolderItems(f); Store.Delete(f); return true; } catch { return false; }''')
P(D,r'''        shortcuts = 0; files = 0; if (f == null || f.apps == null || GamesHost.IsGames(f)) return;''',r'''        shortcuts = 0; files = 0; if (f == null || f.apps == null || GamesHost.IsGames(f) || f.locked) return;''')
P(D,r'''        if (f == null || GamesHost.IsGames(f)) return;
        var apps = f.apps.ToList();''',r'''        if (f == null || GamesHost.IsGames(f) || f.locked) return;   // a locked folder's items are never recycled or moved this way
        var apps = f.apps.ToList();''')
P(D,r'''        list.Add(new MItem(L.T("שנה שם לתיקייה"), "\uE8AC", () => Open(f.id, true)));
        list.Add(new MItem(L.T("הוסף אפליקציה"), "\uE710", () => AddApps(w)));''',r'''        if (f.locked)
        {
            LockedUi.AddSettingsItems(list, f, null, null, removed => { if (removed) Reload(); });
            list.Add(Ipc.CreatorItem(null));
            list.Add(MItem.Separator());
            list.Add(new MItem(L.T("מחק תיקייה"), "\uE74D", () => DeleteFolder(w)) { Danger = true });
            MenuWindow.Open(list, null); return;
        }
        list.Add(new MItem(L.T("שנה שם לתיקייה"), "\uE8AC", () => Open(f.id, true)));
        list.Add(new MItem(L.T("הוסף אפליקציה"), "\uE710", () => AddApps(w)));''')
P(D,r'''        var f = w.Cfg;
        int r = Dlg.Show(null, L.T("מחיקת תיקייה"), FolderWindow.DeleteText(f), new[] { L.T("מחק"), L.T("ביטול") }, -1, 0);''',r'''        var f = w.Cfg;
        if (!LockedUi.CanDelete(null, f)) return;
        int r = Dlg.Show(null, L.T("מחיקת תיקייה"), FolderWindow.DeleteText(f), new[] { L.T("מחק"), L.T("ביטול") }, -1, 0);''')
P(D,r'''        var f = w.Cfg; int added = 0;
        if (GamesHost.IsGames(f)) { e.Effects = DragDropEffects.None; return; }''',r'''        var f = w.Cfg; int added = 0;
        if (GamesHost.IsGames(f)) { e.Effects = DragDropEffects.None; return; }
        if (f.locked && !LockedVault.IsUnlocked(f.id)) { if (Items.HasItem(e.Data)) Items.Mark("keep"); e.Effects = DragDropEffects.None; return; }   // v0.11: open it first''')
# Manager
P(D,r'''        bot.Children.Add(newBtn); bot.Children.Add(settingsBtn);''',r'''        var lockBtn = UI.Btn(rd, L.T("＋  תיקייה נעולה חדשה"), W(0x24), Colors.White); lockBtn.Margin = new Thickness(0, 0, 0, 8); lockBtn.Click += (s, e) => NewLockedFolder();
        bot.Children.Add(newBtn); bot.Children.Add(lockBtn); bot.Children.Add(settingsBtn);''')
P(D,r'''    public void RequestNewFolder() { NewFolder(); }''',r'''    public void RequestNewFolder() { NewFolder(); }
    void NewLockedFolder()
    {
        if (!ConfirmLeave()) return;
        var c = LockedUi.Create(this, false, 0, 0); if (c == null) return;
        LockedVault.Lock(c.id);
        HostApp.NotifyFolderChanged(c.id);
        var fresh = Store.Load(c.id) ?? c; folders.Add(fresh); cur = fresh; showSettings = false; showAll = false; dirty = false;
        BuildSide(); BuildMain();
    }''')
P(D,r'''        if (cur == null) return;
        var r = Dlg.Show(this, L.T("מחיקת תיקייה"), FolderWindow.DeleteText(cur), new[] { L.T("מחק"), L.T("ביטול") }, -1, 0);''',r'''        if (cur == null) return;
        if (!LockedUi.CanDelete(this, cur)) return;
        var r = Dlg.Show(this, L.T("מחיקת תיקייה"), FolderWindow.DeleteText(cur), new[] { L.T("מחק"), L.T("ביטול") }, -1, 0);''')
P(D,r'''        Grid.SetRow(appsSec, 2); g.Children.Add(appsSec);''',r'''        FrameworkElement appsEl = appsSec;
        if (cur.locked)
        {   // v0.11: a locked folder shows only its lock settings here (its items are encrypted)
            string lid = cur.id;
            appsEl = LockedUi.ManagerCard(this, cur, rd, Accent, removed =>
            {
                var fresh = Store.Load(lid); int ix = folders.FindIndex(x => x.id == lid);
                if (fresh != null && ix >= 0) { folders[ix] = fresh; cur = fresh; }
                if (removed) HostApp.NotifyFolderChanged(lid);
                BuildSide(); BuildMain();
            });
        }
        Grid.SetRow(appsEl, 2); g.Children.Add(appsEl);''')
P(D,r'''            if (sid == f.id) { Items.Mark("keep"); return; }
            if (Items.Adopt(f, it)) added = 1;''',r'''            if (sid == f.id || (f.locked && !LockedVault.IsUnlocked(f.id))) { Items.Mark("keep"); return; }
            if (Items.Adopt(f, it)) added = 1;''')
# host start / exit + program modes
P(D,r'''            host.Start();
            Updater.OnAutoFound''',r'''            host.Start();
            LockedVault.Install(app.Dispatcher);   // v0.11: idle timeout + Windows lock
            LockedVault.AutoLock += lid => { try { var hp = HostApp.Current; if (hp != null && hp.HasPopup(lid)) { var pw = hp.EnsurePopup(lid); if (pw != null && pw.IsOpen) pw.Quit(); } } catch { } };
            app.Exit += (s0, e0) => LockedVault.Shutdown();
            Updater.OnAutoFound''')
P(D,r'''        if (a.Length >= 1 && a[0] == "--selftest") return SelfTest.Run(a);''',r'''        if (a.Length >= 1 && a[0] == "--selftest") return SelfTest.Run(a);
        if (a.Length >= 1 && a[0] == "--locktest") return LockedSelfTest.Cli(a);''')
P(D,r'''a[0] == "--selftest" || a[0] == "--uninstall"''',r'''a[0] == "--selftest" || a[0] == "--locktest" || a[0] == "--uninstall"''')
P(D,r'''            if (extra.Count > 0)
            {   // files dropped onto the desktop shortcut''',r'''            if (cfg.locked && extra.Count > 0) { new ToastWindow(L.T("התיקייה נעולה. פתח אותה כדי להוסיף קבצים.")).Show(); var tq = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) }; tq.Tick += (s0, e0) => Environment.Exit(0); tq.Start(); app.Run(); return 0; }
            if (cfg.locked)
            {   // v0.11 (no resident host): ask for the password first
                if (!LockedUi.Unlock(null, cfg)) { Environment.Exit(0); return 0; }
                cfg = Store.Load(a[1]) ?? cfg; app.Exit += (s0, e0) => LockedVault.Shutdown();
            }
            if (extra.Count > 0)
            {   // files dropped onto the desktop shortcut''')
# ---- Desktop2 menu
P('Desktop2.cs',r'''        list.Add(new MItem(L.T("תיקיית Windows חדשה"), "\uE8B7", () => NewWinFolderAt(new Point(cp.x, cp.y), true)));''',r'''        list.Add(new MItem(L.T("תיקיית Windows חדשה"), "\uE8B7", () => NewWinFolderAt(new Point(cp.x, cp.y), true)));
        list.Add(new MItem(L.T("תיקייה נעולה חדשה"), LockedVault.LockGlyph, () => NewLockedAt(new Point(cp.x, cp.y))));''')
P('Desktop2.cs',r'''    // a regular Windows (file-system) folder in the user's Desktop''',r'''    void NewLockedAt(Point where)
    {
        try
        {
            var c = LockedUi.Create(null, true, where.X - Metrics.M.CellW / 2, where.Y - Metrics.M.CellH / 2);
            if (c == null) return;
            Host.ReloadNow(); Reflow(false);
            Host.Open(c.id);
        }
        catch (Exception ex) { Dlg.Info(null, L.T("תיקייה נעולה חדשה"), ex.Message); }
    }
    // a regular Windows (file-system) folder in the user's Desktop''')
# ---- RealFolders
P('RealFolders.cs',r'''        foreach (var c in all)
        {
            try
            {
                if (string.IsNullOrEmpty(c.dir))''',r'''        foreach (var c in all)
        {
            if (c.locked) continue;   // v0.11: a locked folder has no Desktop directory (its files are in the encrypted vault)
            try
            {
                if (string.IsNullOrEmpty(c.dir))''')
P('RealFolders.cs',r'''        if (f.apps == null) f.apps = new List<AppCfg>();
        EnsureDir(f);''',r'''        if (f.apps == null) f.apps = new List<AppCfg>();
        if (f.locked) return false;
        EnsureDir(f);''')
# ---- Features095
F='Features095.cs'
P(F,r'''        c.apps = c.apps.Select((a, i) => new { a, i }).OrderBy(x => FolderSearch.NameOf(x.a), StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.i).Select(x => x.a).ToList();''',r'''        Set(c, c.apps.Select((a, i) => new { a, i }).OrderBy(x => FolderSearch.NameOf(x.a), StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.i).Select(x => x.a).ToList());''')
P(F,r'''        c.apps = c.apps.Select((a, i) => new { a, i }).OrderByDescending(x => x.a == null ? 0 : x.a.uses).ThenBy(x => FolderSearch.NameOf(x.a), StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.i).Select(x => x.a).ToList();
    }''',r'''        Set(c, c.apps.Select((a, i) => new { a, i }).OrderByDescending(x => x.a == null ? 0 : x.a.uses).ThenBy(x => FolderSearch.NameOf(x.a), StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.i).Select(x => x.a).ToList());
    }
    // a locked folder's list is the vault session's own list: sorted in place so it stays the same object
    static void Set(FolderCfg c, List<AppCfg> sorted) { if (c.locked) { c.apps.Clear(); c.apps.AddRange(sorted); } else c.apps = sorted; }''')
P(F,r'''    public static string NormBadge(string s) { return (s != null && Array.IndexOf(Badges, s) >= 0) ? s : ""; }''',r'''    public static string NormBadge(string s) { return (s != null && (Array.IndexOf(Badges, s) >= 0 || s == LockedVault.LockGlyph)) ? s : ""; }''')
P(F,r'''    public static List<BitmapSource> Icons(FolderCfg c) { return c == null || c.apps == null ? ''',r'''    public static List<BitmapSource> Icons(FolderCfg c) { return c == null || c.apps == null || c.locked ? ''')
# ---- Lang hook
P('Lang.cs',r'''    public static IEnumerable<string> Keys { get { return Tr.Keys; } }''',r'''    public static IEnumerable<string> Keys { get { return Tr.Keys; } }
    static L() { LockedLang.Add(Tr); }   // v0.11 locked-folder texts''')
# ---- SelfTest hook
P('SelfTest.cs',r'''                GamesSelfTest.Run(chk, tmp);''',r'''                GamesSelfTest.Run(chk, tmp);
                LockedSelfTest.Run(chk, tmp);''')
# build.ps1
P('../build.ps1',r'''src\LayoutSelfTest.cs''',r'''src\LayoutSelfTest.cs src\LockedVault.cs src\LockedUi.cs src\LockedLang.cs src\LockedSelfTest.cs''')
print("patched ok")
