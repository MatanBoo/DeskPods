using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

// Auto-file NEW desktop files into a chosen DeskPods folder. Off by default.
// Reuses the host desktop watcher. Never touches existing items, folders, or DeskPods directories.
public class AutoFileRule
{
    public bool on { get; set; }
    public string group { get; set; }
    public string ext { get; set; }
    public string nameHas { get; set; }
    public string folderId { get; set; }
    public AutoFileRule() { group = "images"; ext = ""; nameHas = ""; folderId = ""; }
}

public class AutoFileMove
{
    public string utc { get; set; }
    public string name { get; set; }
    public string from { get; set; }
    public string to { get; set; }
    public string folder { get; set; }
    public string folderId { get; set; }
    public bool undone { get; set; }
}

static class AutoFile
{
    public static readonly string[] Groups = { "images", "videos", "audio", "documents", "archives", "installers", "shortcuts", "code", "custom" };
    public static readonly string[] LangKeys = {
        "סידור אוטומטי",
        "קבצים חדשים שנוחתים על שולחן העבודה יכולים לעבור לבד לתיקייה שבחרת. כבוי כברירת מחדל. פריטים שכבר על שולחן העבודה לא זזים.",
        "סידור אוטומטי של קבצים חדשים",
        "רק קבצים שמופיעים אחרי ההפעלה. תיקיות, פריטים קיימים ותיקיות של DeskPods לא זזים.",
        "כללים",
        "הוסף כלל",
        "סוג קובץ",
        "סיומות מותאמות",
        "השם מכיל",
        "תיקיית יעד",
        "בחר תיקייה",
        "תמונות וצילומי מסך",
        "סרטונים",
        "שמע",
        "מסמכים",
        "ארכיונים",
        "מתקינים",
        "קיצורי דרך",
        "קוד",
        "סיומות מותאמות אישית",
        "הצעות להתחלה",
        "צילומי מסך",
        "הפעל",
        "מחק כלל",
        "יומן העברות",
        "עדיין אין העברות.",
        "בטל העברה",
        "הועבר {0} אל {1}",
        "קודם צור תיקיית DeskPods, ואז בחר אותה כאן.",
        "למשל png, jpg או .pdf .docx",
        "אופציונלי",
        "כלל בלי תיקיית יעד לא יופעל.",
        "הוחזר לשולחן העבודה"
    };

