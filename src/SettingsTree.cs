using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

// Settings fills the DeskPods window. The app's own navigation is hidden until Back.
// Categories expand to sub-categories; the chosen sub-category's settings fill the content pane.
static class SettingsTreeLang
{
    public static readonly string[] KeysForTest = {
        "חזרה", "נראות", "שולחן עבודה", "מערכת", "גודל ותצוגה", "ריחוף", "פתיחה וסגירה", "גרירה",
        "קצב וביצועים", "מארח ולחיצה", "תיקיות Windows", "איפוס", "רשימת משחקים", "סקירה",
        "הגרסה המותקנת ואיך מגיעים עדכונים", "מודולים", "אימות ותיקון", "סמן עכבר"
    };
    public static void Add(Dictionary<string, string[]> tr)
    {
        string[] keys = KeysForTest;
        string[][] vals = {
            new[] { "Back", "Назад", "رجوع", "Atrás", "Retour", "Zurück", "Voltar", "返回" },
            new[] { "Appearance", "Оформление", "المظهر", "Apariencia", "Apparence", "Darstellung", "Aparência", "外观" },
            new[] { "Desktop", "Рабочий стол", "سطح المكتب", "Escritorio", "Bureau", "Desktop", "Área de trabalho", "桌面" },
            new[] { "System", "Система", "النظام", "Sistema", "Système", "System", "Sistema", "系统" },
            new[] { "Size and layout", "Размер и раскладка", "الحجم والتخطيط", "Tamaño y diseño", "Taille et disposition", "Größe und Layout", "Tamanho e layout", "大小和布局" },
            new[] { "Hover", "Наведение", "التمرير", "Al pasar el cursor", "Survol", "Hover", "Ao passar o mouse", "悬停" },
            new[] { "Open and close", "Открытие и закрытие", "الفتح والإغلاق", "Abrir y cerrar", "Ouverture et fermeture", "Öffnen und Schließen", "Abrir e fechar", "打开和关闭" },
            new[] { "Dragging", "Перетаскивание", "السحب", "Arrastre", "Glisser", "Ziehen", "Arrastar", "拖动" },
            new[] { "Rate and performance", "Частота и производительность", "المعدل والأداء", "Frecuencia y rendimiento", "Fréquence et performances", "Rate und Leistung", "Taxa e desempenho", "刷新率与性能" },
            new[] { "Host and clicks", "Хост и щелчки", "المضيف والنقر", "Anfitrión y clics", "Hôte et clics", "Host und Klicks", "Host e cliques", "主机与点击" },
            new[] { "Windows folders", "Папки Windows", "مجلدات Windows", "Carpetas de Windows", "Dossiers Windows", "Windows-Ordner", "Pastas do Windows", "Windows 文件夹" },
            new[] { "Reset", "Сброс", "إعادة الضبط", "Restablecer", "Réinitialiser", "Zurücksetzen", "Redefinir", "重置" },
            new[] { "Game list", "Список игр", "قائمة الألعاب", "Lista de juegos", "Liste des jeux", "Spieleliste", "Lista de jogos", "游戏列表" },
            new[] { "Overview", "Обзор", "نظرة عامة", "Resumen", "Aperçu", "Überblick", "Visão geral", "概览" },
            new[] { "The installed version and how updates arrive", "Установленная версия и как приходят обновления", "الإصدار المثبّت وكيف تصل التحديثات", "La versión instalada y cómo llegan las actualizaciones", "La version installée et comment arrivent les mises à jour", "Die installierte Version und wie Updates ankommen", "A versão instalada e como as atualizações chegam", "已安装的版本以及更新如何到达" },
            new[] { "Modules", "Модули", "الوحدات", "Módulos", "Modules", "Module", "Módulos", "模块" },
            new[] { "Verify and repair", "Проверка и исправление", "التحقق والإصلاح", "Verificar y reparar", "Vérifier et réparer", "Prüfen und reparieren", "Verificar e reparar", "验证和修复" },
            new[] { "Mouse cursor", "Курсор мыши", "مؤشر الفأرة", "Cursor del ratón", "Curseur de la souris", "Mauszeiger", "Cursor do mouse", "鼠标指针" }
        };
        for (int i = 0; i < keys.Length; i++) if (!tr.ContainsKey(keys[i])) tr.Add(keys[i], vals[i]);
    }
}

sealed class SettingsSub
{
    public string Id, Cat, Title, Hint, Blurb;
}

sealed class SettingsCat
{
    public string Id, Title, Glyph, Tip;
    public SettingsSub[] Subs;
}

static class SettingsCatalog
{
    public static readonly SettingsCat[] Cats = {
        new SettingsCat { Id = "design", Title = "עיצוב", Glyph = "\uE790", Tip = "כפתורים, בחירה, זוהר והדגשת אייקון בעת מעבר עכבר", Subs = new[] {
            new SettingsSub { Id = "design.color", Cat = "design", Title = "צבע הדגשה", Blurb = "כפתורים, בחירה, זוהר והדגשת אייקון בעת מעבר עכבר" },
            new SettingsSub { Id = "design.size", Cat = "design", Title = "גודל ותצוגה", Blurb = "״כמו שולחן העבודה״ מתאים את עצמו לגודל ולרווחים של האייקונים של Windows (גם אחרי Ctrl+גלגלת)." },
            new SettingsSub { Id = "design.cursor", Cat = "design", Title = "סמן עכבר", Blurb = "סמן עכבר אופציונלי עם תנועה חלקה. כבוי כברירת מחדל. DeskPods מפעיל ועוצר את Glide בעצמו, בלי הפעלה אוטומטית של Glide ובלי עדכונים של Glide." }
        }},
        new SettingsCat { Id = "appear", Title = "נראות", Glyph = "\uE7F4", Tip = "כל הגדרות האנימציה, מחולקות לפי קטגוריות", Subs = new[] {
            new SettingsSub { Id = "appear.hover", Cat = "appear", Title = "ריחוף", Blurb = "מתג ראשי לכל אנימציות הריחוף (בתוך תיקיות, על התיקיות ועל אייקוני שולחן העבודה)" },
            new SettingsSub { Id = "appear.open", Cat = "appear", Title = "פתיחה וסגירה", Blurb = "אנימציית פתיחה וסגירה של תיקייה" },
            new SettingsSub { Id = "appear.drag", Cat = "appear", Title = "גרירה", Blurb = "אנימציית גרירה" },
            new SettingsSub { Id = "appear.rate", Cat = "appear", Title = "קצב וביצועים", Blurb = "קצב רענון וביצועים" }
        }},
        new SettingsCat { Id = "desk", Title = "שולחן עבודה", Glyph = "\uE80F", Tip = "שולחן העבודה, התיקיות וההתנהגות של התוכנה", Subs = new[] {
            new SettingsSub { Id = "desk.lang", Cat = "desk", Title = "שפה", Blurb = "שפת התוכנה. אוטומטי בוחר לפי שפת התצוגה של Windows." },
            new SettingsSub { Id = "desk.host", Cat = "desk", Title = "מארח ולחיצה", Blurb = "שולחן העבודה, התיקיות וההתנהגות של התוכנה" },
            new SettingsSub { Id = "desk.win", Cat = "desk", Title = "תיקיות Windows", Blurb = "תיקייה רגילה נפתחת בסייר הקבצים. קליק ימני עליה ← ״הפוך לתיקיית אפליקציות״ הופך אותה לתיקייה של התוכנה, ומתפריט התיקייה אפשר להחזיר אותה לתיקייה רגילה." },
            new SettingsSub { Id = "desk.autofile", Cat = "desk", Title = "סידור אוטומטי", Blurb = "קבצים חדשים שנוחתים על שולחן העבודה יכולים לעבור לבד לתיקייה שבחרת. כבוי כברירת מחדל. פריטים שכבר על שולחן העבודה לא זזים." },
            new SettingsSub { Id = "desk.daynight", Cat = "desk", Title = "מצב יום ולילה", Blurb = "כבוי משאיר את המראה הכהה הנוכחי. אפשר לעקוב אחרי מצב בהיר / כהה של Windows, או לקבוע שעות ליום וללילה." }
        }},
        new SettingsCat { Id = "sys", Title = "מערכת", Glyph = "\uE713", Tip = "כל שינוי נשמר ומוחל מיד", Subs = new[] {
            new SettingsSub { Id = "sys.backup", Cat = "sys", Title = "גיבוי", Blurb = "ייצוא וייבוא של כל ההגדרות לקובץ גיבוי אחד." },
            new SettingsSub { Id = "sys.updates", Cat = "sys", Title = "עדכונים", Blurb = "הגרסה המותקנת ואיך מגיעים עדכונים" },
            new SettingsSub { Id = "sys.reset", Cat = "sys", Title = "איפוס", Blurb = "איפוס הגדרות לברירת מחדל" }
        }},
        new SettingsCat { Id = "games", Title = "משחקים", Glyph = "\uE7FC", Tip = "תיקיית המשחקים: הפעלה, חלון פרטים, הוספה והסתרה של משחקים", Subs = new[] {
            new SettingsSub { Id = "games.mode", Cat = "games", Title = "מצב משחק", Blurb = "כשמשחק פתוח, DeskPods עובר למצב קל בלי שום אפקטים: בלי אנימציות, בלי זכוכית מטושטשת ובלי עבודה ברקע. הסמלים והתיקיות נשארים על שולחן העבודה. אפשר להדליק ולכבות מתי שרוצים, וזה חל מיד." },
            new SettingsSub { Id = "games.folder", Cat = "games", Title = "תיקיית משחקים", Hint = "תיקיית המשחקים האוטומטית", Blurb = "תיקיית המשחקים: הפעלה, חלון פרטים, הוספה והסתרה של משחקים" },
            new SettingsSub { Id = "games.list", Cat = "games", Title = "רשימת משחקים", Blurb = "כבה משחק כדי להסתיר אותו מהתיקייה, או הוסף משחק ש-DeskPods לא מצא לבד. הבחירות נשמרות גם אחרי סריקה, ונמחקות כשמכבים את תיקיית המשחקים." }
        }},
        new SettingsCat { Id = "modules", Title = "מודולים", Glyph = "\uE74C", Tip = "כל תכונה של DeskPods היא מודול שאפשר לכבות, למחוק ולהתקין שוב", Subs = new[] {
            new SettingsSub { Id = "modules.main", Cat = "modules", Title = "מודולים", Blurb = "כל תכונה של DeskPods היא מודול שאפשר לכבות, למחוק ולהתקין שוב" }
        }},
        new SettingsCat { Id = "about", Title = "אודות", Glyph = "\uE946", Tip = AboutInfo.KeyBlurb, Subs = new[] {
            new SettingsSub { Id = "about.main", Cat = "about", Title = "סקירה", Blurb = AboutInfo.KeyBlurb }
        }}
    };

