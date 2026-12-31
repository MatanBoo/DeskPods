using System.Collections.Generic;

// Modules, Verify / Repair, folder buttons, and widget network labels. Hebrew is the key.
static class ModulesLang
{
    public static readonly string[] KeysForTest = {
        "מודולים", "כל תכונה של DeskPods היא מודול שאפשר לכבות, למחוק ולהתקין שוב",
        "תיקיות שולחן העבודה", "ווידג'טים", "תיקיית משחקים", "חיפוש בתוך התוכנה", "תיקיות נעולות",
        "ווידג'טים מהקהילה", "סל המיחזור", "מצב משחק", "Glide",
        "כבוי", "פעיל", "חסר מהמחשב", "מחק מהמחשב", "התקן מ-GitHub",
        "כיבוי משאיר את הקבצים שלך במקום. מחיקה מסירה רק את קובץ המודול, לא את הקבצים והתיקיות שלך.",
        "הורדת מודולים מ-GitHub מנוהלת על ידי Microsoft Store.",
        "למחוק את המודול \"{0}\"? הקבצים והתיקיות שלך לא יימחקו.",
        "המודול נמחק. אפשר להתקין אותו שוב מ-GitHub.",
        "המודול הותקן ונבדק ב-SHA-256.",
        "ההתקנה נכשלה: {0}",
        "אימות", "בודק את DeskPods ואת כל קובצי הקהילה שמותקנים במחשב.",
        "בודק…", "לא נמצאה בעיה", "נמצאה בעיה",
        "תיקון", "הקבצים הנוכחיים יגובו לפני ההחלפה. הקבצים, התיקיות וההגדרות שלך לא ישתנו.",
        "התיקון הסתיים. הקבצים המקוריים שוחזרו, והעותק הקודם נשמר בגיבוי.",
        "התיקון נכשל: {0}",
        "נבדק מקומית מול ה-SHA-256 שנשמר בהתקנה.",
        "לא ניתן להגיע ל-GitHub. נבדק רק מה שאפשר לבדוק במחשב הזה.",
        "בגרסת Microsoft Store לא מורידים סיכומי SHA-256 מ-GitHub. נבדק רק מה שאפשר לבדוק במחשב הזה.",
        "הקובץ {0} השתנה או שובש אחרי ההתקנה.",
        "הווידג'ט מהקהילה {0} השתנה או שובש אחרי ההתקנה.",
        "חסר סיכום SHA-256 רשמי לקובץ {0}.",
        "תיקיית הווידג'טים", "תיקיית התוכנה",
        "פותח את התיקייה בסייר הקבצים.",
        "לא מתחבר לאינטרנט", "מתחבר אל: ",
        "מתחבר לאינטרנט רק לפי ההגדרות שלך",
        "גיבוי לפני תיקון",
        "בגרסת Microsoft Store אפשר לתקן מודול רק מהעותק המקומי של החבילה. הורדה מ-GitHub כבויה.",
        "אין עותק מקומי של המודול. כשיש חיבור ל-GitHub, תיקון מוריד את קובץ המודול הרשמי ובודק SHA-256."
    };

