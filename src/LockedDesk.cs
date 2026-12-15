using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

// ---------------------------------------------------------------- v0.11.1 a locked folder is also a REAL folder on the Windows Desktop
// <Desktop>\<name>\  holds only: the hidden ".deskpods.json" marker and the hidden ".deskpods-vault" (vault.json, index.dpv, files\<random>.dpv).
// Nothing in there has a plain name or plain content. Anything dropped into that folder in File Explorer is picked up and encrypted
// (the original is removed only after the encrypted copy was read back and verified). While the folder is locked, DeskPods asks for the password first.
static class LockedDesk
{
    public const string VaultSub = ".deskpods-vault";
    public const string BusyName = ".deskpods-busy";     // remove-lock in progress: the inbox leaves the folder alone
    public static string BackupRoot;                     // selftest override; null = %LOCALAPPDATA%\DeskPods\backups
    static readonly object gate = new object();
    static readonly Dictionary<string, string> cache = new Dictionary<string, string>();   // id -> desktop dir
    static DateTime lastScan = DateTime.MinValue;
    static Dictionary<string, string> scan = new Dictionary<string, string>();
    public static readonly List<string> Log = new List<string>();
    static void Note(string s) { lock (Log) Log.Add(s); try { Crash.Note("[locked-desk] " + s); } catch { } }

    // the folder's Desktop directory (found by its marker, so Explorer renames are followed); null = none
    public static string DeskDirOf(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        lock (gate)
        {
            string d;
            if (cache.TryGetValue(id, out d) && Directory.Exists(d) && RealFolders.MarkerId(d) == id) return d;
            cache.Remove(id);
            if ((DateTime.UtcNow - lastScan).TotalSeconds > 2) { scan = RealFolders.Scan(); lastScan = DateTime.UtcNow; }
            if (scan.TryGetValue(id, out d) && Directory.Exists(d)) { cache[id] = d; return d; }
            return null;
        }
    }
    public static void Forget(string id) { lock (gate) { cache.Remove(id); lastScan = DateTime.MinValue; } }
    // where the vault of this folder is: inside its Desktop folder once moved there, else the old %LOCALAPPDATA% place
    public static string VaultDirOf(string id)
    {
        var d = DeskDirOf(id); if (d == null) return null;
        var v = Path.Combine(d, VaultSub);
        return Directory.Exists(v) ? v : null;
    }