    static List<SettingsSub> flat;
    public static List<SettingsSub> All()
    {
        if (flat != null) return flat;
        flat = new List<SettingsSub>();
        foreach (var c in Cats) foreach (var s in c.Subs) flat.Add(s);
        return flat;
    }
    public static SettingsSub At(int i) { var a = All(); if (i < 0 || i >= a.Count) return null; return a[i]; }
    public static int IndexOf(string id)
    {
        var a = All();
        for (int i = 0; i < a.Count; i++) if (a[i].Id == id) return i;
        return -1;
    }
    public static string CatOf(int page) { var s = At(page); return s == null ? "" : s.Cat; }
    public static int FirstOf(string cat)
    {
        var a = All();
        for (int i = 0; i < a.Count; i++) if (a[i].Cat == cat) return i;
        return -1;
    }
    public static string Badge(SettingsSub s)
    {
        if (s == null) return "";
        string cat = "";
        foreach (var c in Cats) if (c.Id == s.Cat) cat = L.T(c.Title);
        string sub = L.T(s.Title);
        if (cat.Length == 0) return sub;
        return cat + " · " + sub;
    }
}

partial class ManagerWindow
{
    Border appSide;
    ColumnDefinition appSideCol;
    readonly HashSet<string> openCats = new HashSet<string>();
    bool openCatsReady;
    ScrollViewer settingsNavScroll;
    int builtSettingsPage = -1;
    readonly HashSet<string> animOpen = new HashSet<string>();
    readonly HashSet<string> animClose = new HashSet<string>();
    string animPrimary;
    string lastCatAnim = "";
    int lastCatAnimMs, lastCatAnimRate;
    double lastCatFrom, lastCatTo;
    readonly List<double> lastCatHeights = new List<double>();
    int clientAreaOverride = -1;
    bool lastWinAnim = true;
    string backFolderId;
    bool backShowAll;
    string backWidget;
    bool backReady;
    string starterShotFolder = "", starterInstFolder = "";

    double SettingsScrollGet(int page)
    {
        if (page < 0 || page >= settingsScroll.Count) return 0;
        return settingsScroll[page];
    }
    void SettingsScrollSet(int page, double y)
    {
        if (page < 0) return;
        while (settingsScroll.Count <= page) settingsScroll.Add(0);
        settingsScroll[page] = y;
    }

    void SyncAppNav()
    {
        if (appSide == null) return;
        if (showSettings)
        {
            appSide.Visibility = Visibility.Collapsed;
            if (appSideCol != null) appSideCol.Width = new GridLength(0);
        }
        else
        {
            appSide.Visibility = Visibility.Visible;
            if (appSideCol != null) appSideCol.Width = new GridLength(290);
        }
    }

    void CaptureBack()
    {
        if (showSettings && backReady) return;
        backFolderId = cur != null ? cur.id : null;
        backShowAll = cur == null && showAll;
        backWidget = (cur == null && !showAll) ? widgetPage : null;
        backReady = true;
    }

    public void LeaveSettings()
    {
        if (!showSettings) return;
        if (!ConfirmLeave()) return;
        showSettings = false;
        settingsQuery = "";
        settingsSearchOpen = false;
        pendingJumpTitle = null;
        pendingJumpDesc = null;
        string folder = backFolderId;
        bool all = backShowAll;
        string widget = backWidget;
        backFolderId = null; backShowAll = false; backWidget = null; backReady = false;
        cur = null; showAll = false; widgetPage = null;
        if (!string.IsNullOrEmpty(widget)) { widgetPage = widget; BuildSide(); BuildMain(); return; }
        if (all) { showAll = true; BuildSide(); BuildMain(); return; }
        if (!string.IsNullOrEmpty(folder))
        {
            foreach (var f in folders) if (f != null && f.id == folder) { cur = f; break; }
        }
        if (cur == null && folders.Count > 0) cur = folders[0];
        BuildSide(); BuildMain();
    }

    void EnsureOpenCats()
    {
        if (openCatsReady) return;
        openCatsReady = true;
        string c = SettingsCatalog.CatOf(settingsPage);
        if (c.Length > 0) openCats.Add(c);
    }
    void OpenCategoryForPage(int page)
    {
        string c = SettingsCatalog.CatOf(page);
        if (c.Length > 0) openCats.Add(c);
        openCatsReady = true;
    }
    string CurrentSubId()
    {
        var s = SettingsCatalog.At(settingsPage);
        return s == null ? "design.color" : s.Id;
    }
    void RememberAllTabs()
    {
        settingsTabTitles.Clear();
        var all = SettingsCatalog.All();
        for (int i = 0; i < all.Count; i++) RememberSettingsTab(i, SettingsCatalog.Badge(all[i]));
    }

    void ToggleCategory(string id)
    {
        bool opening = !openCats.Contains(id);
        animPrimary = id;
        animOpen.Clear();
        animClose.Clear();
        if (opening)
        {
            var was = new List<string>();
            foreach (var c in openCats) was.Add(c);
            openCats.Clear();
            openCats.Add(id);
            animOpen.Add(id);
            for (int i = 0; i < was.Count; i++) if (was[i] != id) animClose.Add(was[i]);
            if (SettingsCatalog.CatOf(settingsPage) != id)
            {
                int first = SettingsCatalog.FirstOf(id);
                if (first >= 0 && first != settingsPage)
                {
                    if (paneScroll != null) SettingsScrollSet(settingsPage, paneScroll.VerticalOffset);
                    settingsPage = first;
                    SettingsScrollSet(first, 0);
                }
            }
        }
        else
        {
            openCats.Remove(id);
            animClose.Add(id);
        }
        BuildSettings(false);
    }