    static readonly Dictionary<string, string[]> Exts = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        { "images", new[] { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tif", ".tiff", ".heic", ".ico", ".jfif" } },
        { "videos", new[] { ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".webm", ".m4v", ".mpeg", ".mpg" } },
        { "audio", new[] { ".mp3", ".wav", ".flac", ".aac", ".ogg", ".m4a", ".wma", ".opus" } },
        { "documents", new[] { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".rtf", ".odt", ".csv", ".md", ".ods", ".odp" } },
        { "archives", new[] { ".zip", ".rar", ".7z", ".tar", ".gz", ".bz2", ".xz", ".cab" } },
        { "installers", new[] { ".exe", ".msi" } },
        { "shortcuts", new[] { ".lnk", ".url" } },
        { "code", new[] { ".cs", ".js", ".ts", ".py", ".cpp", ".c", ".h", ".hpp", ".java", ".json", ".xml", ".html", ".htm", ".css", ".go", ".rs", ".php", ".rb", ".sh", ".ps1", ".sql" } }
    };

    public static readonly List<AutoFileMove> Log = new List<AutoFileMove>();
    const int LogMax = 40;
    static HostApp host;
    static DispatcherTimer deb, retry;
    static readonly HashSet<string> pending = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, int> tries = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    static HashSet<string> baseline = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    static bool on;
    public static string DeskOverride;   // selftest: throwaway desktop
    public static bool QuietToast;       // selftest: no toast window
    public static bool TestMode;         // selftest: do not write settings.json
    public static Settings TestSettings;

    public static string Desk { get { return DeskOverride ?? RealFolders.DeskDir; } }

    public static string GroupTitle(string g)
    {
        if (g == "videos") return L.T("סרטונים");
        if (g == "audio") return L.T("שמע");
        if (g == "documents") return L.T("מסמכים");
        if (g == "archives") return L.T("ארכיונים");
        if (g == "installers") return L.T("מתקינים");
        if (g == "shortcuts") return L.T("קיצורי דרך");
        if (g == "code") return L.T("קוד");
        if (g == "custom") return L.T("סיומות מותאמות אישית");
        return L.T("תמונות וצילומי מסך");
    }

    public static string NormGroup(string g)
    {
        if (string.IsNullOrEmpty(g)) return "images";
        g = g.Trim().ToLowerInvariant();
        return Array.IndexOf(Groups, g) >= 0 ? g : "images";
    }

    public static List<string> ParseExts(string raw)
    {
        var r = new List<string>();
        if (string.IsNullOrEmpty(raw)) return r;
        foreach (var part in raw.Split(new[] { ',', ';', ' ', '|', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string e = part.Trim().ToLowerInvariant();
            if (e.Length == 0) continue;
            if (!e.StartsWith(".")) e = "." + e;
            if (e.Length < 2) continue;
            if (!r.Contains(e)) r.Add(e);
        }
        return r;
    }

    public static bool IsTempName(string name)
    {
        if (string.IsNullOrEmpty(name)) return true;
        if (name.StartsWith("~$", StringComparison.Ordinal)) return true;
        string n = name.ToLowerInvariant();
        if (n.EndsWith(".crdownload") || n.EndsWith(".part") || n.EndsWith(".tmp") || n.EndsWith(".download") || n.EndsWith(".partial") || n.EndsWith(".opdownload")) return true;
        return false;
    }

    public static bool Matches(AutoFileRule rule, string fileName)
    {
        if (rule == null || !rule.on || string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(rule.folderId)) return false;
        if (IsTempName(fileName)) return false;
        if (!string.IsNullOrEmpty(rule.nameHas) && fileName.IndexOf(rule.nameHas.Trim(), StringComparison.OrdinalIgnoreCase) < 0) return false;
        string ext = "";
        try { ext = Path.GetExtension(fileName).ToLowerInvariant(); } catch { }
        string g = NormGroup(rule.group);
        if (g == "custom")
        {
            var list = ParseExts(rule.ext);
            return list.Count > 0 && list.Contains(ext);
        }
        string[] xs;
        if (!Exts.TryGetValue(g, out xs)) return false;
        return Array.IndexOf(xs, ext) >= 0;
    }

    public static AutoFileRule FirstMatch(IList<AutoFileRule> rules, string fileName)
    {
        if (rules == null) return null;
        foreach (var r in rules) if (Matches(r, fileName)) return r;
        return null;
    }

    public static string CollisionName(string dir, string file)
    {
        return Store.UniquePath(dir, file);
    }

    public static bool SameDir(string a, string b)
    {
        try { return string.Equals((a ?? "").TrimEnd('\\'), (b ?? "").TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); } catch { return false; }
    }

    public static bool IsDesktopFile(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
        try
        {
            if (Directory.Exists(path)) return false;
            string parent = Path.GetDirectoryName(path);
            if (!SameDir(parent, Desk)) return false;
            string name = Path.GetFileName(path);
            if (string.Equals(name, "desktop.ini", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "thumbs.db", StringComparison.OrdinalIgnoreCase)) return false;
            if (RealFolders.IsAppDir(path)) return false;
            try
            {
                var at = File.GetAttributes(path);
                if ((at & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.Directory)) != 0) return false;
            }
            catch { return false; }
            return true;
        }
        catch { return false; }
    }

    public static bool IsStable(string path)
    {
        try
        {
            if (!File.Exists(path)) return false;
            var fi = new FileInfo(path);
            if (fi.Length <= 0)
            {
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext != ".lnk" && ext != ".url") return false;
            }
            using (var fs = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None)) { }
            return true;
        }
        catch { return false; }
    }