    // create the Desktop folder (and move an old vault into it) / follow a rename. Safe to call again and again.
    public static string Ensure(FolderCfg c, bool create)
    {
        if (c == null || !c.locked || string.IsNullOrEmpty(c.id)) return null;
        using (var m = new Mutex(false, "Local\\DeskPodsLockedDesk"))
        {
            bool got = false; try { got = m.WaitOne(10000); } catch (AbandonedMutexException) { got = true; }
            try
            {
                string want = Store.SafeName(string.IsNullOrEmpty(c.name) ? "Locked" : c.name);
                string dir = DeskDirOf(c.id);
                if (dir == null)
                {
                    if (!create) return null;
                    dir = Path.Combine(RealFolders.DeskDir, want); int i = 2;
                    while (Directory.Exists(dir) || File.Exists(dir)) dir = Path.Combine(RealFolders.DeskDir, want + " (" + (i++) + ")");
                    Directory.CreateDirectory(dir); RealFolders.WriteMarker(dir, c.id);
                    Note("created " + dir); Forget(c.id);
                    if (RealFolders.Root == null) Native.Notify(0x8, dir);
                }
                // move an old vault (%LOCALAPPDATA%\DeskPods\vaults\<id>) into the Desktop folder, verified, with a backup first
                string old = Path.Combine(LockedVault.Root, c.id), dest = Path.Combine(dir, VaultSub);
                if (Directory.Exists(old) && File.Exists(Path.Combine(old, "vault.json")) && !Directory.Exists(dest))
                {
                    if (LockedVault.IsUnlocked(c.id)) LockedVault.Lock(c.id);
                    MoveVault(c.id, old, dest);
                }
                else if (Directory.Exists(dest)) Hide(dest);
                // follow the name given in DeskPods
                string cur = Path.GetFileName(dir.TrimEnd('\\'));
                if (!string.Equals(cur, want, StringComparison.Ordinal) && string.Equals(Path.GetDirectoryName(dir.TrimEnd('\\')), RealFolders.DeskDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        string np = Path.Combine(RealFolders.DeskDir, want);
                        if (string.Equals(cur, want, StringComparison.OrdinalIgnoreCase)) { var t = dir + ".dp_tmp"; Directory.Move(dir, t); Directory.Move(t, np); }
                        else { int i = 2; while (Directory.Exists(np) || File.Exists(np)) np = Path.Combine(RealFolders.DeskDir, want + " (" + (i++) + ")"); Directory.Move(dir, np); }
                        if (RealFolders.Root == null) Native.Notify(0x20000, dir);
                        dir = np; Forget(c.id);
                    }
                    catch (Exception ex) { Note("rename failed: " + ex.Message); }
                }
                return dir;
            }
            finally { if (got) try { m.ReleaseMutex(); } catch { } }
        }
    }
    static void Hide(string p) { try { var a = File.GetAttributes(p); if ((a & FileAttributes.Hidden) == 0) File.SetAttributes(p, a | FileAttributes.Hidden); } catch { } }
    static string Sha(string f) { using (var s = File.OpenRead(f)) using (var h = SHA256.Create()) return Convert.ToBase64String(h.ComputeHash(s)); }
    static void CopyDir(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), false);
        foreach (var d in Directory.GetDirectories(from)) CopyDir(d, Path.Combine(to, Path.GetFileName(d)));
    }
    static bool SameTree(string a, string b)
    {
        var fa = Directory.GetFiles(a, "*", SearchOption.AllDirectories).Select(x => x.Substring(a.Length)).OrderBy(x => x).ToList();
        var fb = Directory.GetFiles(b, "*", SearchOption.AllDirectories).Select(x => x.Substring(b.Length)).OrderBy(x => x).ToList();
        if (!fa.SequenceEqual(fb, StringComparer.OrdinalIgnoreCase)) return false;
        foreach (var r in fa) if (Sha(a + r) != Sha(b + r)) return false;
        return true;
    }
    // backup -> copy -> verify every byte -> switch -> remove the old copy. Any failure leaves the old vault in place.
    public static void MoveVault(string id, string old, string dest)
    {
        string broot = BackupRoot ?? Path.Combine(Store.Dir, "backups");
        string bak = Path.Combine(broot, "vault-" + id + "-" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        string tmp = dest + ".tmp";
        try
        {
            CopyDir(old, bak);
            if (!SameTree(old, bak)) throw new IOException("backup verify failed");
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
            CopyDir(old, tmp);
            if (!SameTree(old, tmp)) throw new IOException("copy verify failed");
            Directory.Move(tmp, dest); Hide(dest);
            Forget(id);
            Directory.Delete(old, true);
            Note("vault " + id + " moved into the Desktop folder (backup: " + bak + ")");
        }
        catch (Exception ex)
        {
            Note("vault move failed, kept in place: " + ex.Message);
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
            try { if (Directory.Exists(dest) && Directory.Exists(old)) Directory.Delete(dest, true); } catch { }
        }
    }
    // host start: every locked folder gets its Desktop folder (old vaults are moved in)
    public static void MigrateAll()
    {
        foreach (var c in Store.LoadAll().Where(x => x.locked))
        {
            try { if (LockedVault.Exists(c.id) || Directory.Exists(Path.Combine(LockedVault.Root, c.id))) Ensure(c, true); }
            catch (Exception ex) { Note("migrate " + c.id + ": " + ex.Message); }
        }
    }
    // Explorer renamed the Desktop folder: the DeskPods name follows. false = the Desktop folder is gone (the folder and its vault are never deleted for that)
    public static bool Follow(FolderCfg c, out bool changed)
    {
        changed = false;
        var d = DeskDirOf(c.id); if (d == null) return false;
        string n = Path.GetFileName(d.TrimEnd('\\'));
        if (!string.Equals(Store.SafeName(c.name ?? ""), n, StringComparison.Ordinal)) { c.name = n; changed = true; }
        return true;
    }
    // the folder was deleted in DeskPods (only possible when it holds no encrypted files): its empty Desktop folder goes too
    public static void RemoveDir(string id)
    {
        var d = DeskDirOf(id); if (d == null) return;
        try
        {
            if (LockedVault.HasFiles(id)) return;
            var v = Path.Combine(d, VaultSub); if (Directory.Exists(v)) Directory.Delete(v, true);
            var left = Directory.GetFileSystemEntries(d).Where(p => !RealFolders.Ignored(p)).ToList();
            if (left.Count == 0) { Directory.Delete(d, true); if (RealFolders.Root == null) Native.Notify(0x10, d); }
            else foreach (var mk in new[] { RealFolders.MarkerName, RealFolders.LegacyMarkerName }) { var mp = Path.Combine(d, mk); if (File.Exists(mp)) { File.SetAttributes(mp, FileAttributes.Normal); File.Delete(mp); } }
            Forget(id);
        }
        catch (Exception ex) { Note("remove dir: " + ex.Message); }
    }
    public static void SetBusy(string id, bool on)
    {
        var d = DeskDirOf(id); if (d == null) return;
        var b = Path.Combine(d, BusyName);
        try { if (on) { File.WriteAllText(b, "remove-lock"); File.SetAttributes(b, FileAttributes.Hidden); } else if (File.Exists(b)) { File.SetAttributes(b, FileAttributes.Normal); File.Delete(b); } } catch { }
    }
    public static bool IsBusy(string dir) { return File.Exists(Path.Combine(dir, BusyName)); }

    // what was dropped into the Desktop folder in Explorer (never the marker, the vault, desktop.ini, temp / partial downloads)
    public static List<string> Inbox(string dir)
    {
        var r = new List<string>();
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir) || IsBusy(dir)) return r;
        foreach (var p in Directory.GetFileSystemEntries(dir))
        {
            string n = Path.GetFileName(p);
            if (string.Equals(n, VaultSub, StringComparison.OrdinalIgnoreCase) || string.Equals(n, BusyName, StringComparison.OrdinalIgnoreCase)) continue;
            if (string.Equals(n, RealFolders.MarkerName, StringComparison.OrdinalIgnoreCase) || string.Equals(n, RealFolders.LegacyMarkerName, StringComparison.OrdinalIgnoreCase) || string.Equals(n, "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
            string ext = (Path.GetExtension(n) ?? "").ToLowerInvariant();
            if (ext == ".crdownload" || ext == ".part" || ext == ".partial" || ext == ".tmp" || n.StartsWith("~$")) continue;
            r.Add(p);
        }
        return r;
    }
    static bool Ready(string p)
    {
        if (Directory.Exists(p)) return true;
        try { using (new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.None)) { } return true; } catch { return false; }
    }

    // ---- the host side: watch the Desktop for files dropped into locked folders
    static FileSystemWatcher fw; static Dispatcher disp; static DispatcherTimer deb;
    static readonly HashSet<string> pending = new HashSet<string>(), working = new HashSet<string>();
    static readonly Dictionary<string, string> declined = new Dictionary<string, string>();
    public static void Watch(Dispatcher d)
    {
        disp = d;
        deb = new DispatcherTimer(DispatcherPriority.Background, d) { Interval = TimeSpan.FromMilliseconds(1500) };
        deb.Tick += (s, e) => { deb.Stop(); List<string> ids; lock (pending) { ids = pending.ToList(); pending.Clear(); } foreach (var id in ids) Process(id); };
        try
        {
            fw = new FileSystemWatcher(RealFolders.DeskDir) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size | NotifyFilters.LastWrite, InternalBufferSize = 32768, EnableRaisingEvents = true };
            FileSystemEventHandler h = (s, e) => Hit(e.FullPath);
            fw.Created += h; fw.Changed += h; fw.Renamed += (s, e) => Hit(e.FullPath);
        }
        catch (Exception ex) { Note("watch: " + ex.Message); }
        d.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => { foreach (var c in Store.LoadAll().Where(x => x.locked)) Queue(c.id); }));   // anything dropped while DeskPods was off
    }
    static void Hit(string path)
    {
        try
        {
            string parent = Path.GetDirectoryName(path); if (parent == null) return;
            if (path.IndexOf("\\" + VaultSub, StringComparison.OrdinalIgnoreCase) >= 0) return;   // our own vault writes
            string id = RealFolders.MarkerId(parent); if (id == null) return;
            Queue(id);
        }
        catch { }
    }
    static void Queue(string id)
    {
        lock (pending) pending.Add(id);
        var d = disp; if (d != null) d.BeginInvoke(new Action(() => { deb.Stop(); deb.Start(); }));
    }
    static void Process(string id)
    {
        if (working.Contains(id)) { Queue(id); return; }
        var f = Store.Load(id); if (f == null || !f.locked || !LockedVault.Exists(id)) return;
        var dir = DeskDirOf(id); var items = Inbox(dir); if (items.Count == 0) { declined.Remove(id); return; }
        if (items.Any(p => !Ready(p))) { Queue(id); return; }   // still being copied
        string sig = string.Join("|", items.OrderBy(x => x));
        string dsig; if (!LockedVault.IsUnlocked(id) && declined.TryGetValue(id, out dsig) && dsig == sig) return;   // already asked for exactly these
        Note("inbox " + id + ": " + items.Count + " new item(s)");
        EncryptInto(null, id, items.ToArray(), string.Format(L.T("{0} פריטים חדשים נוספו לתיקייה הנעולה. הקלד את הסיסמה כדי להצפין אותם."), items.Count), () => declined[id] = sig);
    }

    // encrypt paths into a locked folder (asks for the password / Windows Hello first when it is locked), on a background thread
    public static void EncryptInto(Window owner, string id, string[] paths, string askMsg, Action onDeclined)
    {
        if (paths == null || paths.Length == 0 || working.Contains(id)) return;
        var f = Store.Load(id); if (f == null || !f.locked) return;
        working.Add(id);
        bool was = LockedVault.IsUnlocked(id);
        try
        {
            if (!was && !LockedUi.Unlock(owner, f, askMsg)) { working.Remove(id); if (onDeclined != null) onDeclined(); Toast(L.T("הקבצים לא הוצפנו עדיין. הם יוצפנו כשתפתח את התיקייה.")); return; }
        }
        catch (Exception ex) { working.Remove(id); Crash.Log("locked unlock for drop", ex); return; }
        var d = Dispatcher.CurrentDispatcher;
        Toast(L.T("מצפין…"));
        Task.Factory.StartNew(() => LockedVault.Prepare(id, paths, null)).ContinueWith(t => d.BeginInvoke(new Action(() =>
        {
            try
            {
                var preps = t.Exception == null ? t.Result : new List<VaultPrep>();
                if (t.Exception != null) Crash.Log("locked encrypt", t.Exception);
                var cfg = Store.Load(id); int sk = 0; var added = new List<AppCfg>();
                if (cfg != null && cfg.locked) added = LockedVault.Commit(cfg, preps, out sk);
                if (added.Count > 0) { try { HostApp.NotifyFolderChanged(id); } catch { } Toast(L.T("＋ הוצפנו ") + added.Count); }
                if (preps.Any(p => Directory.Exists(p.Path))) Toast(L.T("אי אפשר להכניס תיקיות לתיקייה נעולה, רק קבצים."));
                bool open = false; try { var hp = HostApp.Current; open = hp != null && hp.HasPopup(id) && hp.EnsurePopup(id).IsOpen; } catch { }
                if (!was && !open) LockedVault.Lock(id);
            }
            catch (Exception ex) { Crash.Log("locked encrypt commit", ex); }
            finally { working.Remove(id); }
        })));
    }
    public static void Toast(string text)
    {
        try
        {
            var w = new ToastWindow(text); w.Show();
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) }; t.Tick += (s, e) => { t.Stop(); try { w.Close(); } catch { } }; t.Start();
        }
        catch { }
    }

    public static readonly string[] KeysForTest = {
        "{0} פריטים חדשים נוספו לתיקייה הנעולה. הקלד את הסיסמה כדי להצפין אותם.",
        "הקבצים לא הוצפנו עדיין. הם יוצפנו כשתפתח את התיקייה.",
        "אי אפשר להכניס תיקיות לתיקייה נעולה, רק קבצים.",
        "גררת קבצים לתיקייה נעולה. הקלד את הסיסמה כדי להצפין אותם.",
    };
    public static void AddLang(Dictionary<string, string[]> tr)
    {
        if (!tr.ContainsKey(KeysForTest[0])) tr[KeysForTest[0]] = new[] { "{0} new items were added to the locked folder. Type the password to encrypt them.", "В защищённую папку добавлено новых элементов: {0}. Введите пароль, чтобы зашифровать их.", "أُضيف {0} عنصرًا جديدًا إلى المجلد المقفل. اكتب كلمة المرور لتشفيرها.", "Se añadieron {0} elementos nuevos a la carpeta bloqueada. Escribe la contraseña para cifrarlos.", "{0} nouveaux éléments ont été ajoutés au dossier verrouillé. Tapez le mot de passe pour les chiffrer.", "{0} neue Elemente wurden zum geschützten Ordner hinzugefügt. Gib das Passwort ein, um sie zu verschlüsseln.", "{0} novos itens foram adicionados à pasta bloqueada. Digite a senha para criptografá-los.", "有 {0} 个新项目添加到加密文件夹。输入密码以加密它们。" };
        if (!tr.ContainsKey(KeysForTest[1])) tr[KeysForTest[1]] = new[] { "The files aren't encrypted yet. They'll be encrypted when you open the folder.", "Файлы ещё не зашифрованы. Они будут зашифрованы, когда вы откроете папку.", "لم تُشفَّر الملفات بعد. ستُشفَّر عند فتح المجلد.", "Los archivos aún no están cifrados. Se cifrarán cuando abras la carpeta.", "Les fichiers ne sont pas encore chiffrés. Ils le seront à l'ouverture du dossier.", "Die Dateien sind noch nicht verschlüsselt. Das passiert, wenn du den Ordner öffnest.", "Os arquivos ainda não foram criptografados. Isso acontecerá quando você abrir a pasta.", "文件尚未加密。打开文件夹时将进行加密。" };
        if (!tr.ContainsKey(KeysForTest[2])) tr[KeysForTest[2]] = new[] { "Folders can't go into a locked folder, only files.", "В защищённую папку можно добавлять только файлы, не папки.", "لا يمكن وضع مجلدات داخل مجلد مقفل، الملفات فقط.", "No se pueden meter carpetas en una carpeta bloqueada, solo archivos.", "Impossible de mettre des dossiers dans un dossier verrouillé, seulement des fichiers.", "In einen geschützten Ordner passen nur Dateien, keine Ordner.", "Não é possível colocar pastas numa pasta bloqueada, apenas arquivos.", "加密文件夹中只能放文件，不能放文件夹。" };
        if (!tr.ContainsKey(KeysForTest[3])) tr[KeysForTest[3]] = new[] { "You dropped files on a locked folder. Type the password to encrypt them.", "Вы перетащили файлы в защищённую папку. Введите пароль, чтобы зашифровать их.", "أفلتّ ملفات على مجلد مقفل. اكتب كلمة المرور لتشفيرها.", "Soltaste archivos en una carpeta bloqueada. Escribe la contraseña para cifrarlos.", "Vous avez déposé des fichiers sur un dossier verrouillé. Tapez le mot de passe pour les chiffrer.", "Du hast Dateien auf einen geschützten Ordner gezogen. Gib das Passwort ein, um sie zu verschlüsseln.", "Você soltou arquivos numa pasta bloqueada. Digite a senha para criptografá-los.", "你把文件拖到了加密文件夹。输入密码以加密它们。" };
    }
}

