using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

// DeskPods modules: a small core plus one real DLL per feature.
// A module runs only when its DLL is on disk and the user left it on. Turning it off or deleting the
// file unloads the feature. User files, desktop folders, and settings are never deleted with a module.
static class Modules
{
    public const string Folders = "folders";
    public const string Widgets = "widgets";
    public const string Games = "games";
    public const string Search = "search";
    public const string Locked = "locked";
    public const string Community = "community";
    public const string Recycle = "recycle";
    public const string GameMode = "gamemode";
    public const string Glide = "glide";

    public static readonly string[] Ids = { Folders, Widgets, Games, Search, Locked, Community, Recycle, GameMode, Glide };

    public static string DirOverride;
    public static string StateOverride;
    public static bool SkipLoadForTest;
    public static Func<string, byte[]> DownloadOverride;   // selftest: file name -> bytes
    public static string SumsOverride;                     // selftest: SHA256SUMS.txt body

    static readonly object Gate = new object();
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
    static readonly Dictionary<string, Assembly> Loaded = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);
    static State state;
    static bool booted;
    static bool resolveHooked;

    public class Item
    {
        public bool enabled { get; set; }
        public bool deleted { get; set; }
        public Item() { enabled = true; deleted = false; }
    }
    public class State
    {
        public bool seeded { get; set; }
        public Dictionary<string, Item> items { get; set; }
        public State() { items = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase); }
    }

    public static string Dir
    {
        get
        {
            if (!string.IsNullOrEmpty(DirOverride)) return DirOverride;
            return Path.Combine(Store.Dir, "modules");
        }
    }
    public static string StatePath
    {
        get
        {
            if (!string.IsNullOrEmpty(StateOverride)) return StateOverride;
            return Path.Combine(Store.Dir, "modules.json");
        }
    }

    public static string FileName(string id)
    {
        if (id == Folders) return "DeskPods.Folders.dll";
        if (id == Widgets) return "DeskPods.Widgets.dll";
        if (id == Games) return "DeskPods.Games.dll";
        if (id == Search) return "DeskPods.Search.dll";
        if (id == Locked) return "DeskPods.Locked.dll";
        if (id == Community) return "DeskPods.Community.dll";
        if (id == Recycle) return "DeskPods.Recycle.dll";
        if (id == GameMode) return "DeskPods.GameMode.dll";
        if (id == Glide) return "DeskPods.Glide.dll";
        return "";
    }
    public static string TitleKey(string id)
    {
        if (id == Folders) return "תיקיות שולחן העבודה";
        if (id == Widgets) return "ווידג'טים";
        if (id == Games) return "תיקיית משחקים";
        if (id == Search) return "חיפוש בתוך התוכנה";
        if (id == Locked) return "תיקיות נעולות";
        if (id == Community) return "ווידג'טים מהקהילה";
        if (id == Recycle) return "סל המיחזור";
        if (id == GameMode) return "מצב משחק";
        if (id == Glide) return "Glide";
        return id ?? "";
    }
    public static string ResourceName(string id) { return "module." + id; }
    public static string PathOf(string id)
    {
        string n = FileName(id);
        return n.Length == 0 ? "" : Path.Combine(Dir, n);
    }
    public static bool Known(string id) { return Array.IndexOf(Ids, id) >= 0; }
    public static bool DefaultEnabled(string id) { return id != Glide; }

    public static void Boot()
    {
        lock (Gate)
        {
            if (booted) return;
            booted = true;
            EnsureResolve();
            try { Directory.CreateDirectory(Dir); } catch { }
            state = ReadState();
            if (!state.seeded)
            {
                foreach (var id in Ids)
                {
                    Item it = ItemOf(state, id);
                    if (!it.deleted) TrySeed(id);
                    it.enabled = DefaultEnabled(id) && !it.deleted;
                }
                state.seeded = true;
                WriteState(state);
            }
            else
            {
                // A missing file stays missing. Repair or Install from GitHub puts it back.
                // Only a module this install has never seen is copied in from the packaged folder.
                bool dirty = false;
                foreach (var id in Ids)
                {
                    bool fresh = state.items == null || !state.items.ContainsKey(id);
                    Item it = ItemOf(state, id);
                    if (fresh)
                    {
                        dirty = true;
                        it.enabled = DefaultEnabled(id) && !it.deleted;
                    }
                    if (!it.deleted && fresh) TrySeed(id);
                }
                if (dirty) WriteState(state);
            }
            // DLLs stay on disk until a feature actually needs them (lazy load).
        }
        try { L.AddModuleLangs(); } catch { }
    }

    public static bool IsLoaded(string id)
    {
        if (!Known(id)) return false;
        lock (Gate) return Loaded.ContainsKey(id);
    }
    public static int LoadedCount
    {
        get { lock (Gate) return Loaded.Count; }
    }
    public static string[] LoadedIds()
    {
        lock (Gate)
        {
            var l = new List<string>();
            foreach (var id in Ids) if (Loaded.ContainsKey(id)) l.Add(id);
            return l.ToArray();
        }
    }
    // Load one module now. Returns false when the file is missing, disabled, or deleted.
    public static bool Ensure(string id)
    {
        if (!Known(id)) return false;
        Boot();
        lock (Gate)
        {
            TryLoad(id);
            return Loaded.ContainsKey(id);
        }
    }
    public static void EnsureAll()
    {
        Boot();
        lock (Gate) { foreach (var id in Ids) TryLoad(id); }
        try { L.AddModuleLangs(); } catch { }
    }

    public static Assembly Asm(string id)
    {
        Boot();
        lock (Gate)
        {
            Assembly a;
            if (Loaded.TryGetValue(id, out a)) return a;
            TryLoad(id);
            return Loaded.TryGetValue(id, out a) ? a : null;
        }
    }

    static void EnsureResolve()
    {
        if (resolveHooked) return;
        resolveHooked = true;
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            try
            {
                string n = e.Name ?? "";
                if (n.StartsWith("DeskPods,", StringComparison.OrdinalIgnoreCase) || n.StartsWith("DeskPods ", StringComparison.OrdinalIgnoreCase))
                    return Assembly.GetExecutingAssembly();
            }
            catch { }
            return null;
        };
    }

    public static string ImplOf(string id)
    {
        if (id == Folders) return "RealFolders";
        if (id == Widgets) return "WidgetHost";
        if (id == Games) return "GamesHost";
        if (id == Search) return "AppSearch";
        if (id == Locked) return "LockedVault";
        if (id == Community) return "CommunityStore";
        if (id == Recycle) return "RecycleBin";
        if (id == GameMode) return "GameMode";
        if (id == Glide) return "GlideHost";
        return "";
    }

    public static Type FindType(Assembly asm, string name)
    {
        if (asm == null || string.IsNullOrEmpty(name)) return null;
        try
        {
            Type t = asm.GetType(name);
            if (t != null) return t;
            return asm.ManifestModule.GetType(name);
        }
        catch { return null; }
    }

    public static void ResetForTest()
    {
        lock (Gate)
        {
            booted = false; state = null; Loaded.Clear();
        }
    }

    public static bool Present(string id)
    {
        Boot();
        try { string p = PathOf(id); return p.Length > 0 && File.Exists(p); } catch { return false; }
    }
    public static bool Enabled(string id)
    {
        Boot();
        Item it = ItemOf(StateNow(), id);
        return it.enabled && !it.deleted;
    }
    public static bool Active(string id)
    {
        if (!Known(id)) return true;
        Boot();
        if (!Present(id) || !Enabled(id)) return false;
        return true;   // available: the DLL loads on first use, not at Boot
    }
    public static bool GitHubInstallAllowed { get { return !Pkg.IsPackaged; } }

    public static void SetEnabled(string id, bool on)
    {
        if (!Known(id)) return;
        Boot();
        if (!on && id == Glide) { try { GlideHost.Stop(); } catch { try { CursorRestore.Apply(); } catch { } } }
        lock (Gate)
        {
            Item it = ItemOf(state, id);
            if (it.deleted && on) return;
            it.enabled = on;
            WriteState(state);
            if (on) TryLoad(id);
            else Loaded.Remove(id);
        }
        Apply(id);
    }

    // Deletes only the module DLL. Never touches desktop files, folders, vaults, or settings.
    public static bool Delete(string id, out string err)
    {
        err = "";
        if (!Known(id)) { err = "unknown module"; return false; }
        Boot();
        try
        {
            if (id == Glide) { try { GlideHost.Stop(); } catch { try { CursorRestore.Apply(); } catch { } } }
            string p = PathOf(id);
            if (File.Exists(p)) File.Delete(p);
            if (id == Glide)
            {
                try
                {
                    string gd = Path.Combine(Dir, "glide");
                    if (Directory.Exists(gd)) Directory.Delete(gd, true);
                }
                catch { }
            }
            lock (Gate)
            {
                Item it = ItemOf(state, id);
                it.deleted = true; it.enabled = false;
                Loaded.Remove(id);
                WriteState(state);
            }
            Apply(id);
            return true;
        }
        catch (Exception ex) { err = ex.Message; return false; }
    }

    public static bool InstallFromGitHub(string id, out string err)
    {
        err = "";
        if (!Known(id)) { err = "unknown module"; return false; }
        if (!GitHubInstallAllowed) { err = L.T("הורדת מודולים מ-GitHub מנוהלת על ידי Microsoft Store."); return false; }
        Boot();
        try
        {
            string name = FileName(id);
            string sums = SumsOverride;
            if (sums == null) sums = FetchSums();
            string want = SumOf(sums, name);
            if (string.IsNullOrEmpty(want)) { err = string.Format(L.T("חסר סיכום SHA-256 רשמי לקובץ {0}."), name); return false; }
            byte[] data = DownloadOverride != null ? DownloadOverride(name) : DownloadReleaseFile(name);
            if (data == null || data.Length < 64) { err = "empty download"; return false; }
            string got = Sha256(data);
            if (!string.Equals(got, want, StringComparison.OrdinalIgnoreCase)) { err = "SHA-256 mismatch"; return false; }
            if (!LooksLikeModule(data, id)) { err = "not a DeskPods module"; return false; }
            Directory.CreateDirectory(Dir);
            string dest = PathOf(id);
            string tmp = dest + ".tmp";
            File.WriteAllBytes(tmp, data);
            if (File.Exists(dest)) File.Replace(tmp, dest, null); else File.Move(tmp, dest);
            if (id == Glide && !InstallGlideExtras(sums, out err)) return false;
            lock (Gate)
            {
                Item it = ItemOf(state, id);
                it.deleted = false; it.enabled = true;
                WriteState(state);
                TryLoad(id);
            }
            Apply(id);
            return true;
        }
        catch (Exception ex) { err = ex.Message; return false; }
    }

    public static string Sha256(byte[] data)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
    }
    public static string Sha256File(string path)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
        using (var fs = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
    }
    public static string SumOf(string sums, string name)
    {
        if (string.IsNullOrEmpty(sums) || string.IsNullOrEmpty(name)) return "";
        string[] lines = sums.Replace("\r\n", "\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = (lines[i] ?? "").Trim();
            if (line.Length < 66) continue;
            string hash = line.Substring(0, 64).ToLowerInvariant();
            string file = line.Substring(64).Trim();
            if (file.StartsWith("*")) file = file.Substring(1);
            if (string.Equals(file, name, StringComparison.OrdinalIgnoreCase)) return hash;
        }
        return "";
    }
    public static string SumsUrl(string version)
    {
        return "https://github.com/MatanBoo/DeskPods/releases/download/" + AboutInfo.TagOf(version) + "/SHA256SUMS.txt";
    }
    public static string FileUrl(string version, string name)
    {
        return "https://github.com/MatanBoo/DeskPods/releases/download/" + AboutInfo.TagOf(version) + "/" + Uri.EscapeDataString(name);
    }

    static string FetchSums()
    {
        if (Pkg.IsPackaged) throw new InvalidOperationException("Microsoft Store builds do not download modules from GitHub.");
        string url = SumsUrl(Updater.Current);
        if (!Updater.IsTrustedUpdateUrl(url)) throw new Exception("untrusted URL");
        return Updater.GetTrustedText(url);
    }
    static byte[] DownloadReleaseFile(string name)
    {
        if (Pkg.IsPackaged) throw new InvalidOperationException("Microsoft Store builds do not download modules from GitHub.");
        string url = FileUrl(Updater.Current, name);
        if (!Updater.IsTrustedUpdateUrl(url)) throw new Exception("untrusted URL");
        long max = string.Equals(name, "Glide.exe", StringComparison.OrdinalIgnoreCase) ? 32L * 1024 * 1024 : 8 * 1024 * 1024;
        return Verify.DownloadBytes(url, max);
    }
    static bool InstallGlideExtras(string sums, out string err)
    {
        err = "";
        try
        {
            string destDir = Path.Combine(Dir, "glide");
            Directory.CreateDirectory(destDir);
            string want = SumOf(sums, "Glide.exe");
            if (string.IsNullOrEmpty(want)) { err = string.Format(L.T("חסר סיכום SHA-256 רשמי לקובץ {0}."), "Glide.exe"); return false; }
            byte[] data = DownloadOverride != null ? DownloadOverride("Glide.exe") : DownloadReleaseFile("Glide.exe");
            if (data == null || data.Length < 64) { err = "empty download"; return false; }
            if (!string.Equals(Sha256(data), want, StringComparison.OrdinalIgnoreCase)) { err = "SHA-256 mismatch"; return false; }
            if (data[0] != (byte)'M' || data[1] != (byte)'Z') { err = "not Glide.exe"; return false; }
            string dest = Path.Combine(destDir, "Glide.exe");
            string tmp = dest + ".tmp";
            File.WriteAllBytes(tmp, data);
            if (File.Exists(dest)) File.Replace(tmp, dest, null); else File.Move(tmp, dest);
            try
            {
                string licSrc = Path.Combine(Path.GetDirectoryName(Store.Exe) ?? "", "modules", "glide", "LICENSE-Glide.txt");
                if (!File.Exists(licSrc)) licSrc = Path.Combine(Path.GetDirectoryName(Store.Exe) ?? "", "LICENSE-Glide.txt");
                if (File.Exists(licSrc)) File.Copy(licSrc, Path.Combine(destDir, "LICENSE-Glide.txt"), true);
            }
            catch { }
            return true;
        }
        catch (Exception ex) { err = ex.Message; return false; }
    }

    public static bool LooksLikeModulePublic(byte[] data, string id) { return LooksLikeModule(data, id); }
    static bool LooksLikeModule(byte[] data, string id)
    {
        if (data == null || data.Length < 64) return false;
        if (data[0] != (byte)'M' || data[1] != (byte)'Z') return false;
        try
        {
            var asm = Assembly.Load(data);
            Type t = FindType(asm, "DeskPodsModule");
            if (t == null) return false;
            var f = t.GetField("Id");
            if (f == null || !string.Equals(f.GetValue(null) as string, id, StringComparison.Ordinal)) return false;
            return FindType(asm, ImplOf(id)) != null;
        }
        catch { return false; }
    }

    static void TrySeed(string id)
    {
        try
        {
            string dest = PathOf(id);
            if (File.Exists(dest))
            {
                if (id == Glide) TrySeedGlideFiles();
                return;
            }
            byte[] data = ReadPackaged(id);
            if (data == null || data.Length == 0) return;
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(dest, data);
            if (id == Glide) TrySeedGlideFiles();
        }
        catch { }
    }
    static void TrySeedGlideFiles()
    {
        try
        {
            string destDir = Path.Combine(Dir, "glide");
            Directory.CreateDirectory(destDir);
            foreach (var name in new[] { "Glide.exe", "LICENSE-Glide.txt" })
            {
                string dest = Path.Combine(destDir, name);
                if (File.Exists(dest)) continue;
                string beside = Path.Combine(Path.GetDirectoryName(Store.Exe) ?? "", "modules", "glide", name);
                if (beside.Length > 0 && File.Exists(beside) && !string.Equals(Path.GetFullPath(beside), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase))
                    File.Copy(beside, dest, false);
            }
        }
        catch { }
    }
    // Official module bytes that shipped next to DeskPods.exe. Never embedded in the exe.
    public static string PackagedPath(string id)
    {
        try
        {
            string dir = Path.GetDirectoryName(Store.Exe) ?? "";
            return Path.Combine(dir, "modules", FileName(id));
        }
        catch { return ""; }
    }
    public static byte[] ReadPackaged(string id)
    {
        try
        {
            string beside = PackagedPath(id);
            if (beside.Length == 0 || !File.Exists(beside)) return null;
            string dest = PathOf(id);
            if (dest.Length > 0 && string.Equals(Path.GetFullPath(beside), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase))
                return null;
            return File.ReadAllBytes(beside);
        }
        catch { return null; }
    }
    public static byte[] ReadEmbedded(string id) { return ReadPackaged(id); }

    static void TryLoad(string id)
    {
        if (SkipLoadForTest) return;
        try
        {
            if (!PresentUnlocked(id) || !EnabledUnlocked(id)) { Loaded.Remove(id); return; }
            if (Loaded.ContainsKey(id)) return;
            var asm = Assembly.Load(File.ReadAllBytes(PathOf(id)));
            Type t = FindType(asm, "DeskPodsModule");
            if (t == null) return;
            var f = t.GetField("Id");
            if (f == null || !string.Equals(f.GetValue(null) as string, id, StringComparison.Ordinal)) return;
            if (FindType(asm, ImplOf(id)) == null) return;
            Loaded[id] = asm;
            try { L.AddModuleLangs(); } catch { }
        }
        catch { Loaded.Remove(id); }
    }
    static bool PresentUnlocked(string id)
    {
        try { string p = PathOf(id); return p.Length > 0 && File.Exists(p); } catch { return false; }
    }
    static bool EnabledUnlocked(string id)
    {
        Item it = ItemOf(state ?? ReadState(), id);
        return it.enabled && !it.deleted;
    }

    static State StateNow()
    {
        lock (Gate) { if (state == null) state = ReadState(); return state; }
    }
    static Item ItemOf(State s, string id)
    {
        if (s.items == null) s.items = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
        Item it;
        if (!s.items.TryGetValue(id, out it) || it == null) { it = new Item(); s.items[id] = it; }
        return it;
    }
    static State ReadState()
    {
        try
        {
            if (File.Exists(StatePath))
            {
                var s = Json.Deserialize<State>(File.ReadAllText(StatePath, Encoding.UTF8));
                if (s != null) { if (s.items == null) s.items = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase); return s; }
            }
        }
        catch { }
        return new State();
    }
    static void WriteState(State s)
    {
        try
        {
            string dir = Path.GetDirectoryName(StatePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            Store.WriteAtomic(StatePath, Json.Serialize(s));
        }
        catch { }
    }

    // Stop or start the feature. Never deletes the user's desktop files or folders.
    public static void Apply(string id)
    {
        try
        {
            if (id == Folders) ApplyFolders();
            else if (id == Widgets) ApplyWidgets();
            else if (id == Games) ApplyGames();
            else if (id == Locked) ApplyLocked();
            else if (id == Community) ApplyCommunity();
            else if (id == Recycle) ApplyRecycle();
            else if (id == GameMode) { try { global::GameMode.SettingChanged(); } catch { } }
            else if (id == Glide) { try { GlideHost.ApplyFromSettings(); } catch { } }
        }
        catch (Exception ex) { try { Crash.Log("module " + id, ex); } catch { } }
    }
    public static void ApplyAll()
    {
        foreach (var id in Ids) Apply(id);
    }

    static void ApplyFolders()
    {
        var host = HostApp.Current;
        if (!Active(Folders))
        {
            try { Take.Restore(); } catch { }
            if (host != null) { try { host.HideFoldersForModule(); } catch { } }
            return;
        }
        if (host != null) { try { host.ShowFoldersForModule(); } catch { } }
    }
    static void ApplyWidgets()
    {
        try
        {
            if (!Active(Widgets)) WidgetHost.Stop();
            else if (HostApp.Current != null && HostApp.Current.App != null) WidgetHost.Start(HostApp.Current.App.Dispatcher);
        }
        catch { }
    }
    static void ApplyGames()
    {
        try
        {
            if (!Active(Games))
            {
                try { if (GamesHost.HasEngine) GamesHost.Engine.HaltKeepData(); } catch { }
                if (HostApp.Current != null) HostApp.Current.SetGamesFolder(null);
            }
            else if (HostApp.Current != null && HostApp.Current.Settings != null && HostApp.Current.Settings.gamesFolder)
            {
                try { GamesHost.Engine.Enable(false); GamesHost.Engine.RescanAsync(); } catch { }
            }
        }
        catch { }
    }
    static void ApplyLocked()
    {
        try
        {
            if (!Active(Locked)) LockedDesk.StopWatch();
            else if (HostApp.Current != null && HostApp.Current.App != null) LockedDesk.Watch(HostApp.Current.App.Dispatcher);
        }
        catch { }
    }
    static void ApplyCommunity()
    {
        try { if (Active(Widgets)) WidgetHost.Apply(WidgetStore.Load()); } catch { }
    }
    static void ApplyRecycle()
    {
        try { if (HostApp.Current != null && HostApp.Current.Desk != null) HostApp.Current.Desk.Sync(); } catch { }
    }
}