    public static void Add(Dictionary<string, string[]> tr)
    {
        Put(tr, "מודולים", "Modules", "Модули", "الوحدات", "Módulos", "Modules", "Module", "Módulos", "模块");
        Put(tr, "כל תכונה של DeskPods היא מודול שאפשר לכבות, למחוק ולהתקין שוב",
            "Every DeskPods feature is a module you can turn off, delete, and install again",
            "Каждая возможность DeskPods — модуль, который можно выключить, удалить и установить снова",
            "كل ميزة في DeskPods وحدة يمكن إيقافها وحذفها وتثبيتها مرة أخرى",
            "Cada función de DeskPods es un módulo que puedes apagar, eliminar e instalar de nuevo",
            "Chaque fonction de DeskPods est un module que vous pouvez désactiver, supprimer et réinstaller",
            "Jede DeskPods-Funktion ist ein Modul, das Sie ausschalten, löschen und erneut installieren können",
            "Cada recurso do DeskPods é um módulo que você pode desligar, excluir e instalar de novo",
            "DeskPods 的每项功能都是可关闭、删除并重新安装的模块");
        Put(tr, "תיקיות שולחן העבודה", "Desktop folders", "Папки рабочего стола", "مجلدات سطح المكتب", "Carpetas del escritorio", "Dossiers du bureau", "Desktop-Ordner", "Pastas da área de trabalho", "桌面文件夹");
        Put(tr, "ווידג'טים", "Widgets", "Виджеты", "الأدوات", "Widgets", "Widgets", "Widgets", "Widgets", "小组件");
        Put(tr, "תיקיית משחקים", "Games folder", "Папка игр", "مجلد الألعاب", "Carpeta de juegos", "Dossier Jeux", "Spieleordner", "Pasta de jogos", "游戏文件夹");
        Put(tr, "חיפוש בתוך התוכנה", "Search inside the app", "Поиск в приложении", "البحث داخل التطبيق", "Búsqueda dentro de la app", "Recherche dans l'application", "Suche in der App", "Pesquisa no aplicativo", "应用内搜索");
        Put(tr, "תיקיות נעולות", "Locked folders", "Заблокированные папки", "المجلدات المقفلة", "Carpetas bloqueadas", "Dossiers verrouillés", "Gesperrte Ordner", "Pastas bloqueadas", "锁定文件夹");
        Put(tr, "ווידג'טים מהקהילה", "Community widgets", "Виджеты сообщества", "أدوات المجتمع", "Widgets de la comunidad", "Widgets de la communauté", "Community-Widgets", "Widgets da comunidade", "社区小组件");
        Put(tr, "סל המיחזור", "Recycle Bin", "Корзина", "سلة المحذوفات", "Papelera de reciclaje", "Corbeille", "Papierkorb", "Lixeira", "回收站");
        Put(tr, "מצב משחק", "Game Mode", "Игровой режим", "وضع اللعب", "Modo juego", "Mode jeu", "Spielmodus", "Modo de jogo", "游戏模式");
        Put(tr, "Glide", "Glide", "Glide", "Glide", "Glide", "Glide", "Glide", "Glide", "Glide");
        Put(tr, "כבוי", "Off", "Выкл.", "متوقف", "Apagado", "Désactivé", "Aus", "Desligado", "关闭");
        Put(tr, "פעיל", "On", "Вкл.", "يعمل", "Encendido", "Activé", "Ein", "Ligado", "开启");
        Put(tr, "חסר מהמחשב", "Missing from this PC", "Нет на этом компьютере", "غير موجود على هذا الجهاز", "Falta en este PC", "Absent de ce PC", "Auf diesem PC nicht vorhanden", "Ausente neste PC", "此电脑上缺失");
        Put(tr, "מחק מהמחשב", "Delete from this PC", "Удалить с этого компьютера", "احذف من هذا الجهاز", "Eliminar de este PC", "Supprimer de ce PC", "Von diesem PC löschen", "Excluir deste PC", "从此电脑删除");
        Put(tr, "התקן מ-GitHub", "Install from GitHub", "Установить с GitHub", "ثبّت من GitHub", "Instalar desde GitHub", "Installer depuis GitHub", "Von GitHub installieren", "Instalar do GitHub", "从 GitHub 安装");
        Put(tr, "כיבוי משאיר את הקבצים שלך במקום. מחיקה מסירה רק את קובץ המודול, לא את הקבצים והתיקיות שלך.",
            "Turning a module off leaves your files in place. Delete removes only the module file, not your files or folders.",
            "Выключение модуля оставляет ваши файлы на месте. Удаление убирает только файл модуля, а не ваши файлы и папки.",
            "إيقاف الوحدة يُبقي ملفاتك في مكانها. الحذف يزيل ملف الوحدة فقط، وليس ملفاتك أو مجلداتك.",
            "Apagar un módulo deja tus archivos en su sitio. Eliminar quita solo el archivo del módulo, no tus archivos ni carpetas.",
            "Désactiver un module laisse vos fichiers en place. Supprimer n'enlève que le fichier du module, pas vos fichiers ni vos dossiers.",
            "Ausschalten lässt Ihre Dateien unberührt. Löschen entfernt nur die Moduldatei, nicht Ihre Dateien oder Ordner.",
            "Desligar um módulo deixa seus arquivos no lugar. Excluir remove só o arquivo do módulo, não seus arquivos ou pastas.",
            "关闭模块会保留你的文件。删除只会移除模块文件，不会删除你的文件或文件夹。");
        Put(tr, "הורדת מודולים מ-GitHub מנוהלת על ידי Microsoft Store.",
            "Downloading modules from GitHub is managed by the Microsoft Store.",
            "Загрузка модулей с GitHub управляется Microsoft Store.",
            "تنزيل الوحدات من GitHub تديره Microsoft Store.",
            "La descarga de módulos desde GitHub la administra Microsoft Store.",
            "Le téléchargement des modules depuis GitHub est géré par le Microsoft Store.",
            "Das Herunterladen von Modulen von GitHub wird vom Microsoft Store verwaltet.",
            "O download de módulos do GitHub é gerenciado pela Microsoft Store.",
            "从 GitHub 下载模块由 Microsoft Store 管理。");
        Put(tr, "למחוק את המודול \"{0}\"? הקבצים והתיקיות שלך לא יימחקו.",
            "Delete the \"{0}\" module? Your files and folders will not be deleted.",
            "Удалить модуль «{0}»? Ваши файлы и папки не будут удалены.",
            "هل تريد حذف الوحدة \"{0}\"؟ لن تُحذف ملفاتك ومجلداتك.",
            "¿Eliminar el módulo \"{0}\"? Tus archivos y carpetas no se eliminarán.",
            "Supprimer le module « {0} » ? Vos fichiers et dossiers ne seront pas supprimés.",
            "Modul „{0}“ löschen? Ihre Dateien und Ordner werden nicht gelöscht.",
            "Excluir o módulo \"{0}\"? Seus arquivos e pastas não serão excluídos.",
            "要删除“{0}”模块吗？你的文件和文件夹不会被删除。");
        Put(tr, "המודול נמחק. אפשר להתקין אותו שוב מ-GitHub.",
            "The module was deleted. You can install it again from GitHub.",
            "Модуль удалён. Его можно снова установить с GitHub.",
            "حُذفت الوحدة. يمكنك تثبيتها مرة أخرى من GitHub.",
            "El módulo se eliminó. Puedes instalarlo de nuevo desde GitHub.",
            "Le module a été supprimé. Vous pouvez le réinstaller depuis GitHub.",
            "Das Modul wurde gelöscht. Sie können es erneut von GitHub installieren.",
            "O módulo foi excluído. Você pode instalá-lo de novo pelo GitHub.",
            "模块已删除。你可以从 GitHub 重新安装。");
        Put(tr, "המודול הותקן ונבדק ב-SHA-256.",
            "The module was installed and checked with SHA-256.",
            "Модуль установлен и проверен по SHA-256.",
            "ثُبّتت الوحدة وتم التحقق منها عبر SHA-256.",
            "El módulo se instaló y se comprobó con SHA-256.",
            "Le module a été installé et vérifié avec SHA-256.",
            "Das Modul wurde installiert und mit SHA-256 geprüft.",
            "O módulo foi instalado e verificado com SHA-256.",
            "模块已安装并通过 SHA-256 校验。");
        Put(tr, "ההתקנה נכשלה: {0}", "Install failed: {0}", "Установка не удалась: {0}", "فشل التثبيت: {0}", "Error al instalar: {0}", "Échec de l'installation : {0}", "Installation fehlgeschlagen: {0}", "Falha na instalação: {0}", "安装失败：{0}");
        Put(tr, "אימות", "Verify", "Проверить", "تحقق", "Verificar", "Vérifier", "Prüfen", "Verificar", "验证");
        Put(tr, "בודק את DeskPods ואת כל קובצי הקהילה שמותקנים במחשב.",
            "Checks DeskPods and every community file installed on this PC.",
            "Проверяет DeskPods и все файлы сообщества, установленные на этом компьютере.",
            "يفحص DeskPods وكل ملفات المجتمع المثبتة على هذا الجهاز.",
            "Comprueba DeskPods y todos los archivos de la comunidad instalados en este PC.",
            "Vérifie DeskPods et chaque fichier communautaire installé sur ce PC.",
            "Prüft DeskPods und jede auf diesem PC installierte Community-Datei.",
            "Verifica o DeskPods e todos os arquivos da comunidade instalados neste PC.",
            "检查 DeskPods 以及这台电脑上安装的所有社区文件。");
        Put(tr, "בודק…", "Checking…", "Проверка…", "جارٍ التحقق…", "Comprobando…", "Vérification…", "Prüfung…", "Verificando…", "正在检查…");
        Put(tr, "לא נמצאה בעיה", "No problem found", "Проблем не найдено", "لم يتم العثور على مشكلة", "No se encontró ningún problema", "Aucun problème trouvé", "Kein Problem gefunden", "Nenhum problema encontrado", "未发现问题");
        Put(tr, "נמצאה בעיה", "A problem was found", "Найдена проблема", "تم العثور على مشكلة", "Se encontró un problema", "Un problème a été trouvé", "Ein Problem wurde gefunden", "Foi encontrado um problema", "发现问题");
        Put(tr, "תיקון", "Repair", "Исправить", "إصلاح", "Reparar", "Réparer", "Reparieren", "Reparar", "修复");
        Put(tr, "הקבצים הנוכחיים יגובו לפני ההחלפה. הקבצים, התיקיות וההגדרות שלך לא ישתנו.",
            "The current files are backed up before they are replaced. Your files, folders, and settings are not changed.",
            "Текущие файлы сохраняются в резервную копию перед заменой. Ваши файлы, папки и настройки не меняются.",
            "تُنسخ الملفات الحالية احتياطيًا قبل استبدالها. لن تتغير ملفاتك أو مجلداتك أو إعداداتك.",
            "Los archivos actuales se copian antes de reemplazarlos. Tus archivos, carpetas y ajustes no cambian.",
            "Les fichiers actuels sont sauvegardés avant d'être remplacés. Vos fichiers, dossiers et réglages ne changent pas.",
            "Die aktuellen Dateien werden vor dem Ersetzen gesichert. Ihre Dateien, Ordner und Einstellungen bleiben unverändert.",
            "Os arquivos atuais são copiados antes da substituição. Seus arquivos, pastas e configurações não mudam.",
            "替换前会先备份当前文件。你的文件、文件夹和设置不会被改动。");
        Put(tr, "התיקון הסתיים. הקבצים המקוריים שוחזרו, והעותק הקודם נשמר בגיבוי.",
            "Repair finished. The original files were restored, and the previous copy was kept as a backup.",
            "Исправление завершено. Исходные файлы восстановлены, предыдущая копия сохранена.",
            "اكتمل الإصلاح. استُعيدت الملفات الأصلية، وحُفظت النسخة السابقة كنسخة احتياطية.",
            "Reparación terminada. Se restauraron los archivos originales y la copia anterior quedó guardada.",
            "Réparation terminée. Les fichiers d'origine ont été restaurés, et la copie précédente a été conservée.",
            "Reparatur abgeschlossen. Die Originaldateien wurden wiederhergestellt, die vorherige Kopie bleibt als Sicherung.",
            "Reparo concluído. Os arquivos originais foram restaurados e a cópia anterior ficou salva.",
            "修复完成。原始文件已恢复，先前的副本已作为备份保留。");
        Put(tr, "התיקון נכשל: {0}", "Repair failed: {0}", "Исправление не удалось: {0}", "فشل الإصلاح: {0}", "Error al reparar: {0}", "Échec de la réparation : {0}", "Reparatur fehlgeschlagen: {0}", "Falha no reparo: {0}", "修复失败：{0}");
        Put(tr, "נבדק מקומית מול ה-SHA-256 שנשמר בהתקנה.",
            "Checked locally against the SHA-256 saved at install.",
            "Проверено локально по SHA-256, сохранённому при установке.",
            "تم الفحص محليًا مقابل SHA-256 المحفوظ عند التثبيت.",
            "Comprobado en local con el SHA-256 guardado al instalar.",
            "Vérifié localement avec le SHA-256 enregistré à l'installation.",
            "Lokal gegen den bei der Installation gespeicherten SHA-256 geprüft.",
            "Verificado localmente com o SHA-256 salvo na instalação.",
            "已在本地对照安装时保存的 SHA-256 进行检查。");
        Put(tr, "לא ניתן להגיע ל-GitHub. נבדק רק מה שאפשר לבדוק במחשב הזה.",
            "GitHub could not be reached. Only what this PC can check was checked.",
            "Не удалось связаться с GitHub. Проверено только то, что можно проверить на этом компьютере.",
            "تعذّر الوصول إلى GitHub. تم فحص ما يمكن فحصه على هذا الجهاز فقط.",
            "No se pudo conectar con GitHub. Solo se comprobó lo que este PC puede comprobar.",
            "GitHub est injoignable. Seul ce que ce PC peut vérifier a été vérifié.",
            "GitHub war nicht erreichbar. Geprüft wurde nur, was dieser PC prüfen kann.",
            "Não foi possível alcançar o GitHub. Só foi verificado o que este PC consegue verificar.",
            "无法连接 GitHub。只检查了这台电脑能检查的内容。");
        Put(tr, "בגרסת Microsoft Store לא מורידים סיכומי SHA-256 מ-GitHub. נבדק רק מה שאפשר לבדוק במחשב הזה.",
            "The Microsoft Store build does not download SHA-256 sums from GitHub. Only what this PC can check was checked.",
            "Сборка Microsoft Store не скачивает суммы SHA-256 с GitHub. Проверено только то, что можно проверить на этом компьютере.",
            "إصدار Microsoft Store لا ينزّل مجاميع SHA-256 من GitHub. تم فحص ما يمكن فحصه على هذا الجهاز فقط.",
            "La versión de Microsoft Store no descarga sumas SHA-256 de GitHub. Solo se comprobó lo que este PC puede comprobar.",
            "La version Microsoft Store ne télécharge pas les sommes SHA-256 depuis GitHub. Seul ce que ce PC peut vérifier a été vérifié.",
            "Die Microsoft-Store-Version lädt keine SHA-256-Summen von GitHub. Geprüft wurde nur, was dieser PC prüfen kann.",
            "A versão da Microsoft Store não baixa somas SHA-256 do GitHub. Só foi verificado o que este PC consegue verificar.",
            "Microsoft Store 版本不会从 GitHub 下载 SHA-256 校验和。只检查了这台电脑能检查的内容。");
        Put(tr, "הקובץ {0} השתנה או שובש אחרי ההתקנה.",
            "The file {0} was changed or tampered with after install.",
            "Файл {0} был изменён или повреждён после установки.",
            "تم تغيير الملف {0} أو العبث به بعد التثبيت.",
            "El archivo {0} se cambió o se alteró después de la instalación.",
            "Le fichier {0} a été modifié ou altéré après l'installation.",
            "Die Datei {0} wurde nach der Installation geändert oder manipuliert.",
            "O arquivo {0} foi alterado ou adulterado depois da instalação.",
            "文件 {0} 在安装后被更改或篡改。");
        Put(tr, "הווידג'ט מהקהילה {0} השתנה או שובש אחרי ההתקנה.",
            "The community widget {0} was changed or tampered with after install.",
            "Виджет сообщества {0} был изменён или повреждён после установки.",
            "تم تغيير أداة المجتمع {0} أو العبث بها بعد التثبيت.",
            "El widget de la comunidad {0} se cambió o se alteró después de la instalación.",
            "Le widget communautaire {0} a été modifié ou altéré après l'installation.",
            "Das Community-Widget {0} wurde nach der Installation geändert oder manipuliert.",
            "O widget da comunidade {0} foi alterado ou adulterado depois da instalação.",
            "社区小组件 {0} 在安装后被更改或篡改。");
        Put(tr, "חסר סיכום SHA-256 רשמי לקובץ {0}.",
            "There is no official SHA-256 for the file {0}.",
            "Нет официального SHA-256 для файла {0}.",
            "لا يوجد SHA-256 رسمي للملف {0}.",
            "No hay un SHA-256 oficial para el archivo {0}.",
            "Il n'y a pas de SHA-256 officiel pour le fichier {0}.",
            "Für die Datei {0} gibt es keinen offiziellen SHA-256.",
            "Não há um SHA-256 oficial para o arquivo {0}.",
            "文件 {0} 没有官方 SHA-256。");
        Put(tr, "תיקיית הווידג'טים", "Widgets folder", "Папка виджетов", "مجلد الأدوات", "Carpeta de widgets", "Dossier des widgets", "Widget-Ordner", "Pasta de widgets", "小组件文件夹");
        Put(tr, "תיקיית התוכנה", "App folder", "Папка программы", "مجلد التطبيق", "Carpeta de la app", "Dossier de l'application", "App-Ordner", "Pasta do aplicativo", "应用文件夹");
        Put(tr, "פותח את התיקייה בסייר הקבצים.",
            "Opens the folder in File Explorer.",
            "Открывает папку в проводнике.",
            "يفتح المجلد في مستكشف الملفات.",
            "Abre la carpeta en el Explorador de archivos.",
            "Ouvre le dossier dans l'Explorateur de fichiers.",
            "Öffnet den Ordner im Datei-Explorer.",
            "Abre a pasta no Explorador de Arquivos.",
            "在文件资源管理器中打开该文件夹。");
        Put(tr, "מתחבר לאינטרנט רק לפי ההגדרות שלך",
            "Uses the internet only with your current settings",
            "Подключается к интернету только при текущих настройках",
            "يتصل بالإنترنت فقط وفق إعداداتك الحالية",
            "Usa internet solo con tu configuración actual",
            "Utilise Internet uniquement avec vos réglages actuels",
            "Nutzt das Internet nur mit Ihren aktuellen Einstellungen",
            "Usa a internet só com as suas configurações atuais",
            "仅在你当前的设置下联网");
        Put(tr, "גיבוי לפני תיקון", "Backup before repair", "Резервная копия перед исправлением", "نسخة احتياطية قبل الإصلاح", "Copia antes de reparar", "Sauvegarde avant réparation", "Sicherung vor der Reparatur", "Backup antes do reparo", "修复前备份");
        Put(tr, "בגרסת Microsoft Store אפשר לתקן מודול רק מהעותק המקומי של החבילה. הורדה מ-GitHub כבויה.",
            "A Microsoft Store build can repair a module only from the local package copy. GitHub download is off.",
            "Сборка Microsoft Store может восстановить модуль только из локальной копии пакета. Загрузка с GitHub отключена.",
            "يمكن لإصدار Microsoft Store إصلاح الوحدة فقط من النسخة المحلية للحزمة. التنزيل من GitHub متوقف.",
            "Una compilación de Microsoft Store solo puede reparar un módulo desde la copia local del paquete. La descarga de GitHub está desactivada.",
            "Une version Microsoft Store ne peut réparer un module qu'à partir de la copie locale du package. Le téléchargement GitHub est désactivé.",
            "Ein Microsoft-Store-Build kann ein Modul nur aus der lokalen Paketkopie reparieren. Der GitHub-Download ist aus.",
            "Uma compilação da Microsoft Store só pode reparar um módulo a partir da cópia local do pacote. O download do GitHub está desligado.",
            "Microsoft Store 版本只能从本地软件包副本修复模块。已关闭从 GitHub 下载。");
        Put(tr, "אין עותק מקומי של המודול. כשיש חיבור ל-GitHub, תיקון מוריד את קובץ המודול הרשמי ובודק SHA-256.",
            "There is no local copy of the module. When GitHub is reachable, Repair downloads the official module file and checks SHA-256.",
            "Локальной копии модуля нет. Если GitHub доступен, восстановление скачивает официальный файл модуля и проверяет SHA-256.",
            "لا توجد نسخة محلية من الوحدة. عند الوصول إلى GitHub، يقوم الإصلاح بتنزيل ملف الوحدة الرسمي ويتحقق من SHA-256.",
            "No hay una copia local del módulo. Cuando GitHub está disponible, Reparar descarga el archivo oficial del módulo y comprueba SHA-256.",
            "Il n'y a pas de copie locale du module. Lorsque GitHub est joignable, Réparer télécharge le fichier officiel du module et vérifie le SHA-256.",
            "Es gibt keine lokale Kopie des Moduls. Wenn GitHub erreichbar ist, lädt Reparieren die offizielle Moduldatei herunter und prüft SHA-256.",
            "Não há uma cópia local do módulo. Quando o GitHub está acessível, Reparar baixa o arquivo oficial do módulo e confere o SHA-256.",
            "没有模块的本地副本。能访问 GitHub 时，修复会下载官方模块文件并校验 SHA-256。");
    }

    static void Put(Dictionary<string, string[]> tr, string he, string en, string ru, string ar, string es, string fr, string de, string pt, string zh)
    {
        if (!tr.ContainsKey(he)) tr[he] = new[] { en, ru, ar, es, fr, de, pt, zh };
    }
}