// ---------------------------------------------------------------- tests (part of --locktest / --selftest), all in throwaway folders
static class LockedDeskTest
{
    public static void Run(Action<string, bool> chk, string tmp)
    {
        string oldRoot = LockedVault.Root, oldDesk = RealFolders.Root, oldBak = LockedDesk.BackupRoot;
        string vr = Path.Combine(tmp, "ld_vaults"), desk = Path.Combine(tmp, "ld_desk"), bak = Path.Combine(tmp, "ld_bak"), src = Path.Combine(tmp, "ld_src");
        string id = "ld" + VaultCrypto.NewId().Substring(0, 6), pw = "secret-123";
        try
        {
            foreach (var d in new[] { vr, desk, bak, src }) Directory.CreateDirectory(d);
            LockedVault.Root = vr; RealFolders.Root = desk; LockedDesk.BackupRoot = bak; LockedDesk.Forget(id);
            LockedVault.Create(id, pw); LockedVault.Unlock(id, pw);
            var c = new FolderCfg { id = id, name = "Secret Stuff", locked = true }; LockedVault.Attach(c);
            string f1 = Path.Combine(src, "plan-secret.txt"); File.WriteAllText(f1, "TOPSECRET-PAYLOAD-123");
            int sk; LockedVault.Commit(c, LockedVault.Prepare(id, new[] { f1 }, null), out sk);
            chk("locked desk: an old-style vault (in AppData) holds a file", c.apps.Count == 1 && !File.Exists(f1) && Directory.Exists(Path.Combine(vr, id)));
            LockedVault.Lock(id);
            string dir = LockedDesk.Ensure(c, true);
            chk("locked desk: a real Desktop folder is made with the folder's name and the DeskPods marker", dir != null && Path.GetFileName(dir) == "Secret Stuff" && RealFolders.MarkerId(dir) == id);
            string vsub = Path.Combine(dir, LockedDesk.VaultSub);
            chk("locked desk: the old vault was backed up, copied, verified and moved into it (old place gone)", Directory.Exists(vsub) && !Directory.Exists(Path.Combine(vr, id)) && LockedVault.Dir(id) == vsub && LockedVault.Exists(id) && Directory.GetDirectories(bak).Length == 1
                && (File.GetAttributes(vsub) & FileAttributes.Hidden) != 0);
            chk("locked desk: after the move it opens with the same password and keeps its list", LockedVault.Unlock(id, pw));
            c = new FolderCfg { id = id, name = "Secret Stuff", locked = true }; LockedVault.Attach(c);
            chk("locked desk: the item list survived the move", c.apps.Count == 1 && c.apps[0].name == "plan-secret.txt");
            string f2 = Path.Combine(dir, "tax-return-2026.pdf"); File.WriteAllText(f2, "PDFSECRET-456");
            File.WriteAllText(Path.Combine(dir, "big.crdownload"), "partial");
            var inbox = LockedDesk.Inbox(dir);
            chk("locked desk: a file dropped into the Desktop folder in Explorer is picked up (never the marker, the vault or a partial download)", inbox.Count == 1 && inbox[0] == f2);
            File.Delete(Path.Combine(dir, "big.crdownload"));
            LockedVault.Commit(c, LockedVault.Prepare(id, inbox.ToArray(), null), out sk);
            chk("locked desk: it is encrypted into the vault and only then the original is removed", c.apps.Count == 2 && !File.Exists(f2) && LockedDesk.Inbox(dir).Count == 0);
            bool leak = false;
            foreach (var p in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
            {
                string n = Path.GetFileName(p); if (n.Contains("plan-secret") || n.Contains("tax-return")) leak = true;
                string b = File.ReadAllText(p, Encoding.GetEncoding(28591));
                if (b.Contains("TOPSECRET") || b.Contains("PDFSECRET") || b.Contains("plan-secret") || b.Contains("tax-return")) leak = true;
            }
            chk("locked desk: nothing in the Desktop folder has a plain file name or plain content", !leak);
            var a2 = c.apps.First(x => x.name == "tax-return-2026.pdf"); string outp = LockedVault.Extract(id, a2, src);
            chk("locked desk: a file from the Desktop-folder vault decrypts back exactly", outp != null && File.ReadAllText(outp) == "PDFSECRET-456");
            string x1 = Path.Combine(dir, "x.txt");
            LockedDesk.SetBusy(id, true); File.WriteAllText(x1, "x");
            bool busyIgnored = LockedDesk.Inbox(dir).Count == 0;
            LockedDesk.SetBusy(id, false);
            chk("locked desk: while the lock is being removed the inbox leaves the folder alone", busyIgnored && LockedDesk.Inbox(dir).Count == 1);
            Directory.Move(vsub, vsub + "_off"); LockedDesk.Forget(id);
            LockedVault.Commit(c, LockedVault.Prepare(id, new[] { x1 }, null), out sk);
            bool kept = File.Exists(x1) && !Directory.Exists(vsub) && !Directory.Exists(Path.Combine(vr, id));
            Directory.Move(vsub + "_off", vsub); LockedDesk.Forget(id); File.Delete(x1);
            chk("locked desk: with its vault missing nothing is written and the original file is kept", kept);
            c.name = "Renamed Vault"; LockedDesk.Ensure(c, false); var nd = LockedDesk.DeskDirOf(id);
            chk("locked desk: renaming in DeskPods renames the Desktop folder (vault still found)", nd != null && Path.GetFileName(nd) == "Renamed Vault" && LockedVault.Exists(id));
            Directory.Move(nd, Path.Combine(desk, "Explorer Name")); LockedDesk.Forget(id); bool ch;
            chk("locked desk: a rename in File Explorer is followed", LockedDesk.Follow(c, out ch) && ch && c.name == "Explorer Name" && LockedVault.Exists(id));
            LockedDesk.RemoveDir(id);
            chk("locked desk: the Desktop folder of a vault with files is never removed", LockedVault.Exists(id) && LockedDesk.DeskDirOf(id) != null);
            LockedDesk.Ensure(c, true);
            chk("locked desk: calling it again never makes a second folder", Directory.GetDirectories(desk).Length == 1);
            string d2 = LockedDesk.DeskDirOf(id); List<string> failed;
            var back = LockedVault.Unvault(id, pw, d2, out failed);
            chk("locked desk: remove lock decrypts into the same Desktop folder and removes the vault", back != null && failed.Count == 0 && !LockedVault.Exists(id) && File.ReadAllText(Path.Combine(d2, "plan-secret.txt")) == "TOPSECRET-PAYLOAD-123" && !Directory.Exists(Path.Combine(d2, LockedDesk.VaultSub)));
            var tr = (Dictionary<string, string[]>)typeof(L).GetField("Tr", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
            chk("locked desk: its texts exist in all 9 languages", LockedDesk.KeysForTest.All(k => { string[] v; return tr.TryGetValue(k, out v) && v.Length == 8 && v.All(s => !string.IsNullOrEmpty(s)); }));
        }
        catch (Exception ex) { chk("locked desk: unexpected error " + ex, false); }
        finally
        {
            try { LockedVault.LockAll(); } catch { }
            LockedVault.Root = oldRoot; RealFolders.Root = oldDesk; LockedDesk.BackupRoot = oldBak; LockedDesk.Forget(id);
            foreach (var d in new[] { vr, desk, bak, src }) { try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch { } }
        }
    }
}