    void RenderSettings()
    {
        InvalidateSettingsIndex();
        EnsureOpenCats();
        var sub = SettingsCatalog.At(settingsPage);
        if (sub == null) { settingsPage = 0; sub = SettingsCatalog.At(0); }
        double keep;
        if (paneScroll != null && builtSettingsPage == settingsPage) { keep = paneScroll.VerticalOffset; SettingsScrollSet(settingsPage, keep); }
        else keep = SettingsScrollGet(settingsPage);
        double navKeep = settingsNavScroll == null ? 0 : settingsNavScroll.VerticalOffset;
        bool revealing = !string.IsNullOrEmpty(pendingJumpTitle);

        var outer = new Grid();
        outer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(300) });
        outer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var nav = new Border { Tag = "settings-tree", Background = new SolidColorBrush(Color.FromArgb(0x30, 0, 0, 0)), BorderBrush = new SolidColorBrush(W(0x12)), BorderThickness = new Thickness(1, 0, 0, 0) };
        var np = new StackPanel { Margin = new Thickness(14, 16, 14, 16) };
        np.Children.Add(MakeSettingsBack());
        np.Children.Add(MakeSettingsTitleRow());
        var ns = UI.Lbl(L.T("כל שינוי נשמר ומוחל מיד"), 12, false, 0.5); ns.Margin = new Thickness(6, 0, 0, 8); np.Children.Add(ns);
        np.Children.Add(MakeSettingsSearchPanel());
        foreach (var cat in SettingsCatalog.Cats) np.Children.Add(MakeCatBlock(cat));
        animOpen.Clear();
        animClose.Clear();
        var navSv = new ScrollViewer { Tag = "settings-nav-scroll", Focusable = false, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = np };
        QuietScroll(navSv);
        settingsNavScroll = navSv;
        nav.Child = navSv;
        outer.Children.Add(nav);

        var sp = new StackPanel { Margin = new Thickness(34, 26, 34, 30) };
        var t = UI.Lbl(L.T(sub.Title), 24, true, 1); t.Margin = new Thickness(6, 0, 0, 2); sp.Children.Add(t);
        if (!string.IsNullOrEmpty(sub.Blurb))
        {
            var subL = UI.Lbl(L.T(sub.Blurb), 12.5, false, 0.55); subL.Margin = new Thickness(6, 0, 0, 10); sp.Children.Add(subL);
        }
        var body = new StackPanel { Tag = "settings-body" };
        settingsBodyHost = body;
        FillSettingsBody(body);
        sp.Children.Add(body);
        ApplySettingsFilter();

        var sv = new ScrollViewer { Tag = "settings-scroll", Focusable = false, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = sp };
        QuietScroll(sv);
        paneScroll = sv;
        builtSettingsPage = settingsPage;
        NotePage("settings:" + settingsPage);
        ScheduleSettingReveal(sv);
        if (!revealing) { RestoreOffset(sv, keep); HoldBring(); }
        RestoreOffset(navSv, navKeep);
        paneBorder = new Border { Child = sv };
        Grid.SetColumn(paneBorder, 1); outer.Children.Add(paneBorder);
        mainHost.Child = outer;
    }

    Button MakeSettingsBack()
    {
        var btn = new Button
        {
            Tag = "settings-back", Cursor = Cursors.Hand, Background = new SolidColorBrush(Color.FromArgb(0x18, 255, 255, 255)),
            BorderThickness = new Thickness(0), Padding = new Thickness(8, 8, 10, 8), HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left
        };
        var shell = new FrameworkElementFactory(typeof(Border));
        shell.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
        shell.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
        shell.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        shell.AppendChild(presenter);
        btn.Template = new ControlTemplate(typeof(Button)) { VisualTree = shell };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var icon = new TextBlock
        {
            Text = "\uE72B", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 16,
            Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Tag = "settings-back-icon",
            FlowDirection = FlowDirection.LeftToRight
        };
        if (L.IsRtl)
        {
            icon.RenderTransformOrigin = new Point(0.5, 0.5);
            icon.RenderTransform = new ScaleTransform(-1, 1);
        }
        icon.Margin = new Thickness(L.IsRtl ? 8 : 0, 0, L.IsRtl ? 0 : 8, 0);
        var lab = UI.Lbl(L.T("חזרה"), 15, true, 1); lab.Tag = "settings-back-label"; lab.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(icon); row.Children.Add(lab);
        btn.Content = row;
        btn.Click += (s, e) => LeaveSettings();
        return btn;
    }

    FrameworkElement MakeCatBlock(SettingsCat cat)
    {
        bool open = openCats.Contains(cat.Id);
        bool here = SettingsCatalog.CatOf(settingsPage) == cat.Id;
        Color acc = Accent;
        var box = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
        var head = new Border
        {
            Tag = (open ? "settings-cat-open:" : "settings-cat:") + cat.Id,
            CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 9, 10, 9), Cursor = Cursors.Hand,
            Background = new SolidColorBrush(here ? Color.FromArgb(0x28, acc.R, acc.G, acc.B) : W(0x0A)),
            BorderBrush = new SolidColorBrush(here ? Color.FromArgb(0x70, acc.R, acc.G, acc.B) : W(0x10)),
            BorderThickness = new Thickness(1)
        };
        if (!string.IsNullOrEmpty(cat.Tip)) head.ToolTip = L.T(cat.Tip);
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bool openingAnim = animOpen.Contains(cat.Id);
        bool closingAnim = animClose.Contains(cat.Id);
        bool animating = openingAnim || closingAnim;
        double closedAngle = L.IsRtl ? 90 : -90;
        double chevAngle = open ? 0 : closedAngle;
        if (animating) chevAngle = openingAnim ? closedAngle : 0;
        var chevRot = new RotateTransform(chevAngle);
        var chev = new TextBlock
        {
            Text = "\uE70D",
            FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromArgb(0xCC, 255, 255, 255)),
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(L.IsRtl ? 8 : 0, 0, L.IsRtl ? 0 : 8, 0),
            FlowDirection = FlowDirection.LeftToRight, Tag = "settings-chevron:" + cat.Id,
            RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = chevRot
        };
        var title = UI.Lbl(L.T(cat.Title), 15, true, 1); title.VerticalAlignment = VerticalAlignment.Center;
        g.Children.Add(chev);
        Grid.SetColumn(title, 1); g.Children.Add(title);
        if (cat.Id == "games")
        {
            GamesNavToggle = Toggle(st.gamesFolder, SetGamesOn);
            GamesNavToggle.Tag = "games-nav-toggle";
            GamesNavToggle.VerticalAlignment = VerticalAlignment.Center;
            GamesNavToggle.MouseLeftButtonUp += (s, e) => { e.Handled = true; };
            Grid.SetColumn(GamesNavToggle, 2); g.Children.Add(GamesNavToggle);
        }
        else
        {
            var glyph = new TextBlock
            {
                Text = cat.Glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 16,
                Foreground = new SolidColorBrush(here ? acc : Color.FromArgb(0xCC, 255, 255, 255)),
                VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight
            };
            Grid.SetColumn(glyph, 2); g.Children.Add(glyph);
        }
        head.Child = g;
        string cid = cat.Id;
        head.MouseLeftButtonUp += (s, e) => { e.Handled = true; ToggleCategory(cid); };
        box.Children.Add(head);
        if (open || animating)
        {
            var subs = new StackPanel();
            foreach (var sub in cat.Subs) subs.Children.Add(MakeSubRow(sub));
            var clip = new Border { ClipToBounds = true, Child = subs, Tag = "settings-cat-body:" + cat.Id };
            box.Children.Add(clip);
            if (animating) PlayCatAnim(clip, chevRot, openingAnim, cat.Id, closedAngle);
        }
        return box;
    }

    bool ClientAreaAnimationOn()
    {
        if (clientAreaOverride == 0) return false;
        if (clientAreaOverride == 1) return true;
        try { return SystemParameters.ClientAreaAnimation; } catch { return true; }
    }

    int CatAnimMs()
    {
        if (Motion.Dormant) return 1;
        if (!st.animations) return 1;
        // Sidebar rows still slide when DeskPods animations are on, even if Windows visual effects are off.
        lastWinAnim = ClientAreaAnimationOn();
        return 280;
    }

    void PlayCatAnim(Border clip, RotateTransform chev, bool opening, string id, double closedAngle)
    {
        int ms = CatAnimMs();
        bool primary = id == animPrimary;
        if (primary)
        {
            lastCatAnim = (opening ? "open:" : "close:") + id;
            lastCatAnimMs = ms;
            lastCatFrom = 0; lastCatTo = 0;
            lastCatHeights.Clear();
            try { lastCatAnimRate = Motion.RateFor(null); } catch { lastCatAnimRate = 60; }
        }
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var dur = TimeSpan.FromMilliseconds(ms);
        if (chev != null) chev.BeginAnimation(RotateTransform.AngleProperty, Motion.P(new DoubleAnimation(opening ? 0 : closedAngle, dur) { EasingFunction = ease }));
        if (opening) { clip.MaxHeight = 0; clip.Opacity = 0; clip.Visibility = Visibility.Visible; }
        else clip.Opacity = 1;
        bool started = false;
        EventHandler onLayout = null;
        Action<bool> start = delegate(bool force)
        {
            if (started || clip == null) return;
            double width = clip.ActualWidth;
            var parent = clip.Parent as FrameworkElement;
            if (width < 8 && parent != null) width = parent.ActualWidth;
            if (width < 8 && !force) return;
            if (width < 8) width = 240;
            started = true;
            if (onLayout != null) clip.LayoutUpdated -= onLayout;
            double h = CatBodyHeight(clip, width);
            if (primary) { lastCatFrom = opening ? 0 : h; lastCatTo = opening ? h : 0; }
            DoubleAnimation a;
            if (opening)
            {
                clip.MaxHeight = 0; clip.Opacity = 0;
                a = Motion.P(new DoubleAnimation(0, h, dur) { EasingFunction = ease });
                a.Completed += delegate { try { clip.BeginAnimation(FrameworkElement.MaxHeightProperty, null); clip.MaxHeight = double.PositiveInfinity; clip.Opacity = 1; } catch { } };
                clip.BeginAnimation(UIElement.OpacityProperty, Motion.P(new DoubleAnimation(0, 1, dur)));
            }
            else
            {
                a = Motion.P(new DoubleAnimation(h, 0, dur) { EasingFunction = ease });
                a.Completed += delegate { try { clip.Visibility = Visibility.Collapsed; } catch { } };
                clip.BeginAnimation(UIElement.OpacityProperty, Motion.P(new DoubleAnimation(1, 0, dur)));
            }
            if (primary) a.CurrentTimeInvalidated += delegate
            {
                try { if (lastCatHeights.Count < 16 && !double.IsNaN(clip.MaxHeight) && !double.IsInfinity(clip.MaxHeight)) lastCatHeights.Add(clip.MaxHeight); } catch { }
            };
            clip.BeginAnimation(FrameworkElement.MaxHeightProperty, a);
        };
        onLayout = delegate { start(false); };
        clip.Loaded += delegate { start(false); };
        clip.LayoutUpdated += onLayout;
        if (clip.IsLoaded) start(false);
        clip.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate { start(false); }));
        clip.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { start(true); }));
    }

    double CatBodyHeight(Border clip, double width)
    {
        clip.BeginAnimation(FrameworkElement.MaxHeightProperty, null);
        var child = clip.Child as FrameworkElement;
        double h = 0;
        if (child != null)
        {
            child.Measure(new Size(Math.Max(100, width), double.PositiveInfinity));
            h = child.DesiredSize.Height + clip.Padding.Top + clip.Padding.Bottom;
        }
        if (h < 8)
        {
            clip.MaxHeight = double.PositiveInfinity;
            clip.Measure(new Size(Math.Max(100, width), double.PositiveInfinity));
            h = clip.DesiredSize.Height;
        }
        return Math.Max(8, h);
    }

    void RestoreOffset(ScrollViewer sv, double y) { KeepScroll(sv, y); }

    FrameworkElement MakeSettingsTitleRow()
    {
        var row = new Grid { Tag = "settings-title-row", Margin = new Thickness(6, 6, 0, 2) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var nt = UI.Lbl(L.T("הגדרות"), 26, true, 1);
        nt.Tag = "settings-title";
        nt.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(nt);
        var icon = new TextBlock
        {
            Text = "\uE721", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 16, Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            FlowDirection = FlowDirection.LeftToRight, IsHitTestVisible = false
        };
        var btn = new Border
        {
            Tag = "settings-search-btn", Width = 36, Height = 36, CornerRadius = new CornerRadius(12),
            Cursor = Cursors.Hand, Margin = new Thickness(8, 0, 0, 0), ToolTip = L.T("חיפוש בהגדרות…"),
            VerticalAlignment = VerticalAlignment.Center, Child = icon
        };
        settingsSearchButton = btn;
        PaintSettingsSearchButton();
        btn.MouseLeftButtonUp += (s, e) => { e.Handled = true; ToggleSettingsSearch(); };
        Grid.SetColumn(btn, 1);
        row.Children.Add(btn);
        return row;
    }

    FrameworkElement MakeSettingsSearchPanel()
    {
        var panel = new StackPanel
        {
            Tag = "settings-search-panel",
            Margin = new Thickness(0, 0, 0, 8),
            Visibility = settingsSearchOpen ? Visibility.Visible : Visibility.Collapsed
        };
        settingsSearchPanel = panel;
        var bar = MakeSearchBar("settings", L.T("חיפוש בהגדרות…"), settingsQuery, OnSettingsQuery);
        bar.Margin = new Thickness(0, 4, 0, 4);
        panel.Children.Add(bar);
        settingsResultsHost = new StackPanel { Tag = "search-results:settings", Visibility = Visibility.Collapsed };
        var sv = new ScrollViewer
        {
            Tag = "settings-search-results", MaxHeight = 280, Focusable = false,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = settingsResultsHost
        };
        panel.Children.Add(sv);
        return panel;
    }

    FrameworkElement MakeSubRow(SettingsSub sub)
    {
        int page = SettingsCatalog.IndexOf(sub.Id);
        bool on = settingsPage == page;
        Color acc = Accent;
        var b = new Border
        {
            Tag = (on ? "settings-sub-on:" : "settings-sub:") + sub.Id,
            CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(L.IsRtl ? 0 : 22, 0, L.IsRtl ? 22 : 0, 4), Cursor = Cursors.Hand,
            Background = new SolidColorBrush(on ? Color.FromArgb(0x3A, acc.R, acc.G, acc.B) : Colors.Transparent),
            BorderBrush = new SolidColorBrush(on ? Color.FromArgb(0xB0, acc.R, acc.G, acc.B) : Colors.Transparent),
            BorderThickness = new Thickness(1)
        };
        var stack = new StackPanel();
        stack.Children.Add(UI.Lbl(L.T(sub.Title), 13.5, true, on ? 1 : 0.88));
        if (!string.IsNullOrEmpty(sub.Hint))
        {
            var h = UI.Lbl(L.T(sub.Hint), 11, false, 0.5); h.Margin = new Thickness(0, 1, 0, 0); stack.Children.Add(h);
        }
        b.Child = stack;
        int p = page;
        b.MouseLeftButtonUp += (s, e) =>
        {
            e.Handled = true;
            if (settingsPage == p) return;
            if (paneScroll != null) SettingsScrollSet(settingsPage, paneScroll.VerticalOffset);
            settingsPage = p; SettingsScrollSet(p, 0); OpenCategoryForPage(p); BuildSettings(false);
        };
        return b;
    }

    void AddSysNote(StackPanel sp)
    {
        if (sysNote.Length == 0) return;
        var n = UI.Lbl(sysNote, 12.5, false, 0.7); n.Margin = new Thickness(6, 0, 0, 12); sp.Children.Add(n);
    }
    void AddSettingsWelcome(StackPanel sp)
    {
        var wlb = UI.Btn(rd, L.T("פתח מסך פתיחה"), Color.FromArgb(0x2E, 255, 255, 255), Colors.White); wlb.Padding = new Thickness(18, 8, 18, 8);
        wlb.Tag = "welcome-open"; welcomeBtn = wlb;
        wlb.Click += (s, e) => OpenWelcome();
        var wlc = Card(SRow(L.T("מסך פתיחה"), L.T("הצג שוב את מסך הפתיחה: הסבר קצר על DeskPods, שפה, צבע הדגשה ועדכונים אוטומטיים."), wlb, true));
        wlc.Margin = new Thickness(0, 10, 0, 6); sp.Children.Add(wlc);
    }

    void FillDesignColor(StackPanel sp)
    {
        sp.Children.Add(Card(SRow(L.T("צבע הדגשה"), L.T("כפתורים, בחירה, זוהר והדגשת אייקון בעת מעבר עכבר"), Swatches(), true)));
    }
    void FillDesignSize(StackPanel sp)
    {
        string[] wsKeys = { "match", "small", "medium", "large", "custom" };
        int wsSel = Math.Max(0, Array.IndexOf(wsKeys, string.IsNullOrEmpty(st.widgetSize) ? "match" : st.widgetSize));
        string[] posKeys = { "mouse", "center", "folder" };
        int posSel = Math.Max(0, Array.IndexOf(posKeys, string.IsNullOrEmpty(st.position) ? "center" : st.position));
        int[] colOpts = { 0, 2, 3, 4, 5 };
        var rows = new List<FrameworkElement>();
        rows.Add(SRow(L.T("גודל התיקיות על שולחן העבודה"), L.T("״כמו שולחן העבודה״ מתאים את עצמו לגודל ולרווחים של האייקונים של Windows (גם אחרי Ctrl+גלגלת)."),
            Segmented(new[] { L.T("כמו שולחן העבודה"), L.T("קטן"), L.T("בינוני"), L.T("גדול"), L.T("מותאם") }, wsSel, i => { st.widgetSize = wsKeys[i]; SaveSt(); BuildMain(); }, "setting-widget-size"), false));
        if (wsSel == 4) rows.Add(SliderRow(L.T("גודל מותאם"), L.T("בפיקסלים"), 24, 160, st.widgetCustom <= 0 ? 56 : st.widgetCustom, v => v + "px", v => { st.widgetCustom = v; SaveSt(); }, false));
        rows.Add(SRow(L.T("הצג שמות אפליקציות"), L.T("בתוך חלונית התיקייה"), Toggle(st.showNames, v => { st.showNames = v; SaveSt(); }), false));
        rows.Add(SRow(L.T("מספר עמודות"), L.T("אוטומטי: 3 עמודות, ו-4 כשיש יותר מ-9 אפליקציות"), Segmented(new[] { L.T("אוטומטי"), "2", "3", "4", "5" }, Math.Max(0, Array.IndexOf(colOpts, st.columns)), i => { st.columns = colOpts[i]; SaveSt(); }), false));
        rows.Add(SliderRow(L.T("גודל אייקונים בתיקייה"), null, 48, 128, Math.Max(48, Math.Min(128, st.iconSize)), v => v + "px", v => { st.iconSize = v; SaveSt(); }, false));
        rows.Add(SRow(L.T("מיקום פתיחה"), null, Segmented(new[] { L.T("ליד העכבר"), L.T("מרכז המסך"), L.T("ליד התיקייה") }, posSel, i => { st.position = posKeys[i]; SaveSt(); }), true));
        sp.Children.Add(Card(rows.ToArray()));
    }
    void FillDeskLang(StackPanel sp) { sp.Children.Add(Card(LangRow())); }
    void FillDeskHost(StackPanel sp)
    {
        if (!st.hostMode && folders.Count == 0)
        {
            var tipTb = UI.Lbl(L.T("טיפ להתחלה: צור את התיקייה הראשונה שלך והפעל את ״מצב מארח״ כדי שהתיקיות יופיעו על שולחן העבודה."), 13, false, 0.95); tipTb.TextWrapping = TextWrapping.Wrap;
            sp.Children.Add(new Border { Background = new SolidColorBrush(Color.FromArgb(0x38, Accent.R, Accent.G, Accent.B)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x90, Accent.R, Accent.G, Accent.B)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(16, 11, 16, 11), Margin = new Thickness(0, 4, 0, 14), Child = tipTb });
        }
        sp.Children.Add(Sec(L.T("שולחן עבודה, תיקיות והתנהגות")));
        var rows = new List<FrameworkElement>();
        rows.Add(SRow(L.T("פתיחה בלחיצה אחת"), L.T("הגדרת Windows עצמה (אפשרויות תיקייה ← לחיצה אחת לפתיחת פריט). חלה על כל האייקונים בשולחן העבודה ובסייר הקבצים. כיבוי מחזיר בדיוק את המצב שהיה לפני."), Toggle(!Native.IsDoubleClick(), SetSingleClick), false));
        rows.Add(SRow(L.T("מצב מארח (תוכנה קטנה ברקע)"), L.T("מציגה כל תיקייה כווידג׳ט על שולחן העבודה: לחיצה אחת פותחת מיד ואפשר לגרור אליה קבצים. כיבוי סוגר אותה."), Toggle(st.hostMode, SetHost), false));
        rows.Add(SRow(L.T("השתלטות על שולחן העבודה") + (st.hostMode ? "" : L.T(" (דורש מצב מארח)")), L.T("כל האייקונים בשולחן העבודה מוצגים על ידי התוכנה ומתנהגים כמו התיקיות (לחיצה אחת, ריחוף, גרירה, תפריט מותאם). האייקונים של Windows מוסתרים באופן הפיך וחוזרים מיד בכיבוי, סגירה או קריסה. למקרה חירום: ״DeskPods RESTORE desktop.bat״ בתיקיית התוכנה."),
            Toggle(st.hostMode && st.takeover, v => { if (!st.hostMode) { sysNote = L.T("השתלטות על שולחן העבודה זמינה רק כשמצב מארח פעיל."); BuildMain(); return; } st.takeover = v; SaveSt(); }), false));
        rows.Add(SRow(L.T("הפעלה עם Windows"), L.T("התוכנה עולה אוטומטית כשנכנסים ל-Windows (רק במצב מארח)"), Toggle(st.autostart && Fx.AutostartOn(), v => { st.autostart = v; SaveSt(); try { Fx.SetAutostart(v && st.hostMode); } catch (Exception ex) { sysNote = L.T("שגיאה: ") + ex.Message; } BuildMain(); }), true));
        sp.Children.Add(Card(rows.ToArray()));
        AddSysNote(sp);
    }
    void FillDeskWin(StackPanel sp)
    {
        var rows = new List<FrameworkElement>();
        var wb = UI.Btn(rd, L.T("＋  תיקיית Windows חדשה"), Color.FromArgb(0x2E, 255, 255, 255), Colors.White); wb.Padding = new Thickness(18, 8, 18, 8);
        wb.Click += (s, e) => { Ipc.NewWinFolder(); sysNote = L.T("נוצרה תיקיית Windows חדשה בשולחן העבודה (") + Store.Desktop + ")."; BuildMain(); };
        rows.Add(SRow(L.T("תיקיות Windows רגילות"), L.T("תיקייה רגילה נפתחת בסייר הקבצים. קליק ימני עליה ← ״הפוך לתיקיית אפליקציות״ הופך אותה לתיקייה של התוכנה, ומתפריט התיקייה אפשר להחזיר אותה לתיקייה רגילה."), wb, false));
        var ob = UI.Btn(rd, L.T("פתח בסייר"), Color.FromArgb(0x2E, 255, 255, 255), Colors.White); ob.Padding = new Thickness(18, 8, 18, 8);
        ob.Click += (s, e) => { try { Process.Start("explorer.exe", "\"" + Store.Desktop + "\""); } catch { } };
        rows.Add(SRow(L.T("התיקיות אמיתיות"), L.T("כל תיקיית אפליקציות היא תיקייה אמיתית בתוך ") + Store.Desktop + L.T(" עם הקבצים והקיצורים עצמם. גרירה פנימה מעבירה את הקובץ לתיקייה, ״הסר מהתיקייה״ מחזיר אותו לשולחן העבודה, ומחיקה הולכת לסל המיחזור."), ob, true));
        sp.Children.Add(Card(rows.ToArray()));
        AddSysNote(sp);
    }
    void FillSysBackup(StackPanel sp)
    {
        sp.Children.Add(Sec(L.T("גיבוי")));
        sp.Children.Add(Card(BackupRow()));
    }
    void FillSysUpdates(StackPanel sp)
    {
        sp.Children.Add(Sec(L.T("עדכונים")));
        sp.Children.Add(UpdatesCard());
    }
    void FillSysReset(StackPanel sp)
    {
        var rb = UI.Btn(rd, L.T("איפוס הגדרות לברירת מחדל"), Color.FromArgb(0x40, 0xFF, 0x45, 0x3A), Colors.White); rb.Padding = new Thickness(22, 10, 22, 10);
        rb.HorizontalAlignment = HorizontalAlignment.Center; rb.Margin = new Thickness(0, 4, 0, 10);
        rb.Click += (s, e) =>
        {
            int r = Dlg.Show(this, L.T("איפוס הגדרות"), L.T("להחזיר את כל הגדרות התצוגה והאנימציה לברירת המחדל?\nהתיקיות, האפליקציות שבהן, מצב המארח וההשתלטות על שולחן העבודה לא ישתנו."), new[] { L.T("אפס"), L.T("ביטול") }, -1, 0);
            if (r != 0) return;
            st = Fx.ResetVisual(st); Motion.Apply(st); SaveSt(); sysNote = L.T("הגדרות התצוגה והאנימציה אופסו לברירת המחדל."); BuildSide(); BuildMain();
        };
        sp.Children.Add(rb);
        var ub = UI.Btn(rd, L.T("אפס והסר"), Color.FromArgb(0x40, 0xFF, 0x45, 0x3A), Colors.White); ub.Padding = new Thickness(18, 8, 18, 8);
        ub.Click += (s, e) =>
        {
            int r = Dlg.Show(this, L.T("איפוס Windows והסרה נקייה"), L.T("הפעולה תחזיר את אייקוני שולחן העבודה של Windows, תחזיר את מצב הלחיצה המקורי (כפולה / אחת), תסיר את ההפעלה האוטומטית ותסגור את DeskPods.\nשום קובץ או תיקייה לא יימחקו, והתיקיות שלך יישארו בשולחן העבודה.\nלהמשיך?"), new[] { L.T("אפס והסר"), L.T("ביטול") }, -1, 0);
            if (r != 0) return;
            try { Process.Start(new ProcessStartInfo(Store.Exe, "--uninstall") { UseShellExecute = false }); }
            catch (Exception ex) { sysNote = L.T("שגיאה: ") + ex.Message; BuildMain(); return; }
            var qt = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(8) }; qt.Tick += (s2, e2) => Environment.Exit(0); qt.Start();
        };
        sp.Children.Add(Card(SRow(L.T("איפוס Windows והסרה נקייה"), L.T("מחזיר את אייקוני שולחן העבודה ואת מצב הלחיצה של Windows, מסיר את ההפעלה האוטומטית ועוצר את התוכנה. שום קובץ או תיקייה לא נמחקים."), ub, true)));
        AddSysNote(sp);
    }
    void FillAppearHover(StackPanel sp)
    {
        sp.Children.Add(Sec(L.T("אנימציות מעבר עכבר")));
        string[] hvKeys = { "bounce", "glow", "subtle", "off" };
        int hvSel = Math.Max(0, Array.IndexOf(hvKeys, string.IsNullOrEmpty(st.hoverStyle) ? "bounce" : st.hoverStyle));
        sp.Children.Add(Card(
            SRow(L.T("אנימציות מעבר עכבר"), L.T("מתג ראשי לכל אנימציות הריחוף (בתוך תיקיות, על התיקיות ועל אייקוני שולחן העבודה)"), Toggle(st.hoverOn, v => { st.hoverOn = v; SaveSt(); }), false),
            SRow(L.T("סגנון"), L.T("קפיצה: הגדלה קפיצית עם זוהר  ·  זוהר: הילה צבעונית והגדלה קלה  ·  עדין: הגדלה קטנה ושקטה  ·  כבוי: רק הדגשה"), Segmented(new[] { L.T("קפיצה"), L.T("זוהר"), L.T("עדין"), L.T("כבוי") }, hvSel, i => { st.hoverStyle = hvKeys[i]; SaveSt(); }), false),
            SRow(L.T("ריחוף בתוך תיקיות"), L.T("האפליקציות שבחלונית התיקייה הפתוחה"), Toggle(st.hoverInFolders, v => { st.hoverInFolders = v; SaveSt(); }), false),
            SRow(L.T("ריחוף על שולחן העבודה"), L.T("התיקיות ושאר האייקונים בשולחן העבודה"), Toggle(st.hoverDesktop, v => { st.hoverDesktop = v; SaveSt(); }), false),
            SliderRow(L.T("עוצמת ההגדלה"), L.T("כמה האייקון גדל במעבר עכבר"), 102, 125, (int)Math.Round(Fx.Scale(st) * 100), v => "×" + (v / 100.0).ToString("0.00"), v => { st.hoverScale = v / 100.0; SaveSt(); }, false),
            SliderRow(L.T("מהירות"), L.T("100% = רגיל. ערך גבוה = אנימציה מהירה יותר"), 50, 200, st.hoverSpeed <= 0 ? 100 : st.hoverSpeed, v => v + "%", v => { st.hoverSpeed = v; SaveSt(); }, false),
            SliderRow(L.T("עוצמת הזוהר"), L.T("ההילה הצבעונית וההדגשה מסביב לאייקון"), 0, 100, Math.Max(0, Math.Min(100, st.glowIntensity)), v => v + "%", v => { st.glowIntensity = v; SaveSt(); }, true)));
    }
    void FillAppearOpen(StackPanel sp)
    {
        sp.Children.Add(Sec(L.T("אנימציית פתיחה וסגירה של תיקייה")));
        sp.Children.Add(Card(
            SRow(L.T("אנימציית פתיחה וסגירה"), L.T("כבוי = התיקייה מופיעה ונעלמת מיד"), Toggle(st.folderAnim, v => { st.folderAnim = v; SaveSt(); }), false),
            SliderRow(L.T("מהירות"), L.T("100% = רגיל. ערך גבוה = פתיחה וסגירה מהירות יותר"), 50, 200, st.folderAnimSpeed <= 0 ? 100 : st.folderAnimSpeed, v => v + "%", v => { st.folderAnimSpeed = v; SaveSt(); }, false),
            SRow(L.T("זום"), L.T("החלונית גדלה מעט בזמן הפתיחה וקטנה בסגירה"), Toggle(st.folderZoom, v => { st.folderZoom = v; SaveSt(); }), false),
            SRow(L.T("דהייה"), L.T("הופעה והיעלמות הדרגתית"), Toggle(st.folderFade, v => { st.folderFade = v; SaveSt(); }), false),
            SRow(L.T("טשטוש הרקע"), L.T("טשטוש והחשכה של שולחן העבודה מאחורי התיקייה"), Toggle(st.backdropBlur, v => { st.backdropBlur = v; SaveSt(); }), false),
            SliderRow(L.T("אטימות הלוח"), L.T("כמה הלוח של התיקייה כהה ואטום"), 30, 100, (int)Math.Round(Math.Max(0.3, Math.Min(1, st.panelOpacity)) * 100), v => v + "%", v => { st.panelOpacity = v / 100.0; SaveSt(); }, true)));
    }
    void FillAppearDrag(StackPanel sp)
    {
        sp.Children.Add(Sec(L.T("אנימציית גרירה")));
        sp.Children.Add(Card(
            SRow(L.T("אייקון רוח רפאים"), L.T("אייקון גדול שעוקב אחרי העכבר בזמן גרירה (כבוי = סמן הגרירה הרגיל של Windows)"), Toggle(st.dragGhost, v => { st.dragGhost = v; SaveSt(); }), false),
            SRow(L.T("הטיה וצל"), L.T("האייקון הנגרר נוטה לכיוון התנועה ומטיל צל"), Toggle(st.dragTilt, v => { st.dragTilt = v; SaveSt(); }), false),
            SRow(L.T("מסגרת יעד"), L.T("מסגרת שמראה איפה התיקייה תינחת ברשת של שולחן העבודה"), Toggle(st.snapPreview, v => { st.snapPreview = v; SaveSt(); }), false),
            SRow(L.T("נחיתה אלסטית"), L.T("קפיצה קטנה כשהפריט נוחת במקומו"), Toggle(st.dragSettle, v => { st.dragSettle = v; SaveSt(); }), false),
            SliderRow(L.T("חלקות המעקב"), L.T("0 = צמוד לעכבר, ערך גבוה = רך ומאחר יותר"), 0, 100, Math.Max(0, Math.Min(100, st.dragSmooth)), v => v.ToString(), v => { st.dragSmooth = v; SaveSt(); }, true)));
    }
    void FillAppearRate(StackPanel sp)
    {
        sp.Children.Add(Sec(L.T("קצב רענון וביצועים")));
        sp.Children.Add(Card(
            RateRow(),
            RateManualRow(),
            new Border { Height = 1, Background = new SolidColorBrush(W(0x12)) },
            SRow(L.T("אנימציות קטנות נוספות"), L.T("הסרת פריט, לחיצה על אפליקציה, הבהוב של אזור השחרור"), Toggle(st.animations, v => { st.animations = v; SaveSt(); }), true)));
    }
    void FillGameMode(StackPanel sp)
    {
        sp.Children.Add(Sec(L.T("מצב משחק")));
        var gmT = Toggle(!st.gameModeOff, v =>
        {
            st.gameModeOff = !v; SaveSt();
            var hc = HostApp.Current; if (hc != null) hc.Settings.gameModeOff = !v;
            try { GameMode.SettingChanged(); } catch { }
        }); gmT.Tag = "game-mode";
        string gmDesc = L.T("כשמשחק פתוח, DeskPods עובר למצב קל בלי שום אפקטים: בלי אנימציות, בלי זכוכית מטושטשת ובלי עבודה ברקע. הסמלים והתיקיות נשארים על שולחן העבודה. אפשר להדליק ולכבות מתי שרוצים, וזה חל מיד.");
        if (!st.gamesFolder) gmDesc += "\n" + L.T("מצב משחק מזהה משחקים דרך תיקיית המשחקים, לכן היא צריכה להיות דלוקה.");
        else if (GameMode.Active) gmDesc += "\n" + L.T("עכשיו: משחק פתוח, מצב קל פועל.");
        var hideT = Toggle(st.gameHideIcons, v => { st.gameHideIcons = v; SaveSt(); var hc = HostApp.Current; if (hc != null) { hc.Settings.gameHideIcons = v; hc.FullscreenSettingChanged(); } }); hideT.Tag = "toggle";
        sp.Children.Add(Card(SRow(L.T("מצב משחק"), gmDesc, gmT, false),
            SRow(L.T("הסתר סמלים כשמשחק במסך מלא"), L.T("כבוי (מומלץ): הסמלים והתיקיות נשארים על שולחן העבודה גם כשמשחק או חלון אחר במסך מלא. דלוק: הם מוסתרים עד שחוזרים לשולחן העבודה."), hideT, true)));
    }
    void FillGameFolder(StackPanel sp)
    {
        sp.Children.Add(Sec(L.T("תיקיית משחקים")));
        var rows = new List<FrameworkElement>();
        rows.Add(SRow(L.T("תיקיית משחקים אוטומטית"), L.T("מוצאת לבד משחקים מותקנים מ-Steam, Epic ו-Xbox ומציגה אותם בתיקייה אחת עם התמונות שלהם. בלי חשבון ובלי אינטרנט, והמשחקים לא זזים ממקומם. כיבוי מוחק את כל נתוני המשחקים של DeskPods."), Toggle(st.gamesFolder, SetGamesOn), !st.gamesFolder));
        if (st.gamesFolder)
        {
            try { if (!GamesHost.Engine.Enabled) GamesHost.Engine.Enable(false); } catch { }
            rows.Add(SRow(L.T("חלון פרטי משחק"), L.T("לחיצה על משחק פותחת חלון עם התמונה, זמן המשחק והכפתורים. כשכבוי, לחיצה על משחק פשוט מפעילה אותו."),
                Toggle(!st.gamesNoDetails, v => { st.gamesNoDetails = !v; SaveSt(); GamesHost.SetNoDetails(!v); }), false));
            rows.Add(SRow(L.T("הורד תמונות משחקים חסרות"), L.T("כשל-Steam אין תמונה של משחק במחשב, DeskPods מוריד אותה פעם אחת משרת התמונות של Steam ושומר אותה. כשכבוי, תיקיית המשחקים לא מתחברת לאינטרנט בכלל."),
                Toggle(st.gamesOnlineArt, v => { st.gamesOnlineArt = v; SaveSt(); try { GamesHost.ArtSettingChanged(v); } catch { } }), false));
            string sortNow = GamesHost.SortMode();
            var sortSeg = Segmented(new[] { L.T("לפי שם"), L.T("שוחק לאחרונה") }, sortNow == GameSort.Recent ? 1 : 0, i => { GamesHost.SetSort(i == 1 ? GameSort.Recent : GameSort.ByName); }); sortSeg.Tag = "games-sort";
            rows.Add(SRow(L.T("מיון המשחקים"), L.T("לפי שם (א'-ת') או לפי המשחק ששיחקת בו לאחרונה. משחקים שעוד לא שוחקו מופיעים בסוף."), sortSeg, false));
            var rb = UI.Btn(rd, L.T("סרוק משחקים מחדש"), W(0x2E), Colors.White); rb.Padding = new Thickness(18, 8, 18, 8); rb.Tag = "games-rescan";
            rb.Click += (s, e) => { GamesHost.Rescan(); };
            rows.Add(SRow(L.T("סריקה"), L.T("DeskPods בודק לבד כשמתקינים או מסירים משחק. אפשר גם לבדוק עכשיו."), rb, true));
        }
        sp.Children.Add(Card(rows.ToArray()));
        if (!st.gamesFolder)
        {
            var off = UI.Lbl(L.T("כשהתיקייה כבויה, DeskPods לא סורק משחקים ולא שומר עליהם שום מידע."), 12.5, false, 0.55); off.Margin = new Thickness(6, 0, 0, 12); sp.Children.Add(off);
            return;
        }
        if (!st.hostMode) { var hm = UI.Lbl(L.T("תיקיית המשחקים מופיעה על שולחן העבודה כשמצב מארח פעיל."), 12.5, false, 0.7); hm.Margin = new Thickness(6, 0, 0, 12); sp.Children.Add(hm); }
    }
    void FillGameList(StackPanel sp)
    {
        if (!st.gamesFolder)
        {
            sp.Children.Add(Card(SRow(L.T("המשחקים בתיקייה"), L.T("כשהתיקייה כבויה, DeskPods לא סורק משחקים ולא שומר עליהם שום מידע."), new Border(), true)));
            return;
        }
        if (!Modules.Active(Modules.Games))
        {
            sp.Children.Add(Card(SRow(L.T("המשחקים בתיקייה"), L.T("כשהתיקייה כבויה, DeskPods לא סורק משחקים ולא שומר עליהם שום מידע."), new Border(), true)));
            return;
        }
        var e2 = GamesHost.Engine;
        try { if (!e2.Enabled) e2.Enable(false); } catch { }
        sp.Children.Add(Sec(L.T("המשחקים בתיקייה")));
        var help = UI.Lbl(L.T("כבה משחק כדי להסתיר אותו מהתיקייה, או הוסף משחק ש-DeskPods לא מצא לבד. הבחירות נשמרות גם אחרי סריקה, ונמחקות כשמכבים את תיקיית המשחקים."), 12.5, false, 0.55);
        help.Margin = new Thickness(6, 0, 0, 10); sp.Children.Add(help);
        var ab = UI.Btn(rd, L.T("הוסף משחק…"), Accent, Colors.White); ab.Padding = new Thickness(18, 8, 18, 8); ab.Margin = new Thickness(6, 0, 0, 14); ab.HorizontalAlignment = HorizontalAlignment.Left; ab.Tag = "games-add";
        ab.Click += (s, e) => AddGameDialog();
        sp.Children.Add(ab);
        var anchor = new Border();
        sp.Children.Add(Card(SRow(L.T("המשחקים בתיקייה"), L.T("כבה משחק כדי להסתיר אותו מהתיקייה, או הוסף משחק ש-DeskPods לא מצא לבד. הבחירות נשמרות גם אחרי סריקה, ונמחקות כשמכבים את תיקיית המשחקים."), anchor, true)));
        var list = e2.AllGames;
        if (list.Count == 0) { var none = UI.Lbl(L.T("עוד לא נמצאו משחקים. אם יש לך משחקים מותקנים, נסה סריקה מחדש או הוסף אותם ידנית."), 12.5, false, 0.55); none.Margin = new Thickness(6, 0, 0, 12); sp.Children.Add(none); return; }
        var gl = new List<FrameworkElement>(); foreach (var g in list) gl.Add(GameRow(g, e2));
        var cnt = UI.Lbl(string.Format(L.T("{0} משחקים · {1} מוסתרים"), list.Count, list.Count(x => e2.IsHidden(x.Key))), 12, false, 0.5); cnt.Margin = new Thickness(6, 0, 0, 8); sp.Children.Add(cnt);
        sp.Children.Add(Card(gl.ToArray()));
    }
    void FillDeskAutoFile(StackPanel sp)
    {
        if (st.autoFileRules == null) st.autoFileRules = new List<AutoFileRule>();
        sp.Children.Add(Sec(L.T("סידור אוטומטי")));
        var en = Toggle(st.autoFile, v =>
        {
            if (v) AutoFile.Enable(st); else AutoFile.Disable(st);
            SaveSt();
            try { AutoFile.SettingsChanged(); } catch { }
            BuildMain();
        });
        sp.Children.Add(Card(SRow(L.T("סידור אוטומטי של קבצים חדשים"), L.T("רק קבצים שמופיעים אחרי ההפעלה. תיקיות, פריטים קיימים ותיקיות של DeskPods לא זזים."), en, true)));

        var folders = Nest.DesktopFolders();
        if (folders.Count == 0)
        {
            var none = UI.Lbl(L.T("קודם צור תיקיית DeskPods, ואז בחר אותה כאן."), 12.5, false, 0.7); none.Margin = new Thickness(6, 0, 0, 12); sp.Children.Add(none);
        }

        sp.Children.Add(Sec(L.T("הצעות להתחלה")));
        sp.Children.Add(StarterRule(L.T("צילומי מסך"), "images", folders, true));
        sp.Children.Add(StarterRule(L.T("מתקינים"), "installers", folders, false));

        sp.Children.Add(Sec(L.T("כללים")));
        if (st.autoFileRules.Count == 0)
        {
            var empty = UI.Lbl(L.T("כלל בלי תיקיית יעד לא יופעל."), 12.5, false, 0.55); empty.Margin = new Thickness(6, 0, 0, 10); sp.Children.Add(empty);
        }
        foreach (var rule in st.autoFileRules.ToList()) sp.Children.Add(RuleCard(rule, folders));

        var add = UI.Btn(rd, L.T("הוסף כלל"), Accent, Colors.White); add.Padding = new Thickness(18, 8, 18, 8); add.Margin = new Thickness(6, 0, 0, 14); add.HorizontalAlignment = HorizontalAlignment.Left;
        add.Click += (s, e) =>
        {
            st.autoFileRules.Add(new AutoFileRule { on = false, group = "images" });
            SaveSt(); BuildMain();
        };
        sp.Children.Add(add);

        sp.Children.Add(Sec(L.T("יומן העברות")));
        try { AutoFile.ReloadLog(); } catch { }
        if (AutoFile.Log.Count == 0)
        {
            sp.Children.Add(Card(SRow(L.T("יומן העברות"), L.T("עדיין אין העברות."), new Border(), true)));
        }
        else
        {
            var rows = new List<FrameworkElement>();
            int i = 0;
            foreach (var mv in AutoFile.Log)
            {
                i++;
                string line = (mv.undone ? L.T("הוחזר לשולחן העבודה") + " · " : "") + (mv.name ?? "") + " → " + (mv.folder ?? "");
                FrameworkElement ctl = new Border();
                if (!mv.undone)
                {
                    var ub = UI.Btn(rd, L.T("בטל העברה"), W(0x2E), Colors.White); ub.Padding = new Thickness(14, 6, 14, 6);
                    var captured = mv;
                    ub.Click += (s, e) => { AutoFile.Undo(captured); BuildMain(); };
                    ctl = ub;
                }
                rows.Add(SRow(line, mv.utc, ctl, i == AutoFile.Log.Count));
            }
            sp.Children.Add(Card(rows.ToArray()));
        }
        AddSysNote(sp);
    }

    FrameworkElement StarterRule(string title, string group, List<FolderCfg> folders, bool shots)
    {
        string pick = shots ? starterShotFolder : starterInstFolder;
        var wrap = new StackPanel();
        wrap.Children.Add(UI.Lbl(title, 15.5, true, 1));
        wrap.Children.Add(FolderPick(folders, pick, id => { if (shots) starterShotFolder = id; else starterInstFolder = id; }));
        var go = UI.Btn(rd, L.T("הפעל"), Accent, Colors.White); go.Padding = new Thickness(18, 8, 18, 8); go.Margin = new Thickness(0, 10, 0, 0); go.HorizontalAlignment = HorizontalAlignment.Left;
        go.Click += (s, e) =>
        {
            string chosen = shots ? starterShotFolder : starterInstFolder;
            if (string.IsNullOrEmpty(chosen)) { sysNote = L.T("בחר תיקייה"); BuildMain(); return; }
            if (st.autoFileRules == null) st.autoFileRules = new List<AutoFileRule>();
            st.autoFileRules.Add(new AutoFileRule { on = true, group = group, folderId = chosen });
            if (!st.autoFile) AutoFile.Enable(st);
            SaveSt(); try { AutoFile.SettingsChanged(); } catch { }
            BuildMain();
        };
        wrap.Children.Add(go);
        wrap.Margin = new Thickness(0, 0, 0, 12);
        return new Border { Background = new SolidColorBrush(Theme.Card), CornerRadius = new CornerRadius(18), Padding = new Thickness(22, 16, 22, 16), Child = wrap, Margin = new Thickness(0, 0, 0, 12) };
    }

    FrameworkElement RuleCard(AutoFileRule rule, List<FolderCfg> folders)
    {
        var wrap = new StackPanel { Margin = new Thickness(0, 10, 0, 10) };
        wrap.Children.Add(SRow(AutoFile.GroupTitle(rule.group), L.T("סוג קובץ"), Toggle(rule.on, v => { rule.on = v; SaveSt(); }), false));
        var gwrap = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (var g in AutoFile.Groups)
        {
            string gg = g;
            bool onG = AutoFile.NormGroup(rule.group) == gg;
            var gb = UI.Btn(rd, AutoFile.GroupTitle(gg), onG ? Accent : W(0x2E), Colors.White); gb.Padding = new Thickness(10, 6, 10, 6); gb.Margin = new Thickness(0, 0, 6, 6);
            gb.Click += (s, e) => { rule.group = gg; SaveSt(); BuildMain(); };
            gwrap.Children.Add(gb);
        }
        wrap.Children.Add(SRow(L.T("סוג קובץ"), null, gwrap, false));
        if (AutoFile.NormGroup(rule.group) == "custom")
        {
            var tb = new TextBox { Text = rule.ext ?? "", MinWidth = 240 };
            tb.LostFocus += (s, e) => { rule.ext = tb.Text; SaveSt(); };
            wrap.Children.Add(SRow(L.T("סיומות מותאמות"), L.T("למשל png, jpg או .pdf .docx"), tb, false));
        }
        var nb = new TextBox { Text = rule.nameHas ?? "", MinWidth = 240 };
        nb.LostFocus += (s, e) => { rule.nameHas = nb.Text; SaveSt(); };
        wrap.Children.Add(SRow(L.T("השם מכיל"), L.T("אופציונלי"), nb, false));
        wrap.Children.Add(SRow(L.T("תיקיית יעד"), string.IsNullOrEmpty(rule.folderId) ? L.T("כלל בלי תיקיית יעד לא יופעל.") : null, FolderPick(folders, rule.folderId, id => { rule.folderId = id; SaveSt(); }), false));
        var del = UI.Btn(rd, L.T("מחק כלל"), Color.FromArgb(0x30, 0xFF, 0x45, 0x3A), Color.FromRgb(0xFF, 0x7A, 0x70)); del.Padding = new Thickness(14, 6, 14, 6);
        del.Click += (s, e) => { st.autoFileRules.Remove(rule); SaveSt(); BuildMain(); };
        wrap.Children.Add(del);
        return new Border { Background = new SolidColorBrush(Theme.Card), CornerRadius = new CornerRadius(18), Padding = new Thickness(22, 8, 22, 16), Child = wrap, Margin = new Thickness(0, 0, 0, 12) };
    }

    FrameworkElement FolderPick(List<FolderCfg> folders, string selected, Action<string> cb)
    {
        var sp = new WrapPanel { Orientation = Orientation.Horizontal };
        if (folders == null || folders.Count == 0)
        {
            sp.Children.Add(UI.Lbl(L.T("בחר תיקייה"), 13, false, 0.6));
            return sp;
        }
        foreach (var f in folders)
        {
            string id = f.id;
            bool on = string.Equals(id, selected, StringComparison.OrdinalIgnoreCase);
            var b = UI.Btn(rd, f.name, on ? Accent : W(0x2E), Colors.White); b.Padding = new Thickness(12, 6, 12, 6); b.Margin = new Thickness(0, 0, 8, 8);
            b.Click += (s, e) => { cb(id); BuildMain(); };
            sp.Children.Add(b);
        }
        return sp;
    }

    void FillDeskDayNight(StackPanel sp)
    {
        sp.Children.Add(Sec(L.T("מצב יום ולילה")));
        string[] keys = { DayNight.Off, DayNight.Windows, DayNight.Schedule };
        int sel = Math.Max(0, Array.IndexOf(keys, DayNight.NormMode(st.dayNight)));
        var rows = new List<FrameworkElement>();
        rows.Add(SRow(L.T("מצב יום ולילה"), L.T("כבוי משאיר את המראה הכהה הנוכחי. אפשר לעקוב אחרי מצב בהיר / כהה של Windows, או לקבוע שעות ליום וללילה."),
            Segmented(new[] { L.T("כבוי"), L.T("לפי Windows"), L.T("לפי שעה") }, sel, i =>
            {
                st.dayNight = keys[i]; SaveSt();
                try { DayNight.SettingsChanged(); } catch { }
                BuildMain();
            }), false));
        if (DayNight.NormMode(st.dayNight) == DayNight.Schedule)
        {
            var d0 = new TextBox { Text = DayNight.NormTime(st.dayStart, DayNight.DefaultDayStart), Width = 90, FlowDirection = FlowDirection.LeftToRight };
            d0.LostFocus += (s, e) => { st.dayStart = DayNight.NormTime(d0.Text, DayNight.DefaultDayStart); SaveSt(); try { DayNight.SettingsChanged(); } catch { } };
            var n0 = new TextBox { Text = DayNight.NormTime(st.nightStart, DayNight.DefaultNightStart), Width = 90, FlowDirection = FlowDirection.LeftToRight };
            n0.LostFocus += (s, e) => { st.nightStart = DayNight.NormTime(n0.Text, DayNight.DefaultNightStart); SaveSt(); try { DayNight.SettingsChanged(); } catch { } };
            rows.Add(SRow(L.T("תחילת היום"), "HH:mm", d0, false));
            rows.Add(SRow(L.T("תחילת הלילה"), "HH:mm", n0, false));
        }
        bool dayNow = DayNight.ResolveIsDay(st, DateTime.Now, DayNight.ReadWindowsLight());
        rows.Add(SRow(dayNow ? L.T("עכשיו: מצב יום") : L.T("עכשיו: מצב לילה"), L.T("מצב לילה הוא מראה הזכוכית הכהה של היום. מצב יום הוא אותה זכוכית בגוון בהיר, עם טקסט כהה וצבע ההדגשה נשאר."), new Border(), true));
        sp.Children.Add(Card(rows.ToArray()));
        AddSysNote(sp);
    }

    void FillAbout(StackPanel sp) { BuildAboutPage(sp); AddAboutTools(sp); }
    void FillModulesPage(StackPanel sp) { FillModules(sp); }
    void FillDesignCursor(StackPanel sp)
    {
        sp.Children.Add(Sec(L.T("סמן עכבר")));
        bool moduleOn = Modules.Present(Modules.Glide) && Modules.Enabled(Modules.Glide);
        var tg = Toggle(st.glideOn, v =>
        {
            st.glideOn = v; SaveSt();
            var hc = HostApp.Current; if (hc != null) hc.Settings.glideOn = v;
            try { GlideHost.ApplyFromSettings(); } catch { }
        });
        tg.Tag = "glide-toggle";
        string desc = L.T("כבוי כברירת מחדל. פועל רק כשמודול Glide דלוק.");
        if (!moduleOn) desc += " " + L.T("הפעילו קודם את מודול Glide בהגדרות ← מודולים.");
        var help = UI.Lbl(L.T("סמן עכבר אופציונלי עם תנועה חלקה. כבוי כברירת מחדל. DeskPods מפעיל ועוצר את Glide בעצמו, בלי הפעלה אוטומטית של Glide ובלי עדכונים של Glide."), 12.5, false, 0.55);
        help.Margin = new Thickness(6, 0, 0, 10); help.TextWrapping = TextWrapping.Wrap; sp.Children.Add(help);
        int mat = GlideConfig.ClampMaterial(st.glideMaterial);
        var matSeg = Segmented(new[] { L.T("זכוכית של הסמן"), L.T("מתכת"), L.T("דיו"), L.T("חימר") }, mat, i =>
        {
            st.glideMaterial = i; SaveSt();
            try { GlideHost.ApplyFromSettings(); } catch { }
        });
        matSeg.Tag = "glide-material";
        int size = GlideConfig.ClampSize(st.glideSize);
        sp.Children.Add(Card(
            SRow(L.T("סמן זכוכית נוזלית (Glide)"), desc, tg, false),
            SRow(L.T("חומר"), L.T("כבוי כברירת מחדל. פועל רק כשמודול Glide דלוק."), matSeg, false),
            SliderRow(L.T("גודל הסמן"), L.T("כבוי כברירת מחדל. פועל רק כשמודול Glide דלוק."), 50, 300, size, v => v + "%", v =>
            {
                st.glideSize = v; SaveSt();
                try { GlideHost.ApplyFromSettings(); } catch { }
            }, true)));
        var credit = new TextBlock { Text = L.T(GlideLang.Credit), FontSize = 12.5, Opacity = 0.7, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6, 4, 6, 8), Cursor = System.Windows.Input.Cursors.Hand, Tag = "glide-credit" };
        credit.MouseLeftButtonUp += (s, e) => { e.Handled = true; AboutInfo.Open(GlideLang.Url); };
        sp.Children.Add(credit);
    }

    public int SettingsPageForSub(string id) { return SettingsCatalog.IndexOf(id); }
    public void ShowSettingsSubForTest(string id)
    {
        int p = SettingsCatalog.IndexOf(id);
        if (p < 0) return;
        ShowSettingsTabForTest(p);
    }
    public void SetSettingsCategoryOpenForTest(string catId, bool open)
    {
        EnsureOpenCats();
        if (open) openCats.Add(catId); else openCats.Remove(catId);
        if (showSettings) BuildSettings(false);
    }
    public bool SettingsCategoryOpenForTest(string catId) { return openCats.Contains(catId); }
    public string SettingsSubIdForTest() { return CurrentSubId(); }
    public string[] SettingsSubIdsForTest()
    {
        var all = SettingsCatalog.All();
        var ids = new string[all.Count];
        for (int i = 0; i < all.Count; i++) ids[i] = all[i].Id;
        return ids;
    }
    public bool AppNavHiddenForTest()
    {
        return appSide != null && appSide.Visibility != Visibility.Visible;
    }
    public string SettingsCatAnimForTest { get { return lastCatAnim ?? ""; } }
    public int SettingsCatAnimMsForTest { get { return lastCatAnimMs; } }
    public int SettingsCatAnimRateForTest { get { return lastCatAnimRate; } }
    public double SettingsCatFromForTest { get { return lastCatFrom; } }
    public double SettingsCatToForTest { get { return lastCatTo; } }
    public double[] SettingsCatHeightsForTest { get { return lastCatHeights.ToArray(); } }
    public int CatAnimMsForTest() { return CatAnimMs(); }
    public bool SettingsWinAnimForTest { get { return lastWinAnim; } }
    public void SetClientAreaAnimationForTest(bool on) { clientAreaOverride = on ? 1 : 0; }
    public void ClearClientAreaAnimationForTest() { clientAreaOverride = -1; }
    public void SetSmallAnimationsForTest(bool on) { st.animations = on; }
    public string WidgetSizeForTest { get { return st.widgetSize; } }
    public void SetWidgetSizeForTest(string size) { st.widgetSize = string.IsNullOrEmpty(size) ? "match" : size; try { SaveSt(); } catch { } }
}