    public static HashSet<string> SnapshotDesktop()
    {
        var s = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (!Directory.Exists(Desk)) return s;
            foreach (var p in Directory.GetFiles(Desk))
            {
                try { s.Add(Path.GetFileName(p)); } catch { }
            }
        }
        catch { }
        return s;
    }

    public static void RememberBaseline(Settings st)
    {
        baseline = SnapshotDesktop();
        if (st != null)
        {
            st.autoFileSeen = baseline.ToList();
            try { Store.SaveSettings(st); } catch { }
        }
    }

    static void LoadBaseline(Settings st)
    {
        baseline = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (st != null && st.autoFileSeen != null)
            foreach (var n in st.autoFileSeen) if (!string.IsNullOrEmpty(n)) baseline.Add(n);
        if (baseline.Count == 0) baseline = SnapshotDesktop();
    }

    public static void Attach(HostApp h)
    {
        host = h;
        SettingsChanged();
    }

    public static void ReloadLog() { LoadLog(); }

    public static void SettingsChanged()
    {
        LoadLog();
        if (host == null && !TestMode) return;   // only the resident host moves files
        Settings s = null;
        try { s = host != null ? host.Settings : Store.LoadSettings(); } catch { s = new Settings(); }
        bool want = s != null && s.autoFile;
        if (want && !on)
        {
            LoadBaseline(s);
            on = true;
        }
        else if (!want)
        {
            on = false;
            pending.Clear(); tries.Clear();
            if (deb != null) deb.Stop();
            if (retry != null) retry.Stop();
        }
        else LoadBaseline(s);
        if (on) ScanNew();
    }

    public static void ScanNew()
    {
        if (!on) return;
        try
        {
            if (!Directory.Exists(Desk)) return;
            foreach (var p in Directory.GetFiles(Desk))
            {
                string n = Path.GetFileName(p);
                if (baseline.Contains(n) || IsTempName(n)) continue;
                Note(p);
            }
        }
        catch { }
    }

    // called from the existing desktop watcher (Created / Renamed). Idle when the feature is off.
    public static void Note(string path)
    {
        if (!on || string.IsNullOrEmpty(path)) return;
        try
        {
            var d = Disp();
            if (d != null && !d.CheckAccess()) { d.BeginInvoke(new Action(() => Note(path))); return; }
        }
        catch { }
        try
        {
            if (GameMode.Lite) return;
        }
        catch { }
        string name = Path.GetFileName(path);
        if (IsTempName(name)) return;
        pending.Add(path);
        ArmDebounce();
    }

    static Dispatcher Disp()
    {
        if (host != null) return host.App.Dispatcher;
        return Application.Current != null ? Application.Current.Dispatcher : Dispatcher.CurrentDispatcher;
    }

    static void ArmDebounce()
    {
        if (deb == null)
        {
            deb = new DispatcherTimer(DispatcherPriority.Background, Disp()) { Interval = TimeSpan.FromMilliseconds(700) };
            deb.Tick += (s, e) => { deb.Stop(); Drain(); };
        }
        deb.Stop(); deb.Start();
    }

    static void ArmRetry()
    {
        if (retry == null)
        {
            retry = new DispatcherTimer(DispatcherPriority.Background, Disp()) { Interval = TimeSpan.FromMilliseconds(350) };
            retry.Tick += (s, e) => { retry.Stop(); Drain(); };
        }
        retry.Stop(); retry.Start();
    }

    static void Drain()
    {
        if (!on) { pending.Clear(); return; }
        var batch = pending.ToList(); pending.Clear();
        bool again = false;
        foreach (var path in batch)
        {
            int n; tries.TryGetValue(path, out n);
            var r = TryFile(path, false);
            if (r == FileResult.Retry)
            {
                n++; tries[path] = n;
                if (n < 12) { pending.Add(path); again = true; }
                else tries.Remove(path);
            }
            else tries.Remove(path);
        }
        if (again) ArmRetry();
    }

    public enum FileResult { Skip, Moved, Retry }

    public static FileResult TryFile(string path, bool ignoreBaseline)
    {
        try
        {
            if (!on && !ignoreBaseline) return FileResult.Skip;
            if (!IsDesktopFile(path))
            {
                if (File.Exists(path) && IsTempName(Path.GetFileName(path))) return FileResult.Skip;
                if (!File.Exists(path)) return FileResult.Skip;
                return FileResult.Skip;
            }
            string name = Path.GetFileName(path);
            if (!ignoreBaseline && baseline.Contains(name)) return FileResult.Skip;
            if (IsTempName(name)) return FileResult.Skip;
            if (!IsStable(path)) return FileResult.Retry;
            Settings s = TestSettings;
            if (s == null) try { s = Store.LoadSettings(); } catch { s = new Settings(); }
            var rule = FirstMatch(s.autoFileRules, name);
            if (rule == null) { baseline.Add(name); PersistSeen(); return FileResult.Skip; }
            var folder = Store.Load(rule.folderId);
            if (folder == null || folder.locked || GamesHost.IsGames(folder)) return FileResult.Skip;
            string dir = folder.dir;
            try { dir = RealFolders.EnsureDir(folder); } catch { }
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return FileResult.Skip;
            if (SameDir(Path.GetDirectoryName(path), dir)) return FileResult.Skip;
            string dest = CollisionName(dir, name);
            try { File.Move(path, dest); }
            catch (Exception ex)
            {
                try { Crash.Log("auto-file move " + name, ex); } catch { }
                return FileResult.Retry;
            }
            try { Native.Notify(0x4, path); Native.Notify(0x2, dest); } catch { }
            var mv = new AutoFileMove
            {
                utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                name = Path.GetFileName(dest),
                from = path,
                to = dest,
                folder = folder.name,
                folderId = folder.id
            };
            PushLog(mv);
            if (!TestMode) try { if (host != null) host.ReloadNow(); } catch { }
            if (!QuietToast) ShowToast(mv);
            return FileResult.Moved;
        }
        catch (Exception ex)
        {
            try { Crash.Log("auto-file", ex); } catch { }
            return FileResult.Skip;
        }
    }

    public static bool Undo(AutoFileMove mv)
    {
        if (mv == null || mv.undone || string.IsNullOrEmpty(mv.to)) return false;
        try
        {
            if (!File.Exists(mv.to)) return false;
            string dest = CollisionName(Desk, Path.GetFileName(mv.to));
            File.Move(mv.to, dest);
            try { Native.Notify(0x4, mv.to); Native.Notify(0x2, dest); } catch { }
            mv.undone = true;
            baseline.Add(Path.GetFileName(dest));
            PersistSeen();
            SaveLog();
            if (!TestMode) try { if (host != null) host.ReloadNow(); } catch { }
            return File.Exists(dest) && !File.Exists(mv.to);
        }
        catch (Exception ex)
        {
            try { Crash.Log("auto-file undo", ex); } catch { }
            return false;
        }
    }

    static void PersistSeen()
    {
        if (TestMode) { if (TestSettings != null) TestSettings.autoFileSeen = baseline.ToList(); return; }
        try
        {
            var s = Store.LoadSettings();
            s.autoFileSeen = baseline.ToList();
            Store.SaveSettings(s);
        }
        catch { }
    }

    static string LogPath { get { return Path.Combine(Store.Dir, "autofile-log.json"); } }

    static void LoadLog()
    {
        try
        {
            Log.Clear();
            if (!File.Exists(LogPath)) return;
            var js = new System.Web.Script.Serialization.JavaScriptSerializer();
            var list = js.Deserialize<List<AutoFileMove>>(File.ReadAllText(LogPath, Encoding.UTF8));
            if (list != null) Log.AddRange(list);
        }
        catch { }
    }

    static void PushLog(AutoFileMove mv)
    {
        Log.Insert(0, mv);
        while (Log.Count > LogMax) Log.RemoveAt(Log.Count - 1);
        SaveLog();
    }

    static void SaveLog()
    {
        if (TestMode) return;
        try
        {
            var js = new System.Web.Script.Serialization.JavaScriptSerializer();
            Store.WriteAtomic(LogPath, js.Serialize(Log));
        }
        catch { }
    }

    static void ShowToast(AutoFileMove mv)
    {
        try
        {
            var disp = Disp();
            disp.BeginInvoke(new Action(() =>
            {
                try
                {
                    string text = string.Format(L.T("הועבר {0} אל {1}"), mv.name, mv.folder);
                    var t = new ToastWindow(text, true, () => { Undo(mv); });
                    t.Show();
                }
                catch { }
            }));
        }
        catch { }
    }

    public static void Enable(Settings st)
    {
        if (st == null) return;
        st.autoFile = true;
        RememberBaseline(st);
        on = true;
        LoadBaseline(st);
    }

    public static void Disable(Settings st)
    {
        if (st == null) return;
        st.autoFile = false;
        on = false;
        pending.Clear();
    }

    // selftest helpers that do not need the host watcher
    public static FileResult FileNowForTest(string path, Settings s)
    {
        on = true;
        if (s != null && s.autoFileSeen != null)
        {
            baseline = new HashSet<string>(s.autoFileSeen, StringComparer.OrdinalIgnoreCase);
        }
        QuietToast = true;
        return TryFile(path, false);
    }

    public static void AddLang(Dictionary<string, string[]> tr)
    {
        string[] keys = LangKeys;
        string[][] vals = {
            new[] { "Auto-file", "Автосортировка", "الترتيب التلقائي", "Organización automática", "Rangement automatique", "Automatisch ablegen", "Organização automática", "自动整理" },
            new[] { "New files that land on the desktop can move by themselves into a folder you choose. Off by default. Items already on the desktop stay put.", "Новые файлы на рабочем столе могут сами перемещаться в выбранную папку. По умолчанию выключено. То, что уже на рабочем столе, не трогается.", "يمكن للملفات الجديدة على سطح المكتب أن تنتقل وحدها إلى مجلد تختاره. متوقف افتراضيًا. العناصر الموجودة مسبقًا لا تتحرك.", "Los archivos nuevos del escritorio pueden moverse solos a una carpeta que elijas. Desactivado de forma predeterminada. Lo que ya está en el escritorio no se mueve.", "Les nouveaux fichiers du bureau peuvent aller tout seuls dans un dossier que vous choisissez. Désactivé par défaut. Ce qui est déjà sur le bureau ne bouge pas.", "Neue Dateien auf dem Desktop können von selbst in einen Ordner Ihrer Wahl wandern. Standardmäßig aus. Was schon auf dem Desktop liegt, bleibt.", "Arquivos novos na área de trabalho podem ir sozinhos para uma pasta que você escolher. Desligado por padrão. O que já está na área de trabalho não se move.", "落到桌面上的新文件可以自动移到你选择的文件夹。默认关闭。桌面上已有的项目不会移动。" },
            new[] { "Auto-file new files", "Автосортировка новых файлов", "ترتيب الملفات الجديدة تلقائيًا", "Organizar archivos nuevos", "Ranger automatiquement les nouveaux fichiers", "Neue Dateien automatisch ablegen", "Organizar arquivos novos", "自动整理新文件" },
            new[] { "Only files that appear after you turn this on. Folders, existing items and DeskPods folders stay where they are.", "Только файлы, которые появляются после включения. Папки, существующие элементы и папки DeskPods остаются на месте.", "فقط الملفات التي تظهر بعد التشغيل. المجلدات والعناصر الحالية ومجلدات DeskPods تبقى في مكانها.", "Solo los archivos que aparecen después de activarlo. Las carpetas, los elementos existentes y las carpetas de DeskPods se quedan donde están.", "Uniquement les fichiers qui apparaissent après l'activation. Les dossiers, les éléments existants et les dossiers DeskPods restent en place.", "Nur Dateien, die nach dem Einschalten erscheinen. Ordner, vorhandene Elemente und DeskPods-Ordner bleiben, wo sie sind.", "Somente arquivos que aparecem depois de ligar. Pastas, itens existentes e pastas do DeskPods ficam onde estão.", "只处理开启之后新出现的文件。文件夹、已有项目和 DeskPods 文件夹都保持原位。" },
            new[] { "Rules", "Правила", "القواعد", "Reglas", "Règles", "Regeln", "Regras", "规则" },
            new[] { "Add rule", "Добавить правило", "إضافة قاعدة", "Añadir regla", "Ajouter une règle", "Regel hinzufügen", "Adicionar regra", "添加规则" },
            new[] { "File type", "Тип файла", "نوع الملف", "Tipo de archivo", "Type de fichier", "Dateityp", "Tipo de arquivo", "文件类型" },
            new[] { "Custom extensions", "Свои расширения", "امتدادات مخصصة", "Extensiones personalizadas", "Extensions personnalisées", "Eigene Erweiterungen", "Extensões personalizadas", "自定义扩展名" },
            new[] { "Name contains", "Имя содержит", "الاسم يحتوي على", "El nombre contiene", "Le nom contient", "Name enthält", "O nome contém", "名称包含" },
            new[] { "Target folder", "Целевая папка", "المجلد الهدف", "Carpeta de destino", "Dossier cible", "Zielordner", "Pasta de destino", "目标文件夹" },
            new[] { "Choose a folder", "Выберите папку", "اختر مجلدًا", "Elige una carpeta", "Choisir un dossier", "Ordner wählen", "Escolher uma pasta", "选择文件夹" },
            new[] { "Images and screenshots", "Изображения и снимки экрана", "الصور ولقطات الشاشة", "Imágenes y capturas", "Images et captures d'écran", "Bilder und Screenshots", "Imagens e capturas de tela", "图片和截图" },
            new[] { "Videos", "Видео", "فيديو", "Vídeos", "Vidéos", "Videos", "Vídeos", "视频" },
            new[] { "Audio", "Аудио", "صوت", "Audio", "Audio", "Audio", "Áudio", "音频" },
            new[] { "Documents", "Документы", "مستندات", "Documentos", "Documents", "Dokumente", "Documentos", "文档" },
            new[] { "Archives", "Архивы", "أرشيفات", "Archivos comprimidos", "Archives", "Archive", "Arquivos compactados", "压缩包" },
            new[] { "Installers", "Установщики", "برامج التثبيت", "Instaladores", "Installateurs", "Installationsprogramme", "Instaladores", "安装程序" },
            new[] { "Shortcuts", "Ярлыки", "اختصارات", "Accesos directos", "Raccourcis", "Verknüpfungen", "Atalhos", "快捷方式" },
            new[] { "Code", "Код", "تعليمات برمجية", "Código", "Code", "Code", "Código", "代码" },
            new[] { "Custom extensions", "Свои расширения", "امتدادات مخصصة", "Extensiones personalizadas", "Extensions personnalisées", "Eigene Erweiterungen", "Extensões personalizadas", "自定义扩展名" },
            new[] { "Starter suggestions", "Готовые предложения", "اقتراحات للبدء", "Sugerencias iniciales", "Suggestions de départ", "Startvorschläge", "Sugestões iniciais", "入门建议" },
            new[] { "Screenshots", "Снимки экрана", "لقطات الشاشة", "Capturas de pantalla", "Captures d'écran", "Screenshots", "Capturas de tela", "截图" },
            new[] { "Turn on", "Включить", "تشغيل", "Activar", "Activer", "Einschalten", "Ligar", "启用" },
            new[] { "Delete rule", "Удалить правило", "حذف القاعدة", "Eliminar regla", "Supprimer la règle", "Regel löschen", "Excluir regra", "删除规则" },
            new[] { "Move log", "Журнал перемещений", "سجل النقل", "Registro de movimientos", "Journal des déplacements", "Verschiebeprotokoll", "Registro de movimentações", "移动记录" },
            new[] { "No moves yet.", "Перемещений пока нет.", "لا توجد عمليات نقل بعد.", "Aún no hay movimientos.", "Aucun déplacement pour le moment.", "Noch keine Verschiebungen.", "Ainda não há movimentações.", "还没有移动记录。" },
            new[] { "Undo move", "Отменить перемещение", "تراجع عن النقل", "Deshacer el movimiento", "Annuler le déplacement", "Verschieben rückgängig", "Desfazer a movimentação", "撤销移动" },
            new[] { "Moved {0} to {1}", "Перемещено {0} в {1}", "تم نقل {0} إلى {1}", "Se movió {0} a {1}", "{0} a été déplacé vers {1}", "{0} wurde nach {1} verschoben", "{0} foi movido para {1}", "已将 {0} 移到 {1}" },
            new[] { "Create a DeskPods folder first, then choose it here.", "Сначала создайте папку DeskPods, затем выберите её здесь.", "أنشئ مجلد DeskPods أولًا ثم اختره هنا.", "Crea primero una carpeta de DeskPods y luego elígela aquí.", "Créez d'abord un dossier DeskPods, puis choisissez-le ici.", "Erstellen Sie zuerst einen DeskPods-Ordner und wählen Sie ihn dann hier.", "Crie primeiro uma pasta do DeskPods e depois escolha-a aqui.", "请先创建一个 DeskPods 文件夹，然后在这里选择它。" },
            new[] { "e.g. png, jpg or .pdf .docx", "например png, jpg или .pdf .docx", "مثل png أو jpg أو .pdf .docx", "p. ej. png, jpg o .pdf .docx", "p. ex. png, jpg ou .pdf .docx", "z. B. png, jpg oder .pdf .docx", "ex.: png, jpg ou .pdf .docx", "例如 png、jpg 或 .pdf .docx" },
            new[] { "Optional", "Необязательно", "اختياري", "Opcional", "Facultatif", "Optional", "Opcional", "可选" },
            new[] { "A rule without a target folder will not run.", "Правило без целевой папки не выполняется.", "قاعدة بلا مجلد هدف لن تعمل.", "Una regla sin carpeta de destino no se ejecutará.", "Une règle sans dossier cible ne s'exécute pas.", "Eine Regel ohne Zielordner wird nicht ausgeführt.", "Uma regra sem pasta de destino não será executada.", "没有目标文件夹的规则不会运行。" },
            new[] { "Moved back to the desktop", "Возвращено на рабочий стол", "أُعيد إلى سطح المكتب", "Devuelto al escritorio", "Remis sur le bureau", "Zurück auf den Desktop gelegt", "Devolvido à área de trabalho", "已放回桌面" }
        };
        for (int i = 0; i < keys.Length; i++) if (!tr.ContainsKey(keys[i])) tr.Add(keys[i], vals[i]);
    }
}
